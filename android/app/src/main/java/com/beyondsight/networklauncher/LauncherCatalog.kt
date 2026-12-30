package com.beyondsight.networklauncher

/**
 * Kenneth's Network Launcher, Android shell slice 1.
 *
 * Names, Home order, submenu order, and Useful descriptions are
 * carried over from the Windows launcher source
 * (HomeScreenEntryBuilder) so Android is the same launcher, not a
 * different one wearing its name. Entries that are not ported yet
 * say so plainly; nothing here pretends to work.
 */
enum class EntryAction {
    SUBMENU,
    NOT_PORTED,
    DATE_AND_TIME,
    EXIT_LAUNCHER,
    ABOUT,
    UPDATE_CHECK,
    FILING_CABINET,
    INSTALL_FILING_CABINET,
    READING_ROOM,
    INSTALL_READING_ROOM
}

/**
 * My Filing Cabinet, the first small app ported to Android, as its
 * own separate APK like Windows. The launcher downloads it from
 * Kenneth's GitHub prerelease and Android asks permission to
 * install it; Home then opens the installed app.
 */
object FilingCabinetInstall {
    const val VERSION = "0.2.1"
    const val PACKAGE = "com.beyondsight.myfilingcabinet"
    const val DEBUG_PACKAGE = "com.beyondsight.myfilingcabinet.debug"
    const val APK_URL =
        "https://github.com/BeyondSight22/network-launcher/releases/download/" +
            "android-filing-cabinet-v0.2.1/My-Filing-Cabinet-Android-0.2.1-debug.apk"
    const val APK_FILE = "My-Filing-Cabinet-Android-0.2.1-debug.apk"
    /** Published SHA-256 of the 0.2.1 APK; verified before install. */
    const val APK_SHA256 =
        "ca23df883506db69e0537d788feedb185fe8f52361f3e0682dfa7c9f1d38332f"
    const val APK_SIZE = 966623L
}

/**
 * The Reading Room, second small app ported to Android, its own
 * separate APK like Windows. Home Browser opens it when
 * installed and offers the verified download when it is not.
 */
object ReadingRoomInstall {
    const val VERSION = "0.1.0"
    const val PACKAGE = "com.beyondsight.thereadingroom"
    const val DEBUG_PACKAGE = "com.beyondsight.thereadingroom.debug"
    const val APK_URL =
        "https://github.com/BeyondSight22/network-launcher/releases/download/" +
            "android-reading-room-v0.1.0/The-Reading-Room-Android-0.1.0-debug.apk"
    const val APK_FILE = "The-Reading-Room-Android-0.1.0-debug.apk"
    /** Published SHA-256 of the 0.1.0 APK; verified before install. */
    const val APK_SHA256 =
        "9152958a15a8a623591faa72b4bb3b09759ce48acd5c135eec068d7c5c8cf6f8"
    const val APK_SIZE = 929182L
}

/**
 * One ported small app as the launcher installs and updates it:
 * catalog version with built-in checksum for the offline road,
 * GitHub tag prefix for the per-app update road, and the plain
 * words each screen says.
 */
data class SmallAppInstallSpec(
    val name: String,
    val version: String,
    val packageName: String,
    val debugPackage: String,
    val apkUrl: String,
    val apkFile: String,
    val apkSha256: String,
    val apkSize: Long,
    val tagPrefix: String,
    val filePrefix: String,
    /** "My Filing Cabinet is its own file manager app, like on Windows" */
    val introLine: String,
    /** Said after an update download is offered. */
    val keptNote: String,
    /** Where Home opens it, for the up-to-date message. */
    val homeLine: String
) {
    fun apkFileFor(version: String): String = "$filePrefix-$version-debug.apk"
}

