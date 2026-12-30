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
            "notes.txt. Text file, 2 kilobytes. 3 of 10.",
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
        assertTrue(spoken.contains("exact picker steps"))
        assertTrue(spoken.endsWith("2 of 8."))
        assertTrue(FilingCabinetLogic.ANDROID_LIMIT.contains("entire file system"))
        assertTrue(FilingCabinetLogic.ANDROID_LIMIT.contains("private files stay blocked"))
    }

    @Test
    fun sortOrdersKeepFoldersFirst() {
        val entries = listOf(
            entry("small.txt", false, 10).copy(modifiedMs = 300),
            entry("big.txt", false, 900).copy(modifiedMs = 100),
            entry("Music", true).copy(modifiedMs = 50)
        )
        assertEquals(
            listOf("Music", "small.txt", "big.txt"),
            FilingCabinetLogic.sorted(entries, CabinetSort.NEWEST).map { it.name }
        )
        assertEquals(
            listOf("Music", "big.txt", "small.txt"),
            FilingCabinetLogic.sorted(entries, CabinetSort.LARGEST).map { it.name }
        )
        assertEquals(CabinetSort.NAME, CabinetSort.fromId("nonsense"))
    }

    @Test
    fun propertiesAndStorageWords() {
        val file = entry("song.mp3", false, 2048)
            .copy(mimeType = "audio/mpeg", modifiedMs = 0)
        val text = FilingCabinetLogic.propertiesText(file, "Internal storage, Music")
        assertTrue(text.contains("Kind: Audio file"))
        assertTrue(text.contains("Size: 2 kilobytes"))
        assertTrue(text.contains("Location: Internal storage, Music"))
        val folderText = FilingCabinetLogic.propertiesText(
            entry("Music", true), "Internal storage", 12, 4096
        )
        assertTrue(folderText.contains("Contains 12 items"))
        assertTrue(folderText.contains("Size: 4 kilobytes"))
        assertEquals(
            "Storage: 1 gigabytes free of 2 gigabytes.",
            FilingCabinetLogic.storageText(1024L*1024*1024, 2L*1024*1024*1024)
        )
        assertEquals("0.2.1", FilingCabinetLogic.VERSION)
        assertTrue(FilingCabinetLogic.ANDROID_LIMIT.contains("own file manager"))
    }

    @Test
    fun eachPlaceGrantIsCheckedByName() {
        val places = FilingCabinetLogic.PLACES.associateBy { it.id }
        // Documents is only Documents, never the other places.
        assertTrue(FilingCabinetLogic.grantBelongsToPlace(
            "primary:Documents", places.getValue("documents")))
        for (id in listOf("download", "pictures", "music", "movies")) {
            assertFalse(FilingCabinetLogic.grantBelongsToPlace(
                "primary:Documents", places.getValue(id)))
        }
        // Android refuses Download itself; a folder inside counts.
        assertTrue(FilingCabinetLogic.grantBelongsToPlace(
            "primary:Download/Kenneth", places.getValue("download")))
        assertTrue(FilingCabinetLogic.androidRefusesWholePlace(
            places.getValue("internal")))
        assertTrue(FilingCabinetLogic.androidRefusesWholePlace(
            places.getValue("download")))
        assertFalse(FilingCabinetLogic.androidRefusesWholePlace(
            places.getValue("pictures")))
        val downloadSteps = FilingCabinetLogic.pickerInstructions(
            places.getValue("download"))
        assertTrue(downloadSteps.contains("Can't use this folder"))
        assertTrue(downloadSteps.contains("Use this folder"))
        assertTrue(downloadSteps.contains("Allow"))
        val picturesSteps = FilingCabinetLogic.pickerInstructions(
            places.getValue("pictures"))
        assertTrue(picturesSteps.contains("says Documents"))
        assertTrue(picturesSteps.contains("really is Pictures"))
        val wrong = FilingCabinetLogic.wrongFolderWords(
            places.getValue("pictures"), "Documents", "Documents")
        assertTrue(wrong.contains("Pictures is still not allowed"))
        assertTrue(wrong.contains("Documents is allowed instead"))
        assertTrue(FilingCabinetLogic.allowedWords(
            places.getValue("music"), "Music").contains("Music is allowed"))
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
