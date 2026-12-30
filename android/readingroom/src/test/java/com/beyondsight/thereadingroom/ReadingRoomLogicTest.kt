package com.beyondsight.thereadingroom

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class ReadingRoomLogicTest {
    @Test
    fun quickSitesMatchWindows() {
        assertEquals(
            listOf(
                "YouTube (opens in your real browser)", "Google",
                "Wikipedia", "BARD", "Bookshare", "NFB Newsline"
            ),
            ReadingRoomLogic.quickSites.map { it.name }
        )
        assertEquals(
            listOf("Quick sites", "Google", "Wikipedia", "BARD"),
            ReadingRoomLogic.startPageChoices
        )
        assertNull(ReadingRoomLogic.startPageUrl("Quick sites"))
        assertEquals(
            "https://en.wikipedia.org",
            ReadingRoomLogic.startPageUrl("Wikipedia")
        )
    }

    @Test
    fun addressResolverMatchesWindows() {
        assertNull(ReadingRoomLogic.resolveAddress(""))
        assertNull(ReadingRoomLogic.resolveAddress("   "))
        assertNull(ReadingRoomLogic.resolveAddress(null))
        assertEquals(
            "https://en.wikipedia.org/wiki/Cat",
            ReadingRoomLogic.resolveAddress("https://en.wikipedia.org/wiki/Cat")
        )
        assertEquals(
            "https://wikipedia.org",
            ReadingRoomLogic.resolveAddress("wikipedia.org")
        )
        assertEquals(
            "https://www.google.com/search?q=orbit+reader",
            ReadingRoomLogic.resolveAddress("orbit reader")
        )
        assertTrue(ReadingRoomLogic.isSearch("orbit reader"))
        assertTrue(ReadingRoomLogic.isSearch("weather"))
        assertFalse(ReadingRoomLogic.isSearch("wikipedia.org"))
        assertFalse(ReadingRoomLogic.isSearch("https://wikipedia.org"))
    }

    @Test
    fun heavySitesHandOffLikeWindows() {
        assertEquals("YouTube", HeavySites.friendlyName("https://www.youtube.com/watch?v=x"))
        assertEquals("YouTube", HeavySites.friendlyName("https://youtu.be/x"))
        assertEquals("Facebook", HeavySites.friendlyName("https://m.facebook.com/"))
        assertEquals("X", HeavySites.friendlyName("https://x.com/home"))
        assertEquals("Spotify", HeavySites.friendlyName("https://open.spotify.com/"))
        // Look-alikes and reading sites stay in the room.
        assertNull(HeavySites.friendlyName("https://notyoutube.com/"))
        assertNull(HeavySites.friendlyName("https://youtube.com.example.org/"))
        assertNull(HeavySites.friendlyName("https://en.wikipedia.org/"))
        assertNull(HeavySites.friendlyName("https://nlsbard.loc.gov/"))
        assertNull(HeavySites.friendlyName("about:blank"))
        assertNull(HeavySites.friendlyName(null))
        assertTrue(HeavySites.isHeavy("https://www.netflix.com/"))
        assertFalse(HeavySites.isHeavy("https://www.bookshare.org/"))
    }

    @Test
    fun bookmarksAndHistoryRoundTrip() {
        val entries = listOf(
            PageEntry("Cat | Wikipedia", "https://en.wikipedia.org/wiki/Cat"),
            PageEntry("BARD", "https://nlsbard.loc.gov")
        )
        val decoded = ReadingRoomLogic.decodeEntries(
            ReadingRoomLogic.encodeEntries(entries)
        )
        assertEquals("Cat / Wikipedia", decoded[0].title)
        assertEquals(entries[1], decoded[1])
        assertEquals(emptyList<PageEntry>(), ReadingRoomLogic.decodeEntries(""))
        assertEquals(emptyList<PageEntry>(), ReadingRoomLogic.decodeEntries("junk line"))
    }

    @Test
    fun recordEntryNewestFirstOneCopyCapped() {
        var entries = emptyList<PageEntry>()
        entries = ReadingRoomLogic.recordEntry(entries, "One", "https://one.example")
        entries = ReadingRoomLogic.recordEntry(entries, "Two", "https://two.example")
        entries = ReadingRoomLogic.recordEntry(entries, "One again", "https://one.example")
        assertEquals(listOf("One again", "Two"), entries.map { it.title })
        // Blank pages never record.
        assertEquals(
            entries,
            ReadingRoomLogic.recordEntry(entries, "Blank", "about:blank")
        )
        val capped = (1..5).fold(emptyList<PageEntry>()) { acc, n ->
            ReadingRoomLogic.recordEntry(acc, "P$n", "https://p$n.example", cap = 3)
        }
        assertEquals(listOf("P5", "P4", "P3"), capped.map { it.title })
        assertTrue(ReadingRoomLogic.isBookmarked(entries, "https://two.example"))
        assertFalse(ReadingRoomLogic.isBookmarked(entries, "https://no.example"))
        assertEquals(
            listOf("One again"),
            ReadingRoomLogic.removeEntry(entries, "https://two.example").map { it.title }
        )
    }

    @Test
    fun readerTextCleansAndCapsPlainly() {
        assertEquals(
            "First line\n\nSecond line",
            ReadingRoomLogic.cleanReaderText("\nFirst line  \n\n\n\nSecond line\n\n")
        )
        assertEquals("", ReadingRoomLogic.cleanReaderText(null))
        val capped = ReadingRoomLogic.cleanReaderText("a".repeat(100), cap = 10)
        assertTrue(capped.startsWith("aaaaaaaaaa"))
        assertTrue(capped.contains("Reader view stopped here"))
    }

    @Test
    fun androidBrandingIsNetworkLauncherOnly() {
        val allText = buildString {
            ReadingRoomLogic.quickSites.forEach {
                append(it.name).append(' ').append(it.url).append(' ')
            }
            ReadingRoomLogic.startPageChoices.forEach { append(it).append(' ') }
        }.lowercase()
        assertTrue(!allText.contains("braillemer"))
        assertTrue(!allText.contains("braille mer"))
    }
}
