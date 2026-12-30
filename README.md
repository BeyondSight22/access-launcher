# Network Launcher

**Help people. Don't hurt people.**

Network Launcher is Kenneth's (BeyondSight22) launcher of small,
useful, accessible Windows apps, connected by one launcher. It is
keyboard-driven and accessibility-first, built with WPF and .NET 8,
designed for use with a screen reader such as NVDA, or with its own
built-in voice guidance for people who do not use a screen reader.

On startup, NVDA says: "Welcome to Braillemer. Network Launcher.
My Filing Cabinet selected."

## Why it changed: from all-in-one to a network of small apps

Network Launcher did not start this way, and the changes were made
for reasons, not for decoration.

It began as Access Launcher, one app with everything inside it as
applets. Kenneth's own verdict on that shape: an all-in-one
approach wasn't the right call. One huge app means one huge
download, one thing breaking can take everything with it, and
nobody can pick only the pieces they actually want.

So on 2026-12-27 Kenneth renamed it **Network Launcher** and split
it apart. The name carries the new meaning: not one big program,
but a *network* of small Windows apps, each doing one useful thing
well, connected by one launcher that helps people get things done
in an easy-to-understand manner. Network Launcher is Kenneth's
side of the work — small, useful projects. The network is part
of a larger project.

Each applet became its own small Windows app, one at a time, and
the in-launcher applet was removed only after Kenneth proved the
standalone app working on his own laptop with NVDA. That
replace-as-proven rule is why nothing vanished before its
replacement worked: Calculator and Voice Recorder first, then
Calendar, Contacts, File Manager, Media Player, and System
Monitor. Things that did not earn their place were removed
outright: Braille Practice Mode, App Launcher, and MIDI Player.

As of v0.20.36 there are no applets left in the launcher at
all, and no way to load one: the old applet plugin loader is
gone too. The only screen inside the launcher itself is
**The Control Room**, its own settings, because settings are
launcher-specific. Everything else — nineteen small apps, App installer included — is its own Windows program.

## What counts as useful

Kenneth sorts apps by one test. A **Useful app** helps a person
get something real done: after using it, has the person
accomplished, created, organized, or communicated something? If
yes, it belongs under **Useful apps**, and its entry speaks a
description of what it is really for, so nobody has to guess. If a
person has mainly enjoyed something — played, listened, watched —
that is good and worth having, but it is consumption more than
doing, so it sits under **Additional apps**. Both shelves belong
in the launcher; the line just tells people what kind of help they
are reaching for. Normal note taker apps sit on the main Home
screen.

## Kenneth's own names

Generic names are the normal blueprint, and Kenneth wanted these
apps to be his own thing: same functionality, unique identity.
Plain words, questions as names, names that say what the app is
for in the way a person would actually say it:

- **My Memos** — record important notes and memos by voice, and
  play them back later (was Voice Recorder)
- **My Player** — play your music and media files (was Media
  Player)
- **The Writing Desk** — write documents with spell check, find,
  word count, bold, italic, underline, and headings; .docx, .rtf,
  and .txt in Documents\BrailleMER files (was Network Word
  Processor; built after QUILL for All installed but did not work
  for Kenneth, rather than leaving a dead choice)
- **My Filing Cabinet** — search, open, delete, rename, copy,
  cut, paste, new folder, battery status; .docx and .rtf files
  open in your chosen word processor (was File Manager)
- **My People** — keep people's names, phone numbers, and email
  addresses in one place (was Contacts)
- **When Is It** — keep track of your days, events, and
  appointments so you do not miss what matters (was Calendar;
  events in Documents\BrailleMER files\Calendar data)
- **How's My Computer** — a plain-language health summary first,
  "Your computer is doing fine" or what needs attention and why,
  then battery, processor, memory, disk, uptime, and network;
  R repeats the status, because NVDA needs time to read it (was
  System Monitor)
- **Notetastic** — write and keep plain text files, quick and
  simple; Kenneth's own name for the editor brought back as a
  small app
