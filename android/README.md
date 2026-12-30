# Network Launcher for Android — shell and small apps

Kenneth directed an Android version of this exact launcher on
2026-12-30, for Samsung and Pixel phones both. This is standard
Android only, no Samsung-only or Pixel-only APIs, TalkBack-first.

Version 0.1.7-android-shell carries the Network Launcher name
only on Android. It is the shell: the same Home screen
order and names as Windows (My Filing Cabinet, Browser, Mail,
Word Processor, Useful apps, Games, Additional apps, System
Utilities, App installer, The Control Room, Power and Exit), the
same submenu names and Useful descriptions, and the same real CC0
audio-icon recordings, scheduled after an estimate of TalkBack
finishing the name and cancelled by moving on.

My Filing Cabinet is ported, as its own file manager app
(`android/filingcabinet/`, version 0.2.1) with its own icon and
name, like Windows. It opens Internal storage first when
Android has allowed it, and offers Recent, sort by name, newest, oldest,
largest, or smallest, share, and properties with kind, size,
changed date, and location. Home
opens it when installed and offers the download when it is not;
App installer downloads it too, and Android asks permission to
install it. The App installer also updates it: it compares the
installed cabinet version with the newest cabinet release on
GitHub and offers the update in plain words. Every APK the
launcher downloads, its own updates included, is verified
against its published SHA-256 checksum and size before the
installer opens; a mismatch is deleted and never installed. Inside the cabinet, Android scoped storage is the
plain limit: Android does not let any app view the entire file
system, and system folders and other apps' private files stay
blocked. Android also refuses to grant the whole Internal
storage or the Download folder itself. The Places screen offers
Internal storage (which explains that refusal and points at the
folders), Documents, Download, Pictures, Music, and Movies.
Each place is allowed on its own: spoken Samsung picker steps
come first, the picker opens at that place, and the cabinet
checks the folder Android really gave, so a Documents grant
never stands in for another place. Download is reached by
allowing a folder inside Download. Allowed places are
remembered, places can be switched, another folder
can be chosen, and Recent remembers files and folders opened
lately. There it lists folders and files with their path and
sort spoken, opens and shares files with other apps, searches,
renames, copies, cuts, pastes, deletes with confirmation (no
Recycle Bin on Android, and it says so first), and creates
folders and text files where the folder's provider allows.

The Reading Room is ported too, as its own reading app
(`android/readingroom/`, version 0.1.0) with its own icon and
name, like Windows. Browser on the Home screen opens it when
installed and offers the verified download when it is not; App
installer installs and updates it the same way as the cabinet.
Inside, it reads web pages by ear with TalkBack: address or
search, the Windows quick sites (Google, Wikipedia, BARD,
Bookshare, NFB Newsline), back, forward, reload, and stop,
reader view plain text, a headings-and-links list to jump by,
bookmarks and history kept inside the app, and start-page,
save-history, and text-size settings. Plain limit, same as
Windows: this room is for reading pages, not a full browser.
Heavy video and social sites (YouTube, Facebook, Instagram,
TikTok, X, Threads, Snapchat, Netflix, Hulu, Disney Plus, Max,
Prime Video, Twitch, Vimeo, Dailymotion, Discord, Spotify) open
in the real browser instead, downloads hand off to the real
browser too, and choosing files to upload is not in the room
yet. It is also offered as a browser choice for links other
apps hand over.

Plain limits of this slice: entries not ported yet say so and do
not pretend to work. Date and Time really announces, About this
computer really reports the phone, and Exit really closes.
App installer lists the nineteen small apps; My Filing Cabinet
and The Reading Room install now, the rest come in later
slices, and Android will ask permission for each one. Windows System scan (SFC), NVDA Braille settings, and
Windows Power cannot work the same on Android; their Android
versions come in later slices. Only Kenneth's phone proves
TalkBack speech — his test device is a Samsung Galaxy A53, and
the same APK is meant for Pixel phones too.

Updater, from 0.1.1: the app checks Kenneth's GitHub Android
releases on open, announces a new version once (never nags for
the same version again), downloads the APK, and opens the
Android installer, with the install-permission setting road when
Android asks. The Control Room, Are there updates, checks by
hand any time. Version 0.1.0 had no updater, so moving from
0.1.0 to 0.1.1 is one manual download; Android may also refuse
to install 0.1.1 over 0.1.0 because 0.1.0 was signed with a
throwaway CI debug key, in which case uninstall 0.1.0 first.
From 0.1.1 on, CI signs with one stable test key kept in GitHub
Actions secrets (never in this repo), so updates install over
the last version. Play Protect may still warn about the test
signature; that is a warning about an unsigned-by-a-store test
app, not evidence the app harms people.

Build: JDK 17 and Gradle 8.9, `gradle -p android assembleDebug`
builds the launcher shell, My Filing Cabinet, and The Reading
Room. CI
(`.github/workflows/android.yml`) tests and builds the debug
APKs on every Android push and publishes each new version once
as a GitHub prerelease. The debug APK is a test build, not a
store release; Android will warn about installing it, which is
normal for a test APK.
