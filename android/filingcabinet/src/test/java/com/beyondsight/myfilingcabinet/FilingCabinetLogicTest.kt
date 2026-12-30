package com.beyondsight.myfilingcabinet

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class FilingCabinetLogicTest {
    private fun entry(name: String, folder: Boolean, size: Long = 0) =
        CabinetEntry(
            documentId = name,
            name = name,
            mimeType = if (folder) CabinetEntry.FOLDER_MIME else "text/plain",
            sizeBytes = size,
            modifiedMs = 0,
            flags = 0
        )

    @Test
    fun foldersFirstThenName() {
        val sorted = FilingCabinetLogic.sorted(
            listOf(
                entry("zebra.txt", false),
                entry("Music", true),
                entry("apple.txt", false),
                entry("Documents", true)
            )
        )
        assertEquals(
            listOf("Documents", "Music", "apple.txt", "zebra.txt"),
            sorted.map { it.name }
        )
    }

    @Test
    fun plainSizes() {
        assertEquals("1 byte", FilingCabinetLogic.formatSize(1))
        assertEquals("500 bytes", FilingCabinetLogic.formatSize(500))
        assertEquals("2 kilobytes", FilingCabinetLogic.formatSize(2048))
        assertEquals("1.5 megabytes", FilingCabinetLogic.formatSize(1572864))
        assertEquals("size unknown", FilingCabinetLogic.formatSize(-1))
    }

    @Test
    fun spokenDescriptionReadsOnce() {
        val file = entry("notes.txt", false, 2048)
        assertEquals(
            "notes.txt. File, 2 kilobytes. 3 of 10.",
            FilingCabinetLogic.spokenDescription(file, 2, 10)
        )
        val folder = entry("Music", true).copy(parentPath = "Documents")
        assertEquals(
            "Music. In Documents. Folder. 1 of 4.",
            FilingCabinetLogic.spokenDescription(folder, 0, 4)
        )
    }

    @Test
    fun searchMatchesPartOfName() {
        assertTrue(FilingCabinetLogic.matchesSearch("My Notes.txt", "notes"))
        assertFalse(FilingCabinetLogic.matchesSearch("My Notes.txt", "photo"))
    }

    @Test
    fun uniqueNameAvoidsCollisions() {
        assertEquals(
            "notes copy.txt",
            FilingCabinetLogic.uniqueName("notes.txt", listOf("Notes.txt"))
        )
        assertEquals(
            "notes copy 2.txt",
            FilingCabinetLogic.uniqueName(
                "notes.txt", listOf("notes.txt", "notes copy.txt")
            )
        )
        assertEquals(
            "new.txt",
            FilingCabinetLogic.uniqueName("new.txt", listOf("notes.txt"))
        )
    }

    @Test
    fun textFileNameAndNameProblems() {
        assertEquals("shopping.txt", FilingCabinetLogic.textFileName("shopping"))
        assertEquals("shopping.md", FilingCabinetLogic.textFileName("shopping.md"))
        assertNull(FilingCabinetLogic.nameProblem("good name.txt"))
        assertTrue(FilingCabinetLogic.nameProblem("  ") != null)
        assertTrue(FilingCabinetLogic.nameProblem("a/b") != null)
    }

    @Test
    fun placesOrderCoverageAndLimit() {
        assertEquals(
            listOf("Internal storage", "Documents", "Download", "Pictures", "Music", "Movies"),
            FilingCabinetLogic.PLACES.map { it.name }
        )
        assertEquals("primary:", FilingCabinetLogic.PLACES.first().documentId)
        assertTrue(FilingCabinetLogic.covers("primary:", "primary:Documents"))
        assertTrue(FilingCabinetLogic.covers("primary:Documents", "primary:Documents"))
        assertFalse(FilingCabinetLogic.covers("primary:Documents", "primary:Download"))
        assertFalse(FilingCabinetLogic.covers("primary:Doc", "primary:Documents"))
        val spoken = FilingCabinetLogic.placeDescription(
            FilingCabinetLogic.PLACES[1], allowed = false, index = 1, total = 8
        )
        assertTrue(spoken.contains("Use this folder and Allow"))
        assertTrue(spoken.endsWith("2 of 8."))
        assertTrue(FilingCabinetLogic.ANDROID_LIMIT.contains("entire file system"))
        assertTrue(FilingCabinetLogic.ANDROID_LIMIT.contains("private files stay blocked"))
    }

    @Test
    fun noBrailleMerBrandingOnAndroid() {
        val text = listOf(
            FilingCabinetLogic.VERSION,
            FilingCabinetLogic.spokenDescription(entry("a.txt", false), 0, 1),
            FilingCabinetLogic.ANDROID_LIMIT,
            FilingCabinetLogic.PLACES.joinToString(" ") { it.name + " " + it.description }
        ).joinToString(" ").lowercase()
        assertFalse(text.contains("braillemer"))
    }
}