- **The Reading Room** — browser brought back as its own
  small app: address or search words, quick sites, bookmarks,
  history, pages read line by line with links to follow.
  Plain limit: basic pages and links, not a full browser
  replacement. YouTube and other heavy video/social sites
  open in your real browser instead; The Reading Room is
  for reading pages.
- **My Mailbox** — mail brought back as its own small app,
  everything the same: folders, messages, reading line by line,
  compose, reply, search, delete, attachments. App-password
  sign-in only; Gmail browser OAuth sign-in is not supported.
  Password stored encrypted by Windows for your user only.
- **The Travel Desk** — plan a trip offline, an Uber ride
  or a vacation; booking stays in the app you book with,
  and the exact words export to a text file in
  Documents\\BrailleMER files\\Travel Desk to carry to your
  phone (Kenneth, 2026-12-28)
- **My Shopping List** — add what you need to buy with
  quantities, check items off as you get them, remove them,
  and export a plain text file in
  Documents\BrailleMER files\Shopping List to carry to your
  phone (Kenneth, 2026-12-28)
- **The Bill Keeper** — keep track of bills with amounts,
  due words like the 1st of the month, and how often; mark
  each one paid, hear what is still to pay and the total,
  start a new round each month, and export a plain text
  file in Documents\BrailleMER files\Bill Keeper to carry
  to your phone. Offline; it does not pay anything or talk
  to a bank (Kenneth, 2026-12-28)
- **My Passwords Notebook** — passwords in one notebook,
  encrypted on your computer with your own master
  password; the list never speaks a password, copying is
  its own key, and it locks itself after 5 quiet minutes.
  Local only, no account, no server. Plain limit: if you
  forget the master password, the notebook cannot be
  opened by anyone, and there is no recovery road
  (Kenneth, 2026-12-28)
- **Weather by Ear** — plain-words weather from
  Open-Meteo, no account or key: right now, today, and
  the week ahead, read line by line. Your place and units
  are remembered. Plain limit: online only; with no
  connection it says so instead of guessing
  (Kenneth, 2026-12-28)
- **The Calculation Machine** — work out numbers, money, and
  everyday math; Kenneth's own name (was Calculator)
- **The Control Room** — settings rewritten completely as plain
  questions: How should it talk? How should it look and feel?
  Which apps should open? What about Braille? How do I get
  online? Are there updates? What about Windows itself? About
  this computer (was Settings). The online section's Wi-Fi and
  Bluetooth checks run in the background, so arrowing into it
  does not lag; rows say Checking... until they fill in. In
  What about Braille?, Open Braille settings calls the Braille
  Settings NVDA add-on (NVDA+Alt+Shift+B) to open NVDA's
  Braille settings directly. If that add-on is missing or
  disabled, Network Launcher downloads it (Braille Settings
  0.1.0) and opens it so NVDA asks to install it; Windows may
  ask permission, and NVDA must restart when it asks, after
  which Network Launcher tries opening Braille settings again.
  If the download or install does not finish, it says so and
  gives the NVDA menu road instead
- **Response** — Kenneth's own copyright-free reaction
  game as its own small Windows app (v0.20.53), in the
  Games category: the game calls a command and you answer
  with the matching key before time runs out, and the
  time allowed shrinks as your score climbs. Basic mode:
  Space Tap, T Twist, U Tug. Advanced mode adds W Twirl
  and G Toggle and starts quicker. Settings before Start
  (Shift+Tab from Start): Sound set (Default or
  Realistic), Mode (Basic or Advanced), and Speak help at
  start, all saved, with a saved high score. Its sounds
  are generated, not samples.
- **Memory Sequence** — renamed from Audio Simon
  (v0.20.54), its own small Windows app in the Games
  category: listen to the tone sequence, then play it
  back on keys 1 to 4 (1 Green highest, 2 Red, 3 Yellow,
  4 Blue lowest), the sequence growing by one every
  round. The playback speeds up after several sequences --
  quicker at rounds 5, 9, 13, and 17, and the game says
  "Speeding up" when it does. R hears the
  sequence again, no time limit on your turn, high score
  saved. Settings before Start (Shift+Tab from Start):
  Speed (Normal or Fast), Speak pad names, and Speak help
  at start, all saved. Its tones are generated, not
  samples from an actual game.