val filingCabinetSpec = SmallAppInstallSpec(
    name = "My Filing Cabinet",
    version = FilingCabinetInstall.VERSION,
    packageName = FilingCabinetInstall.PACKAGE,
    debugPackage = FilingCabinetInstall.DEBUG_PACKAGE,
    apkUrl = FilingCabinetInstall.APK_URL,
    apkFile = FilingCabinetInstall.APK_FILE,
    apkSha256 = FilingCabinetInstall.APK_SHA256,
    apkSize = FilingCabinetInstall.APK_SIZE,
    tagPrefix = "android-filing-cabinet-v",
    filePrefix = "My-Filing-Cabinet-Android",
    introLine = "My Filing Cabinet is its own file manager app, like on Windows",
    keptNote = "Your folder choice is kept.",
    homeLine = "My Filing Cabinet on the Home screen opens it."
)

val readingRoomSpec = SmallAppInstallSpec(
    name = "The Reading Room",
    version = ReadingRoomInstall.VERSION,
    packageName = ReadingRoomInstall.PACKAGE,
    debugPackage = ReadingRoomInstall.DEBUG_PACKAGE,
    apkUrl = ReadingRoomInstall.APK_URL,
    apkFile = ReadingRoomInstall.APK_FILE,
    apkSha256 = ReadingRoomInstall.APK_SHA256,
    apkSize = ReadingRoomInstall.APK_SIZE,
    tagPrefix = "android-reading-room-v",
    filePrefix = "The-Reading-Room-Android",
    introLine = "The Reading Room is its own reading app, like on Windows",
    keptNote = "Your bookmarks and history are kept.",
    homeLine = "Browser on the Home screen opens it."
)

data class LauncherEntry(
    val name: String,
    val description: String = "",
    val sound: String = "generic",
    val action: EntryAction = EntryAction.NOT_PORTED,
    val children: List<LauncherEntry> = emptyList(),
    val notPortedNote: String = ""
)

data class LauncherScreen(
    val title: String,
    val entries: List<LauncherEntry>,
    val intro: String = ""
)

object LauncherCatalog {
    private fun notPorted(
        name: String,
        description: String,
        sound: String,
        note: String = "$name is not ported to Android yet. It opens in a later slice."
    ) = LauncherEntry(name, description, sound, EntryAction.NOT_PORTED, notPortedNote = note)

    val usefulApps = listOf(
        notPorted("When Is It", "Keep track of your days, events, and appointments so you do not miss what matters.", "calendar"),
        notPorted("The Calculation Machine", "Work out numbers, money, and everyday math.", "calculation_machine"),
        notPorted("My People", "Keep people's names, phone numbers, and email addresses in one place.", "people"),
        notPorted("My Memos", "Record important notes and memos by voice, and play them back later.", "memos"),
        notPorted("Notetastic", "Write and keep plain text files, quick and simple.", "notetastic"),
        notPorted("The Travel Desk", "Plan a trip, an Uber ride or a vacation, and carry the exact words to your phone.", "travel_desk"),
        notPorted("My Shopping List", "Keep what you need to buy, check items off, and carry the list to your phone.", "shopping_list"),
        notPorted("The Bill Keeper", "Keep track of your bills, amounts, and due dates, and mark them paid.", "bill_keeper"),
        notPorted("My Passwords Notebook", "Keep your passwords in one notebook, locked with your own master password.", "passwords_notebook"),
        notPorted("Weather by Ear", "Hear the weather in plain words: right now, today, and the week ahead.", "weather")
    )

    val games = listOf(
        notPorted("Response", "Play Response: answer each command before time runs out.", "response"),
        notPorted("Memory Sequence", "Play Memory Sequence by ear: listen to the tone sequence, then play it back.", "memory_sequence")
    )

    val additionalApps = listOf(
        notPorted("My Player", "Play your music and media files.", "player"),
        LauncherEntry(
            "Date and Time",
            "Hear the current date and time.",
            "date_and_time",
            EntryAction.DATE_AND_TIME
        ),
        notPorted("How's My Computer", "Hear a plain-language health summary of this phone.", "computer")
    )

    val systemUtilities = listOf(
        notPorted(
            "System scan",
            "Check this phone and repair problems it finds. Idea by Dominic Wysokinski.",
            "system_scan",
            "System scan is not ported to Android yet. Windows runs SFC; Android needs its own phone check in a later slice. Idea by Dominic Wysokinski."
        )
    )

