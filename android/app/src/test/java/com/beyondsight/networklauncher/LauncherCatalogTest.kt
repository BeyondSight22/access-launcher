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
        assertEquals("0.1.2", AndroidUpdaterLogic.versionFromTag("android-v0.1.2-shell"))
        assertEquals(null, AndroidUpdaterLogic.versionFromTag("v0.20.54"))
        assertTrue(AndroidUpdaterLogic.isNewer("0.1.3"))
        assertTrue(!AndroidUpdaterLogic.isNewer("0.1.2"))
        assertTrue(!AndroidUpdaterLogic.isNewer("0.1.1"))
        val chosen = AndroidUpdaterLogic.chooseUpdate(listOf(
            "android-v0.1.1-shell" to "https://example.invalid/old.apk",
            "android-v0.1.2-shell" to "https://example.invalid/current.apk",
            "android-v0.2.0-shell" to "https://example.invalid/new.apk",
            "android-v0.3.0-shell" to "",
            // The Filing Cabinet release must never read as a
            // launcher update.
            "android-filing-cabinet-v0.1.0" to "https://example.invalid/cabinet.apk"
        ))
        assertEquals("0.2.0", chosen?.version)
        assertEquals(null, AndroidUpdaterLogic.chooseUpdate(listOf(
            "android-v0.1.2-shell" to "https://example.invalid/current.apk",
            "android-filing-cabinet-v0.1.0" to "https://example.invalid/cabinet.apk"
        )))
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
        assertTrue(FilingCabinetInstall.APK_URL.contains("android-filing-cabinet-v0.1.0"))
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
