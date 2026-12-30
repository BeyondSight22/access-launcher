package com.beyondsight.networklauncher

import android.app.Activity
import android.media.AudioAttributes
import android.media.SoundPool
import android.os.Build
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.view.Gravity
import android.view.View
import android.view.accessibility.AccessibilityEvent
import android.view.accessibility.AccessibilityNodeInfo
import android.widget.Button
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView
import java.text.DateFormat
import java.util.Date

/**
 * TalkBack-first shell. Standard Android only: no Samsung or
 * Pixel specific APIs, so the same APK serves both.
 *
 * Each row is one Button whose content description carries name,
 * description, and position once, so TalkBack does not read the
 * visible text and then repeat it. The audio icon (the same real
 * CC0 recordings as Windows) is scheduled after an estimate of
 * TalkBack finishing the name, and cancelled by moving on or
 * opening, matching Kenneth's Windows timing rule.
 */
class MainActivity : Activity() {
    private val handler = Handler(Looper.getMainLooper())
    private var soundPool: SoundPool? = null
    private val soundIds = mutableMapOf<String, Int>()
    private var pendingSound: Runnable? = null
    private val stack = ArrayDeque<LauncherScreen>()

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        try {
            setUpSounds()
            show(LauncherCatalog.home, push = false)
        } catch (error: Throwable) {
            showError(error)
        }
    }

    override fun onDestroy() {
        cancelPendingSound()
        soundPool?.release()
        soundPool = null
        super.onDestroy()
    }

    @Deprecated("Back is handled here for the launcher stack")
    override fun onBackPressed() {
        cancelPendingSound()
        if (stack.size > 1) {
            stack.removeLast()
            render(stack.last())
        } else {
            super.onBackPressed()
        }
    }

    private fun setUpSounds() {
        val attributes = AudioAttributes.Builder()
            .setUsage(AudioAttributes.USAGE_ASSISTANCE_ACCESSIBILITY)
            .setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION)
            .build()
        soundPool = SoundPool.Builder()
            .setMaxStreams(1)
            .setAudioAttributes(attributes)
            .build()
        val names = listOf(
            "additional_apps", "app_installer", "bill_keeper", "browser_external",
            "calculation_machine", "calendar", "computer", "control_room",
            "date_and_time", "editor_external", "filing_cabinet", "games",
            "generic", "mail_external", "mailbox", "memory_sequence", "memos",
            "notetastic", "passwords_notebook", "people", "player",
            "player_external", "power_and_exit", "reading_room",
            "recorder_external", "response", "shopping_list", "system_scan",
            "system_utilities", "travel_desk", "useful_apps", "weather",
            "word_processor_external", "writing_desk"
        )
        for (name in names) {
            val resId = resources.getIdentifier("icon_$name", "raw", packageName)
            if (resId != 0) {
                soundPool?.load(this, resId, 1)?.let { soundIds[name] = it }
            }
        }
    }

    private fun scheduleSound(entry: LauncherEntry) {
        cancelPendingSound()
        val soundId = soundIds[entry.sound] ?: soundIds["generic"] ?: return
        val runnable = Runnable {
            try {
                soundPool?.play(soundId, 1f, 1f, 1, 0, 1f)
            } catch (_: Throwable) {
                // A missing sound must never take the launcher down.
            }
        }
        pendingSound = runnable
        handler.postDelayed(runnable, LauncherCatalog.audioIconDelayMs(entry.name))
    }

    private fun cancelPendingSound() {
        pendingSound?.let { handler.removeCallbacks(it) }
        pendingSound = null
    }

    private fun show(screen: LauncherScreen, push: Boolean = true) {
        if (push) stack.addLast(screen) else if (stack.isEmpty()) stack.addLast(screen)
        render(screen)
    }

    private fun render(screen: LauncherScreen) {
        cancelPendingSound()
        val column = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(dp(16), dp(16), dp(16), dp(16))
        }
        val heading = TextView(this).apply {
            text = if (screen.intro.isEmpty()) screen.title else "${screen.intro} ${screen.title}."
            textSize = 26f
            gravity = Gravity.START
            isFocusable = true
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
                isAccessibilityHeading = true
            }
            contentDescription = text
        }
        column.addView(heading)

        var firstButton: Button? = null
        screen.entries.forEachIndexed { index, entry ->
            val button = Button(this).apply {
                text = if (entry.description.isEmpty()) entry.name
                    else "${entry.name}\n${entry.description}"
                textSize = 20f
                isAllCaps = false
                gravity = Gravity.START or Gravity.CENTER_VERTICAL
                minHeight = dp(64)
                contentDescription = buildString {
                    append(entry.name).append(". ")
                    if (entry.description.isNotEmpty()) append(entry.description).append(" ")
                    append(index + 1).append(" of ").append(screen.entries.size).append(".")
                }
                setOnClickListener { open(entry) }
                setOnFocusChangeListener { _, hasFocus ->
                    if (hasFocus) scheduleSound(entry)
                }
                accessibilityDelegate = object : View.AccessibilityDelegate() {
                    override fun sendAccessibilityEvent(host: View, eventType: Int) {
                        if (eventType == AccessibilityEvent.TYPE_VIEW_ACCESSIBILITY_FOCUSED) {
                            scheduleSound(entry)
                        }
                        super.sendAccessibilityEvent(host, eventType)
                    }

                    override fun onInitializeAccessibilityNodeInfo(
                        host: View,
                        info: AccessibilityNodeInfo
                    ) {
                        super.onInitializeAccessibilityNodeInfo(host, info)
                        info.className = Button::class.java.name
                    }
                }
            }
            if (firstButton == null) firstButton = button
            column.addView(
                button,
                LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT,
                    LinearLayout.LayoutParams.WRAP_CONTENT
                ).apply { topMargin = dp(8) }
            )
        }

        if (stack.size > 1) {
            val back = Button(this).apply {
                text = "Back"
                textSize = 20f
                isAllCaps = false
                minHeight = dp(64)
                contentDescription = "Back. Return to the previous screen."
                setOnClickListener { onBackPressed() }
            }
            column.addView(
                back,
                LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT,
                    LinearLayout.LayoutParams.WRAP_CONTENT
                ).apply { topMargin = dp(16) }
            )
        }

        setContentView(ScrollView(this).apply { addView(column) })
        title = screen.title
        // Land TalkBack on the first entry, like Windows lands on
        // My Filing Cabinet, instead of leaving focus nowhere.
        firstButton?.post {
            firstButton.requestFocus()
            firstButton.performAccessibilityAction(
                AccessibilityNodeInfo.ACTION_ACCESSIBILITY_FOCUS, null
            )
        }
    }

    private fun open(entry: LauncherEntry) {
        cancelPendingSound()
        try {
            when (entry.action) {
                EntryAction.SUBMENU -> show(LauncherScreen(entry.name, entry.children))
                EntryAction.NOT_PORTED -> showMessage(entry.name, entry.notPortedNote)
                EntryAction.DATE_AND_TIME -> {
                    val now = Date()
                    val spoken = DateFormat.getDateTimeInstance(
                        DateFormat.FULL, DateFormat.SHORT
                    ).format(now)
                    showMessage("Date and Time", "It is $spoken.")
                }
                EntryAction.ABOUT -> showMessage(
                    "About this computer",
                    "Network Launcher Android shell 0.1.0. " +
                        "This phone: ${Build.MANUFACTURER} ${Build.MODEL}, " +
                        "Android ${Build.VERSION.RELEASE}. " +
                        "Same Home screen, names, and sounds as Windows; " +
                        "small apps port one by one in later slices."
                )
                EntryAction.EXIT_LAUNCHER -> finish()
            }
        } catch (error: Throwable) {
            showError(error)
        }
    }

    private fun showMessage(title: String, message: String) {
        cancelPendingSound()
        val column = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(dp(16), dp(16), dp(16), dp(16))
        }
        val heading = TextView(this).apply {
            text = title
            textSize = 26f
            isFocusable = true
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
                isAccessibilityHeading = true
            }
        }
        val body = TextView(this).apply {
            text = message
            textSize = 20f
            isFocusable = true
            contentDescription = message
        }
        val back = Button(this).apply {
            text = "Back"
            textSize = 20f
            isAllCaps = false
            minHeight = dp(64)
            contentDescription = "Back. Return to the previous screen."
            setOnClickListener { render(stack.last()) }
        }
        column.addView(heading)
        column.addView(body)
        column.addView(
            back,
            LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT,
                LinearLayout.LayoutParams.WRAP_CONTENT
            ).apply { topMargin = dp(16) }
        )
        setContentView(ScrollView(this).apply { addView(column) })
        this.title = title
        body.post {
            body.requestFocus()
            body.performAccessibilityAction(
                AccessibilityNodeInfo.ACTION_ACCESSIBILITY_FOCUS, null
            )
        }
    }

    private fun showError(error: Throwable) {
        val message = "Network Launcher hit a problem and stayed open. " +
            (error.message ?: error.javaClass.simpleName)
        val text = TextView(this).apply {
            this.text = message
            textSize = 20f
            isFocusable = true
            contentDescription = message
            setPadding(dp(16), dp(16), dp(16), dp(16))
        }
        setContentView(text)
    }

    private fun dp(value: Int): Int =
        (value * resources.displayMetrics.density).toInt()
}
