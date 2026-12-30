package com.beyondsight.myfilingcabinet

import android.app.Activity
import android.content.Context
import android.content.Intent
import android.media.MediaPlayer
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.os.Handler
import android.os.Environment
import android.os.Looper
import android.os.StatFs
import android.provider.DocumentsContract
import android.view.Gravity
import android.view.accessibility.AccessibilityNodeInfo
import android.widget.Button
import android.widget.EditText
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView
import org.json.JSONArray
import org.json.JSONObject

/**
 * My Filing Cabinet for Android: its own file manager app, and
 * the first small app ported from the Windows launcher. It has
 * its own icon and name, opens Internal storage first when
 * Kenneth has allowed it, and still opens from Network Launcher.
 *
 * Android scoped storage is the plain limit: no app can view the
 * entire file system, and system folders and other apps' private
 * files stay blocked. The Places screen offers Internal storage,
 * Documents, Download, Pictures, Music, and Movies through
 * Android's folder picker (Storage Access Framework), opening the
 * picker at each place. Every allowed place is remembered, places
 * can be switched, and the last folder is restored. Inside a
 * folder it lists folders and files, opens files
 * with other apps, and renames, deletes (with confirmation),
 * copies, cuts, pastes, searches, and creates folders and text
 * files where the folder's provider allows it. There is no
 * Recycle Bin on Android: delete here is permanent, and the app
 * says so before it happens.
 *
 * TalkBack-first, standard Android only (Samsung and Pixel both):
 * one content description per row, read once, headings, focus
 * lands on the first entry, and every failure is spoken plainly
 * instead of silence.
 */
class MainActivity : Activity() {
    private data class FolderRef(val documentId: String, val name: String)
    private data class Clipboard(
        val treeUri: Uri,
        val documentId: String,
        val name: String,
        val isFolder: Boolean,
        val cut: Boolean
    )
    private data class RecentEntry(
        val treeUri: Uri,
        val entry: CabinetEntry,
        val openedMs: Long
    )
    private data class Btn(
        val label: String,
        val description: String,
        val action: () -> Unit
    )

    private val handler = Handler(Looper.getMainLooper())
    private var treeUri: Uri? = null
    private val folderStack = mutableListOf<FolderRef>()
    private var clipboard: Clipboard? = null
    private var pendingPlace: CabinetPlace? = null
    private var currentPlaceId: String? = null
    private var currentBack: (() -> Unit)? = null
    private var loadGeneration = 0
    private var player: MediaPlayer? = null

