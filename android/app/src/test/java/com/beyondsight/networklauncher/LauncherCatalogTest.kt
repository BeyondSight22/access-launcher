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
        assertEquals("0.1.4", AndroidUpdaterLogic.versionFromTag("android-v0.1.4-shell"))
        assertEquals(null, AndroidUpdaterLogic.versionFromTag("v0.20.54"))
        assertTrue(AndroidUpdaterLogic.isNewer("0.1.5"))
        assertTrue(!AndroidUpdaterLogic.isNewer("0.1.4"))
        assertTrue(!AndroidUpdaterLogic.isNewer("0.1.2"))
        val chosen = AndroidUpdaterLogic.chooseUpdate(listOf(
            ReleaseAsset("android-v0.1.2-shell", "https://example.invalid/old.apk"),
            ReleaseAsset("android-v0.1.4-shell", "https://example.invalid/current.apk"),
            ReleaseAsset("android-v0.2.0-shell", "https://example.invalid/new.apk", "a".repeat(64), 123),
            ReleaseAsset("android-v0.3.0-shell", ""),
            // The Filing Cabinet release must never read as a
            // launcher update.
            ReleaseAsset("android-filing-cabinet-v0.1.0", "https://example.invalid/cabinet.apk")
        ))
        assertEquals("0.2.0", chosen?.version)
        assertEquals("a".repeat(64), chosen?.sha256)
        assertEquals(123L, chosen?.sizeBytes)
        assertEquals(null, AndroidUpdaterLogic.chooseUpdate(listOf(
            ReleaseAsset("android-v0.1.4-shell", "https://example.invalid/current.apk"),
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
        val sha = "f364bc3f7fee0c4ad7b5b117e1d6fdb63a80c45984a8d5f5fb0fce72322d5b15"
        assertTrue(DownloadVerification.matches(sha, 946095, sha, 946095))
        assertTrue(DownloadVerification.matches(sha.uppercase(), 946095, sha, 946095))
        assertTrue(!DownloadVerification.matches("0".repeat(64), 946095, sha, 946095))
        assertTrue(!DownloadVerification.matches(sha, 123, sha, 946095))
        // No published checksum: never verified, never installed.
        assertTrue(!DownloadVerification.matches(sha, 946095, "", 946095))
        assertEquals(sha, DownloadVerification.sha256FromDigest("sha256:$sha"))
        assertEquals("", DownloadVerification.sha256FromDigest("md5:abc"))
        assertEquals("", DownloadVerification.sha256FromDigest(null))
        assertEquals(sha, FilingCabinetInstall.APK_SHA256)
        assertEquals(946095L, FilingCabinetInstall.APK_SIZE)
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
        assertTrue(FilingCabinetInstall.APK_URL.contains("android-filing-cabinet-v0.1.1"))
        // Every other catalog app still says not ported plainly.
        LauncherCatalog.appInstallerCatalog
            .filter { it.name != "My Filing Cabinet" }
            .forEach { assertTrue(it.notPortedNote.contains("not ported") ||
                it.notPortedNote.contains("later slice")) }
    }

    @Test
    fun audioDelayMatchesWindowsEstimate() {
        assertEquals(600L, LauncherCatalog.audioIconDelayMs("Mail"))
        assertEquals(350L + 60L * "My Filing Cabinet".length,
            LauncherCatalog.audioIconDelayMs("My Filing Cabinet"))
    }
}
