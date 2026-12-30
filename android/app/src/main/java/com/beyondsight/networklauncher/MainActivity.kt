package com.beyondsight.networklauncher

import android.app.Activity
import android.app.DownloadManager
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import android.net.Uri
import android.os.Environment
import android.provider.Settings
import android.media.AudioAttributes
import android.media.SoundPool
import android.os.Build
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.view.Gravity
import android.view.View
import android.view.accessibility.AccessibilityEvent
import android.view.accessibility.AccessibilityNodeInfo
import android.widget.Button
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView
import org.json.JSONArray
import java.io.File
import java.net.HttpURLConnection
import java.net.URL
import java.security.MessageDigest
import java.text.DateFormat
import java.util.Date

/**
 * TalkBack-first shell. Standard Android only: no Samsung or
 * Pixel specific APIs, so the same APK serves both.
 *
 * Each row is one Button whose content description carries name,
 * description, and position once, so TalkBack does not read the
 * visible text and then repeat it. The audio icon (the same real
 * CC0 recordings as Windows) is scheduled after an estimate of
 * TalkBack finishing the name, and cancelled by moving on or
 * opening, matching Kenneth's Windows timing rule.
 */
class MainActivity : Activity() {
    private val handler = Handler(Looper.getMainLooper())
    private var soundPool: SoundPool? = null
    private val soundIds = mutableMapOf<String, Int>()
    private var pendingSound: Runnable? = null
    private val stack = ArrayDeque<LauncherScreen>()
    private var downloadReceiver: BroadcastReceiver? = null
    private var pendingUpdate: AndroidUpdate? = null

