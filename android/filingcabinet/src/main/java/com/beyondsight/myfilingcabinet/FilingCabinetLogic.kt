package com.beyondsight.myfilingcabinet

import java.text.DateFormat
import java.util.Date
import java.util.Locale

/** One folder or file, as listed by the Storage Access Framework. */
data class CabinetEntry(
    val documentId: String,
    val name: String,
    val mimeType: String,
    val sizeBytes: Long,
    val modifiedMs: Long,
    val flags: Int,
    /** Folder path above this entry, filled in for search results. */
    val parentPath: String = ""
) {
    val isFolder: Boolean get() = mimeType == FOLDER_MIME

    companion object {
        const val FOLDER_MIME = "vnd.android.document/directory"
    }
}

/**
 * Pure listing and naming logic for My Filing Cabinet, unit-tested
 * without Android. The Windows app lists folders first, then files,
 * each by name; Android does the same so the cabinet feels the same.
 */
/** A place Kenneth can open from the cabinet's Places screen. */
data class CabinetPlace(
    val id: String,
    val name: String,
    /** External-storage document ID, for example primary:Documents. */
    val documentId: String,
    val description: String
)

/** How a folder list is ordered. Folders stay first, like Windows. */
enum class CabinetSort(val id: String, val label: String, val description: String) {
    NAME("name", "Name", "Folders first, then files, each from A to Z."),
    NEWEST("newest", "Newest first", "Folders first, then files, newest changed first."),
    OLDEST("oldest", "Oldest first", "Folders first, then files, oldest changed first."),
    LARGEST("largest", "Largest first", "Folders first, then files, largest first."),
    SMALLEST("smallest", "Smallest first", "Folders first, then files, smallest first.");

    companion object {
        fun fromId(id: String?): CabinetSort =
            entries.firstOrNull { it.id == id } ?: NAME
    }
}

object FilingCabinetLogic {
    const val VERSION = "0.2.0"

    const val ANDROID_LIMIT =
        "My Filing Cabinet is its own file manager app. Android does not " +
            "let any app view the entire file system. System folders and " +
            "other apps' private files stay blocked. Places opens the " +
            "folders Android allows, once you allow each one."

    /** Places in the order TalkBack meets them. */
    val PLACES = listOf(
        CabinetPlace(
            "internal", "Internal storage", "primary:",
            "Internal storage. The main storage on this phone, with " +
                "Documents, Download, Pictures, Music, and Movies inside it."
        ),
        CabinetPlace(
            "documents", "Documents", "primary:Documents",
            "Documents. Your documents folder."
        ),
        CabinetPlace(
            "download", "Download", "primary:Download",
            "Download. Files downloaded to this phone."
        ),
        CabinetPlace(
            "pictures", "Pictures", "primary:Pictures",
            "Pictures. Your pictures folder."
        ),
        CabinetPlace(
            "music", "Music", "primary:Music",
            "Music. Your music folder."
        ),
        CabinetPlace(
            "movies", "Movies", "primary:Movies",
            "Movies. Your movies folder."
        )
    )

    fun placeById(id: String?): CabinetPlace? = PLACES.firstOrNull { it.id == id }

    /**
     * True when a granted folder already covers a place, so no new
     * picker is needed. Internal storage (primary:) covers every
     * place below it.
     */
    fun covers(grantedDocumentId: String, placeDocumentId: String): Boolean {
        if (grantedDocumentId == placeDocumentId) return true
        val granted = grantedDocumentId.trimEnd('/')
        // Internal storage itself is "primary:", and its children
        // are "primary:Documents" and so on, with no slash between.
        if (granted.endsWith(":")) return placeDocumentId.startsWith(granted)
        return placeDocumentId.startsWith("$granted/")
    }

    /** One content description for a Places row, read once. */
    fun placeDescription(place: CabinetPlace, allowed: Boolean, index: Int, total: Int): String =
        buildString {
            append(place.description).append(" ")
            append(
                if (allowed) "Allowed already. Double tap to open."
                else "Not allowed yet. Double tap, then choose Use this folder and Allow in Android's picker."
            )
            append(" ").append(index + 1).append(" of ").append(total).append(".")
        }

    fun sorted(
        entries: List<CabinetEntry>,
        sort: CabinetSort = CabinetSort.NAME
    ): List<CabinetEntry> {
        val byName = compareBy<CabinetEntry> { it.name.lowercase(Locale.US) }
        val withinKind = when (sort) {
            CabinetSort.NAME -> byName
            CabinetSort.NEWEST ->
                compareByDescending<CabinetEntry> { it.modifiedMs }.then(byName)
            CabinetSort.OLDEST ->
                compareBy<CabinetEntry> { it.modifiedMs }.then(byName)
            CabinetSort.LARGEST ->
                compareByDescending<CabinetEntry> { it.sizeBytes }.then(byName)
            CabinetSort.SMALLEST ->
                compareBy<CabinetEntry> { it.sizeBytes }.then(byName)
        }
        return entries.sortedWith(
            compareByDescending<CabinetEntry> { it.isFolder }.then(withinKind)
        )
    }

