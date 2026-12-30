package com.beyondsight.thereadingroom

import java.net.URI
import java.net.URLEncoder

/**
 * The Reading Room on Android: the same reading-by-ear browser
 * Kenneth has on Windows, as its own small app. Pure logic here
 * (address resolving, heavy-site handoff, bookmarks and history
 * lists) so it unit-tests without Android; MainActivity carries
 * the WebView and TalkBack screens.
 *
 * Plain limit, same as Windows: this room is for reading pages,
 * not a full browser replacement. Heavy video and social sites
 * open in the person's real browser instead.
 */
data class QuickSite(val name: String, val url: String)

data class PageEntry(val title: String, val url: String)

object ReadingRoomLogic {
    /** Same quick sites, same order, as Windows. */
    val quickSites = listOf(
        QuickSite("YouTube (opens in your real browser)", "https://www.youtube.com"),
        QuickSite("Google", "https://www.google.com"),
        QuickSite("Wikipedia", "https://en.wikipedia.org"),
        QuickSite("BARD", "https://nlsbard.loc.gov"),
        QuickSite("Bookshare", "https://www.bookshare.org"),
        QuickSite("NFB Newsline", "https://nfb.org/programs-services/nfb-newsline")
    )

    /** Start-page choices, same as Windows settings. */
    val startPageChoices = listOf("Quick sites", "Google", "Wikipedia", "BARD")

    fun startPageUrl(startPage: String): String? =
        quickSites.firstOrNull { it.name == startPage && !HeavySites.isHeavy(it.url) }?.url

    /**
     * Turns what Kenneth types into a web address, exactly like
     * Windows: a full address opens as-is, a site name like
     * wikipedia.org gets https:// added, and anything else
     * becomes a Google search. Null when nothing was typed.
     */
    fun resolveAddress(input: String?): String? {
        val text = input?.trim().orEmpty()
        if (text.isEmpty()) return null
        if (text.startsWith("http://", ignoreCase = true) ||
            text.startsWith("https://", ignoreCase = true)
        ) {
            return text
        }
        val looksLikeDomain = !text.contains(' ') && text.contains('.') &&
            !text.startsWith('.') && !text.endsWith('.')
        if (looksLikeDomain) return "https://$text"
        return "https://www.google.com/search?q=" +
            URLEncoder.encode(text, "UTF-8")
    }

    fun isSearch(input: String?): Boolean {
        val text = input?.trim().orEmpty()
        return text.isNotEmpty() &&
            !text.startsWith("http://", ignoreCase = true) &&
            !text.startsWith("https://", ignoreCase = true) &&
            (text.contains(' ') || !text.contains('.'))
    }

    // Bookmarks and history: one "title|url" line each, newest
    // first, the same shape Windows keeps on disk.

    fun encodeEntries(entries: List<PageEntry>): String =
        entries.joinToString("\n") { "${it.title.replace("|", "/").replace("\n", " ")}|${it.url}" }

    fun decodeEntries(text: String?): List<PageEntry> =
        text.orEmpty().lines()
            .mapNotNull { line ->
                val parts = line.split("|", limit = 2)
                if (parts.size == 2 && parts[1].trim().isNotEmpty()) {
                    PageEntry(parts[0], parts[1].trim())
                } else {
                    null
                }
            }

    /** Newest first, one copy per address, capped like Windows. */
    fun recordEntry(
        entries: List<PageEntry>,
        title: String,
        url: String,
        cap: Int = 100
    ): List<PageEntry> {
        if (url.isBlank() || url == "about:blank") return entries
        val cleanTitle = title.trim().ifEmpty { url }
        return (listOf(PageEntry(cleanTitle, url)) +
            entries.filter { it.url != url }).take(cap)
    }

    fun removeEntry(entries: List<PageEntry>, url: String): List<PageEntry> =
        entries.filter { it.url != url }

    fun isBookmarked(entries: List<PageEntry>, url: String?): Boolean =
        !url.isNullOrBlank() && entries.any { it.url == url }

    /**
     * Reader-view text cleanup: collapse the blank-line runs and
     * trailing spaces web pages hand back, cap the length so a
     * huge page cannot swamp TalkBack, and say so when capped.
     */
    fun cleanReaderText(raw: String?, cap: Int = 60000): String {
        val lines = raw.orEmpty().lines().map { it.trimEnd() }
        val kept = mutableListOf<String>()
        var blankRun = 0
        for (line in lines) {
            if (line.isBlank()) {
                blankRun++
                if (blankRun <= 1 && kept.isNotEmpty()) kept.add("")
            } else {
                blankRun = 0
                kept.add(line)
            }
        }
        while (kept.lastOrNull()?.isBlank() == true) kept.removeAt(kept.lastIndex)
        val text = kept.joinToString("\n").trim()
        if (text.length <= cap) return text
        return text.substring(0, cap).trimEnd() +
            "\n\nReader view stopped here. The page is longer than " +
            "reader view carries; open it in your real browser to " +
            "read the rest."
    }
}

/**
 * Heavy video and social sites open in the real browser, the
 * same list Windows uses (HeavySitePolicy). Subdomains count;
 * look-alike names do not.
 */
object HeavySites {
    private val heavyDomains = mapOf(
        "youtube.com" to "YouTube",
        "youtu.be" to "YouTube",
        "facebook.com" to "Facebook",
        "fb.watch" to "Facebook",
        "instagram.com" to "Instagram",
        "tiktok.com" to "TikTok",
        "x.com" to "X",
        "twitter.com" to "X",
        "threads.net" to "Threads",
        "snapchat.com" to "Snapchat",
        "netflix.com" to "Netflix",
        "hulu.com" to "Hulu",
        "disneyplus.com" to "Disney Plus",
        "max.com" to "Max",
        "primevideo.com" to "Prime Video",
        "twitch.tv" to "Twitch",
        "vimeo.com" to "Vimeo",
        "dailymotion.com" to "Dailymotion",
        "discord.com" to "Discord",
        "spotify.com" to "Spotify"
    )

    fun friendlyName(url: String?): String? {
        if (url.isNullOrBlank()) return null
        val uri = try {
            URI(url.trim())
        } catch (_: Throwable) {
            return null
        }
        if (uri.scheme != "http" && uri.scheme != "https") return null
        val host = uri.host?.lowercase() ?: return null
        for ((domain, name) in heavyDomains) {
            if (host == domain || host.endsWith(".$domain")) return name
        }
        return null
    }

    fun isHeavy(url: String?): Boolean = friendlyName(url) != null
}
