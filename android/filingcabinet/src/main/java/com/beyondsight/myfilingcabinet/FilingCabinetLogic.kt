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
object FilingCabinetLogic {
    const val VERSION = "0.1.0"

    fun sorted(entries: List<CabinetEntry>): List<CabinetEntry> =
        entries.sortedWith(
            compareByDescending<CabinetEntry> { it.isFolder }
                .thenBy { it.name.lowercase(Locale.US) }
        )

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
                append("File, ").append(formatSize(entry.sizeBytes)).append(". ")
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