    private val prefs get() = getSharedPreferences("cabinet", Context.MODE_PRIVATE)

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        try {
            playCabinetSound()
            // Migrate the single folder remembered by 0.1.0.
            prefs.getString("treeUri", null)?.let { old ->
                if (prefs.getString("place_custom", null) == null) {
                    prefs.edit().putString("place_custom", old).apply()
                }
            }
            // Its own file manager: Internal storage first when
            // allowed, otherwise Places with Internal storage first
            // for TalkBack focus.
            val internal = FilingCabinetLogic.PLACES.first()
            if (placeRoot(internal)?.second == true) {
                openPlace(internal)
            } else {
                showPlaces()
            }
        } catch (error: Throwable) {
            showError(error)
        }
    }

    override fun onDestroy() {
        player?.release()
        player = null
        super.onDestroy()
    }

    @Deprecated("Back follows the cabinet's own screen stack")
    override fun onBackPressed() {
        val back = currentBack
        if (back != null) {
            try { back() } catch (error: Throwable) { showError(error) }
        } else {
            super.onBackPressed()
        }
    }

    private fun playCabinetSound() {
        // The same real filing-cabinet recording as Windows, after
        // an estimate of TalkBack finishing the first name.
        handler.postDelayed({
            try {
                player = MediaPlayer.create(this, R.raw.icon_filing_cabinet)
                player?.setOnCompletionListener { it.release(); player = null }
                player?.start()
            } catch (_: Throwable) {
                // A missing sound must never take the app down.
            }
        }, 1200)
    }

    // ---- Folder choice (Storage Access Framework) ----

    private fun hasPersistedPermission(uri: Uri): Boolean =
        contentResolver.persistedUriPermissions.any {
            it.uri == uri && it.isReadPermission
        }

    /** Every folder Kenneth has allowed, by place id. */
    private fun grantedRoots(): Map<String, Uri> {
        val roots = linkedMapOf<String, Uri>()
        for (place in FilingCabinetLogic.PLACES) {
            prefs.getString("place_" + place.id, null)?.let { saved ->
                val uri = Uri.parse(saved)
                if (hasPersistedPermission(uri)) roots[place.id] = uri
            }
        }
        prefs.getString("place_custom", null)?.let { saved ->
            val uri = Uri.parse(saved)
            if (hasPersistedPermission(uri)) roots["custom"] = uri
        }
        return roots
    }

    private fun treeDocumentId(uri: Uri): String? = try {
        DocumentsContract.getTreeDocumentId(uri)
    } catch (_: Throwable) {
        null
    }

    /**
     * The granted folder to open for a place, and whether it
     * covers the whole place. A place's own grant wins, but only
     * when the folder Android gave really belongs to that place:
     * a Documents grant saved under another row by an older
     * version does not make that row allowed. A folder inside
     * Download counts for Download, because Android refuses
     * Download itself. An ancestor grant covering the place
     * counts too. Anything else is not allowed, plainly.
     */
    private fun placeRoot(place: CabinetPlace): Pair<Uri, Boolean>? {
        val roots = grantedRoots()
        roots[place.id]?.let { own ->
            val ownId = treeDocumentId(own)
            if (ownId != null &&
                FilingCabinetLogic.grantBelongsToPlace(ownId, place)
            ) {
                return own to FilingCabinetLogic.covers(ownId, place.documentId)
            }
        }
        for (uri in roots.values) {
            val id = treeDocumentId(uri) ?: continue
            if (FilingCabinetLogic.covers(id, place.documentId)) {
                return uri to true
            }
        }
        return null
    }

    private fun placeAllowed(place: CabinetPlace): Boolean =
        if (place.id == "internal") placeRoot(place)?.second == true
        else placeRoot(place) != null

    private fun showPlaces() {
        currentBack = null
        val buttons = mutableListOf<Btn>()
        val hasRecent = recentEntries().isNotEmpty()
        val hasLast = lastFolderLabel() != null
        val total = FilingCabinetLogic.PLACES.size + 2 +
            (if (hasRecent) 1 else 0) + (if (hasLast) 1 else 0)
        FilingCabinetLogic.PLACES.forEachIndexed { index, place ->
            buttons.add(Btn(
                place.name,
                FilingCabinetLogic.placeDescription(
                    place, placeAllowed(place), index, total
                ),
                { openPlace(place) }
            ))
        }
        if (hasRecent) {
            buttons.add(Btn(
                "Recent",
                "Recent. Files and folders opened lately in My Filing Cabinet. " +
                    (buttons.size + 1) + " of " + total + ".",
                { showRecent() }
            ))
        }
        lastFolderLabel()?.let { label ->
            buttons.add(Btn(
                "Continue where I left off",
                "Continue where I left off. Back to $label, the last folder open. " +
                    (buttons.size + 1) + " of " + total + ".",
                { if (!restoreLastFolder()) showPlaces() }
            ))
        }
        buttons.add(Btn(
            "Choose another folder",
            "Choose another folder. Android's folder picker opens anywhere " +
                "Android allows. Pick a folder, then choose Use this folder and Allow. " +
                (buttons.size + 1) + " of " + total + ".",
            { showPickerInstructions(null) }
        ))
        buttons.add(Btn(
            "Help",
            "Help. What My Filing Cabinet can and cannot do. " +
                (buttons.size + 1) + " of " + total + ".",
            { showHelp { showPlaces() } }
        ))
        val storage = storageWords()
        showScreen(
            title = "My Filing Cabinet",
            body = "My Filing Cabinet, your file manager. Places. " +
                FilingCabinetLogic.ANDROID_LIMIT +
                if (storage.isNotEmpty()) " $storage" else "",
            buttons = buttons
        )
    }

    private fun storageWords(): String = try {
        val stat = StatFs(Environment.getExternalStorageDirectory().path)
        FilingCabinetLogic.storageText(stat.availableBytes, stat.totalBytes)
    } catch (_: Throwable) {
        ""
    }

    private fun openPlace(place: CabinetPlace) {
        if (place.id == "internal" && placeRoot(place)?.second != true) {
            // Android refuses the whole Internal storage, so this
            // row explains and points at the folders instead of
            // opening a picker whose Use this folder is greyed out.
            showPickerInstructions(place)
            return
        }
        val found = placeRoot(place)
        if (found == null) {
            showPickerInstructions(place)
            return
        }
        val (covering, coversWholePlace) = found
        treeUri = covering
        currentPlaceId = place.id
        val rootId = treeDocumentId(covering) ?: run {
            showPickerInstructions(place); return
        }
        folderStack.clear()
        if (coversWholePlace && rootId != place.documentId) {
            folderStack.add(FolderRef(rootId, rootName(covering, rootId)))
            folderStack.add(FolderRef(place.documentId, place.name))
        } else {
            // The granted folder itself: the place, or a folder
            // inside Download that Android gave instead.
            folderStack.add(
                FolderRef(
                    rootId,
                    if (rootId == place.documentId) place.name
                    else rootName(covering, rootId)
                )
            )
        }
        recordRecent(
            covering,
            CabinetEntry(
                folderStack.last().documentId, folderStack.last().name,
                CabinetEntry.FOLDER_MIME, -1, 0, 0
            )
        )
        renderFolder()
    }

    /** Spoken Samsung steps first, then the picker. */
    private fun showPickerInstructions(place: CabinetPlace?) {
        currentBack = { showPlaces() }
        val buttons = mutableListOf<Btn>()
        if (place?.id == "internal") {
            for (folderPlace in FilingCabinetLogic.PLACES.drop(1)) {
                buttons.add(Btn(
                    "Allow " + folderPlace.name,
                    "Allow " + folderPlace.name + ". " +
                        if (placeAllowed(folderPlace)) {
                            "Allowed already. Double tap to open it."
                        } else {
                            "Not allowed yet. Double tap for its picker steps."
                        },
                    { openPlace(folderPlace) }
                ))
            }
            buttons.add(Btn(
                "Choose another folder",
                "Choose another folder. Allow any other folder Android offers.",
                { showPickerInstructions(null) }
            ))
        } else {
            buttons.add(Btn(
                "Open Android picker",
                "Open Android picker. " +
                    (place?.let { "Allow " + it.name + "." }
                        ?: "Choose a folder to allow."),
                { pickFolder(place) }
            ))
        }
        buttons.add(Btn("Back to Places", "Back to Places.", { showPlaces() }))
        showScreen(
            title = place?.let { "Allow " + it.name } ?: "Choose another folder",
            body = FilingCabinetLogic.pickerInstructions(place),
            buttons = buttons
        )
    }

    private fun pickFolder(place: CabinetPlace?) {
        pendingPlace = place
        try {
            val intent = Intent(Intent.ACTION_OPEN_DOCUMENT_TREE).apply {
                addFlags(
                    Intent.FLAG_GRANT_READ_URI_PERMISSION or
                        Intent.FLAG_GRANT_WRITE_URI_PERMISSION or
                        Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION or
                        Intent.FLAG_GRANT_PREFIX_URI_PERMISSION
                )
                // Open Android's picker at this place, so Kenneth
                // only has to choose Use this folder and Allow.
                if (place != null) {
                    putExtra(
                        DocumentsContract.EXTRA_INITIAL_URI,
                        DocumentsContract.buildDocumentUri(
                            "com.android.externalstorage.documents",
                            place.documentId
                        )
                    )
                }
            }
            @Suppress("DEPRECATION")
            startActivityForResult(intent, REQUEST_PICK_TREE)
        } catch (error: Throwable) {
            showMessage(
                "Places",
                "Android's folder picker could not open. " + plainError(error)
            ) { showPlaces() }
        }
    }

    private fun lastFolderLabel(): String? =
        prefs.getString("lastLabel", null)?.takeIf { it.isNotBlank() }

    private fun saveLastFolder() {
        val tree = treeUri ?: return
        if (folderStack.isEmpty()) return
        prefs.edit()
            .putString("lastTreeUri", tree.toString())
            .putString("lastPlaceId", currentPlaceId)
            .putString(
                "lastStack",
                folderStack.joinToString("\u001f") { it.documentId + "\u001e" + it.name }
            )
            .putString("lastLabel", folderStack.last().name)
            .apply()
    }

    private fun restoreLastFolder(): Boolean {
        val saved = prefs.getString("lastTreeUri", null)?.let { Uri.parse(it) }
            ?: return false
        if (!hasPersistedPermission(saved)) return false
        val stackText = prefs.getString("lastStack", null) ?: return false
        val stack = stackText.split("\u001f").mapNotNull { part ->
            val pieces = part.split("\u001e", limit = 2)
            if (pieces.size == 2) FolderRef(pieces[0], pieces[1]) else null
        }
        if (stack.isEmpty()) return false
        treeUri = saved
        currentPlaceId = prefs.getString("lastPlaceId", null)
        folderStack.clear()
        folderStack.addAll(stack)
        renderFolder()
        return true
    }

    @Deprecated("Folder picker result")
    override fun onActivityResult(requestCode: Int, resultCode: Int, data: Intent?) {
        super.onActivityResult(requestCode, resultCode, data)
        if (requestCode != REQUEST_PICK_TREE) return
        val place = pendingPlace
        pendingPlace = null
        val uri = data?.data
        if (resultCode != RESULT_OK || uri == null) {
            showMessage(
                "Places",
                (place?.let { it.name + " is still not allowed. " } ?: "") +
                    "No folder was allowed, so nothing changed."
            ) { showPlaces() }
            return
        }
        try {
            val flags = (data.flags and
                (Intent.FLAG_GRANT_READ_URI_PERMISSION or
                    Intent.FLAG_GRANT_WRITE_URI_PERMISSION))
            contentResolver.takePersistableUriPermission(uri, flags)
            val grantedId = treeDocumentId(uri)
            val grantedName = grantedId?.let { rootName(uri, it) }
                ?: "That folder"
            if (place == null) {
                prefs.edit().putString("place_custom", uri.toString()).apply()
                showAllowed(place, uri, grantedName)
                return
            }
            if (grantedId != null &&
                FilingCabinetLogic.grantBelongsToPlace(grantedId, place)
            ) {
                prefs.edit()
                    .putString("place_" + place.id, uri.toString())
                    .apply()
                showAllowed(place, uri, grantedName)
                return
            }
            // Android gave a different folder than the row asked
            // for, for example Documents when Download was tapped.
            // Save it under the place it really is, if it is one,
            // and say plainly that the tapped place is not allowed.
            val realPlace = FilingCabinetLogic.PLACES.firstOrNull {
                grantedId != null && it.documentId == grantedId
            }
            if (realPlace != null) {
                prefs.edit()
                    .putString("place_" + realPlace.id, uri.toString())
                    .apply()
            } else {
                prefs.edit().putString("place_custom", uri.toString()).apply()
            }
            currentBack = { showPlaces() }
            showScreen(
                place.name + " not allowed",
                FilingCabinetLogic.wrongFolderWords(
                    place, grantedName, realPlace?.name
                ),
                listOf(
                    Btn(
                        "Try " + place.name + " again",
                        "Try " + place.name + " again. Hear the picker steps first.",
                        { showPickerInstructions(place) }
                    ),
                    Btn("Places", "Places. See which places are allowed.", {
                        showPlaces()
                    })
                )
            )
        } catch (error: Throwable) {
            showMessage(
                "My Filing Cabinet",
                "That folder could not be kept. " + plainError(error)
            ) { showPlaces() }
        }
    }

    /** Confirm the grant by name before opening anything. */
    private fun showAllowed(place: CabinetPlace?, uri: Uri, grantedName: String) {
        currentBack = { showPlaces() }
        val openLabel = place?.let { "Open " + it.name } ?: "Open $grantedName"
        showScreen(
            (place?.name ?: grantedName) + " allowed",
            FilingCabinetLogic.allowedWords(place, grantedName),
            listOf(
                Btn(openLabel, "$openLabel now.", {
                    if (place != null) {
                        openPlace(place)
                    } else {
                        treeUri = uri
                        currentPlaceId = "custom"
                        openRoot()
                    }
                }),
                Btn("Places", "Places. Allow another folder, or open one.", {
                    showPlaces()
                })
            )
        )
    }

    private fun openRoot() {
        val tree = treeUri ?: run { showPlaces(); return }
        try {
            val rootId = DocumentsContract.getTreeDocumentId(tree)
            folderStack.clear()
            folderStack.add(FolderRef(rootId, rootName(tree, rootId)))
            renderFolder()
        } catch (error: Throwable) {
            showMessage(
                "My Filing Cabinet",
                "The remembered folder could not open. It may have been " +
                    "moved or its permission removed. Choose a place again. " +
                    plainError(error)
            ) { showPlaces() }
        }
    }

    private fun rootName(tree: Uri, rootId: String): String {
        return try {
            val uri = DocumentsContract.buildDocumentUriUsingTree(tree, rootId)
            contentResolver.query(
                uri,
                arrayOf(DocumentsContract.Document.COLUMN_DISPLAY_NAME),
                null, null, null
            )?.use { cursor ->
                if (cursor.moveToFirst()) cursor.getString(0) else null
            } ?: "My Filing Cabinet"
        } catch (_: Throwable) {
            "My Filing Cabinet"
        }
    }

    // ---- Listing ----

    private fun listChildren(tree: Uri, parentId: String): List<CabinetEntry> {
        val childrenUri =
            DocumentsContract.buildChildDocumentsUriUsingTree(tree, parentId)
        val projection = arrayOf(
            DocumentsContract.Document.COLUMN_DOCUMENT_ID,
            DocumentsContract.Document.COLUMN_DISPLAY_NAME,
            DocumentsContract.Document.COLUMN_MIME_TYPE,
            DocumentsContract.Document.COLUMN_SIZE,
            DocumentsContract.Document.COLUMN_LAST_MODIFIED,
            DocumentsContract.Document.COLUMN_FLAGS
        )
        val entries = mutableListOf<CabinetEntry>()
        contentResolver.query(childrenUri, projection, null, null, null)?.use { cursor ->
            while (cursor.moveToNext()) {
                val id = cursor.getString(0) ?: continue
                val name = cursor.getString(1) ?: "(no name)"
                val mime = cursor.getString(2) ?: ""
                val size = if (cursor.isNull(3)) -1L else cursor.getLong(3)
                val modified = if (cursor.isNull(4)) 0L else cursor.getLong(4)
                val flags = if (cursor.isNull(5)) 0 else cursor.getInt(5)
                entries.add(CabinetEntry(id, name, mime, size, modified, flags))
            }
        }
        return FilingCabinetLogic.sorted(entries, currentSort())
    }

    private fun currentSort(): CabinetSort =
        CabinetSort.fromId(prefs.getString("sort", null))

    private fun renderFolder(status: String = "") {
        val tree = treeUri ?: run { showPlaces(); return }
        val folder = folderStack.lastOrNull() ?: run { openRoot(); return }
        saveLastFolder()
        val generation = ++loadGeneration
        currentBack = if (folderStack.size > 1) {
            { folderStack.removeAt(folderStack.lastIndex); renderFolder() }
        } else {
            { showPlaces() }
        }
        showScreen(
            title = folder.name,
            body = "Opening ${folder.name}.",
            buttons = emptyList()
        )
        Thread {
            try {
                val entries = listChildren(tree, folder.documentId)
                runOnUiThread {
                    if (isFinishing || isDestroyed || generation != loadGeneration) {
                        return@runOnUiThread
                    }
                    showFolderEntries(folder, entries, status)
                }
            } catch (error: Throwable) {
                runOnUiThread {
                    if (isFinishing || isDestroyed || generation != loadGeneration) {
                        return@runOnUiThread
                    }
                    showMessage(
                        folder.name,
                        "This folder could not be read. " + plainError(error) +
                            " You can choose a place.",
                        actionLabel = "Places",
                        action = { showPlaces() }
                    ) { if (folderStack.size > 1) onBackPressed() else showPlaces() }
                }
            }
        }.start()
    }

    private fun showFolderEntries(
        folder: FolderRef,
        entries: List<CabinetEntry>,
        status: String
    ) {
        val folders = entries.count { it.isFolder }
        val files = entries.size - folders
        val body = buildString {
            if (status.isNotEmpty()) append(status).append(" ")
            append("Path: ")
                .append(folderStack.joinToString(", ") { it.name })
                .append(". Sorted by ").append(currentSort().label.lowercase())
                .append(". ")
            if (entries.isEmpty()) {
                append("This folder is empty. Folder actions can create a folder or a text file here.")
            } else {
                append("$folders folders and $files files. ")
                append("Double tap a folder to open it. Double tap a file for its actions. ")
                append("Folder actions is first, for search, new folder, new text file, and paste.")
            }
        }
        val buttons = mutableListOf<Btn>()
        buttons.add(
            Btn(
                "Folder actions",
                "Folder actions. Search, new folder, new text file, paste, and more for ${folder.name}.",
                { showFolderActions(folder, entries) }
            )
        )
        buttons.add(
            Btn(
                "Places",
                "Places. Switch to Internal storage, Documents, Download, " +
                    "Pictures, Music, or Movies.",
                { showPlaces() }
            )
        )
        entries.forEachIndexed { index, entry ->
            buttons.add(
                Btn(
                    entry.name,
                    FilingCabinetLogic.spokenDescription(entry, index, entries.size),
                    { openEntry(entry) { renderFolder() } }
                )
            )
        }
        if (folderStack.size > 1) {
            val parent = folderStack[folderStack.lastIndex - 1]
            buttons.add(
                Btn("Back to ${parent.name}", "Back to ${parent.name}. Up one folder.", {
                    folderStack.removeAt(folderStack.lastIndex)
                    renderFolder()
                })
            )
        }
        currentBack = if (folderStack.size > 1) {
            { folderStack.removeAt(folderStack.lastIndex); renderFolder() }
        } else {
            { showPlaces() }
        }
        showScreen(folder.name, body, buttons)
    }

    private fun openEntry(entry: CabinetEntry, backTo: () -> Unit) {
        treeUri?.let { recordRecent(it, entry) }
        if (entry.isFolder) {
            folderStack.add(FolderRef(entry.documentId, entry.name))
            renderFolder()
        } else {
            showFileActions(entry, backTo)
        }
    }

    // ---- Actions ----

    private fun showFileActions(entry: CabinetEntry, backTo: () -> Unit) {
        val tree = treeUri ?: return
        currentBack = backTo
        val buttons = listOf(
            Btn("Open file", "Open ${entry.name} with another app. Android may ask which app.", {
                openFile(tree, entry)
            }),
            Btn("Share file", "Share ${entry.name} with another app or person. Android asks where to send it.", {
                shareFile(tree, entry)
            }),
            Btn("Properties", "Properties of ${entry.name}. Kind, size, changed date, and location.", {
                showProperties(tree, entry) { showFileActions(entry, backTo) }
            }),
            Btn("Rename", "Rename ${entry.name}.", {
                showPrompt(
                    "Rename",
                    "Type the new name for ${entry.name}.",
                    entry.name,
                    "Rename",
                    { typed -> renameEntry(tree, entry, typed, backTo) },
                    { showFileActions(entry, backTo) }
                )
            }),
            Btn("Copy", "Copy ${entry.name}. Then open a folder and choose Paste here in Folder actions.", {
                clipboard = Clipboard(tree, entry.documentId, entry.name, false, cut = false)
                showMessage(
                    "Copy",
                    "${entry.name} is copied. Open the folder you want, " +
                        "choose Folder actions, then Paste here."
                ) { backTo() }
            }),
            Btn("Cut", "Cut ${entry.name}. It moves when you paste it in another folder.", {
                clipboard = Clipboard(tree, entry.documentId, entry.name, false, cut = true)
                showMessage(
                    "Cut",
                    "${entry.name} is cut. Open the folder you want, " +
                        "choose Folder actions, then Paste here. It moves then, not before."
                ) { backTo() }
            }),
            Btn("Delete", "Delete ${entry.name}. Android has no Recycle Bin here, so this asks first.", {
                showConfirmDelete(entry, backTo)
            }),
            Btn("Back", "Back to the list.", backTo)
        )
        showScreen(
            entry.name,
            FilingCabinetLogic.spokenDescription(entry, 0, 1)
                .replace(" 1 of 1.", ""),
            buttons
        )
    }

    private fun showFolderActions(folder: FolderRef, entries: List<CabinetEntry>) {
        val tree = treeUri ?: return
        val isRoot = folderStack.size <= 1
        currentBack = { renderFolder() }
        val buttons = mutableListOf<Btn>()
        buttons.add(Btn(
            "Search this folder",
            "Search ${folder.name} and the folders below it by name.",
            {
                showPrompt(
                    "Search",
                    "Type part of a name. Search looks in ${folder.name} and below it.",
                    "",
                    "Search",
                    { query -> runSearch(folder, query) },
                    { showFolderActions(folder, entries) }
                )
            }
        ))
        buttons.add(Btn("New folder", "Create a new folder in ${folder.name}.", {
            showPrompt(
                "New folder",
                "Type the new folder's name.",
                "",
                "Create folder",
                { typed -> createEntry(tree, folder, typed, isFolder = true) },
                { showFolderActions(folder, entries) }
            )
        }))
        buttons.add(Btn("New text file", "Create a new plain text file in ${folder.name}.", {
            showPrompt(
                "New text file",
                "Type the new text file's name. .txt is added if you do not type an extension.",
                "",
                "Create text file",
                { typed -> createEntry(tree, folder, typed, isFolder = false) },
                { showFolderActions(folder, entries) }
            )
        }))
        clipboard?.let { clip ->
            buttons.add(Btn(
                "Paste here",
                "Paste ${clip.name} into ${folder.name}." +
                    if (clip.cut) " It moves here." else " A copy is made here.",
                { pasteHere(folder, entries) }
            ))
        }
        if (!isRoot) {
            val asEntry = CabinetEntry(
                folder.documentId, folder.name,
                CabinetEntry.FOLDER_MIME, -1, 0, 0
            )
            buttons.add(Btn("Rename this folder", "Rename ${folder.name}.", {
                showPrompt(
                    "Rename this folder",
                    "Type the new name for ${folder.name}.",
                    folder.name,
                    "Rename",
                    { typed ->
                        renameEntry(tree, asEntry, typed) { renderFolder() }
                    },
                    { showFolderActions(folder, entries) }
                )
            }))
            buttons.add(Btn(
                "Copy this folder",
                "Copy ${folder.name} and everything in it. Then paste in another folder.",
                {
                    clipboard = Clipboard(tree, folder.documentId, folder.name, true, cut = false)
                    showMessage(
                        "Copy this folder",
                        "${folder.name} is copied. Open the folder you want, " +
                            "choose Folder actions, then Paste here."
                    ) { renderFolder() }
                }
            ))
            buttons.add(Btn(
                "Delete this folder",
                "Delete ${folder.name} and everything in it. This asks first, and Android has no Recycle Bin here.",
                { showConfirmDelete(asEntry) { renderFolder() } }
            ))
        }
        buttons.add(Btn(
            "Sort by",
            "Sort by. Now sorted by ${currentSort().label.lowercase()}. " +
                "Name, newest, oldest, largest, or smallest.",
            { showSort(folder, entries) }
        ))
        buttons.add(Btn(
            "Recent",
            "Recent. Files and folders opened lately in My Filing Cabinet.",
            { showRecent() }
        ))
        buttons.add(Btn(
            "Properties of this folder",
            "Properties of ${folder.name}. How many items, size, and location.",
            {
                showProperties(
                    tree,
                    CabinetEntry(
                        folder.documentId, folder.name,
                        CabinetEntry.FOLDER_MIME, -1, 0, 0
                    )
                ) { showFolderActions(folder, entries) }
            }
        ))
        buttons.add(Btn(
            "Places",
            "Places. Switch to Internal storage, Documents, Download, " +
                "Pictures, Music, Movies, or another folder.",
            { showPlaces() }
        ))
        buttons.add(Btn("Help", "Help. What My Filing Cabinet can and cannot do.", {
            showHelp { showFolderActions(folder, entries) }
        }))
        buttons.add(Btn("Back to list", "Back to the list in ${folder.name}.", { renderFolder() }))
        showScreen(
            "Folder actions",
            "Actions for ${folder.name}.",
            buttons
        )
    }


    // ---- Recent, sort, share, properties ----

    private fun recordRecent(tree: Uri, entry: CabinetEntry) {
        try {
            val kept = recentEntries().filterNot {
                it.treeUri == tree && it.entry.documentId == entry.documentId
            }
            val array = JSONArray()
            val all = listOf(
                RecentEntry(tree, entry, System.currentTimeMillis())
            ) + kept
            for (recent in all.take(30)) {
                array.put(JSONObject().apply {
                    put("tree", recent.treeUri.toString())
                    put("id", recent.entry.documentId)
                    put("name", recent.entry.name)
                    put("mime", recent.entry.mimeType)
                    put("size", recent.entry.sizeBytes)
                    put("modified", recent.entry.modifiedMs)
                    put("opened", recent.openedMs)
                })
            }
            prefs.edit().putString("recent", array.toString()).apply()
        } catch (_: Throwable) {
            // Recent is a convenience; never break browsing for it.
        }
    }

    private fun recentEntries(): List<RecentEntry> = try {
        val text = prefs.getString("recent", null) ?: return emptyList()
        val array = JSONArray(text)
        val out = mutableListOf<RecentEntry>()
        for (i in 0 until array.length()) {
            val obj = array.optJSONObject(i) ?: continue
            val tree = Uri.parse(obj.optString("tree"))
            if (!hasPersistedPermission(tree)) continue
            out.add(
                RecentEntry(
                    tree,
                    CabinetEntry(
                        obj.optString("id"),
                        obj.optString("name", "(no name)"),
                        obj.optString("mime"),
                        obj.optLong("size", -1),
                        obj.optLong("modified", 0),
                        0
                    ),
                    obj.optLong("opened", 0)
                )
            )
        }
        out
    } catch (_: Throwable) {
        emptyList()
    }

    private fun showRecent() {
        currentBack = { showPlaces() }
        val recents = recentEntries()
        val buttons = mutableListOf<Btn>()
        recents.forEachIndexed { index, recent ->
            buttons.add(Btn(
                recent.entry.name,
                FilingCabinetLogic.spokenDescription(
                    recent.entry, index, recents.size
                ),
                { openRecent(recent) }
            ))
        }
        buttons.add(Btn("Places", "Places. Internal storage and the other places.", {
            showPlaces()
        }))
        buttons.add(Btn("Back", "Back to Places.", { showPlaces() }))
        showScreen(
            "Recent",
            if (recents.isEmpty()) {
                "Nothing opened yet. Open a folder or file and it will " +
                    "be remembered here."
            } else {
                "Files and folders opened lately, newest first."
            },
            buttons
        )
    }

    private fun openRecent(recent: RecentEntry) {
        treeUri = recent.treeUri
        currentPlaceId = null
        if (recent.entry.isFolder) {
            folderStack.clear()
            folderStack.add(FolderRef(recent.entry.documentId, recent.entry.name))
            recordRecent(recent.treeUri, recent.entry)
            renderFolder()
        } else {
            // Land the stack on the granted root so rename, delete,
            // and Back return to a real list.
            val rootId = treeDocumentId(recent.treeUri)
            folderStack.clear()
            if (rootId != null) {
                folderStack.add(FolderRef(rootId, rootName(recent.treeUri, rootId)))
            }
            recordRecent(recent.treeUri, recent.entry)
            showFileActions(recent.entry) { showRecent() }
        }
    }

    private fun showSort(folder: FolderRef, entries: List<CabinetEntry>) {
        currentBack = { showFolderActions(folder, entries) }
        val current = currentSort()
        val buttons = CabinetSort.entries.map { sort ->
            Btn(
                sort.label + if (sort == current) ", current" else "",
                sort.label + ". " + sort.description +
                    if (sort == current) " This is the current sort." else "",
                {
                    prefs.edit().putString("sort", sort.id).apply()
                    renderFolder("Sorted by ${sort.label.lowercase()}.")
                }
            )
        } + Btn("Back", "Back to Folder actions.", {
            showFolderActions(folder, entries)
        })
        showScreen(
            "Sort by",
            "How ${folder.name} is ordered. Folders stay first. " +
                "Now sorted by ${current.label.lowercase()}.",
            buttons
        )
    }

    private fun shareFile(tree: Uri, entry: CabinetEntry) {
        try {
            val intent = Intent(Intent.ACTION_SEND).apply {
                type = entry.mimeType.ifBlank { "*/*" }
                putExtra(Intent.EXTRA_STREAM, documentUri(tree, entry.documentId))
                addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
            }
            startActivity(Intent.createChooser(intent, "Share ${entry.name}"))
        } catch (error: Throwable) {
            showMessage(
                entry.name,
                "No app on this phone could share ${entry.name}. " +
                    plainError(error)
            ) { renderFolder() }
        }
    }

    private fun showProperties(
        tree: Uri,
        entry: CabinetEntry,
        backTo: () -> Unit
    ) {
        currentBack = backTo
        val location = folderStack.joinToString(", ") { it.name }
        if (!entry.isFolder) {
            showScreen(
                "Properties",
                FilingCabinetLogic.propertiesText(entry, location),
                listOf(
                    Btn("Open file", "Open ${entry.name} with another app.", {
                        openFile(tree, entry)
                    }),
                    Btn("Share file", "Share ${entry.name}.", {
                        shareFile(tree, entry)
                    }),
                    Btn("Back", "Back.", backTo)
                )
            )
            return
        }
        showScreen(
            "Properties",
            "Counting what is in ${entry.name}.",
            emptyList()
        )
        Thread {
            var count = 0
            var size = 0L
            var capped = false
            try {
                val queue = ArrayDeque<String>()
                queue.add(entry.documentId)
                while (queue.isNotEmpty()) {
                    if (count >= 5000) { capped = true; break }
                    val parent = queue.removeFirst()
                    for (child in listChildren(tree, parent)) {
                        count++
                        if (child.isFolder) queue.add(child.documentId)
                        else if (child.sizeBytes > 0) size += child.sizeBytes
                    }
                }
            } catch (_: Throwable) {
                // Say what was counted; a refused folder still gets
                // plain properties below.
            }
            runOnUiThread {
                if (isFinishing || isDestroyed) return@runOnUiThread
                currentBack = backTo
                showScreen(
                    "Properties",
                    FilingCabinetLogic.propertiesText(
                        entry, location, count, size
                    ) + if (capped) {
                        " Counting stopped at 5000 items, so the real " +
                            "count and size are larger."
                    } else "",
                    listOf(Btn("Back", "Back.", backTo))
                )
            }
        }.start()
    }

    private fun showHelp(backTo: () -> Unit) {
        currentBack = backTo
        showScreen(
            "Help",
            "My Filing Cabinet ${FilingCabinetLogic.VERSION} for Android. " +
                "Swipe right and left to move through folders and files. " +
                "Double tap a folder to open it. Double tap a file for Open, " +
                "Rename, Copy, Cut, and Delete. Folder actions, first in every " +
                "folder, holds Search, New folder, New text file, and Paste here. " +
                "Android only lets the cabinet see folders you allowed. " +
                "It will not allow the whole Internal storage or Download " +
                "itself, so allow Documents, Pictures, Music, and Movies " +
                "one at a time in Places, and a folder inside Download. " +
                "Some folders do not allow renaming or deleting; the cabinet " +
                "says so plainly when that happens. Delete is permanent: " +
                "Android has no Recycle Bin for this app. Back goes up one folder.",
            listOf(Btn("Back", "Back.", backTo))
        )
    }

    // ---- Operations ----

    private fun documentUri(tree: Uri, documentId: String): Uri =
        DocumentsContract.buildDocumentUriUsingTree(tree, documentId)

    private fun openFile(tree: Uri, entry: CabinetEntry) {
        try {
            val intent = Intent(Intent.ACTION_VIEW).apply {
                setDataAndType(
                    documentUri(tree, entry.documentId),
                    entry.mimeType.ifBlank { "*/*" }
                )
                addFlags(
                    Intent.FLAG_GRANT_READ_URI_PERMISSION or
                        Intent.FLAG_GRANT_WRITE_URI_PERMISSION
                )
            }
            startActivity(Intent.createChooser(intent, "Open ${entry.name} with"))
        } catch (error: Throwable) {
            showMessage(
                entry.name,
                "No app on this phone opened ${entry.name}. " + plainError(error)
            ) { renderFolder() }
        }
    }

    private fun renameEntry(
        tree: Uri,
        entry: CabinetEntry,
        typed: String,
        backTo: () -> Unit
    ) {
        val newName = typed.trim()
        FilingCabinetLogic.nameProblem(newName)?.let { problem ->
            showMessage("Rename", problem) { backTo() }
            return
        }
        runWork("Renaming ${entry.name}.", {
            val renamed = DocumentsContract.renameDocument(
                contentResolver, documentUri(tree, entry.documentId), newName
            ) ?: throw IllegalStateException(
                "This folder does not allow renaming here."
            )
            // Keep the folder stack honest after a folder rename.
            val index = folderStack.indexOfFirst { it.documentId == entry.documentId }
            if (index >= 0) {
                val newId = try {
                    DocumentsContract.getDocumentId(renamed)
                } catch (_: Throwable) {
                    entry.documentId
                }
                folderStack[index] = FolderRef(newId, newName)
            }
            "Renamed to $newName."
        }) { message -> renderFolder(message) }
    }

    private fun createEntry(
        tree: Uri,
        folder: FolderRef,
        typed: String,
        isFolder: Boolean
    ) {
        val name = if (isFolder) typed.trim() else FilingCabinetLogic.textFileName(typed)
        FilingCabinetLogic.nameProblem(name)?.let { problem ->
            showMessage(if (isFolder) "New folder" else "New text file", problem) {
                renderFolder()
            }
            return
        }
        runWork("Creating $name.", {
            val existing = listChildren(tree, folder.documentId).map { it.name }
            val finalName = FilingCabinetLogic.uniqueName(name, existing)
            DocumentsContract.createDocument(
                contentResolver,
                documentUri(tree, folder.documentId),
                if (isFolder) CabinetEntry.FOLDER_MIME else "text/plain",
                finalName
            ) ?: throw IllegalStateException(
                "This folder does not allow creating here."
            )
            if (isFolder) "Folder $finalName created." else "Text file $finalName created."
        }) { message -> renderFolder(message) }
    }

    private fun showConfirmDelete(entry: CabinetEntry, backTo: () -> Unit) {
        val tree = treeUri ?: return
        currentBack = backTo
        val what = if (entry.isFolder) {
            "${entry.name} and everything in it"
        } else entry.name
        showScreen(
            "Delete?",
            "Delete $what? Android has no Recycle Bin for this app, " +
                "so this cannot be undone.",
            listOf(
                Btn("Delete permanently", "Delete $what permanently.", {
                    runWork("Deleting ${entry.name}.", {
                        deleteRecursive(tree, entry.documentId)
                        if (entry.isFolder) {
                            // Leave the deleted folder if we are inside it.
                            val index = folderStack.indexOfFirst {
                                it.documentId == entry.documentId
                            }
                            if (index > 0) {
                                while (folderStack.size > index) {
                                    folderStack.removeAt(folderStack.lastIndex)
                                }
                            } else if (index == 0) {
                                folderStack.clear()
                                val editor = prefs.edit()
                                    .remove("treeUri")
                                    .remove("lastTreeUri")
                                    .remove("lastStack")
                                    .remove("lastLabel")
                                currentPlaceId?.let { editor.remove("place_" + it) }
                                editor.apply()
                                treeUri = null
                                currentPlaceId = null
                            }
                        }
                        "Deleted ${entry.name}."
                    }) { message ->
                        if (folderStack.isEmpty()) showPlaces()
                        else renderFolder(message)
                    }
                }),
                Btn("Cancel", "Cancel. Keep $what.", backTo)
            )
        )
    }

    private fun deleteRecursive(tree: Uri, documentId: String) {
        // Children first, so providers that refuse non-empty
        // folders still delete cleanly.
        try {
            for (child in listChildren(tree, documentId)) {
                deleteRecursive(tree, child.documentId)
            }
        } catch (_: Throwable) {
            // Not a folder, or listing refused: delete directly.
        }
        val deleted = DocumentsContract.deleteDocument(
            contentResolver, documentUri(tree, documentId)
        )
        if (!deleted) {
            throw IllegalStateException("This folder does not allow deleting here.")
        }
    }

    private fun pasteHere(folder: FolderRef, entries: List<CabinetEntry>) {
        val tree = treeUri ?: return
        val clip = clipboard ?: run {
            showMessage("Paste here", "Nothing is copied or cut yet.") { renderFolder() }
            return
        }
        if (clip.documentId == folder.documentId ||
            (clip.isFolder && folderStack.any { it.documentId == clip.documentId })) {
            showMessage(
                "Paste here",
                "${clip.name} cannot be pasted into itself or into a folder inside it."
            ) { renderFolder() }
            return
        }
        runWork("Pasting ${clip.name}.", {
            val finalName = FilingCabinetLogic.uniqueName(
                clip.name, entries.map { it.name }
            )
            copyRecursive(
                clip.treeUri, clip.documentId, clip.name, clip.isFolder,
                tree, folder.documentId, finalName
            )
            if (clip.cut) {
                deleteRecursive(clip.treeUri, clip.documentId)
                clipboard = null
                "Moved $finalName here."
            } else {
                "Copied $finalName here."
            }
        }) { message -> renderFolder(message) }
    }

    private fun copyRecursive(
        sourceTree: Uri,
        sourceId: String,
        sourceName: String,
        isFolder: Boolean,
        destTree: Uri,
        destFolderId: String,
        destName: String
    ) {
        if (!isFolder) {
            val mime = mimeOf(sourceTree, sourceId)
            val created = DocumentsContract.createDocument(
                contentResolver, documentUri(destTree, destFolderId),
                mime.ifBlank { "application/octet-stream" }, destName
            ) ?: throw IllegalStateException("This folder does not allow creating here.")
            val input = contentResolver.openInputStream(documentUri(sourceTree, sourceId))
                ?: throw IllegalStateException("Could not read $sourceName.")
            val output = contentResolver.openOutputStream(created, "w")
                ?: throw IllegalStateException("Could not write $destName.")
            input.use { ins -> output.use { outs -> ins.copyTo(outs) } }
            return
        }
        val createdFolder = DocumentsContract.createDocument(
            contentResolver, documentUri(destTree, destFolderId),
            CabinetEntry.FOLDER_MIME, destName
        ) ?: throw IllegalStateException("This folder does not allow creating here.")
        val newFolderId = DocumentsContract.getDocumentId(createdFolder)
        for (child in listChildren(sourceTree, sourceId)) {
            copyRecursive(
                sourceTree, child.documentId, child.name, child.isFolder,
                destTree, newFolderId, child.name
            )
        }
    }

    private fun mimeOf(tree: Uri, documentId: String): String {
        return try {
            contentResolver.query(
                documentUri(tree, documentId),
                arrayOf(DocumentsContract.Document.COLUMN_MIME_TYPE),
                null, null, null
            )?.use { cursor -> if (cursor.moveToFirst()) cursor.getString(0) else null }
                ?: ""
        } catch (_: Throwable) {
            ""
        }
    }

    private fun runSearch(folder: FolderRef, query: String) {
        val tree = treeUri ?: return
        if (query.isBlank()) {
            showMessage("Search", "Type part of a name first.") { renderFolder() }
            return
        }
        currentBack = { renderFolder() }
        showScreen("Search", "Searching ${folder.name} for $query.", emptyList())
        Thread {
            try {
                val results = mutableListOf<CabinetEntry>()
                val queue = ArrayDeque<Pair<String, String>>()
                queue.add(folder.documentId to folder.name)
                var visited = 0
                while (queue.isNotEmpty() && visited < 2000 && results.size < 200) {
                    val (parentId, path) = queue.removeFirst()
                    visited++
                    for (child in listChildren(tree, parentId)) {
                        if (FilingCabinetLogic.matchesSearch(child.name, query)) {
                            results.add(child.copy(parentPath = path))
                        }
                        if (child.isFolder) {
                            queue.add(child.documentId to "$path, ${child.name}")
                        }
                    }
                }
                val sorted = FilingCabinetLogic.sorted(results, currentSort())
                runOnUiThread {
                    if (isFinishing || isDestroyed) return@runOnUiThread
                    showSearchResults(folder, query, sorted)
                }
            } catch (error: Throwable) {
                runOnUiThread {
                    if (isFinishing || isDestroyed) return@runOnUiThread
                    showMessage(
                        "Search",
                        "The search could not finish. " + plainError(error)
                    ) { renderFolder() }
                }
            }
        }.start()
    }

    private fun showSearchResults(
        folder: FolderRef,
        query: String,
        results: List<CabinetEntry>
    ) {
        currentBack = { renderFolder() }
        val buttons = mutableListOf<Btn>()
        results.forEachIndexed { index, entry ->
            buttons.add(Btn(
                entry.name,
                FilingCabinetLogic.spokenDescription(entry, index, results.size),
                {
                    if (entry.isFolder) {
                        // Jump straight there; Back returns to the
                        // folder the search started from.
                        folderStack.add(FolderRef(entry.documentId, entry.name))
                        renderFolder()
                    } else {
                        showFileActions(entry) {
                            showSearchResults(folder, query, results)
                        }
                    }
                }
            ))
        }
        buttons.add(Btn("Back to ${folder.name}", "Back to ${folder.name}.", { renderFolder() }))
        showScreen(
            "Search results",
            if (results.isEmpty()) {
                "Nothing named like $query was found in ${folder.name} or below it."
            } else {
                "${results.size} found for $query in ${folder.name} and below it."
            },
            buttons
        )
    }

    /** Background work with a spoken start, result, or plain error. */
    private fun runWork(
        workingMessage: String,
        work: () -> String,
        done: (String) -> Unit
    ) {
        currentBack = null
        showScreen("My Filing Cabinet", workingMessage, emptyList())
        Thread {
            try {
                val message = work()
                runOnUiThread {
                    if (!isFinishing && !isDestroyed) done(message)
                }
            } catch (error: Throwable) {
                runOnUiThread {
                    if (!isFinishing && !isDestroyed) {
                        showMessage(
                            "My Filing Cabinet",
                            "That did not work. " + plainError(error)
                        ) { if (folderStack.isEmpty()) showPlaces() else renderFolder() }
                    }
                }
            }
        }.start()
    }

    private fun plainError(error: Throwable): String =
        error.message?.takeIf { it.isNotBlank() } ?: error.javaClass.simpleName

    // ---- Screens (same shape as the launcher shell) ----

    private fun showScreen(title: String, body: String, buttons: List<Btn>) {
        val column = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(dp(16), dp(16), dp(16), dp(16))
        }
        val heading = TextView(this).apply {
            text = title
            textSize = 26f
            gravity = Gravity.START
            isFocusable = true
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
                isAccessibilityHeading = true
            }
            contentDescription = title
        }
        column.addView(heading)
        if (body.isNotEmpty()) {
            column.addView(TextView(this).apply {
                text = body
                textSize = 20f
                isFocusable = true
                contentDescription = body
            })
        }
        var firstButton: Button? = null
        for (btn in buttons) {
            val button = Button(this).apply {
                text = btn.label
                textSize = 20f
                isAllCaps = false
                gravity = Gravity.START or Gravity.CENTER_VERTICAL
                minHeight = dp(64)
                contentDescription = btn.description
                setOnClickListener {
                    try { btn.action() } catch (error: Throwable) { showError(error) }
                }
            }
            if (firstButton == null) firstButton = button
            column.addView(
                button,
                LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT,
                    LinearLayout.LayoutParams.WRAP_CONTENT
                ).apply { topMargin = dp(8) }
            )
        }
        setContentView(ScrollView(this).apply { addView(column) })
        this.title = title
        // Land TalkBack on the first entry, not nowhere.
        val focusTarget: android.view.View = firstButton ?: heading
        focusTarget.post {
            focusTarget.requestFocus()
            focusTarget.performAccessibilityAction(
                AccessibilityNodeInfo.ACTION_ACCESSIBILITY_FOCUS, null
            )
        }
    }

    private fun showMessage(
        title: String,
        message: String,
        actionLabel: String? = null,
        action: (() -> Unit)? = null,
        backTo: () -> Unit
    ) {
        currentBack = backTo
        val buttons = mutableListOf<Btn>()
        if (actionLabel != null && action != null) {
            buttons.add(Btn(actionLabel, actionLabel, action))
        }
        buttons.add(Btn("Back", "Back. Return to the previous screen.", backTo))
        showScreen(title, message, buttons)
    }

    private fun showPrompt(
        title: String,
        body: String,
        initial: String,
        submitLabel: String,
        submit: (String) -> Unit,
        backTo: () -> Unit
    ) {
        currentBack = backTo
        val column = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(dp(16), dp(16), dp(16), dp(16))
        }
        val heading = TextView(this).apply {
            text = title
            textSize = 26f
            isFocusable = true
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
                isAccessibilityHeading = true
            }
            contentDescription = title
        }
        val bodyView = TextView(this).apply {
            text = body
            textSize = 20f
            isFocusable = true
            contentDescription = body
        }
        val edit = EditText(this).apply {
            setText(initial)
            setSelection(text.length)
            textSize = 20f
            minHeight = dp(64)
            contentDescription = "$title. Type here."
            hint = title
        }
        val submitButton = Button(this).apply {
            text = submitLabel
            textSize = 20f
            isAllCaps = false
            minHeight = dp(64)
            contentDescription = submitLabel
            setOnClickListener {
                try { submit(edit.text.toString()) }
                catch (error: Throwable) { showError(error) }
            }
        }
        val backButton = Button(this).apply {
            text = "Back"
            textSize = 20f
            isAllCaps = false
            minHeight = dp(64)
            contentDescription = "Back. Return to the previous screen."
            setOnClickListener { backTo() }
        }
        column.addView(heading)
        column.addView(bodyView)
        column.addView(edit)
        column.addView(submitButton, LinearLayout.LayoutParams(
            LinearLayout.LayoutParams.MATCH_PARENT,
            LinearLayout.LayoutParams.WRAP_CONTENT
        ).apply { topMargin = dp(8) })
        column.addView(backButton, LinearLayout.LayoutParams(
            LinearLayout.LayoutParams.MATCH_PARENT,
            LinearLayout.LayoutParams.WRAP_CONTENT
        ).apply { topMargin = dp(8) })
        setContentView(ScrollView(this).apply { addView(column) })
        this.title = title
        edit.post {
            edit.requestFocus()
            edit.performAccessibilityAction(
                AccessibilityNodeInfo.ACTION_ACCESSIBILITY_FOCUS, null
            )
        }
    }

    private fun showError(error: Throwable) {
        val message = "My Filing Cabinet hit a problem and stayed open. " +
            plainError(error)
        currentBack = { if (folderStack.isEmpty()) showPlaces() else renderFolder() }
        showScreen(
            "My Filing Cabinet",
            message,
            listOf(Btn("Back", "Back.", { currentBack?.invoke() }))
        )
    }

    private fun dp(value: Int): Int =
        (value * resources.displayMetrics.density).toInt()

    companion object {
        private const val REQUEST_PICK_TREE = 1
    }
}