    val controlRoom = listOf(
        notPorted("How should it talk?", "Voice guidance and screen reader choices.", "control_room"),
        notPorted("How should it look and feel?", "Interface mode and feel.", "control_room"),
        notPorted("Which apps should open?", "Default apps: Browser, Mail, Word Processor, My Memos, My Player, and the editor.", "control_room"),
        notPorted(
            "What about Braille?", "Braille settings for this phone.", "control_room",
            "What about Braille is not ported to Android yet. On Windows it opens NVDA Braille settings; Android needs its own TalkBack and braille road in a later slice."
        ),
        notPorted("How do I get online?", "Wi-Fi and Bluetooth.", "control_room"),
        LauncherEntry("Are there updates?", "Check for Network Launcher updates.", "control_room", EntryAction.UPDATE_CHECK),
        notPorted(
            "What about Windows itself?", "Windows settings on the Windows launcher.", "control_room",
            "What about Windows itself stays on Windows. The Android version of this section comes in a later slice."
        ),
        LauncherEntry("About this computer", "About Network Launcher on this phone.", "control_room", EntryAction.ABOUT)
    )

    /** The nineteen small apps, in Windows manifest order. */
    val appInstallerCatalog = listOf(
        "The Calculation Machine" to "Utilities",
        "My Memos" to "Utilities",
        "When Is It" to "Utilities",
        "My People" to "Utilities",
        "My Filing Cabinet" to "Utilities",
        "The Writing Desk" to "Utilities",
        "My Player" to "Entertainment",
        "How's My Computer" to "Utilities",
        "Notetastic" to "Utilities",
        "My Mailbox" to "Utilities",
        "The Reading Room" to "Entertainment",
        "The Travel Desk" to "Utilities",
        "App installer" to "Utilities",
        "My Shopping List" to "Utilities",
        "The Bill Keeper" to "Utilities",
        "My Passwords Notebook" to "Utilities",
        "Weather by Ear" to "Utilities",
        "Memory Sequence" to "Games",
        "Response" to "Games"
    ).map { (name, category) ->
        if (name == "My Filing Cabinet" || name == "The Reading Room") {
            LauncherEntry(
                name,
                "$category. Separate Android app. Double tap to install, open, or update it.",
                soundFor(name),
                if (name == "My Filing Cabinet") {
                    EntryAction.INSTALL_FILING_CABINET
                } else {
                    EntryAction.INSTALL_READING_ROOM
                }
            )
        } else {
            notPorted(
                name,
                "$category. Not installed on Android yet.",
                soundFor(name),
                "$name is in the App installer catalog. Installing Android small apps comes in a later slice, and Android will ask permission for each one."
            )
        }
    }

    val powerAndExit = listOf(
        notPorted(
            "Shut Down", "Shut down this phone.", "power_and_exit",
            "Shut Down is not ported to Android yet. Android does not let an app shut the phone down the Windows way."
        ),
        notPorted(
            "Lock", "Lock this phone.", "power_and_exit",
            "Lock is not ported to Android yet. It needs Android device-admin permission, decided in a later slice."
        ),
        LauncherEntry("Exit Network Launcher", "Close Network Launcher and return to your phone's home screen.", "power_and_exit", EntryAction.EXIT_LAUNCHER)
    )

