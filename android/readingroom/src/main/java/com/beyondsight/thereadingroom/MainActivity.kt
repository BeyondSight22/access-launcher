package com.beyondsight.thereadingroom

import android.app.Activity
import android.content.Context
import android.content.Intent
import android.graphics.Bitmap
import android.media.AudioAttributes
import android.media.SoundPool
import android.net.Uri
import android.net.http.SslError
import android.os.Build
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.text.InputType
import android.view.Gravity
import android.view.View
import android.view.ViewGroup
import android.view.accessibility.AccessibilityNodeInfo
import android.view.inputmethod.EditorInfo
import android.webkit.CookieManager
import android.webkit.PermissionRequest
import android.webkit.SslErrorHandler
import android.webkit.WebChromeClient
import android.webkit.WebResourceError
import android.webkit.WebResourceRequest
import android.webkit.WebView
import android.webkit.WebViewClient
import android.widget.Button
import android.widget.EditText
import android.widget.HorizontalScrollView
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView
import org.json.JSONArray

/**
 * The Reading Room on Android: reading pages by ear with
 * TalkBack, the same small app Kenneth has on Windows. Standard
 * Android only, Samsung and Pixel both.
 *
 * One heading and one content description per row, focus lands
 * on the first entry, status lines are announced once. The web
 * page itself is Android's WebView, which TalkBack reads with
 * its own web navigation; reader view and the headings-and-links
 * list are the plain-text roads when a page is busy.
 *
 * Plain limits: heavy video and social sites open in the real
 * browser, downloads hand off to the real browser, and choosing
 * files to upload is not in this room yet. Bookmarks and history
 * stay inside this app on this phone.
 */
class MainActivity : Activity() {
    private enum class Screen { HOME, PAGE, LIST, READER, LINKS, SETTINGS, HELP, MESSAGE }

    private val handler = Handler(Looper.getMainLooper())
    private var soundPool: SoundPool? = null
    private var screen: Screen = Screen.HOME
    private var webView: WebView? = null
    private var statusView: TextView? = null
    private var headingView: TextView? = null
    private var addressBox: EditText? = null
    private var loading = false
    private var pageTitle: String = ""
    private var currentUrl: String = ""
    private var pendingAnnounce: String? = null

    private val prefs get() = getSharedPreferences("readingroom", Context.MODE_PRIVATE)

    private var bookmarks: List<PageEntry>
        get() = ReadingRoomLogic.decodeEntries(prefs.getString("bookmarks", ""))
        set(value) = prefs.edit()
            .putString("bookmarks", ReadingRoomLogic.encodeEntries(value)).apply()

    private var history: List<PageEntry>
        get() = ReadingRoomLogic.decodeEntries(prefs.getString("history", ""))
        set(value) = prefs.edit()
            .putString("history", ReadingRoomLogic.encodeEntries(value)).apply()

    private var startPage: String
        get() = prefs.getString("startPage", "Quick sites") ?: "Quick sites"
        set(value) = prefs.edit().putString("startPage", value).apply()

    private var saveHistory: Boolean
        get() = prefs.getBoolean("saveHistory", true)
        set(value) = prefs.edit().putBoolean("saveHistory", value).apply()