- **App installer** — its own small app: choose which small
  apps you want, install or remove each one, A installs or
  updates all (was Download small apps). Categories
  (v0.20.44): C cycles All, Games, Utilities, and
  Entertainment; Control F searches by name. It never updates or
  removes itself while open; the launcher updates it from the
  Home screen before opening it. It learns about new small apps from the release manifest, so an app added after App installer itself was built still shows in its list.

Date and Time is not an app at all anymore: its entry under
Additional apps is a shortcut that announces the current date and
time and stays on the list, because hearing the time should not
mean opening a program. Podcasts, Internet Radio, and Braille TV
belong under Additional apps only once the 1.0 beta comes out, so
they are not built or listed yet.

## Home screen

Escape returns to the Home screen from a submenu.

1. **My Filing Cabinet** — opens the standalone small app, or
   says plainly to use the App installer first. Classic F.
2. **Browser** — your choice, asked on first use: The Reading
   Room (recommended, free, built in), Microsoft Edge,
   Google Chrome, Mozilla Firefox, or Brave. Classic B.
3. **Mail** — your choice: My Mailbox (recommended, free,
   built in), Outlook, Mozilla Thunderbird, or QuickMail
   (free, screen-reader-first). Classic M.
4. **Word Processor** — your choice: The Writing Desk
   (recommended, free, built in), Microsoft Word, LibreOffice
   Writer (free), ONLYOFFICE Documents (free), or QUILL for All
   (free, screen-reader-first, from Community Access). Classic W.
5. **Useful apps** — When Is It, The Calculation Machine,
   My People, My Memos, the editor (Notetastic or Notepad),
   The Travel Desk, My Shopping List, The Bill Keeper, My
   Passwords Notebook, and Weather by Ear, each speaking
   what it is really for. Classic U; inside, L When Is It,
   K The Calculation Machine, C My People, V My Memos,
   T editor, R The Travel Desk, S My Shopping List,
   B The Bill Keeper, P My Passwords Notebook,
   W Weather by Ear.
6. **Games** — Response and Memory Sequence. Classic G; inside,
   R Response, M Memory Sequence (S still works too).
7. **Additional apps** — My Player, Date and Time (announces the
   date and time), and How's My Computer. Classic A; inside, P
   My Player, T Date and Time, H How's My Computer.
8. **System Utilities** — System Utils for short, a section for
   looking after Windows itself, **Dominic Wysokinski's idea**
   (v0.20.49), credited here as he asked. First item:
   **System scan** — Enter runs Windows' built-in SFC check
   (`sfc /scannow`). Once you accept the Windows permission
   prompt, a separate window with a progress bar opens
   (Dominic's follow-up idea, v0.20.51; only quarter
   milestones are announced, so NVDA is not chattered at).
   When the scan finishes, a dialog shows the result in
   plain words — healthy, damaged files repaired, or
   damaged files Windows could not repair — with the full
   final SFC output in a box the arrow keys can read; an
   error gets an error dialog instead. Plain limits:
   Windows asks administrator permission first (say Yes to
   its prompt, or no scan runs), a scan can take many
   minutes, closing the progress window does not stop it,
   and you can keep using the launcher while it runs;
   pressing Enter again says how long it has been going
   instead of starting a second scan. The full SFC
   output is saved in Documents\BrailleMER files\System
   Utilities\Last system scan.txt, so the plain-words result
   never hides what Windows actually said. Classic Y; inside,
   S System scan.
9. **App installer** — its own small app, opened from here;
   the launcher sets it up or updates it first. Checklist of
   the small apps: Up and Down move, Space or Enter installs
   or removes the selected app, A installs or updates all,
   Escape closes. Removing an app deletes its program folder
   and shortcuts; your data in Documents\BrailleMER files is
   kept. C cycles category All, Games, Utilities,
   Entertainment; Control F searches by name, Enter shows
   matches, Escape clears search. App installer cannot
   remove or update itself while open. Classic I.
