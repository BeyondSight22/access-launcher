# Network Launcher for Android — shell slice 1

Kenneth directed an Android version of this exact launcher on
2026-12-30, for Samsung and Pixel phones both. This is standard
Android only, no Samsung-only or Pixel-only APIs, TalkBack-first.

Version 0.1.1-android-shell carries the Network Launcher name
only on Android. It is the shell: the same Home screen
order and names as Windows (My Filing Cabinet, Browser, Mail,
Word Processor, Useful apps, Games, Additional apps, System
Utilities, App installer, The Control Room, Power and Exit), the
same submenu names and Useful descriptions, and the same real CC0
audio-icon recordings, scheduled after an estimate of TalkBack
finishing the name and cancelled by moving on.

Plain limits of this slice: entries not ported yet say so and do
not pretend to work. Date and Time really announces, About this
computer really reports the phone, and Exit really closes.
App installer lists the nineteen small apps; installing Android
small apps comes later, and Android will ask permission for each
one. Windows System scan (SFC), NVDA Braille settings, and
Windows Power cannot work the same on Android; their Android
versions come in later slices. Only Kenneth's phone proves
TalkBack speech — his test device is a Samsung Galaxy A53, and
the same APK is meant for Pixel phones too.

Build: JDK 17 and Gradle 8.9, `gradle -p android assembleDebug`.
CI (`.github/workflows/android.yml`) tests and builds the debug
APK on every Android push. The debug APK is a test build, not a
store release; Android will warn about installing it, which is
normal for a test APK.