    private var textZoom: Int
        get() = prefs.getInt("textZoom", 100)
        set(value) = prefs.edit().putInt("textZoom", value).apply()

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        try {
            setUpSound()
            setUpWebView()
            val handedOver = intent?.dataString
            when {
                handedOver != null && isWebAddress(handedOver) ->
                    navigate(handedOver, null)
                else -> {
                    val startUrl = ReadingRoomLogic.startPageUrl(startPage)
                    if (startUrl != null) {
                        navigate(startUrl, startPage)
                    } else {
                        showHome(
                            "The Reading Room. Choose a quick site, or " +
                                "type an address or search words."
                        )
                    }
                }
            }
            playOpenSound()
        } catch (error: Throwable) {
            showError(error)
        }
    }

    override fun onNewIntent(intent: Intent) {
        super.onNewIntent(intent)
        setIntent(intent)
        val handedOver = intent.dataString
        if (handedOver != null && isWebAddress(handedOver)) {
            navigate(handedOver, null)
        }
    }

    override fun onDestroy() {
        handler.removeCallbacksAndMessages(null)
        soundPool?.release()
        soundPool = null
        webView?.destroy()
        webView = null
        super.onDestroy()
    }

    @Deprecated("Back walks page history, then screens")
    override fun onBackPressed() {
        val view = webView
        when {
            screen == Screen.PAGE && view != null && view.canGoBack() ->
                view.goBack()
            screen == Screen.PAGE -> showHome("Quick sites.")
            screen == Screen.HOME -> super.onBackPressed()
            currentUrl.isNotEmpty() && currentUrl != "about:blank" ->
                showPage(null)
            else -> showHome("Quick sites.")
        }
    }

    private fun isWebAddress(url: String): Boolean =
        url.startsWith("http://", ignoreCase = true) ||
            url.startsWith("https://", ignoreCase = true)

    private fun setUpSound() {
        try {
            val attributes = AudioAttributes.Builder()
                .setUsage(AudioAttributes.USAGE_ASSISTANCE_ACCESSIBILITY)
                .setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION)
                .build()
            soundPool = SoundPool.Builder()
                .setMaxStreams(1)
                .setAudioAttributes(attributes)
                .build()
        } catch (_: Throwable) {
            soundPool = null
        }
    }

    private fun playOpenSound() {
        // The same real page-turning recording as Windows, after
        // TalkBack gets the first words out.
        val pool = soundPool ?: return
        val resId = resources.getIdentifier(
            "icon_reading_room", "raw", packageName
        )
        if (resId == 0) return
        val soundId = pool.load(this, resId, 1)
        pool.setOnLoadCompleteListener { loaded, sampleId, status ->
            if (status == 0 && sampleId == soundId) {
                handler.postDelayed({
                    try {
                        loaded.play(soundId, 1f, 1f, 1, 0, 1f)
                    } catch (_: Throwable) {
                    }
                }, 700L)
            }
        }
    }

    // ---- WebView ----

    private fun setUpWebView() {
        val view = WebView(this)
        webView = view
        view.contentDescription = "Web page."
        view.isFocusable = true
        view.isFocusableInTouchMode = true
        with(view.settings) {
            javaScriptEnabled = true
            domStorageEnabled = true
            loadWithOverviewMode = true
            useWideViewPort = true
            builtInZoomControls = true
            displayZoomControls = false
            mediaPlaybackRequiresUserGesture = true
            textZoom = this@MainActivity.textZoom
            userAgentString = userAgentString + " NetworkLauncherReadingRoom/0.1.0"
        }
        CookieManager.getInstance().setAcceptCookie(true)
        CookieManager.getInstance().setAcceptThirdPartyCookies(view, true)
        view.webViewClient = object : WebViewClient() {
            override fun shouldOverrideUrlLoading(
                view: WebView,
                request: WebResourceRequest
            ): Boolean {
                val url = request.url.toString()
                return when {
                    HeavySites.isHeavy(url) -> {
                        openInRealBrowser(url, null)
                        true
                    }
                    isWebAddress(url) -> false
                    url.startsWith("about:") -> false
                    else -> {
                        // Phone, mail, and app links belong to
                        // their own apps, not this room.
                        openOutside(url)
                        true
                    }
                }
            }

            override fun onPageStarted(view: WebView, url: String, favicon: Bitmap?) {
                loading = true
                currentUrl = url
                if (screen == Screen.PAGE) {
                    addressBox?.setText(url)
                    setStatus("Loading $url", announce = false)
                }
            }

            override fun onPageFinished(view: WebView, url: String) {
                loading = false
                currentUrl = url
                pageTitle = view.title?.trim().orEmpty()
                if (saveHistory && isWebAddress(url)) {
                    history = ReadingRoomLogic.recordEntry(
                        history, pageTitle.ifEmpty { url }, url
                    )
                }
                view.contentDescription =
                    "Web page. ${pageTitle.ifEmpty { url }}"
                if (screen == Screen.PAGE) {
                    headingView?.text = pageTitle.ifEmpty { "The Reading Room" }
                    addressBox?.setText(url)
                    setStatus("Loaded. ${pageTitle.ifEmpty { url }}")
                    focusWebPage()
                } else {
                    pendingAnnounce = "Loaded. ${pageTitle.ifEmpty { url }}"
                }
            }

            override fun onReceivedError(
                view: WebView,
                request: WebResourceRequest,
                error: WebResourceError
            ) {
                if (request.isForMainFrame) {
                    loading = false
                    setStatus(
                        "The page could not load. ${error.description}. " +
                            "Check your internet connection, then Reload."
                    )
                }
            }

            override fun onReceivedSslError(
                view: WebView,
                handler: SslErrorHandler,
                error: SslError
            ) {
                // Never wave a bad certificate through.
                handler.cancel()
                loading = false
                setStatus(
                    "The page could not load safely. Its security " +
                        "certificate did not check out, so The Reading " +
                        "Room stopped instead of opening it."
                )
            }
        }
        view.webChromeClient = object : WebChromeClient() {
            override fun onReceivedTitle(view: WebView, title: String?) {
                pageTitle = title?.trim().orEmpty()
                if (screen == Screen.PAGE && pageTitle.isNotEmpty()) {
                    headingView?.text = pageTitle
                }
            }

            override fun onPermissionRequest(request: PermissionRequest) {
                request.deny()
                setStatus(
                    "The page asked for camera or microphone. " +
                        "The Reading Room said no."
                )
            }
        }
        view.setDownloadListener { url, _, _, _, _ ->
            // Downloads belong to the real browser, plainly.
            setStatus(
                "That is a download. Downloads open in your real browser."
            )
            openInRealBrowser(url, "That download")
        }
    }

    private fun focusWebPage() {
        val view = webView ?: return
        view.post {
            view.requestFocus()
            view.performAccessibilityAction(
                AccessibilityNodeInfo.ACTION_ACCESSIBILITY_FOCUS, null
            )
        }
    }

    private fun navigate(url: String, label: String?) {
        if (HeavySites.isHeavy(url)) {
            openInRealBrowser(url, label)
            if (screen != Screen.PAGE) showHome(null)
            return
        }
        showPage(label?.let { "Loading $it." } ?: "Loading $url")
        webView?.loadUrl(url)
    }

    private fun navigateFromAddressBox() {
        val input = addressBox?.text?.toString()
        val url = ReadingRoomLogic.resolveAddress(input)
        if (url == null) {
            setStatus("Type an address or search words first.")
            return
        }
        navigate(
            url,
            if (ReadingRoomLogic.isSearch(input)) {
                "Searching for ${input?.trim()}"
            } else {
                null
            }
        )
    }

    /**
     * Heavy sites and downloads hand off to a real browser: any
     * browser that is not this app, so choosing The Reading Room
     * as the phone's browser never loops back here.
     */
    private fun openInRealBrowser(url: String, label: String?) {
        val name = HeavySites.friendlyName(url) ?: label ?: "That site"
        val viewIntent = Intent(Intent.ACTION_VIEW, Uri.parse(url))
        val candidates = try {
            packageManager.queryIntentActivities(viewIntent, 0)
        } catch (_: Throwable) {
            emptyList()
        }
        val other = candidates.firstOrNull {
            it.activityInfo.packageName != packageName
        }
        if (other == null) {
            setStatus(
                "$name opens in your real browser, but no other " +
                    "browser was found on this phone."
            )
            return
        }
        try {
            startActivity(
                Intent(Intent.ACTION_VIEW, Uri.parse(url)).apply {
                    setPackage(other.activityInfo.packageName)
                    addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
                }
            )
            setStatus(
                "$name opens in your real browser. " +
                    "The Reading Room is for reading pages."
            )
        } catch (_: Throwable) {
            setStatus("$name could not open in your real browser.")
        }
    }

    private fun openOutside(url: String) {
        try {
            startActivity(
                Intent(Intent.ACTION_VIEW, Uri.parse(url))
                    .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
            )
            setStatus("That link opens in its own app.")
        } catch (_: Throwable) {
            setStatus("No app on this phone opens that link.")
        }
    }

    // ---- Screens ----

    private fun column(): LinearLayout = LinearLayout(this).apply {
        orientation = LinearLayout.VERTICAL
        setPadding(dp(16), dp(16), dp(16), dp(16))
    }

    private fun heading(text: String): TextView = TextView(this).apply {
        this.text = text
        textSize = 26f
        isFocusable = true
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
            isAccessibilityHeading = true
        }
        contentDescription = text
    }

    private fun statusLine(initial: String): TextView = TextView(this).apply {
        text = initial
        textSize = 18f
        // Announced by setStatus once; not a TalkBack stop of
        // its own, so nothing reads twice.
        importantForAccessibility = View.IMPORTANT_FOR_ACCESSIBILITY_NO
    }.also { statusView = it }

    private fun setStatus(message: String, announce: Boolean = true) {
        statusView?.text = message
        if (announce) {
            (statusView ?: window.decorView).announceForAccessibility(message)
        }
    }

    private fun rowButton(
        label: String,
        description: String = label,
        onClick: () -> Unit
    ): Button = Button(this).apply {
        text = label
        textSize = 20f
        isAllCaps = false
        gravity = Gravity.START or Gravity.CENTER_VERTICAL
        minHeight = dp(64)
        contentDescription = description
        setOnClickListener { onClick() }
    }

    private fun addRow(parent: LinearLayout, button: Button) {
        parent.addView(
            button,
            LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT,
                LinearLayout.LayoutParams.WRAP_CONTENT
            ).apply { topMargin = dp(8) }
        )
    }

    private fun focusFirst(view: View?) {
        view?.post {
            view.requestFocus()
            view.performAccessibilityAction(
                AccessibilityNodeInfo.ACTION_ACCESSIBILITY_FOCUS, null
            )
        }
    }

    private fun addressRow(): LinearLayout {
        val row = LinearLayout(this).apply {
            orientation = LinearLayout.HORIZONTAL
        }
        val box = EditText(this).apply {
            hint = "Address or search"
            contentDescription = "Address or search. Type a web address, " +
                "or words to search for, then Go."
            textSize = 20f
            minHeight = dp(64)
            inputType = InputType.TYPE_CLASS_TEXT or
                InputType.TYPE_TEXT_VARIATION_URI
            imeOptions = EditorInfo.IME_ACTION_GO
            setSingleLine(true)
            setOnEditorActionListener { _, actionId, _ ->
                if (actionId == EditorInfo.IME_ACTION_GO) {
                    navigateFromAddressBox()
                    true
                } else {
                    false
                }
            }
        }
        addressBox = box
        row.addView(
            box,
            LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f)
        )
        row.addView(
            rowButton("Go", "Go. Open the address, or search for the words.") {
                navigateFromAddressBox()
            },
            LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.WRAP_CONTENT,
                LinearLayout.LayoutParams.WRAP_CONTENT
            ).apply { leftMargin = dp(8) }
        )
        return row
    }

    private fun showHome(status: String?) {
        screen = Screen.HOME
        detachWebView()
        val layout = column()
        val head = heading("The Reading Room")
        headingView = head
        layout.addView(head)
        layout.addView(statusLine(status ?: "Quick sites."))
        layout.addView(addressRow())
        var first: Button? = null
        ReadingRoomLogic.quickSites.forEachIndexed { index, site ->
            val button = rowButton(
                site.name,
                "${site.name}. Quick site ${index + 1} of " +
                    "${ReadingRoomLogic.quickSites.size}."
            ) { navigate(site.url, site.name) }
            if (first == null) first = button
            addRow(layout, button)
        }
        addRow(layout, rowButton("Bookmarks", "Bookmarks. Pages you saved.") {
            showList(bookmarksMode = true)
        })
        addRow(layout, rowButton("History", "History. Pages you opened, newest first.") {
            showList(bookmarksMode = false)
        })
        addRow(layout, rowButton("Settings", "Settings. Start page, history, and text size.") {
            showSettings()
        })
        addRow(layout, rowButton("Help", "Help. What The Reading Room does, and its plain limits.") {
            showHelp()
        })
        setContentView(ScrollView(this).apply { addView(layout) })
        title = "The Reading Room"
        focusFirst(first)
        status?.let { setStatus(it) }
        pendingAnnounce?.let {
            pendingAnnounce = null
            setStatus(it)
        }
    }

    private fun detachWebView() {
        (webView?.parent as? ViewGroup)?.removeView(webView)
    }

    private fun showPage(status: String?) {
        screen = Screen.PAGE
        detachWebView()
        val layout = column()
        val head = heading(pageTitle.ifEmpty { "The Reading Room" })
        headingView = head
        layout.addView(head)
        layout.addView(statusLine(status ?: ""))
        layout.addView(addressRow())
        addressBox?.setText(currentUrl)
        val view = webView
        if (view != null) {
            layout.addView(
                view,
                LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT, 0, 1f
                ).apply { topMargin = dp(8) }
            )
        }
        layout.addView(toolbarRow(listOf(
            "Back" to { goBack() },
            "Forward" to { goForward() },
            "Reload" to { reloadPage() },
            "Stop" to { stopLoading() },
            "Reader view" to { showReader() },
            "Headings and links" to { showHeadingsAndLinks() }
        )))
        layout.addView(toolbarRow(listOf(
            "Bookmark this page" to { addBookmark() },
            "Bookmarks" to { showList(bookmarksMode = true) },
            "History" to { showList(bookmarksMode = false) },
            "Quick sites" to { showHome("Quick sites.") },
            "Open in real browser" to {
                if (currentUrl.isNotEmpty()) {
                    openInRealBrowser(currentUrl, pageTitle.ifEmpty { null })
                } else {
                    setStatus("Open a page first.")
                }
            },
            "Settings" to { showSettings() },
            "Help" to { showHelp() }
        )))
        setContentView(layout)
        title = pageTitle.ifEmpty { "The Reading Room" }
        status?.let { setStatus(it) }
        if (!loading && currentUrl.isNotEmpty()) focusWebPage()
    }

    private fun toolbarRow(actions: List<Pair<String, () -> Unit>>): HorizontalScrollView {
        val row = LinearLayout(this).apply {
            orientation = LinearLayout.HORIZONTAL
        }
        for ((label, action) in actions) {
            row.addView(
                rowButton(label) { action() },
                LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.WRAP_CONTENT,
                    LinearLayout.LayoutParams.WRAP_CONTENT
                ).apply { rightMargin = dp(8) }
            )
        }
        return HorizontalScrollView(this).apply {
            addView(row)
            layoutParams = LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT,
                LinearLayout.LayoutParams.WRAP_CONTENT
            ).apply { topMargin = dp(8) }
        }
    }

    private fun goBack() {
        val view = webView
        if (view != null && view.canGoBack()) {
            view.goBack()
            setStatus("Going back.")
        } else {
            showHome("No previous page. Quick sites.")
        }
    }

    private fun goForward() {
        val view = webView
        if (view != null && view.canGoForward()) {
            view.goForward()
            setStatus("Going forward.")
        } else {
            setStatus("No next page.")
        }
    }

    private fun reloadPage() {
        if (currentUrl.isEmpty()) {
            setStatus("Open a page first, then Reload.")
            return
        }
        webView?.reload()
        setStatus("Reloading page.")
    }

    private fun stopLoading() {
        if (loading) {
            webView?.stopLoading()
            loading = false
            setStatus("Stopped loading.")
        } else {
            setStatus("Nothing is loading.")
        }
    }

    private fun addBookmark() {
        val url = currentUrl
        if (url.isEmpty() || url == "about:blank" || !isWebAddress(url)) {
            setStatus("Open a page first, then bookmark it.")
            return
        }
        val title = pageTitle.ifEmpty { url }
        if (ReadingRoomLogic.isBookmarked(bookmarks, url)) {
            setStatus("Already bookmarked: $title")
            return
        }
        bookmarks = ReadingRoomLogic.recordEntry(bookmarks, title, url, cap = 500)
        setStatus("Bookmarked: $title. Bookmarks opens your saved pages.")
    }

    private fun showList(bookmarksMode: Boolean) {
        screen = Screen.LIST
        detachWebView()
        val entries = if (bookmarksMode) bookmarks else history
        val name = if (bookmarksMode) "Bookmarks" else "History"
        val layout = column()
        val head = heading(name)
        headingView = head
        layout.addView(head)
        val status = when {
            entries.isEmpty() && bookmarksMode ->
                "Bookmarks. None yet. Open a page, then Bookmark this page."
            entries.isEmpty() -> "History. Nothing yet."
            bookmarksMode -> "Bookmarks. ${entries.size} saved."
            else -> "History. ${entries.size} pages, newest first."
        }
        layout.addView(statusLine(status))
        var first: Button? = null
        entries.forEachIndexed { index, entry ->
            val button = rowButton(
                entry.title,
                "${entry.title}. ${entry.url}. ${index + 1} of ${entries.size}. " +
                    "Double tap for open or remove."
            ) { showEntryActions(entry, bookmarksMode) }
            if (first == null) first = button
            addRow(layout, button)
        }
        val back = rowButton("Back", "Back. Return to the previous screen.") {
            if (currentUrl.isNotEmpty() && currentUrl != "about:blank") {
                showPage(null)
            } else {
                showHome("Quick sites.")
            }
        }
        addRow(layout, back)
        setContentView(ScrollView(this).apply { addView(layout) })
        title = name
        focusFirst(first ?: back)
        setStatus(status)
    }

    private fun showEntryActions(entry: PageEntry, bookmarksMode: Boolean) {
        screen = Screen.MESSAGE
        detachWebView()
        val layout = column()
        val head = heading(entry.title)
        headingView = head
        layout.addView(head)
        layout.addView(statusLine(entry.url))
        val open = rowButton("Open", "Open ${entry.title}.") {
            navigate(entry.url, entry.title)
        }
        addRow(layout, open)
        addRow(
            layout,
            rowButton(
                if (bookmarksMode) "Remove bookmark" else "Remove from history",
                "Remove ${entry.title}."
            ) {
                if (bookmarksMode) {
                    bookmarks = ReadingRoomLogic.removeEntry(bookmarks, entry.url)
                } else {
                    history = ReadingRoomLogic.removeEntry(history, entry.url)
                }
                showList(bookmarksMode)
                setStatus("Removed: ${entry.title}")
            }
        )
        addRow(layout, rowButton("Back", "Back. Return to the list.") {
            showList(bookmarksMode)
        })
        setContentView(ScrollView(this).apply { addView(layout) })
        title = entry.title
        focusFirst(open)
        setStatus(entry.url)
    }

    // ---- Reader view and headings/links ----

    private fun showReader() {
        val view = webView
        if (view == null || currentUrl.isEmpty()) {
            setStatus("Open a page first, then Reader view.")
            return
        }
        setStatus("Getting the page text.")
        view.evaluateJavascript(
            "(function(){return document.body ? document.body.innerText : '';})()"
        ) { value ->
            val raw = decodeJsString(value)
            val text = ReadingRoomLogic.cleanReaderText(raw)
            runOnUiThread {
                if (isFinishing || isDestroyed) return@runOnUiThread
                if (text.isEmpty()) {
                    setStatus(
                        "Reader view found no text on this page. " +
                            "The page itself is still here."
                    )
                    return@runOnUiThread
                }
                screen = Screen.READER
                detachWebView()
                val layout = column()
                val head = heading("Reader view. ${pageTitle.ifEmpty { currentUrl }}")
                headingView = head
                layout.addView(head)
                layout.addView(statusLine("Page text, plain. Swipe to read."))
                val body = TextView(this).apply {
                    this.text = text
                    textSize = 20f
                    isFocusable = true
                    contentDescription = text
                }
                layout.addView(body)
                val back = rowButton("Back to page", "Back to page.") {
                    showPage(null)
                }
                addRow(layout, back)
                addRow(layout, rowButton(
                    "Open in real browser", "Open in real browser."
                ) { openInRealBrowser(currentUrl, pageTitle.ifEmpty { null }) })
                setContentView(ScrollView(this).apply { addView(layout) })
                title = "Reader view"
                focusFirst(body)
                setStatus("Reader view. ${pageTitle.ifEmpty { currentUrl }}")
            }
        }
    }

    private fun showHeadingsAndLinks() {
        val view = webView
        if (view == null || currentUrl.isEmpty()) {
            setStatus("Open a page first, then Headings and links.")
            return
        }
        setStatus("Getting headings and links.")
        val script = """
            (function(){
              var out = [];
              var heads = document.querySelectorAll('h1,h2,h3,h4,h5,h6');
              for (var i = 0; i < heads.length && out.length < 100; i++) {
                var t = (heads[i].innerText || '').trim();
                if (t) out.push({kind:'heading', text:t, index:i});
              }
              var links = document.querySelectorAll('a[href]');
              var seen = {};
              for (var j = 0; j < links.length && out.length < 200; j++) {
                var lt = (links[j].innerText || links[j].getAttribute('aria-label') || '').trim();
                var href = links[j].href;
                if (lt && href && !seen[href + '|' + lt]) {
                  seen[href + '|' + lt] = true;
                  out.push({kind:'link', text:lt, url:href});
                }
              }
              return JSON.stringify(out);
            })()
        """.trimIndent()
        view.evaluateJavascript(script) { value ->
            val json = decodeJsString(value)
            runOnUiThread {
                if (isFinishing || isDestroyed) return@runOnUiThread
                val items = try {
                    val array = JSONArray(json ?: "[]")
                    (0 until array.length()).map { array.getJSONObject(it) }
                } catch (_: Throwable) {
                    emptyList()
                }
                if (items.isEmpty()) {
                    setStatus(
                        "No headings or links found on this page. " +
                            "Reader view may still read it."
                    )
                    return@runOnUiThread
                }
                screen = Screen.LINKS
                detachWebView()
                val layout = column()
                val head = heading("Headings and links")
                headingView = head
                layout.addView(head)
                val status = "Headings and links. ${items.size} found. " +
                    "A heading jumps the page there; a link opens it."
                layout.addView(statusLine(status))
                var first: Button? = null
                items.forEachIndexed { index, item ->
                    val kind = item.optString("kind")
                    val text = item.optString("text")
                    val label = if (kind == "heading") "Heading: $text" else "Link: $text"
                    val button = rowButton(
                        label,
                        "$label. ${index + 1} of ${items.size}."
                    ) {
                        if (kind == "heading") {
                            jumpToHeading(item.optInt("index"))
                        } else {
                            navigate(item.optString("url"), text)
                        }
                    }
                    if (first == null) first = button
                    addRow(layout, button)
                }
                val back = rowButton("Back to page", "Back to page.") {
                    showPage(null)
                }
                addRow(layout, back)
                setContentView(ScrollView(this).apply { addView(layout) })
                title = "Headings and links"
                focusFirst(first ?: back)
                setStatus(status)
            }
        }
    }

    private fun jumpToHeading(index: Int) {
        showPage(null)
        webView?.evaluateJavascript(
            "(function(){var h=document.querySelectorAll('h1,h2,h3,h4,h5,h6');" +
                "if(h[$index]){h[$index].scrollIntoView();return 'ok';}return '';})()",
            null
        )
        setStatus("Jumped to that heading on the page.")
        focusWebPage()
    }

    /** evaluateJavascript hands back a JSON-encoded string. */
    private fun decodeJsString(value: String?): String? {
        if (value.isNullOrEmpty() || value == "null") return null
        return try {
            JSONArray("[$value]").getString(0)
        } catch (_: Throwable) {
            value
        }
    }

    // ---- Settings and help ----

    private fun showSettings() {
        screen = Screen.SETTINGS
        detachWebView()
        val layout = column()
        val head = heading("The Reading Room Settings")
        headingView = head
        layout.addView(head)
        layout.addView(statusLine("Settings. Changes save as you choose them."))
        var first: Button? = null
        for (choice in ReadingRoomLogic.startPageChoices) {
            val current = choice == startPage
            val button = rowButton(
                "Open The Reading Room on: $choice" +
                    if (current) " (chosen)" else "",
                "Open The Reading Room on $choice" +
                    if (current) ". Chosen now." else "."
            ) {
                startPage = choice
                showSettings()
                setStatus("The Reading Room will open on $choice.")
            }
            if (first == null) first = button
            addRow(layout, button)
        }
        addRow(layout, rowButton(
            "Save history: ${if (saveHistory) "On" else "Off"}",
            "Save history ${if (saveHistory) "on" else "off"}. " +
                "Double tap to turn it ${if (saveHistory) "off" else "on"}."
        ) {
            saveHistory = !saveHistory
            showSettings()
            setStatus("Save history ${if (saveHistory) "on" else "off"}.")
        })
        addRow(layout, rowButton(
            "Text size: $textZoom percent",
            "Text size $textZoom percent. Double tap for the next size."
        ) {
            textZoom = when (textZoom) {
                100 -> 125
                125 -> 150
                150 -> 200
                else -> 100
            }
            webView?.settings?.textZoom = textZoom
            showSettings()
            setStatus("Text size $textZoom percent.")
        })
        addRow(layout, rowButton(
            "Clear history",
            "Clear history. Removes every page from History."
        ) { showClearHistoryConfirm() })
        val back = rowButton("Back", "Back. Return to the previous screen.") {
            if (currentUrl.isNotEmpty() && currentUrl != "about:blank") {
                showPage(null)
            } else {
                showHome("Quick sites.")
            }
        }
        addRow(layout, back)
        setContentView(ScrollView(this).apply { addView(layout) })
        title = "The Reading Room Settings"
        focusFirst(first ?: back)
    }

    private fun showClearHistoryConfirm() {
        screen = Screen.MESSAGE
        detachWebView()
        val layout = column()
        val head = heading("Clear history?")
        headingView = head
        layout.addView(head)
        layout.addView(
            statusLine("Clear history removes every page from History. Bookmarks stay.")
        )
        val clear = rowButton("Clear history", "Clear history. Yes, remove it all.") {
            history = emptyList()
            showSettings()
            setStatus("History cleared. Bookmarks stay.")
        }
        addRow(layout, clear)
        addRow(layout, rowButton("Keep history", "Keep history. Change nothing.") {
            showSettings()
        })
        setContentView(ScrollView(this).apply { addView(layout) })
        title = "Clear history?"
        focusFirst(clear)
    }

    private fun showHelp() {
        screen = Screen.HELP
        detachWebView()
        val layout = column()
        val head = heading("Help")
        headingView = head
        layout.addView(head)
        val text = "The Reading Room reads web pages by ear, like on " +
            "Windows. Type an address or search words, then Go. Quick " +
            "sites are Google, Wikipedia, BARD, Bookshare, and NFB " +
            "Newsline. On a page, TalkBack reads the page itself; " +
            "Reader view gives the plain text, and Headings and links " +
            "lists the page's headings and links to jump by. Back, " +
            "Forward, Reload, and Stop sit under the page. Bookmark " +
            "this page saves a page; Bookmarks and History open what " +
            "you saved and visited, newest first, and each entry can " +
            "be removed. Settings chooses the start page, whether " +
            "history is saved, and text size.\n\n" +
            "Plain limits: this room is for reading pages, not a full " +
            "browser. YouTube, Facebook, Instagram, TikTok, X, " +
            "Threads, Snapchat, Netflix, Hulu, Disney Plus, Max, " +
            "Prime Video, Twitch, Vimeo, Dailymotion, Discord, and " +
            "Spotify open in your real browser instead. Downloads " +
            "open in your real browser too, and choosing files to " +
            "upload is not in this room yet. Bookmarks and history " +
            "stay inside this app on this phone. Only your phone " +
            "proves how TalkBack reads a given page."
        layout.addView(statusLine("Help."))
        val body = TextView(this).apply {
            this.text = text
            textSize = 20f
            isFocusable = true
            contentDescription = text
        }
        layout.addView(body)
        val back = rowButton("Back", "Back. Return to the previous screen.") {
            if (currentUrl.isNotEmpty() && currentUrl != "about:blank") {
                showPage(null)
            } else {
                showHome("Quick sites.")
            }
        }
        addRow(layout, back)
        setContentView(ScrollView(this).apply { addView(layout) })
        title = "Help"
        focusFirst(body)
    }

    private fun showError(error: Throwable) {
        val message = "The Reading Room hit a problem and stayed open. " +
            (error.message ?: error.javaClass.simpleName)
        val text = TextView(this).apply {
            this.text = message
            textSize = 20f
            isFocusable = true
            contentDescription = message
            setPadding(dp(16), dp(16), dp(16), dp(16))
        }
        setContentView(text)
        focusFirst(text)
    }

    private fun dp(value: Int): Int =
        (value * resources.displayMetrics.density).toInt()
}