    /** Plain kind words, so TalkBack does not read raw MIME types. */
    fun kindLabel(entry: CabinetEntry): String = when {
        entry.isFolder -> "Folder"
        entry.mimeType.startsWith("text/") -> "Text file"
        entry.mimeType.startsWith("image/") -> "Picture"
        entry.mimeType.startsWith("audio/") -> "Audio file"
        entry.mimeType.startsWith("video/") -> "Video file"
        entry.mimeType == "application/pdf" -> "PDF file"
        entry.mimeType == "application/vnd.android.package-archive" -> "Android app package"
        entry.mimeType.isBlank() -> "File"
        else -> "File"
    }

    /** Properties in plain words, one screen TalkBack can read through. */
    fun propertiesText(
        entry: CabinetEntry,
        location: String,
        folderItemCount: Int? = null,
        folderSizeBytes: Long? = null
    ): String = buildString {
        append(entry.name).append(". ")
        append("Kind: ").append(kindLabel(entry)).append(". ")
        if (entry.isFolder) {
            if (folderItemCount != null) {
                append("Contains ").append(folderItemCount)
                append(if (folderItemCount == 1) " item" else " items")
                append(", counting folders inside it. ")
            }
            if (folderSizeBytes != null) {
                append("Size: ").append(formatSize(folderSizeBytes)).append(". ")
            }
        } else {
            append("Size: ").append(formatSize(entry.sizeBytes)).append(". ")
            if (entry.mimeType.isNotBlank()) {
                append("Type: ").append(entry.mimeType).append(". ")
            }
        }
        val date = formatDate(entry.modifiedMs)
        if (date.isNotEmpty()) append("Changed ").append(date).append(". ")
        if (location.isNotBlank()) append("Location: ").append(location).append(".")
    }

    /** Free-space words for the Places screen. */
    fun storageText(freeBytes: Long, totalBytes: Long): String =
        if (freeBytes < 0 || totalBytes <= 0) ""
        else "Storage: " + formatSize(freeBytes) + " free of " +
            formatSize(totalBytes) + "."

    /** Plain-words size TalkBack can read in one breath. */
    fun formatSize(bytes: Long): String = when {
        bytes < 0 -> "size unknown"
        bytes < 1024 -> if (bytes == 1L) "1 byte" else "$bytes bytes"
        bytes < 1024 * 1024 -> oneDecimal(bytes / 1024.0) + " kilobytes"
        bytes < 1024L * 1024 * 1024 -> oneDecimal(bytes / (1024.0 * 1024)) + " megabytes"
        else -> oneDecimal(bytes / (1024.0 * 1024 * 1024)) + " gigabytes"
    }

    private fun oneDecimal(value: Double): String {
        val rounded = Math.round(value * 10) / 10.0
        return if (rounded == rounded.toLong().toDouble()) rounded.toLong().toString()
        else rounded.toString()
    }

    fun formatDate(modifiedMs: Long): String =
        if (modifiedMs <= 0) ""
        else DateFormat.getDateInstance(DateFormat.MEDIUM).format(Date(modifiedMs))

    /**
     * The one content description a row carries: name, kind, size,
     * date, and position, read once with no repeat.
     */
    fun spokenDescription(entry: CabinetEntry, index: Int, total: Int): String =
        buildString {
            append(entry.name).append(". ")
            if (entry.parentPath.isNotEmpty()) {
                append("In ").append(entry.parentPath).append(". ")
            }
            if (entry.isFolder) {
                append("Folder. ")
            } else {
                append(kindLabel(entry)).append(", ")
                    .append(formatSize(entry.sizeBytes)).append(". ")
            }
            val date = formatDate(entry.modifiedMs)
            if (date.isNotEmpty()) append("Changed ").append(date).append(". ")
            append(index + 1).append(" of ").append(total).append(".")
        }

    fun matchesSearch(name: String, query: String): Boolean =
        query.isBlank() || name.lowercase(Locale.US)
            .contains(query.trim().lowercase(Locale.US))

    /** A name that does not collide with what is already in the folder. */
    fun uniqueName(wanted: String, existingNames: Collection<String>): String {
        val taken = existingNames.map { it.lowercase(Locale.US) }.toSet()
        if (wanted.lowercase(Locale.US) !in taken) return wanted
        val dot = wanted.lastIndexOf('.')
        val base = if (dot > 0) wanted.substring(0, dot) else wanted
        val extension = if (dot > 0) wanted.substring(dot) else ""
        var attempt = "$base copy$extension"
        var number = 2
        while (attempt.lowercase(Locale.US) in taken) {
            attempt = "$base copy $number$extension"
            number++
        }
        return attempt
    }

    /** New text files get .txt unless Kenneth typed an extension. */
    fun textFileName(typed: String): String {
        val name = typed.trim()
        return if (name.contains('.')) name else "$name.txt"
    }

    /** Names Android providers refuse or that would confuse the list. */
    fun nameProblem(name: String): String? = when {
        name.isBlank() -> "Type a name first."
        name.contains('/') || name.contains('\\') ->
            "That name has a slash in it. Names cannot contain slashes."
        name == "." || name == ".." -> "That name cannot be used."
        else -> null
    }
}