10. **The Control Room** — the plain-question settings. Classic C.
11. **Power and Exit** — Shut Down, Lock, Exit to Windows.
   Classic X.

## Your apps, your choice

Nobody should be locked into the launcher author's picks. Browser,
Mail, Word Processor, My Memos, My Player, and the editor are all
**choice apps**: first use asks which one you want in your list,
the choice is saved, and from then on the list entry reads as the
app you chose — Google Chrome, QuickMail, The Writing Desk —
because whatever app people choose is what the list should call
it. Control comma in Modern mode, or O in Classic mode, changes a
choice from its entry, and all six choices are grouped together
under **Default apps** in The Control Room, Which apps should
open?, so there is one place to choose.

The built-in choices are recommended first and free: The Writing
Desk, My Memos, My Player, Notetastic, and My Mailbox. Alternatives include
Windows Sound Recorder, VLC, Windows Media Player, and the
Windows Notepad already installed on the computer — Notepad is
only ever that installed one, never bundled, downloaded, or
substituted.

If a chosen app is not installed, Network Launcher downloads and
installs the official package with winget and announces what it is
doing; QUILL for All downloads its official installer from the
Community Access GitHub releases instead. Windows or the
installer may show a prompt, including a permission prompt, and
Outlook or Microsoft Word may ask for Microsoft sign-in or
activation; Microsoft Word is part of Microsoft 365 or Office. If
an install fails, the failure is announced, the official download
page opens, and your saved choice stays saved. No third-party app
binaries are bundled with Network Launcher.

## Independent updates, and packaging that does not fail silently

The small apps update independently from the launcher, because
re-downloading every app for one app's fix wastes people's time
and bandwidth. Each app has its own version; every release
carries `small-apps-manifest.json` naming each app's version and
the release holding its zip; the App installer, itself a small app in the manifest,
fetches it and downloads only the apps whose own version changed.

Every zip is many small files, never one huge single-file exe:
that shape once failed to open for Kenneth in complete silence,
and silence is the worst failure a screen reader user can be
handed. Startup failures speak instead — an accessible message
naming what went wrong and where the log is. The launcher checks
this repository's releases at startup and from The Control Room,
Are there updates?, prompts before installing, and remembers a
declined version instead of nagging.

## Skeuomorphism, with sound and speech

Skeuomorphism is the old design idea that a thing should look
like what it does, so you know how to use it before anyone
explains it: a notes app that looked like a paper notebook, a
calendar that looked like a desk calendar. Kenneth's names do
that work in words — My Filing Cabinet, The Writing Desk, When
Is It — and on 2026-12-29 he directed the same idea in audio:
the sound plays like the icon would show visually. Sound as
the icon, speech as the name; together they say what the app
is before it opens.

So every app on the lists has a short **real recording** of
the thing itself: a filing cabinet drawer sliding for My
Filing Cabinet, a page turning for The Reading Room, a
letterbox for My Mailbox, a fountain pen writing at The
Writing Desk, calendar pages flipping, calculator buttons, a
doorbell for My People, a padlock for My Passwords Notebook,
wind and rain for Weather by Ear, a ratchet wrench for
System Utilities and a hard disk working for System scan,
and so on for every entry.
The first version (v0.20.42) synthesized imitations in code;
Kenneth's verdict was plain — "They're supposed to sound like
what they are" — so v0.20.43 replaced every one with a real
recording. All recordings are Creative Commons 0 (CC0) from
Freesound, trimmed short and loudness-matched; CC0 needs no
credit, and the makers are credited anyway in
[docs/audio-icon-sources.md](docs/audio-icon-sources.md).

Timing is Kenneth's rule: built-in apps sound immediately
after the screen reader finishes reading the name he chose
(estimated from the name's length; the launcher cannot know
exactly when NVDA finishes, so his test decides the fit).
Apps not originally made for the launcher — outside choices
like Edge or Word — wait 5 seconds after they are landed on.
Moving on, or opening an app, cancels a waiting sound, so
arrowing quickly stays quiet.
Announcements are short and say the new value. Each small app keeps its own settings: Control comma
in Modern mode, O for options in Classic mode. Voice guidance,
for people who do not use a screen reader, is off by default so
it does not talk over one, and turns on in The Control Room, How
should it talk? Braille settings open in the chosen screen
reader's own settings, where they belong — for NVDA, through
the Braille Settings add-on, straight to the Braille category.

