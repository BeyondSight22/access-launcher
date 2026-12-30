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
    fun audioDelayMatchesWindowsEstimate() {
        assertEquals(600L, LauncherCatalog.audioIconDelayMs("Mail"))
        assertEquals(350L + 60L * "My Filing Cabinet".length,
            LauncherCatalog.audioIconDelayMs("My Filing Cabinet"))
    }
}
