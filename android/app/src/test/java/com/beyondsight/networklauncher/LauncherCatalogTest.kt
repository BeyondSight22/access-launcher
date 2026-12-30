package com.beyondsight.networklauncher

import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class LauncherCatalogTest {
    @Test
    fun homeOrderMatchesWindows() {
        assertEquals(
            listOf(
                "My Filing Cabinet", "Browser", "Mail", "Word Processor",
                "Useful apps", "Games", "Additional apps", "System Utilities",
                "App installer", "The Control Room", "Power and Exit"
            ),
            LauncherCatalog.home.entries.map { it.name }
        )
    }

    @Test
    fun submenuCountsMatchWindows() {
        assertEquals(10, LauncherCatalog.usefulApps.size)
        assertEquals(2, LauncherCatalog.games.size)
        assertEquals(3, LauncherCatalog.additionalApps.size)
        assertEquals(1, LauncherCatalog.systemUtilities.size)
        assertEquals(19, LauncherCatalog.appInstallerCatalog.size)
        assertEquals(8, LauncherCatalog.controlRoom.size)
    }

    @Test
    fun placeholdersSayNotPorted() {
        val placeholders = LauncherCatalog.home.entries +
            LauncherCatalog.usefulApps + LauncherCatalog.games
        placeholders.filter { it.action == EntryAction.NOT_PORTED }
            .forEach { assertTrue(it.notPortedNote.contains("not ported")) }
    }

    @Test
    fun androidBrandingIsNetworkLauncherOnly() {
        assertEquals("Welcome to Network Launcher.", LauncherCatalog.home.intro)
        assertEquals("Home screen", LauncherCatalog.home.title)
        assertEquals("My Filing Cabinet", LauncherCatalog.home.entries.first().name)
        val allText = buildString {
            append(LauncherCatalog.home.title).append(' ')
            append(LauncherCatalog.home.intro).append(' ')
            val entries = LauncherCatalog.home.entries + LauncherCatalog.usefulApps +
                LauncherCatalog.games + LauncherCatalog.additionalApps +
                LauncherCatalog.systemUtilities + LauncherCatalog.appInstallerCatalog +
                LauncherCatalog.controlRoom + LauncherCatalog.powerAndExit
            entries.forEach {
                append(it.name).append(' ')
                append(it.description).append(' ')
                append(it.notPortedNote).append(' ')
            }
        }.lowercase()
        assertTrue(!allText.contains("braillemer"))
        assertTrue(!allText.contains("braille mer"))
    }

    @Test
    fun updaterChoosesOnlyNewerAndroidShell() {
        assertEquals("0.1.7", AndroidUpdaterLogic.versionFromTag("android-v0.1.7-shell"))
        assertEquals(null, AndroidUpdaterLogic.versionFromTag("v0.20.54"))
        assertTrue(AndroidUpdaterLogic.isNewer("0.1.8"))
        assertTrue(!AndroidUpdaterLogic.isNewer("0.1.7"))
        assertTrue(!AndroidUpdaterLogic.isNewer("0.1.2"))
        val chosen = AndroidUpdaterLogic.chooseUpdate(listOf(
            ReleaseAsset("android-v0.1.2-shell", "https://example.invalid/old.apk"),
            ReleaseAsset("android-v0.1.7-shell", "https://example.invalid/current.apk"),
            ReleaseAsset("android-v0.2.0-shell", "https://example.invalid/new.apk", "a".repeat(64), 123),
            ReleaseAsset("android-v0.3.0-shell", ""),
            // The Filing Cabinet release must never read as a
            // launcher update.
            ReleaseAsset("android-filing-cabinet-v0.1.0", "https://example.invalid/cabinet.apk"),
            // The Reading Room release must never read as a
            // launcher update either.
            ReleaseAsset("android-reading-room-v0.1.0", "https://example.invalid/reading.apk")
        ))
        assertEquals("0.2.0", chosen?.version)
        assertEquals("a".repeat(64), chosen?.sha256)
        assertEquals(123L, chosen?.sizeBytes)
        assertEquals(null, AndroidUpdaterLogic.chooseUpdate(listOf(
            ReleaseAsset("android-v0.1.7-shell", "https://example.invalid/current.apk"),
            ReleaseAsset("android-filing-cabinet-v0.1.0", "https://example.invalid/cabinet.apk")
        )))
    }

    @Test
    fun cabinetUpdateRoadComparesVersions() {
        assertEquals(
            "0.2.0",
            FilingCabinetUpdateLogic.versionFromTag("android-filing-cabinet-v0.2.0")
        )
        assertEquals(null, FilingCabinetUpdateLogic.versionFromTag("android-v0.2.0-shell"))
        assertEquals(
            "0.1.0",
            FilingCabinetUpdateLogic.parseInstalledVersion("0.1.0-android-debug")
        )
        assertEquals(null, FilingCabinetUpdateLogic.parseInstalledVersion(null))
        assertEquals(null, FilingCabinetUpdateLogic.parseInstalledVersion("unknown"))
        val latest = FilingCabinetUpdateLogic.chooseLatest(listOf(
            ReleaseAsset("android-filing-cabinet-v0.1.0", "https://example.invalid/old.apk"),
            ReleaseAsset("android-filing-cabinet-v0.2.0", "https://example.invalid/new.apk", "b".repeat(64), 456),
            ReleaseAsset("android-v0.9.9-shell", "https://example.invalid/launcher.apk")
        ))
        assertEquals("0.2.0", latest?.version)
        assertTrue(FilingCabinetUpdateLogic.updateAvailable("0.1.0", "0.2.0"))
        assertTrue(FilingCabinetUpdateLogic.updateAvailable(null, "0.2.0"))
        assertTrue(!FilingCabinetUpdateLogic.updateAvailable("0.2.0", "0.2.0"))
        assertTrue(!FilingCabinetUpdateLogic.updateAvailable("0.3.0", "0.2.0"))
    }

    @Test
    fun downloadVerificationNeedsExactChecksumAndSize() {
        val sha = "ca23df883506db69e0537d788feedb185fe8f52361f3e0682dfa7c9f1d38332f"
        assertTrue(DownloadVerification.matches(sha, 966623, sha, 966623))
        assertTrue(DownloadVerification.matches(sha.uppercase(), 966623, sha, 966623))
        assertTrue(!DownloadVerification.matches("0".repeat(64), 966623, sha, 966623))
        assertTrue(!DownloadVerification.matches(sha, 123, sha, 966623))
        // No published checksum: never verified, never installed.
        assertTrue(!DownloadVerification.matches(sha, 966623, "", 966623))
        assertEquals(sha, DownloadVerification.sha256FromDigest("sha256:$sha"))
        assertEquals("", DownloadVerification.sha256FromDigest("md5:abc"))
        assertEquals("", DownloadVerification.sha256FromDigest(null))
        assertEquals(sha, FilingCabinetInstall.APK_SHA256)
        assertEquals(966623L, FilingCabinetInstall.APK_SIZE)
    }

    @Test
    fun filingCabinetIsPortedAndInstallable() {
        assertEquals(
            EntryAction.FILING_CABINET,
            LauncherCatalog.home.entries.first().action
        )
        val catalogEntry = LauncherCatalog.appInstallerCatalog
            .first { it.name == "My Filing Cabinet" }
        assertEquals(EntryAction.INSTALL_FILING_CABINET, catalogEntry.action)
        assertTrue(FilingCabinetInstall.APK_URL.endsWith(".apk"))
        assertTrue(FilingCabinetInstall.APK_URL.contains("android-filing-cabinet-v0.2.1"))
        // Every other catalog app still says not ported plainly.
        LauncherCatalog.appInstallerCatalog
            .filter { it.name != "My Filing Cabinet" && it.name != "The Reading Room" }
            .forEach { assertTrue(it.notPortedNote.contains("not ported") ||
                it.notPortedNote.contains("later slice")) }
    }

    @Test
    fun readingRoomIsPortedAndInstallable() {
        val browser = LauncherCatalog.home.entries.first { it.name == "Browser" }
        assertEquals(EntryAction.READING_ROOM, browser.action)
        assertTrue(browser.description.contains("The Reading Room"))
        val catalogEntry = LauncherCatalog.appInstallerCatalog
            .first { it.name == "The Reading Room" }
        assertEquals(EntryAction.INSTALL_READING_ROOM, catalogEntry.action)
        assertTrue(ReadingRoomInstall.APK_URL.endsWith(".apk"))
        assertTrue(ReadingRoomInstall.APK_URL.contains("android-reading-room-v0.1.0"))
        assertEquals(
            "9152958a15a8a623591faa72b4bb3b09759ce48acd5c135eec068d7c5c8cf6f8",
            ReadingRoomInstall.APK_SHA256
        )
        assertEquals(929182L, ReadingRoomInstall.APK_SIZE)
        assertEquals("The-Reading-Room-Android-0.2.0-debug.apk",
            readingRoomSpec.apkFileFor("0.2.0"))
    }

    @Test
    fun readingRoomUpdateRoadComparesVersions() {
        assertEquals(
            "0.1.0",
            ReadingRoomUpdateLogic.versionFromTag("android-reading-room-v0.1.0")
        )
        assertEquals(null, ReadingRoomUpdateLogic.versionFromTag("android-v0.1.0-shell"))
        assertEquals(
            null,
            ReadingRoomUpdateLogic.versionFromTag("android-filing-cabinet-v0.2.1")
        )
        val latest = ReadingRoomUpdateLogic.chooseLatest(listOf(
            ReleaseAsset("android-reading-room-v0.1.0", "https://example.invalid/old.apk"),
            ReleaseAsset("android-reading-room-v0.2.0", "https://example.invalid/new.apk", "c".repeat(64), 789),
            ReleaseAsset("android-filing-cabinet-v0.9.9", "https://example.invalid/cabinet.apk")
        ))
        assertEquals("0.2.0", latest?.version)
        assertTrue(ReadingRoomUpdateLogic.updateAvailable("0.1.0", "0.2.0"))
        assertTrue(!ReadingRoomUpdateLogic.updateAvailable("0.2.0", "0.2.0"))
    }

    @Test
    fun audioDelayMatchesWindowsEstimate() {
        assertEquals(600L, LauncherCatalog.audioIconDelayMs("Mail"))
        assertEquals(350L + 60L * "My Filing Cabinet".length,
            LauncherCatalog.audioIconDelayMs("My Filing Cabinet"))
    }
}