## BrailleMER, stated plainly

To be plain about the BrailleMER itself: it is far from a first
physical prototype. This repository is the software direction
only. A first physical prototype will most likely see a release
sometime in 2028. Once a BrailleMER prototype exists, Network
Launcher is its launcher.

## Android shell, started

On 2026-12-30 Kenneth directed an Android version of this exact
launcher, for Samsung and Pixel phones both. The Android shell
(0.1.7, in `android/`) carries the Network Launcher name
only on Android, and carries the same Home screen order,
names, submenu descriptions, and real CC0 audio icons, built
TalkBack-first with standard Android only. My Filing Cabinet is
the first small app ported, as its own file manager app with its
own icon and name like Windows, opening Internal storage first
when allowed, with Places, Recent, sort, share, and properties:
Home opens it when installed, App installer downloads
it, updates it when a newer cabinet release exists, and
Android asks permission to install it. Every APK the launcher
downloads is verified against its published SHA-256 checksum
before the installer opens. Android scoped
storage means no app can view the entire file system, and
system folders and other apps' private files stay blocked.
Android also refuses to grant the whole Internal storage or
the Download folder itself, so the cabinet's Places screen
allows Documents, Pictures, Music, and Movies one at a time
with spoken Samsung picker steps, checks the folder Android
really gave each time, and reaches downloads through a folder
inside Download. Allowed places are remembered, places
switch, and Recent remembers what was opened lately. There it
browses, opens, shares, searches, renames, copies,
cuts, pastes, deletes with confirmation, and creates folders
and text files where the folder allows. Entries not ported yet
say so plainly; Date and Time, About this computer, and Exit
really work in the shell. The other small apps port one by one
in later slices. Windows System scan, NVDA Braille settings,
and Windows Power need Android versions of their own. From
0.1.1 the Android app checks GitHub Android releases, announces
a new version once, downloads it, and opens the Android
installer; 0.1.0 had no updater, so that one step is a manual
download. Only Kenneth's phone proves TalkBack speech.

## Install

Download the setup zip from the latest release, unzip the whole
folder, run the installer inside it, and press Enter on Install.
It installs per-user, without admin rights, with Start Menu and
Desktop shortcuts. The installer is not code-signed, so Windows
SmartScreen may warn; choose More info, then Run anyway.

## Data

Your files stay yours, as ordinary files: documents, text files,
calendar events, and recordings live in Documents\BrailleMER
files in your user profile, not in OneDrive. Settings, including
your Default apps choices, are stored locally.

## Build

Requires Windows and the .NET 8 SDK.

```powershell
dotnet build src/AccessLauncher/AccessLauncher.csproj
dotnet run --project src/AccessLauncher/AccessLauncher.csproj
dotnet test tests/AccessLauncher.Tests/AccessLauncher.Tests.csproj
```

Android: JDK 17 and Gradle 8.9,
`gradle -p android testDebugUnitTest assembleDebug` builds the
shell, My Filing Cabinet, and The Reading Room. CI builds the
test APKs on every
Android push and publishes each new version once as a prerelease.

## Credit and terms

Credit, in plain writing: Network Launcher began from Access
Note, a project by Boo15mario (github.com/Boo15mario/access-note).
Boo15mario created that original project and gets full credit for
it. That project is unchanged and left alone — never pushed to,
forked, or given pull requests. Everything in this repository
beyond that starting point is Kenneth's (BeyondSight22) own work,
built here. The Braillemer name idea is credited to Blake
Thompson. Thank you both.

Kenneth's terms, in his words:

"You may not copy or distribute this project. You may fork the
project, but you cannot make a one to one copy of the project.
You may not allow this project to be purchased by anyone. You may
build this project from source, but you may not modify or change
it without permission from me."