    val home = LauncherScreen(
        title = "Home screen",
        intro = "Welcome to Network Launcher.",
        entries = listOf(
            LauncherEntry("My Filing Cabinet", "Your file manager. Search, open, share, and organize your files.", "filing_cabinet", EntryAction.FILING_CABINET),
            LauncherEntry("Browser", "The Reading Room. Read web pages by ear. Heavy video and social sites open in your real browser.", "reading_room", EntryAction.READING_ROOM),
            notPorted("Mail", "Your choice. My Mailbox is recommended, free, and built in on Windows.", "mailbox"),
            notPorted("Word Processor", "Your choice. The Writing Desk is recommended, free, and built in on Windows.", "writing_desk"),
            LauncherEntry("Useful apps", "Apps that help you get things done.", "useful_apps", EntryAction.SUBMENU, usefulApps),
            LauncherEntry("Games", "Response and Memory Sequence.", "games", EntryAction.SUBMENU, games),
            LauncherEntry("Additional apps", "My Player, Date and Time, and How's My Computer.", "additional_apps", EntryAction.SUBMENU, additionalApps),
            LauncherEntry("System Utilities", "Looking after this phone. Idea by Dominic Wysokinski.", "system_utilities", EntryAction.SUBMENU, systemUtilities),
            LauncherEntry("App installer", "Choose which small apps you want.", "app_installer", EntryAction.SUBMENU, appInstallerCatalog),
            LauncherEntry("The Control Room", "Settings as plain questions.", "control_room", EntryAction.SUBMENU, controlRoom),
            LauncherEntry("Power and Exit", "Shut Down, Lock, Exit Network Launcher.", "power_and_exit", EntryAction.SUBMENU, powerAndExit)
        )
    )

    fun soundFor(name: String): String = when (name) {
        "My Filing Cabinet" -> "filing_cabinet"
        "The Reading Room" -> "reading_room"
        "My Mailbox" -> "mailbox"
        "The Writing Desk" -> "writing_desk"
        "My Player" -> "player"
        "How's My Computer" -> "computer"
        "Notetastic" -> "notetastic"
        "App installer" -> "app_installer"
        "The Calculation Machine" -> "calculation_machine"
        "My Memos" -> "memos"
        "When Is It" -> "calendar"
        "My People" -> "people"
        "The Travel Desk" -> "travel_desk"
        "My Shopping List" -> "shopping_list"
        "The Bill Keeper" -> "bill_keeper"
        "My Passwords Notebook" -> "passwords_notebook"
        "Weather by Ear" -> "weather"
        "Memory Sequence" -> "memory_sequence"
        "Response" -> "response"
        else -> "generic"
    }

    /** Same estimate as Windows: name speech, roughly. TalkBack rate varies; Kenneth's test decides. */
    fun audioIconDelayMs(name: String): Long =
        (350L + 60L * name.trim().length).coerceIn(600L, 2500L)
}

/** One APK asset from a GitHub release, with its published checksum. */
data class ReleaseAsset(
    val tag: String,
    val apkUrl: String,
    /** Lowercase hex SHA-256 from GitHub's asset digest, or empty. */
    val sha256: String = "",
    val sizeBytes: Long = 0
)

data class AndroidUpdate(
    val version: String,
    val tag: String,
    val apkUrl: String,
    val sha256: String = "",
    val sizeBytes: Long = 0
)

/** Pure update-choice logic, unit-tested without Android. */
object AndroidUpdaterLogic {
    const val CURRENT_VERSION = "0.1.7"
    private val tagPattern = Regex("""^android-v(\d+)\.(\d+)\.(\d+)-shell$""")

    fun versionFromTag(tag: String): String? =
        tagPattern.matchEntire(tag)?.let { "${it.groupValues[1]}.${it.groupValues[2]}.${it.groupValues[3]}" }

    fun isNewer(candidate: String, current: String = CURRENT_VERSION): Boolean {
        val a = candidate.split(".").map { it.toIntOrNull() ?: return false }
        val b = current.split(".").map { it.toIntOrNull() ?: return false }
        for (i in 0 until maxOf(a.size, b.size)) {
            val x = a.getOrElse(i) { 0 }; val y = b.getOrElse(i) { 0 }
            if (x != y) return x > y
        }
        return false
    }

    fun versionRank(version: String): Int =
        version.split(".").map { it.toIntOrNull() ?: 0 }
            .let { it.getOrElse(0) { 0 } * 1000000 + it.getOrElse(1) { 0 } * 1000 + it.getOrElse(2) { 0 } }

    /** Newest Android shell release with an APK, only if newer than installed. */
    fun chooseUpdate(releases: List<ReleaseAsset>): AndroidUpdate? =
        releases.mapNotNull { asset ->
            val version = versionFromTag(asset.tag) ?: return@mapNotNull null
            if (asset.apkUrl.isBlank() || !isNewer(version)) null
            else AndroidUpdate(version, asset.tag, asset.apkUrl, asset.sha256, asset.sizeBytes)
        }.maxWithOrNull(compareBy { versionRank(it.version) })
}