    private val updaterPrefs get() = getSharedPreferences("updater", Context.MODE_PRIVATE)

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        try {
            setUpSounds()
            show(LauncherCatalog.home, push = false)
            registerDownloadReceiver()
            checkPendingDownload()
            checkForUpdates(manual = false)
        } catch (error: Throwable) {
            showError(error)
        }
    }

    override fun onResume() {
        super.onResume()
        // Returning from the install-permission settings: open the
        // installer once, never in a loop.
        val prefs = updaterPrefs
        if (prefs.getBoolean("awaitingPermission", false) && canInstallPackages()) {
            prefs.edit().putBoolean("awaitingPermission", false).apply()
            val id = prefs.getLong("pendingDownloadId", -1L)
            if (id > 0 && downloadStatus(id) == DownloadManager.STATUS_SUCCESSFUL &&
                prefs.getLong("installerOpenedForId", -1L) != id) {
                verifyThenInstall(id)
            } else if (!prefs.getString("pendingApkUrl", "").isNullOrEmpty() &&
                prefs.getBoolean("downloadWaitingOnPermission", false)) {
                prefs.edit().putBoolean("downloadWaitingOnPermission", false).apply()
                enqueueDownload()
            }
        }
    }

    override fun onDestroy() {
        downloadReceiver?.let { try { unregisterReceiver(it) } catch (_: Throwable) {} }
        downloadReceiver = null
        cancelPendingSound()
        soundPool?.release()
        soundPool = null
        super.onDestroy()
    }

    @Deprecated("Back is handled here for the launcher stack")
    override fun onBackPressed() {
        cancelPendingSound()
        if (stack.size > 1) {
            stack.removeLast()
            render(stack.last())
        } else {
            super.onBackPressed()
        }
    }

    private fun setUpSounds() {
        val attributes = AudioAttributes.Builder()
            .setUsage(AudioAttributes.USAGE_ASSISTANCE_ACCESSIBILITY)
            .setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION)
            .build()
        soundPool = SoundPool.Builder()
            .setMaxStreams(1)
            .setAudioAttributes(attributes)
            .build()
        val names = listOf(
            "additional_apps", "app_installer", "bill_keeper", "browser_external",
            "calculation_machine", "calendar", "computer", "control_room",
            "date_and_time", "editor_external", "filing_cabinet", "games",
            "generic", "mail_external", "mailbox", "memory_sequence", "memos",
            "notetastic", "passwords_notebook", "people", "player",
            "player_external", "power_and_exit", "reading_room",
            "recorder_external", "response", "shopping_list", "system_scan",
            "system_utilities", "travel_desk", "useful_apps", "weather",
            "word_processor_external", "writing_desk"
        )
        for (name in names) {
            val resId = resources.getIdentifier("icon_$name", "raw", packageName)
            if (resId != 0) {
                soundPool?.load(this, resId, 1)?.let { soundIds[name] = it }
            }
        }
    }

    private fun scheduleSound(entry: LauncherEntry) {
        cancelPendingSound()
        val soundId = soundIds[entry.sound] ?: soundIds["generic"] ?: return
        val runnable = Runnable {
            try {
                soundPool?.play(soundId, 1f, 1f, 1, 0, 1f)
            } catch (_: Throwable) {
                // A missing sound must never take the launcher down.
            }
        }
        pendingSound = runnable
        handler.postDelayed(runnable, LauncherCatalog.audioIconDelayMs(entry.name))
    }

    private fun cancelPendingSound() {
        pendingSound?.let { handler.removeCallbacks(it) }
        pendingSound = null
    }

    private fun show(screen: LauncherScreen, push: Boolean = true) {
        if (push) stack.addLast(screen) else if (stack.isEmpty()) stack.addLast(screen)
        render(screen)
    }

    private fun render(screen: LauncherScreen) {
        cancelPendingSound()
        val column = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(dp(16), dp(16), dp(16), dp(16))
        }
        val heading = TextView(this).apply {
            text = if (screen.intro.isEmpty()) screen.title else "${screen.intro} ${screen.title}."
            textSize = 26f
            gravity = Gravity.START
            isFocusable = true
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
                isAccessibilityHeading = true
            }
            contentDescription = text
        }
        column.addView(heading)

        var firstButton: Button? = null
        screen.entries.forEachIndexed { index, entry ->
            val button = Button(this).apply {
                text = if (entry.description.isEmpty()) entry.name
                    else "${entry.name}\n${entry.description}"
                textSize = 20f
                isAllCaps = false
                gravity = Gravity.START or Gravity.CENTER_VERTICAL
                minHeight = dp(64)
                contentDescription = buildString {
                    append(entry.name).append(". ")
                    if (entry.description.isNotEmpty()) append(entry.description).append(" ")
                    append(index + 1).append(" of ").append(screen.entries.size).append(".")
                }
                setOnClickListener { open(entry) }
                setOnFocusChangeListener { _, hasFocus ->
                    if (hasFocus) scheduleSound(entry)
                }
                accessibilityDelegate = object : View.AccessibilityDelegate() {
                    override fun sendAccessibilityEvent(host: View, eventType: Int) {
                        if (eventType == AccessibilityEvent.TYPE_VIEW_ACCESSIBILITY_FOCUSED) {
                            scheduleSound(entry)
                        }
                        super.sendAccessibilityEvent(host, eventType)
                    }

                    override fun onInitializeAccessibilityNodeInfo(
                        host: View,
                        info: AccessibilityNodeInfo
                    ) {
                        super.onInitializeAccessibilityNodeInfo(host, info)
                        info.className = Button::class.java.name
                    }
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

        if (stack.size > 1) {
            val back = Button(this).apply {
                text = "Back"
                textSize = 20f
                isAllCaps = false
                minHeight = dp(64)
                contentDescription = "Back. Return to the previous screen."
                setOnClickListener { onBackPressed() }
            }
            column.addView(
                back,
                LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT,
                    LinearLayout.LayoutParams.WRAP_CONTENT
                ).apply { topMargin = dp(16) }
            )
        }

        setContentView(ScrollView(this).apply { addView(column) })
        title = screen.title
        // Land TalkBack on the first entry, like Windows lands on
        // My Filing Cabinet, instead of leaving focus nowhere.
        firstButton?.post {
            firstButton.requestFocus()
            firstButton.performAccessibilityAction(
                AccessibilityNodeInfo.ACTION_ACCESSIBILITY_FOCUS, null
            )
        }
    }

    private fun open(entry: LauncherEntry) {
        cancelPendingSound()
        try {
            when (entry.action) {
                EntryAction.SUBMENU -> show(LauncherScreen(entry.name, entry.children))
                EntryAction.NOT_PORTED -> showMessage(entry.name, entry.notPortedNote)
                EntryAction.DATE_AND_TIME -> {
                    val now = Date()
                    val spoken = DateFormat.getDateTimeInstance(
                        DateFormat.FULL, DateFormat.SHORT
                    ).format(now)
                    showMessage("Date and Time", "It is $spoken.")
                }
                EntryAction.ABOUT -> showMessage(
                    "About this computer",
                    "Network Launcher Android shell 0.1.7. " +
                        "This phone: ${Build.MANUFACTURER} ${Build.MODEL}, " +
                        "Android ${Build.VERSION.RELEASE}. " +
                        "Same Home screen, names, and sounds as Windows; " +
                        "My Filing Cabinet is its own file manager app, The Reading " +
                        "Room reads web pages by ear, and both update through " +
                        "the App installer. The other small " +
                        "apps port one by one in later slices."
                )
                EntryAction.FILING_CABINET -> openSmallApp(filingCabinetSpec)
                EntryAction.INSTALL_FILING_CABINET -> installSmallApp(filingCabinetSpec)
                EntryAction.READING_ROOM -> openSmallApp(readingRoomSpec)
                EntryAction.INSTALL_READING_ROOM -> installSmallApp(readingRoomSpec)
                EntryAction.UPDATE_CHECK -> checkForUpdates(manual = true)
                EntryAction.EXIT_LAUNCHER -> finish()
            }
        } catch (error: Throwable) {
            showError(error)
        }
    }

    private fun showMessage(
        title: String,
        message: String,
        actionLabel: String? = null,
        action: (() -> Unit)? = null,
        secondActionLabel: String? = null,
        secondAction: (() -> Unit)? = null,
        backLabel: String = "Back",
        backAction: (() -> Unit)? = null
    ) {
        cancelPendingSound()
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
        }
        val body = TextView(this).apply {
            text = message
            textSize = 20f
            isFocusable = true
            contentDescription = message
        }
        val back = Button(this).apply {
            text = backLabel
            textSize = 20f
            isAllCaps = false
            minHeight = dp(64)
            contentDescription = "$backLabel. Return to the previous screen."
            setOnClickListener { if (backAction != null) backAction() else render(stack.last()) }
        }
        column.addView(heading)
        column.addView(body)
        if (actionLabel != null && action != null) {
            val actionButton = Button(this).apply {
                text = actionLabel
                textSize = 20f
                isAllCaps = false
                minHeight = dp(64)
                contentDescription = actionLabel
                setOnClickListener { action() }
            }
            column.addView(
                actionButton,
                LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT,
                    LinearLayout.LayoutParams.WRAP_CONTENT
                ).apply { topMargin = dp(16) }
            )
        }
        if (secondActionLabel != null && secondAction != null) {
            val secondButton = Button(this).apply {
                text = secondActionLabel
                textSize = 20f
                isAllCaps = false
                minHeight = dp(64)
                contentDescription = secondActionLabel
                setOnClickListener { secondAction() }
            }
            column.addView(
                secondButton,
                LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT,
                    LinearLayout.LayoutParams.WRAP_CONTENT
                ).apply { topMargin = dp(16) }
            )
        }
        column.addView(
            back,
            LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT,
                LinearLayout.LayoutParams.WRAP_CONTENT
            ).apply { topMargin = dp(16) }
        )
        setContentView(ScrollView(this).apply { addView(column) })
        this.title = title
        body.post {
            body.requestFocus()
            body.performAccessibilityAction(
                AccessibilityNodeInfo.ACTION_ACCESSIBILITY_FOCUS, null
            )
        }
    }


    // ---- In-app updater (0.1.1 onward) ----
    // Checks Kenneth's GitHub Android releases, announces a new
    // version once, downloads the APK, and opens the Android
    // installer. A version already announced never nags again;
    // The Control Room, Are there updates, checks by hand any time.

    private fun canInstallPackages(): Boolean =
        Build.VERSION.SDK_INT < Build.VERSION_CODES.O ||
            packageManager.canRequestPackageInstalls()

    /** All APK assets from Kenneth's GitHub releases, with checksums. */
    private fun fetchReleaseAssets(
        onDone: (List<ReleaseAsset>?) -> Unit
    ) {
        Thread {
            val assets = try {
                val connection = URL(
                    "https://api.github.com/repos/BeyondSight22/network-launcher/releases?per_page=100"
                ).openConnection() as HttpURLConnection
                connection.setRequestProperty("Accept", "application/vnd.github+json")
                connection.setRequestProperty("User-Agent", "NetworkLauncherAndroid")
                connection.connectTimeout = 15000
                connection.readTimeout = 15000
                val body = connection.inputStream.bufferedReader().readText()
                val releases = JSONArray(body)
                val found = mutableListOf<ReleaseAsset>()
                for (i in 0 until releases.length()) {
                    val release = releases.getJSONObject(i)
                    val tag = release.optString("tag_name")
                    val releaseAssets = release.optJSONArray("assets") ?: continue
                    for (j in 0 until releaseAssets.length()) {
                        val asset = releaseAssets.getJSONObject(j)
                        if (asset.optString("name").endsWith(".apk")) {
                            found.add(
                                ReleaseAsset(
                                    tag = tag,
                                    apkUrl = asset.optString("browser_download_url"),
                                    sha256 = DownloadVerification.sha256FromDigest(
                                        asset.optString("digest")
                                    ),
                                    sizeBytes = asset.optLong("size")
                                )
                            )
                        }
                    }
                }
                found
            } catch (error: Throwable) {
                null
            }
            runOnUiThread {
                if (!isFinishing && !isDestroyed) onDone(assets)
            }
        }.start()
    }

    private fun checkForUpdates(manual: Boolean) {
        if (manual) showMessage("Are there updates?", "Checking for Network Launcher updates.")
        fetchReleaseAssets { assets ->
            if (assets == null) {
                if (manual) showMessage(
                    "Are there updates?",
                    "The update check could not finish. Check your internet connection and try again."
                )
                return@fetchReleaseAssets
            }
            val update = AndroidUpdaterLogic.chooseUpdate(assets)
            when {
                update == null -> if (manual) showMessage(
                    "Are there updates?",
                    "Network Launcher ${AndroidUpdaterLogic.CURRENT_VERSION} is up to date."
                )
                manual || updaterPrefs.getString("lastAnnouncedTag", "") != update.tag -> {
                    updaterPrefs.edit()
                        .putString("lastAnnouncedTag", update.tag).apply()
                    showUpdate(update)
                }
                // Already announced once: stay quiet, no loop.
            }
        }
    }

    private fun showUpdate(update: AndroidUpdate) {
        pendingUpdate = update
        showMessage(
            "Update ready",
            "Network Launcher ${update.version} is ready. You have " +
                "${AndroidUpdaterLogic.CURRENT_VERSION}. Download it here, " +
                "then Android asks you to install it.",
            actionLabel = "Download update",
            action = { downloadUpdate(update) },
            backLabel = "Later"
        )
    }

    private fun downloadUpdate(update: AndroidUpdate) {
        startApkDownload(
            label = "Network Launcher ${update.version}",
            url = update.apkUrl,
            fileName = "Network-Launcher-Android-${update.version}-shell.apk",
            sha256 = update.sha256,
            sizeBytes = update.sizeBytes
        )
    }

    // ---- Ported small apps ----
    // Separate APKs like Windows. Home opens one when installed
    // and offers the verified download when it is not; App
    // installer does the same and offers updates by version.

    private fun smallAppLaunchIntent(spec: SmallAppInstallSpec): Intent? {
        for (pkg in listOf(spec.debugPackage, spec.packageName)) {
            try {
                packageManager.getLaunchIntentForPackage(pkg)?.let { return it }
            } catch (_: Throwable) { }
        }
        return null
    }

    private fun openSmallApp(spec: SmallAppInstallSpec) {
        val intent = smallAppLaunchIntent(spec)
        if (intent != null) {
            try {
                startActivity(intent)
                return
            } catch (_: Throwable) {
                // Fall through to the install prompt below.
            }
        }
        showMessage(
            spec.name,
            "${spec.introLine}, and it is not installed on this " +
                "phone yet. Download it here, then Android asks you " +
                "to install it. After that, ${spec.homeLine}",
            actionLabel = "Download ${spec.name}",
            action = { downloadSmallApp(spec, null) },
            backLabel = "Later"
        )
    }

    private fun installedSmallAppVersion(spec: SmallAppInstallSpec): String? {
        for (pkg in listOf(spec.debugPackage, spec.packageName)) {
            try {
                @Suppress("DEPRECATION")
                val info = packageManager.getPackageInfo(pkg, 0)
                SmallAppUpdateLogic.parseInstalledVersion(info.versionName)
                    ?.let { return it }
            } catch (_: Throwable) { }
        }
        return null
    }

    /**
     * App installer road for a ported small app: compare the
     * installed version with the newest release for that app on
     * GitHub and offer install, update, open, or download again,
     * in plain words.
     */
    private fun installSmallApp(spec: SmallAppInstallSpec) {
        val installed = installedSmallAppVersion(spec)
        showMessage(
            spec.name,
            "Checking for the newest ${spec.name}."
        )
        fetchReleaseAssets { assets ->
            val latest = assets?.let {
                SmallAppUpdateLogic.chooseLatest(it, spec.tagPrefix)
            }
            if (latest == null) {
                // No answer from GitHub: offer the catalog version,
                // whose checksum is built in, and say so plainly.
                showMessage(
                    spec.name,
                    "The update check could not finish, so here is the " +
                        "catalog version, ${spec.name} " +
                        "${spec.version}" +
                        if (installed != null) ", to install over your $installed copy."
                        else ", to install.",
                    actionLabel = "Download ${spec.name} ${spec.version}",
                    action = { downloadSmallApp(spec, null) },
                    backLabel = "Later"
                )
                return@fetchReleaseAssets
            }
            when {
                installed == null -> showMessage(
                    spec.name,
                    "${spec.name} ${latest.version} is a separate " +
                        "Android app, like on Windows, and it is not " +
                        "installed on this phone yet. Download it here, " +
                        "then Android asks you to install it.",
                    actionLabel = "Download ${spec.name} ${latest.version}",
                    action = { downloadSmallApp(spec, latest) },
                    backLabel = "Later"
                )
                SmallAppUpdateLogic.updateAvailable(installed, latest.version) ->
                    showMessage(
                        "${spec.name} update",
                        "${spec.name} ${latest.version} is ready. " +
                            "You have $installed. Download the update " +
                            "here, then Android asks you to install it " +
                            "over your copy. ${spec.keptNote}",
                        actionLabel = "Download update ${latest.version}",
                        action = { downloadSmallApp(spec, latest) },
                        secondActionLabel = "Open ${spec.name}",
                        secondAction = { openSmallApp(spec) },
                        backLabel = "Later"
                    )
                else -> showMessage(
                    spec.name,
                    "${spec.name} $installed is up to date. " +
                        spec.homeLine,
                    actionLabel = "Open ${spec.name}",
                    action = { openSmallApp(spec) },
                    secondActionLabel = "Download again ${latest.version}",
                    secondAction = { downloadSmallApp(spec, latest) },
                    backLabel = "Later"
                )
            }
        }
    }

    private fun downloadSmallApp(spec: SmallAppInstallSpec, latest: AndroidUpdate?) {
        if (latest != null) {
            startApkDownload(
                label = "${spec.name} ${latest.version}",
                url = latest.apkUrl,
                fileName = spec.apkFileFor(latest.version),
                sha256 = latest.sha256,
                sizeBytes = latest.sizeBytes
            )
        } else {
            startApkDownload(
                label = "${spec.name} ${spec.version}",
                url = spec.apkUrl,
                fileName = spec.apkFile,
                sha256 = spec.apkSha256,
                sizeBytes = spec.apkSize
            )
        }
    }

    /**
     * One download-and-install road for launcher updates and small
     * apps: install-permission setting when Android asks, then
     * DownloadManager, then the installer once. No loop.
     */
    private fun startApkDownload(
        label: String,
        url: String,
        fileName: String,
        sha256: String,
        sizeBytes: Long
    ) {
        if (sha256.isBlank()) {
            // No published checksum means no verified install.
            showMessage(
                "Download",
                "$label has no published checksum to verify the " +
                    "download against, so Network Launcher will not " +
                    "install it. Try again later."
            )
            return
        }
        updaterPrefs.edit()
            .putString("pendingLabel", label)
            .putString("pendingApkUrl", url)
            .putString("pendingFileName", fileName)
            .putString("pendingSha256", sha256)
            .putLong("pendingSize", sizeBytes)
            .remove("verifiedDownloadId")
            .apply()
        if (!canInstallPackages()) {
            showMessage(
                "Allow installs",
                "Android needs your permission before Network Launcher can " +
                    "install $label. Open the setting, allow installs " +
                    "from Network Launcher, then come back and the " +
                    "download starts.",
                actionLabel = "Open install permission settings",
                action = {
                    updaterPrefs.edit()
                        .putBoolean("awaitingPermission", true)
                        .putBoolean("downloadWaitingOnPermission", true)
                        .apply()
                    try {
                        startActivity(
                            Intent(
                                Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,
                                Uri.parse("package:$packageName")
                            )
                        )
                    } catch (_: Throwable) {
                        render(stack.last())
                    }
                },
                backLabel = "Later"
            )
            return
        }
        enqueueDownload()
    }

    private fun enqueueDownload() {
        val label = updaterPrefs.getString("pendingLabel", "the update") ?: "the update"
        val url = updaterPrefs.getString("pendingApkUrl", "") ?: ""
        val fileName = updaterPrefs.getString("pendingFileName", "download.apk")
            ?: "download.apk"
        if (url.isEmpty()) return
        try {
            getExternalFilesDir(Environment.DIRECTORY_DOWNLOADS)
                ?.let { File(it, fileName).delete() }
            val request = DownloadManager.Request(Uri.parse(url))
                .setTitle(label)
                .setDescription("Downloading $label")
                .setMimeType("application/vnd.android.package-archive")
                .setNotificationVisibility(
                    DownloadManager.Request.VISIBILITY_VISIBLE_NOTIFY_COMPLETED
                )
                .setDestinationInExternalFilesDir(
                    this, Environment.DIRECTORY_DOWNLOADS, fileName
                )
            val manager = getSystemService(Context.DOWNLOAD_SERVICE) as DownloadManager
            val id = manager.enqueue(request)
            updaterPrefs.edit().putLong("pendingDownloadId", id).apply()
            showMessage(
                "Downloading",
                "Downloading $label. Android will open the installer when " +
                    "it finishes. Play Protect may warn about a test app; " +
                    "that warning is about the test signature, not about " +
                    "harming people."
            )
        } catch (error: Throwable) {
            showMessage(
                "Download",
                "The download of $label could not start. Check your " +
                    "internet connection and try again."
            )
        }
    }

    private fun registerDownloadReceiver() {
        val receiver = object : BroadcastReceiver() {
            override fun onReceive(context: Context, intent: Intent) {
                val id = intent.getLongExtra(DownloadManager.EXTRA_DOWNLOAD_ID, -1L)
                if (id > 0 && id == updaterPrefs.getLong("pendingDownloadId", -1L)) {
                    if (downloadStatus(id) == DownloadManager.STATUS_SUCCESSFUL) {
                        verifyThenInstall(id)
                    } else {
                        val label = updaterPrefs.getString("pendingLabel", "The download")
                        showMessage(
                            "Download",
                            "$label did not finish downloading. Try again."
                        )
                    }
                }
            }
        }
        downloadReceiver = receiver
        val filter = IntentFilter(DownloadManager.ACTION_DOWNLOAD_COMPLETE)
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            registerReceiver(receiver, filter, Context.RECEIVER_EXPORTED)
        } else {
            @Suppress("UnspecifiedRegisterReceiverFlag")
            registerReceiver(receiver, filter)
        }
    }

    private fun downloadStatus(id: Long): Int {
        val manager = getSystemService(Context.DOWNLOAD_SERVICE) as DownloadManager
        manager.query(DownloadManager.Query().setFilterById(id)).use { cursor ->
            return if (cursor.moveToFirst()) {
                cursor.getInt(cursor.getColumnIndexOrThrow(DownloadManager.COLUMN_STATUS))
            } else -1
        }
    }

    private fun checkPendingDownload() {
        val id = updaterPrefs.getLong("pendingDownloadId", -1L)
        if (id > 0 && downloadStatus(id) == DownloadManager.STATUS_SUCCESSFUL &&
            updaterPrefs.getLong("installerOpenedForId", -1L) != id) {
            val label = updaterPrefs.getString("pendingLabel", "The download")
            showMessage(
                "Downloaded",
                "$label is downloaded and ready to install.",
                actionLabel = "Install",
                action = { verifyThenInstall(id) },
                backLabel = "Later"
            )
        }
    }

    /**
     * Verify the downloaded APK against its published SHA-256 and
     * size before the installer ever opens. A mismatch deletes the
     * download and says so plainly; nothing unverified installs.
     */
    private fun verifyThenInstall(id: Long) {
        if (updaterPrefs.getLong("verifiedDownloadId", -1L) == id) {
            openInstaller(id)
            return
        }
        val label = updaterPrefs.getString("pendingLabel", "The download")
        val expectedSha = updaterPrefs.getString("pendingSha256", "") ?: ""
        val expectedSize = updaterPrefs.getLong("pendingSize", 0L)
        showMessage("Verifying download", "Verifying $label before installing.")
        Thread {
            var actualSha = ""
            var actualSize = 0L
            try {
                val manager = getSystemService(Context.DOWNLOAD_SERVICE) as DownloadManager
                val uri = manager.getUriForDownloadedFile(id)
                if (uri != null) {
                    contentResolver.openInputStream(uri)?.use { input ->
                        val digest = MessageDigest.getInstance("SHA-256")
                        val buffer = ByteArray(64 * 1024)
                        while (true) {
                            val read = input.read(buffer)
                            if (read < 0) break
                            digest.update(buffer, 0, read)
                            actualSize += read
                        }
                        actualSha = digest.digest()
                            .joinToString("") { "%02x".format(it) }
                    }
                }
            } catch (_: Throwable) {
                actualSha = ""
            }
            val verified = DownloadVerification.matches(
                actualSha, actualSize, expectedSha, expectedSize
            )
            runOnUiThread {
                if (isFinishing || isDestroyed) return@runOnUiThread
                if (verified) {
                    updaterPrefs.edit().putLong("verifiedDownloadId", id).apply()
                    openInstaller(id)
                } else {
                    try {
                        val manager =
                            getSystemService(Context.DOWNLOAD_SERVICE) as DownloadManager
                        manager.remove(id)
                    } catch (_: Throwable) { }
                    updaterPrefs.edit()
                        .remove("pendingDownloadId")
                        .remove("verifiedDownloadId")
                        .apply()
                    showMessage(
                        "Download not verified",
                        "$label did not match its published checksum, " +
                            "so it was deleted and not installed. " +
                            "Download it again."
                    )
                }
            }
        }.start()
    }

    private fun openInstaller(id: Long) {
        if (updaterPrefs.getLong("verifiedDownloadId", -1L) != id) {
            verifyThenInstall(id)
            return
        }
        if (!canInstallPackages()) {
            val label = updaterPrefs.getString("pendingLabel", "the download")
            showMessage(
                "Allow installs",
                "Android needs your permission before Network Launcher can " +
                    "install $label. Open the setting, allow installs " +
                    "from Network Launcher, then come back and the installer opens.",
                actionLabel = "Open install permission settings",
                action = {
                    updaterPrefs.edit().putBoolean("awaitingPermission", true).apply()
                    try {
                        startActivity(
                            Intent(
                                Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,
                                Uri.parse("package:$packageName")
                            )
                        )
                    } catch (_: Throwable) { }
                },
                backLabel = "Later"
            )
            return
        }
        try {
            val manager = getSystemService(Context.DOWNLOAD_SERVICE) as DownloadManager
            val uri = manager.getUriForDownloadedFile(id)
                ?: throw IllegalStateException("Downloaded file not found")
            updaterPrefs.edit().putLong("installerOpenedForId", id).apply()
            startActivity(
                Intent(Intent.ACTION_VIEW).apply {
                    setDataAndType(uri, "application/vnd.android.package-archive")
                    addFlags(
                        Intent.FLAG_GRANT_READ_URI_PERMISSION or
                            Intent.FLAG_ACTIVITY_NEW_TASK
                    )
                }
            )
        } catch (error: Throwable) {
            showMessage(
                "Downloaded",
                "The installer could not open. Try again."
            )
        }
    }

    private fun showError(error: Throwable) {
        val message = "Network Launcher hit a problem and stayed open. " +
            (error.message ?: error.javaClass.simpleName)
        val text = TextView(this).apply {
            this.text = message
            textSize = 20f
            isFocusable = true
            contentDescription = message
            setPadding(dp(16), dp(16), dp(16), dp(16))
        }
        setContentView(text)
    }

    private fun dp(value: Int): Int =
        (value * resources.displayMetrics.density).toInt()
}