/**
 * Per-app update road for a ported small app: the App installer
 * compares the installed version with the newest release for
 * that app on GitHub, so a future version is offered as an
 * update instead of the catalog version being re-downloaded.
 */
object SmallAppUpdateLogic {
    fun versionFromTag(tag: String, tagPrefix: String): String? {
        if (!tag.startsWith(tagPrefix)) return null
        val version = tag.removePrefix(tagPrefix)
        return if (Regex("""^\d+\.\d+\.\d+$""").matches(version)) version else null
    }

    /** "0.1.0-android-debug" -> "0.1.0"; null when unreadable. */
    fun parseInstalledVersion(versionName: String?): String? {
        if (versionName.isNullOrBlank()) return null
        val match = Regex("""^(\d+)\.(\d+)\.(\d+)""").find(versionName.trim())
            ?: return null
        return "${match.groupValues[1]}.${match.groupValues[2]}.${match.groupValues[3]}"
    }

    /** Newest release for this app with an APK, whatever is installed. */
    fun chooseLatest(releases: List<ReleaseAsset>, tagPrefix: String): AndroidUpdate? =
        releases.mapNotNull { asset ->
            val version = versionFromTag(asset.tag, tagPrefix) ?: return@mapNotNull null
            if (asset.apkUrl.isBlank()) null
            else AndroidUpdate(version, asset.tag, asset.apkUrl, asset.sha256, asset.sizeBytes)
        }.maxWithOrNull(compareBy { AndroidUpdaterLogic.versionRank(it.version) })

    fun updateAvailable(installedVersion: String?, latestVersion: String): Boolean =
        installedVersion == null ||
            AndroidUpdaterLogic.isNewer(latestVersion, installedVersion)
}

object FilingCabinetUpdateLogic {
    fun versionFromTag(tag: String): String? =
        SmallAppUpdateLogic.versionFromTag(tag, filingCabinetSpec.tagPrefix)

    fun parseInstalledVersion(versionName: String?): String? =
        SmallAppUpdateLogic.parseInstalledVersion(versionName)

    fun chooseLatest(releases: List<ReleaseAsset>): AndroidUpdate? =
        SmallAppUpdateLogic.chooseLatest(releases, filingCabinetSpec.tagPrefix)

    fun updateAvailable(installedVersion: String?, latestVersion: String): Boolean =
        SmallAppUpdateLogic.updateAvailable(installedVersion, latestVersion)
}

object ReadingRoomUpdateLogic {
    fun versionFromTag(tag: String): String? =
        SmallAppUpdateLogic.versionFromTag(tag, readingRoomSpec.tagPrefix)

    fun parseInstalledVersion(versionName: String?): String? =
        SmallAppUpdateLogic.parseInstalledVersion(versionName)

    fun chooseLatest(releases: List<ReleaseAsset>): AndroidUpdate? =
        SmallAppUpdateLogic.chooseLatest(releases, readingRoomSpec.tagPrefix)

    fun updateAvailable(installedVersion: String?, latestVersion: String): Boolean =
        SmallAppUpdateLogic.updateAvailable(installedVersion, latestVersion)
}

/** Download verification: exact size and SHA-256, or no install. */
object DownloadVerification {
    fun matches(
        actualSha256: String,
        actualSize: Long,
        expectedSha256: String,
        expectedSize: Long
    ): Boolean {
        if (expectedSha256.isBlank()) return false
        if (expectedSize > 0 && actualSize != expectedSize) return false
        return actualSha256.equals(expectedSha256, ignoreCase = true)
    }

    /** GitHub digest "sha256:abc..." -> "abc..."; empty otherwise. */
    fun sha256FromDigest(digest: String?): String {
        if (digest.isNullOrBlank()) return ""
        val hex = digest.removePrefix("sha256:").trim().lowercase()
        return if (hex.length == 64 && hex.all { it in '0'..'9' || it in 'a'..'f' }) hex else ""
    }
}
