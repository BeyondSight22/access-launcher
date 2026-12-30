# Network Launcher — Kenneth's software direction

Software only. Hardware / physical specifications are out of scope here.

Network Launcher is the menu software for Braillemer, Kenneth's braille
note taker concept running Windows 11 with NVDA. It bypasses the Windows
Start menu. On startup NVDA should say: "Welcome to Braillemer. Network
Launcher. My Filing Cabinet selected." Then the home screen opens. Once a
BrailleMER prototype exists, Network Launcher is its launcher.

Status, plainly: the BrailleMER is far from a first physical
prototype. Work here is the software direction only. A first
physical prototype will most likely see a release sometime
in 2028. (Kenneth, 2026-12-17.)

This is not related to HumanWare's BrailleNote Evolve menu structure.

## Why the changes were made (Kenneth's direction, 2026-12-27/28)

Mission, in Kenneth's words: "Help people. Don't hurt people."

The all-in-one approach wasn't the right call (Kenneth). One huge
app means one huge download and one failure taking everything.
Network Launcher is a network of small, useful, accessible Windows
apps connected by one launcher. Applets became standalone small
apps one at a time; each in-launcher applet was removed only
after Kenneth proved the standalone on his laptop with NVDA
(replace as proven). Braille Practice Mode, App Launcher, and
MIDI Player were removed outright.

Useful test: after using an app, has the person accomplished,
created, organized, or communicated something? Yes is Useful
apps, with a spoken description of what it is really for. Mainly
enjoyed something (played, listened) is Additional apps. Normal
note taker apps sit on main Home.

Kenneth's own names, same functionality, unique identity, not the
normal blueprint: My Memos (Voice Recorder), My Player (Media
Player), The Writing Desk (Network Word Processor, built after
QUILL installed but did not work for Kenneth), My Filing Cabinet
(File Manager), My People (Contacts), When Is It (Calendar),
How's My Computer (System Monitor, plain-language health summary
first, R repeats status because NVDA needs time to read it),
Notetastic (editor brought back, Kenneth's name), The Calculation
Machine (Calculator, Kenneth's name), The Reading Room (browser
brought back, reading pages; heavy sites open in a real
browser), My Mailbox (mail brought back), The Travel Desk
(trip planner, exact words exported for the phone), My
Shopping List (add/check/remove with quantities, text
export for the phone), The Bill Keeper (bills, amounts,
due words, paid marking, still-to-pay total, text export;
offline, pays nothing), My Passwords Notebook (passwords
encrypted locally with a master password, no account, no
recovery if forgotten, auto-lock), Weather by Ear
(plain-words Open-Meteo weather, online only, place and
units remembered), The
Control Room (Settings rewritten as plain questions), App
installer (Download small apps, now a choose/install/remove
checklist, data kept). Seventeen small apps in the App installer.

Choice apps: Browser, Mail, Word Processor, My Memos, My Player,
and editor ask on first use, save the choice, list entry reads as
the chosen app, missing choices install official packages,
grouped under Default apps in The Control Room, Which apps
should open? Notepad is only the installed Windows Notepad.

Small apps update independently (own versions, manifest, only
changed apps download) so one fix does not re-download all.
Many-small-files packaging only; failures speak, never silence.
Skeuomorphic audio icons on every list entry: real CC0 recordings (v0.20.43; synthesized v0.20.42 rejected by Kenneth).

## Home screen (9 items, v0.20.43)

1. My Filing Cabinet (Classic F)
2. Browser — choice app (Classic B)
3. Mail — choice app (Classic M)
4. Word Processor — choice app, The Writing Desk recommended
   (Classic W)
5. Useful apps — When Is It, The Calculation Machine, My People,
   My Memos, editor Notetastic/Notepad, The Travel Desk,
   My Shopping List, The Bill Keeper, My Passwords
   Notebook, Weather by Ear (Classic U; inside
   L/K/C/V/T/R/S/B/P/W)
6. Additional apps — My Player, Date and Time announce shortcut,
   How's My Computer (Classic A). Podcasts, Internet Radio,
   Braille TV only once 1.0 beta comes out, not listed yet
7. App installer — its own small app; launcher sets it up/
   updates it before opening, checklist inside (Classic I)
8. The Control Room — plain-question settings (Classic C)
9. Power and Exit (Classic X)

## The Control Room

How should it talk? How should it look and feel? Which apps
should open? (Default apps, all six choices) What about Braille?
How do I get online? Are there updates? What about Windows
itself? About this computer. Each setting speaks name, current
value, and what it is for.

## Power and Exit

- Shut Down (dot 8)
- Lock (dot 8)
- Exit to Windows (dot 8)

## Other notes from Kenneth

- YouTube via the YouTube Web App installed from Edge: Tab (dots 4-5
  chord) to the install button, dot 8 to install.
- Name idea credit: Blake Thompson.

## Status in this codebase (2026-12-16)

- Title changed from Access Note to Access Launcher.
- Main menu rebuilt to the then-current 12 items, in order.
- Working applets behind: Access Notes, Access Files, Access Browser,
  Access Calendar,
  Access Calculator, Access Mail, Access Media Player, Settings.
- No placeholders left; Braille Practice Mode is locked (below).
- Power and Exit uses the existing exit-options flow.
- Extras removed from the menu for now (code kept): Contacts,
  MIDI Player, System Monitor, Date & Time, App Launcher.
- Braille Practice Mode is locked for now. It will require PC Braille
  key input; how to handle that is not decided yet.
- Braille settings (typing, dot firmness, keyboard echo) are marked
  unavailable for now and cannot be changed.

- Access Files v1 (2026-12-16): starts in the user folder, folders
  first then files, Enter opens, Backspace goes up (then to drives),
  F5 refreshes, Control B announces battery status. Control F
  searches the current folder and subfolders by name (first 200
  matches), F6 switches search box/list, Escape clears search.
  No delete, rename, or copy yet.

- Access Browser v1 (2026-12-16): quick sites (YouTube, Google,
  Wikipedia, BARD, Bookshare, NFB Newsline) plus Control L address /
  search box. Typed site names open directly; other words become a
  Google search. Pages open in the default Windows browser (Edge on
  Braillemer); no embedded browser yet.

- Settings redone to Kenneth's list (2026-12-16): Speech Settings,
  Braille (unavailable), Wi-Fi, Bluetooth, Airplane Mode, Software
  Update, Control Panel, About Device. Wi-Fi/Bluetooth/Airplane/
  Speech open the matching Windows Settings page. Software Update
  is marked unavailable for now (Access Launcher updates, not
  Windows). Control Panel opens Windows Settings and classic
  Control Panel, and holds the existing app options (start screen,
  sounds, theme, Notes options, reset). About Device shows version,
  device name, and Windows version.

- Access Voice Recorder v1 (2026-12-16): R starts/stops recording,
  Space plays/stops the selected recording, Delete twice deletes,
  F5 refreshes. WAV files in Documents, Access Launcher Recordings.

- Access Chat v1 (2026-12-16): quick chat services (Discord,
  WhatsApp Web, Messenger, GroupMe, Telegram Web) plus Control L
  box for pasting a chat or invite link. Chats open in the default
  Windows browser; no built-in chat client yet.

- Access Mail v1 (2026-12-16): compose new email plus Gmail,
  Outlook, Yahoo Mail, iCloud Mail, and Proton Mail. Control L
  box: typing an email address starts a message to that person;
  typing words searches Gmail. Mail sites open in the default
  Windows web browser; no built-in mail client yet.
- Power and Exit menu fixed (2026-12-16): Shut Down, Lock, Exit
  to Windows, Cancel, in Kenneth's order. Items are plain text and
  focus follows selection so NVDA reads the selected item.
- Software Update available (2026-12-16), version 0.2.0: checks
  GitHub Releases (BeyondSight22/network-launcher) at startup and from
  Settings, Software Update. When a newer release with a .zip
  asset exists, Kenneth is prompted; on Yes it downloads, swaps
  files after closing, and relaunches. Publishing a release with
  a higher version tag (for example v0.3.0) and the zip is what
  makes an update appear.
- Access Notes rewritten (2026-12-16, v0.3.0): notes are plain
  .txt files in Documents\Access Notes, visible in Access Files
  (Control N jumps there); old database notes migrate once.
  F7 spell checker finds the next misspelled word and offers
  suggestions; Enter replaces, Escape keeps.
- Still to rewrite from the Boo15mario version: Access Calendar,
  Access Calculator, Access Media Player.
- Access Calculator rewritten (2026-12-16, v0.4.0): type an
  expression, Enter announces the answer; + - * / % ^ parentheses,
  sqrt(), pi, ans; F6 history, Control L clears.
- Installer (2026-12-16): Access Launcher Setup installs per-user
  to LocalAppData\Programs\Access Launcher with Start Menu and
  Desktop shortcuts and an uninstall entry; source in installer/.
- Access Media Player rewritten (2026-12-16, v0.5.0): playlist
  from Music folder and Access Launcher Recordings; Enter/Space
  play-pause, N/P next/previous, S stop, arrows seek 10 seconds,
  volume, mute, T info, O open file, F5 refresh; auto-advances.
- Still to rewrite: Access Calendar.
- Access Calendar rewritten (2026-12-16, v0.6.0): day list for
  the month with event counts, arrows move day/week, Page Up/Down
  month, Home today, Enter events, Control N add event dialog,
  Delete twice removes; events in Documents\Access Calendar\
  events.txt, old database events migrate once. All Boo15mario
  menu apps now rewritten.
- Access Browser embedded (2026-12-16, v0.7.0): pages load
  inside Access Launcher with WebView2, no Chrome/Edge window;
  quick sites, Control L address/search, F6 cycles address/sites/
  page, Alt arrows back/forward, F5 reload, Control Home quick
  sites, Control T page title; new-window links stay inside.
  Chat and Mail still open in the default browser for now.
- Greeting fix (2026-12-16, v0.7.0): "Welcome to Braillemer.
  Access Launcher." now announced after a 1.2 second delay so
  NVDA finishes the window/focus announcement first; Kenneth
  reported no greeting in v0.6.0.

## Roadmap notes (2026-12-19)

- Every applet has its own settings (Control comma in Modern, O
  for options in Classic from list screens). Settings on the home
  screen stays device-wide.
- Tools: Kenneth is planning to add more tools in the future.
  Tools Settings currently holds the Word Processor's options;
  each new tool gets its own settings the same way.
- An AI helper inside Access Launcher was discussed and deferred
  to a later date; Kenneth is sticking to offline tools for now.
- Next: a Media Center (or Entertainment Center) submenu. Move
  Media Player and Voice Recorder into it and add radio and
  podcasts.
- 1.0 target: Kenneth scheduled the 1.0 release for around
  12:00 PM Central on Tuesday, January 19, 2027, about a month
  out, after his own testing.

- ACN chat bridge (2026-12-22, v0.20.5): Kenneth renamed Chat
  to ACN chat bridge and removed the local chat feature. It is
  strictly a hand-off to another community's own app: open or
  download that app, sign-in only there.
  Classic C still opens it from the home screen; inside, Enter
  activates, O opens the Network, D downloads it. Existing
  local chat files on disk are left untouched.

- Network Launcher (2026-12-27, v0.20.8): Kenneth renamed
  Access Launcher to Network Launcher. The BrailleMER is
  still on, in a different direction: applets are to become
  separate Windows apps in a later slice (not in v0.20.8). The
  ACN chat bridge was removed completely. Executable name, install folder, settings/data
  paths, and the update road are unchanged.
- Small apps (2026-12-27, v0.20.9): the launcher has a button
  that downloads and sets up all the small Windows apps —
  "Download small apps" on the home screen. Calculator is the
  first standalone small app; the in-launcher Calculator applet
  stays until Kenneth proves the standalone one. Small apps
  install per-user under Programs\Network Launcher Small Apps
  with Desktop and Start menu shortcuts. Every release must
  carry the small-app zips (Calculator-v<version>-win-x64.zip)
  or that version's button has nothing to fetch.
- Small apps (2026-12-27, v0.20.10): Voice Recorder is the
  second standalone small app; the Download small apps button
  now sets up Calculator and Voice Recorder, each with its own
  already-current check and Desktop/Start shortcuts. The
  standalone Voice Recorder runs the applet module, shares
  Documents\BrailleMER files\Recordings and the settings
  database with the launcher, and the in-launcher applet stays
  until Kenneth proves the standalone one. Every release must
  carry both small-app zips.

- Packaging fix (2026-12-27, v0.20.11): setup and launcher
  would not open for Kenneth, silent after SmartScreen Run
  anyway. Both had shipped as one huge single-file exe
  (setup 255 MB, launcher 197 MB). From v0.20.11 publish
  self-contained many-small-files only, never
  PublishSingleFile. Installer and startup repair the
  Network Launcher Desktop/Start shortcuts and remove old
  Access Launcher shortcuts; startup failures log and show
  an accessible message instead of silence.

- Proven applets removed (2026-12-27, v0.20.12): Kenneth
  tested standalone Calculator and Voice Recorder working
  and directed replace applets as proven. The in-launcher
  Calculator and Voice Recorder registrations and screens are
  removed; their home entries open the installed small apps,
  or announce plainly to use Download small apps first. The
  applet projects remain only as shared code behind the
  standalone apps. Many-small-files packaging, shortcut
  repair, and spoken crash reporting stay.
- Calendar small app (2026-12-27, v0.20.13): Kenneth asked
  for Calendar next, then deciding which apps are useful and
  which are not. Standalone Calendar runs the applet module,
  shares Documents\BrailleMER files\Calendar data and the
  settings database with the launcher, and joins Download
  small apps as the third app. The in-launcher Calendar applet
  stays until Kenneth proves the standalone one.

- Braille Practice Mode removed; Calendar applet replaced
  (2026-12-27, v0.20.14): Kenneth directed "Remove Braille
  Practice mode" while deciding which apps are useful, and
  proved standalone Calendar ("That worked"). Braille
  Practice Mode is gone completely (home entry, Classic R,
  applet project, settings); Braille settings routing to the
  chosen screen reader stays. Home screen is 12 items.
  In-launcher Calendar registration/screen removed; Home
  Calendar opens the installed small app or announces to use
  Download small apps first. The Calendar applet project
  remains only as shared code behind the standalone app.

- Choice apps (2026-12-27, v0.20.15): Kenneth directed the
  Browser applet be replaced by a browser of his choice,
  with a prompt asking what browser he would like in the
  launch list; the same for Mail; Word Processor likewise,
  choosing what fits his needs, with the launcher grabbing
  and installing a missing choice, same for Browser and
  Mail. Editor is replaced by Notepad, and Kenneth added
  Notepad has to be the one currently installed on the
  computer. Files is renamed File Manager everywhere heard
  and becomes its own small app later. Settings stays
  launcher-specific. Media Player stays for now and becomes
  its own small app later. Additional apps holds non-main
  apps with real current content (Contacts, Date and Time,
  App Launcher, MIDI Player, System Monitor); Podcasts,
  Internet Radio, and Braille TV go there only once beta
  comes out and are not built or listed in v0.20.15. The
  Browser, Mail, Word Processor (Tools), and Editor
  (Notes) applets and projects are removed. Home screen is
  13 items. Network Launcher is the launcher for the
  BrailleMER note taker once a prototype exists.

- Contacts own app; App Launcher removed (2026-12-27,
  v0.20.16): Kenneth directed "Make Contacts it's own app
  under additional apps. Those apps shall not be an applet.
  Remove app launcher." Contacts is the fourth small app:
  standalone Contacts.exe reusing the Contacts module and
  screen, shared database so existing contacts carry over,
  keyboard-first, no program sounds, spoken crash
  reporting. Additional apps Contacts opens the installed
  standalone or announces to use Download small apps first;
  Download small apps sets up Calculator, Voice Recorder,
  Calendar, and Contacts with Desktop and Start shortcuts.
  The in-launcher Contacts applet registration, screen, and
  applet classes are removed. App Launcher is removed
  completely: Additional apps entry, Classic A letter,
  applet project, favorite-app storage, and its tests.
  Date and Time, MIDI Player, and System Monitor remain
  under Additional apps only until their own-app slices;
  long-term those apps shall not be applets either.
  QUILL for All joins the Word Processor choices in this
  slice at Kenneth's confirmation: free, screen-reader-
  first, from Community Access. Detection looks for
  quill.exe under Programs\QUILL for All (per-user and
  Program Files) and App Paths; a missing QUILL downloads
  the newest official non-development editor installer
  from github.com/Community-Access/quill releases
  (Quill-for-All-Setup-<version>.exe, older
  Quill-Setup-<version>.exe naming) and runs it with
  announcements at every stage, opening the official
  releases page on any failure. Nothing is bundled.

- File Manager own app (2026-12-27, v0.20.17): Kenneth
  said "File manager is still an applet." File Manager is
  the fifth small app: standalone FileManager.exe reusing
  the exact Files module and screen, shared settings
  database, .docx and .rtf files open in the chosen Word
  Processor (QUILL for All included), keyboard-first, no
  program sounds, spoken crash reporting. Download small
  apps sets up Calculator, Voice Recorder, Calendar,
  Contacts, and File Manager with Desktop and Start
  shortcuts. Replace as proven: the in-launcher File
  Manager applet stays this slice and Home still opens it;
  it comes out only after Kenneth proves the standalone
  app. Media Player remains in-launcher until its own-app
  slice.

- Update prompt loop fix (2026-12-27, v0.20.19): Kenneth reported the software update prompt kept looping. Automatic checks now prompt at most once per version per session, remember a declined version, and do not re-prompt a version whose install was attempted but did not take; manual check in Settings still prompts. Versions compare normalized to three parts. The update copy retries and verifies the installed file version instead of failing silently and relaunching the old build.

- File Manager applet replaced (2026-12-27, v0.20.19): Kenneth proved the standalone ("That seems to work. Replace the in-app applet."). In-launcher File Manager applet, screen, registration, and launcher project reference removed; Home File Manager launches the installed standalone or announces Download small apps first. Standalone and catalog unchanged.

- QuickMail mail choice (2026-12-27, v0.20.19): Kenneth directed adding QuickMail by Kelly Ford to Mail choices, labeled free, screen-reader-first; detected in per-user/Program Files locations, installed via winget KellyLford.QuickMail if missing.

- Startup crash hardening (2026-12-27, v0.20.20): after the
  v0.20.19 fresh install Kenneth heard "Something went
  wrong, but Network Launcher is still running" with an
  exception fragment he could not read back exactly. No
  AutomationId is set anywhere in the code. Announcement
  automation calls, voice-guidance handlers, and startup
  steps are now guarded so they cannot throw into the
  dispatcher; only one launcher copy runs at a time; the
  error box names the exception type and crash log path.

- QUILL install fix (2026-12-27, v0.20.21): Kenneth chose
  QUILL for All and landed on the GitHub releases page.
  Community Access marks every QUILL editor release
  prerelease, and the selector skipped prereleases, so no
  installer was ever found. The selector now prefers stable
  releases, then prerelease non-development editor
  installers (today Quill-Setup-0.5.0.exe), announces the
  asset name, downloads and runs it; the releases page opens
  only on a true failure, with the reason announced.

- Network Word Processor small app (2026-12-27, v0.20.22):
  QUILL for All installed but did not work for Kenneth
  ("installed, but didn't. Wierd."), so he directed making
  our own word processor small app. Standalone Word
  Processor, sixth small app in Download small apps,
  reusing the old in-launcher Word Processor's docx
  converter and spell/find logic from git history: new,
  open, save, save as (.docx/.rtf/.txt), continue current
  document, F7 spell check, find, word count, bold,
  italic, underline, headings, F1 help, Escape closes with
  an unsaved-changes prompt. Documents in
  Documents\BrailleMER files. "Network Word Processor,
  recommended, free, built in" is the first Word Processor
  choice; if not set up it announces Download small apps
  first. QUILL for All stays a choice. File Manager
  .docx/.rtf open in the chosen word processor, including
  Network Word Processor.

- MIDI Player removed, Media Player small app (2026-12-27,
  v0.20.22): Kenneth first said remove Media Player, then
  corrected himself: "No, I meant midi player." MIDI
  Player is removed completely from Additional apps and
  code. Media Player stays and becomes its own small app
  in the same release, seventh in Download small apps,
  reusing the exact applet module; the in-launcher Media
  Player applet stays until Kenneth proves the standalone,
  then it is replaced.

- Home rearrangement (2026-12-27, v0.20.23): normal note
  taker apps on main Home (Notepad, File Manager, Browser,
  Mail, Voice Recorder, Word Processor); Useful apps submenu
  (Calendar, Calculator, Contacts); Additional apps (Media
  Player standalone, Date and Time, System Monitor); then
  Download small apps, Settings, Power and Exit. Voice Recorder then moved to Useful apps under
  Kenneth's rule: if useful and lets people do things like
  taking important notes, under Useful apps, with a spoken
  description of what it is really for. All four Useful
  apps carry descriptions spoken with their entries.
  Media Player entry launches the standalone or says use
  Download small apps first; in-launcher Media applet code
  stays only until Kenneth proves the standalone
  (replace-as-proven), then it is removed.

- Independent small-app updates + Word Processor menus
  (2026-12-27, v0.20.24): Kenneth directed apps update
  independently from the launcher. Each small app has its
  own version in SmallAppCatalog; every release carries
  small-apps-manifest.json (name, version, releaseTag,
  asset per app); Download small apps fetches the manifest
  from the latest release, compares each app's installed
  marker to its own version, downloads only changed apps.
  Fallback without manifest: built-in catalog versions.
  A release now carries only changed apps' zips plus the
  manifest. Word Processor 0.20.24 is the first independent
  move (other six stay 0.20.23): real File/Edit/Format/
  Tools/Help menu bar and full context menu, after Kenneth
  heard only "paste 3 of 3" from the bare Cut/Copy/Paste
  context menu; QuietMenuItem peer reports no position in
  set so items speak name only.

- Media Player applet removed (2026-12-27, v0.20.25):
  Kenneth confirmed Media Player standalone and Word
  Processor working and directed removing the applet.
  In-launcher registration, screen, composition inputs,
  launcher project reference, and applet context actions
  removed; standalone and shared module/screen stay.
  Additional apps Media Player launches the standalone or
  says use Download small apps first. Launcher-only bump;
  small-app versions unchanged, manifest carried.

- Date and Time applet removed (2026-12-28, v0.20.26):
  Kenneth directed removing the applet and making it a
  shortcut that announces the time and date instead.
  Additional apps Date and Time is now an announce entry:
  Enter speaks "Monday, December 28, 2026, 6:48 AM" style
  date and time and stays on the list; Classic T does the
  same. Applet project, screen, registration, composition
  inputs, launcher reference, and AppletId.DateTime removed.
  Launcher-only bump; small-app versions unchanged,
  manifest carried.

- Choice entries rename to the chosen app (2026-12-28,
  v0.20.26, Kenneth's idea): whatever app people choose is
  what the home list calls it. Browser/Mail/Word Processor
  entries show Google Chrome / QuickMail / Network Word
  Processor style names once chosen, generic before a
  choice; Classic B/M/W still match the generic category.

- How's My Computer own small app (2026-12-28, v0.20.27):
  Kenneth renamed System Monitor to "How's My Computer"
  before release; title, catalog, Additional apps entry,
  shortcuts, and asset (Hows-My-Computer-v0.20.27-win-x64.zip)
  carry the new name, exe HowsMyComputer.exe.
  Kenneth directed making it its own small app, its own
  thing different from other apps like it, functionality
  same but unique to him, not the normal blueprint.
  Standalone HowsMyComputer.exe speaks a plain-language
  health summary first (doing fine, or needs attention
  and why), then battery, processor, memory, disk,
  uptime, network. S/B/C/M/D/U/N letter jumps, F5
  refresh, Control C copy report, F1 help, Escape closes,
  no sounds. Eighth small app, own version 0.20.27 in
  catalog/manifest; Additional apps launches standalone
  or says Download small apps first. In-launcher applet
  stays until Kenneth proves the standalone.

- My Memos and My Player choice apps, repo renamed
  (2026-12-28, v0.20.28): Kenneth renamed Voice Recorder
  to "My Memos" and Media Player to "My Player" everywhere
  heard/seen, shortcuts/catalog/manifest, exes MyMemos.exe
  and MyPlayer.exe, old shortcuts removed on startup.
  Both are now choice apps like Browser/Mail/Word
  Processor: My Memos (built-in, recommended) or Windows
  Sound Recorder; My Player (built-in, recommended), VLC,
  or Windows Media Player. Missing choices install via
  winget where official; the list label shows the chosen
  app's name. GitHub repo renamed
  BeyondSight22/access-launcher to
  BeyondSight22/network-launcher; code/docs/manifest/update
  checker point at the new name, GitHub redirects the old.
  How's My Computer standalone proven by Kenneth
  (2026-12-28); in-launcher applet removed in v0.20.28.
  Kenneth: NVDA did not have enough time to read the
  status, so the summary now announces once after focus
  with a short delay, R repeats the status, and the
  refresh timer slowed to 30 seconds. App version 0.20.28.
  Kenneth chose the word processor name "The Writing
  Desk" (2026-12-28): Network Word Processor renamed
  everywhere heard/seen, choice label "The Writing Desk,
  recommended, free, built in", exe TheWritingDesk.exe,
  app version 0.20.28, old Word Processor shortcut
  removed on startup.
  Kenneth chose File Manager -> "My Filing Cabinet"
  (2026-12-28): renamed everywhere heard/seen, exe
  MyFilingCabinet.exe, app version 0.20.28, old File
  Manager shortcut removed on startup. Classic F still
  opens it.
  Kenneth chose Contacts -> "My People" (2026-12-28):
  renamed everywhere heard/seen, exe MyPeople.exe, app
  version 0.20.28, old Contacts shortcut removed on
  startup. Classic C still opens it in Useful apps.
  Kenneth chose Calendar -> "When Is It" (2026-12-28):
  renamed everywhere heard/seen, exe WhenIsIt.exe, app
  version 0.20.28, old Calendar shortcut removed on
  startup. Classic L still opens it in Useful apps.
  Events stay in Documents\BrailleMER files\Calendar data.
  Notetastic (Kenneth's name, 2026-12-28): editor-like
  plain text files editor brought back as ninth small
  app, Useful apps with description "Write and keep
  plain text files, quick and simple", Classic T there.
  Also a choice app: Notetastic (recommended, free,
  built in) or installed Notepad; list label shows the
  chosen name. All choose-your-apps grouped under
  "Default apps" in General settings (Browser, Mail,
  Word Processor, My Memos, My Player, Notetastic);
  settings rewrite still later.
  App installer (Kenneth, 2026-12-28): Download small
  apps entry renamed "App installer" (Classic I). It
  opens a checklist of the small apps: Up/Down move,
  Space or Enter installs or removes the selected app,
  A installs or updates all, Escape closes. Removing
  deletes the program folder and Desktop/Start
  shortcuts; data in Documents\BrailleMER files is kept.

- Settings rewritten completely (2026-12-28, v0.20.29):
  plain question sections in Kenneth's family naming
  style — How should it talk? How should it look and
  feel? Which apps should open? (Default apps, all six
  choices grouped) What about Braille? How do I get
  online? Are there updates? What about Windows itself?
  About this computer. Each setting speaks name, current
  value, and what it is for; Left/Right or Enter/Space
  changes, Escape goes back, no sounds. All existing
  settings and storage preserved. Editor switching fixed
  the same release: the main Home editor entry is a
  choice entry, so Control comma (O in Classic) switches
  between Notetastic and the installed Notepad there and
  in Useful apps, and Default apps cycles it too; the
  entry reads as the chosen editor.

- The Control Room + The Calculation Machine (2026-12-28,
  v0.20.29): Kenneth renamed Settings to "The Control Room" and
  Calculator to "The Calculation Machine" (his name), everywhere
  heard/seen. Editor switching fixed.
- Notetastic one place (2026-12-28, v0.20.30): Kenneth noticed
  Notetastic in two places and directed Useful apps stays; Home
  duplicate removed, Home 9 items, greeting My Filing Cabinet
  selected.
- Description update (2026-12-28): README and this write-up
  rewritten to reflect all changes and why they were made, at
  Kenneth's direction. No code change.

- My Mailbox (2026-12-28, v0.20.31): Kenneth directed mail brought back as small app, everything same, name My Mailbox. Recovered old Mail applet IMAP/SMTP functionality standalone; choice app recommended first alongside Outlook/Thunderbird/QuickMail; App installer catalog/manifest tenth app. Plain limit app-password only, OAuth Gmail unsupported; password DPAPI local only.

- The Reading Room (2026-12-28, v0.20.32): Kenneth approved
  browser brought back as its own small app, name The
  Reading Room (reflects what it can do: reads pages line
  by line, links to follow). Recovered old Browser applet
  (WebView2, quick sites, bookmarks, history, settings)
  standalone; choice app recommended first alongside
  Edge/Chrome/Firefox/Brave; App installer catalog/manifest
  eleventh app. Plain limit: basic pages and links, not a
  full browser replacement. Bookmarks/history stay in old
  Browser folder so they restore.

- Heavy sites to real browser (2026-12-28, v0.20.33):
  Kenneth approved sending YouTube etc. to an actual
  browser. The Reading Room purpose is reading pages;
  heavy video/social domains announce and open in the
  system default browser, YouTube quick site marked
  "opens in your real browser".

- The Travel Desk (2026-12-28, v0.20.34): Kenneth approved
  a trip planner as a Useful small app, Uber ride or
  vacation. Offline plan; booking done in the booking app;
  exact words in a text file exported to Documents\
  BrailleMER files\Travel Desk for phone handoff. Twelfth
  small app, Useful apps entry with description, Classic R.

- All applets removed (2026-12-28, v0.20.35): Kenneth directed
  making sure all applets are removed from the launcher and
  the description updated. Audit found the last leftovers:
  dead applet ids and a dead Files context menu in the
  launcher, unused applet wrapper/registration classes in the
  shared projects behind My Memos, When Is It, My Filing
  Cabinet, My Player, and The Calculation Machine, the applet
  plugin loader that could still load external applets, and
  the applet scaffolding template. All removed. The Control
  Room stays as the only in-launcher screen because settings
  are launcher-specific (Kenneth). The shared module/screen
  code the standalone small apps run is not applet code and
  stays with them. Twelve small apps, Home 9 items, Useful
  apps now lists The Travel Desk in the description too.

- App installer standalone (2026-12-28, v0.20.36): Kenneth
  directed the App installer can be its own app. Thirteenth
  small app in catalog and manifest, Home entry launches it,
  launcher bootstraps/updates it before opening so it never
  overwrites itself while running. Checklist install/remove,
  A installs or updates all other apps; its own entry says it
  updates from Home and cannot remove itself while open. If
  its update fails but an older copy is installed, that copy
  opens and the failure is announced.

- Control Room online lag fix (2026-12-28, v0.20.37):
  Kenneth reported a lag arrowing from What about Braille?
  to How do I get online? Cause: entering the online
  section ran three netsh calls and a PowerShell Bluetooth
  scan synchronously on the UI thread before NVDA could
  announce the section. Those checks now run in the
  background into a 30-second cached snapshot; entering is
  instant, rows say Checking... first time then fill in
  silently with selection preserved, and a stale snapshot
  shows while refreshing. Wi-Fi/Bluetooth actions mark the
  snapshot for refresh. Launcher-only release; small apps
  and manifest unchanged.

- Open Braille settings calls the add-on (2026-12-28,
  v0.20.38): Kenneth clarified the What about Braille?
  option for NVDA should call the Braille Settings add-on
  to open NVDA Braille settings. Enter on Open Braille
  settings now sends NVDA+Alt+Shift+B when NVDA is running
  and the brailleSettings add-on is installed and not
  disabled; NVDA's dialog opens on Braille and speaks for
  itself, no message box on top. If the add-on is missing,
  it says so plainly and gives the NVDA menu road. If NVDA
  is not running, it starts NVDA and asks for Enter again
  once loaded. Other screen readers later, per Kenneth.
  Launcher-only release; small apps and manifest unchanged.

- My Shopping List (2026-12-28, v0.20.39): Kenneth approved
  all four Useful examples (My Shopping List, The Bill
  Keeper, My Passwords Notebook, Weather by Ear) and said
  yes to starting with My Shopping List. Standalone small
  app, fourteenth in catalog/manifest, Useful apps entry
  with description, Classic S. Add items with quantities
  (plain words, like 2 bags) and notes, Space/Enter on the
  list checks off or unchecks, Delete removes with a
  question, menu removes all checked at once. Control E
  exports Shopping List.txt (still-to-get first, checked
  after) to Documents\BrailleMER files\Shopping List for
  phone handoff; Control Shift C copies. Offline.

- App installer stale catalog fix (2026-12-28, v0.20.40):
  Kenneth, up to date on v0.20.39, could not install My
  Shopping List because it never showed in App installer:
  the standalone App installer (v0.20.36) listed only its
  compiled-in catalog, and its version never moved, so it
  never updated. The manifest now carries each app's exe
  and shortcut names, App installer lists manifest
  definitions (catalog order, then newer apps), and App
  installer itself moved to v0.20.40 so the launcher
  updates Kenneth's stale copy before opening it. Space or
  Enter on a not-installed app installs it.

- The other three Useful apps (2026-12-28, v0.20.41):
  Kenneth, after My Shopping List worked, said the other
  ones could be done one at a time or all at once; built
  all at once. The Bill Keeper fifteenth, My Passwords
  Notebook sixteenth, Weather by Ear seventeenth in
  catalog/manifest, Useful apps entries with descriptions,
  Classic B/P/W. Bill Keeper: plain amount/due words,
  Space marks paid, still-to-pay count and total spoken,
  new round unmarks all, Bills.txt export for the phone,
  offline, pays nothing. Passwords Notebook: master
  password set twice (8+ characters), PBKDF2-SHA256 +
  AES-256-GCM encrypted vault in Documents\BrailleMER
  files\Passwords Notebook, list never speaks a password,
  Control Shift C copies it, show-password toggle,
  Control L locks, auto-lock after 5 quiet minutes, no
  account/server/recovery, plain limit stated at setup.
  Weather by Ear: Open-Meteo geocoding + forecast, no key,
  plain lines now/today/week with condition words, feels
  like, humidity, wind compass, rain chance, sunrise and
  sunset; place and Fahrenheit/Celsius remembered and
  refetched on open; online only, says so plainly offline.

- Skeuomorphic audio icons (2026-12-29, v0.20.42): Kenneth
  asked whether the names do what skeuomorphism did for
  icons, then directed the same with audio: sounds play
  like an icon would show visually, all apps. He clarified
  his earlier no-sounds rule was from the previous project.
  Timing in his words: outside apps "wait 5 seconds after
  they're landed on"; built-ins play "immediately after
  the screen reader finishes reading the name I chose for
  the app." Plain limit: the launcher cannot know exactly
  when NVDA finishes, so built-in delay is estimated from
  name length (350 ms + 60 ms a character, clamped
  600-2500 ms); Kenneth's NVDA test decides. Moving on or
  opening an app cancels a waiting sound. First shipped
  v0.20.42 with sounds synthesized in code; Kenneth's verdict
  the same day: "I don't think that sounds too like what I
  wanted. They're supposed to sound like what they are." So
  v0.20.43 replaced every sound with a short trim of a real
  recording -- Creative Commons 0 (CC0) from Freesound,
  license verified on each sound's page, loudness-matched,
  embedded as AudioIcons/*.wav in the Shell assembly; makers
  credited in docs/audio-icon-sources.md (CC0 requires no
  credit). The idea, in Kenneth's framing: skeuomorphism
  with sound and speech -- names say what the app does, and
  the sound plays like the icon would show visually:
  filing cabinet drawer, page turn, mailbox flap, pen
  scratch, toolbox clink, spare drawer, package tape,
  control-room switches and hum, power switch, calendar
  pages, calculator keys, doorbell, record click and hiss,
  pencil scribble, suitcase latches, shopping-list paper,
  register bell, lock clicks, wind and rain, play note,
  clock ticks and chime, fan hum; outside choices get the
  plain shape of their kind (browser click and whoosh,
  envelope slide, typewriter, keyboard keys). Launcher and
  setup move to v0.20.43; small apps unchanged.


## v0.20.44 (2026-12-29): Bop It Game, Games category, search

Kenneth ordered: Bop It NVDA add-on game as its own app,
into App installer under a new Games category; App
installer categories Games, Utilities, Entertainment,
and All; a search feature in App installer. Shipped:
Bop It Game standalone small app (eighteenth), Games
submenu on Home (Classic G, B inside), category field in
catalog and manifest (My Player and The Reading Room are
Entertainment, the rest Utilities), C cycles category in
App installer, Control F searches by name. Audio icons
for Games and Bop It Game use the generated bop thump
from Kenneth's add-on, not a copyrighted sample. Simon
audio game is next, after Kenneth tests this slice.

## v0.20.45 (2026-12-29): Bop It Game settings like the add-on

Kenneth tested v0.20.44 and said it did not behave like
the add-on and had no settings like the add-on game. The
settings were in the window but before Start in tab order
with no heading, so they were not findable. Fixed: a
labeled Settings group in the add-on's exact order (Sound
set, Mode, Speak help at start), explicit tab order,
scrollable window, opening announcement names Shift+Tab
for settings, no help spoken on open regardless of the
Speak help setting, timers stopped on restart/close.
Same commands, timing, sounds (byte-identical generated
sounds), defaults, and saved settings as add-on 0.4.0.
Launcher, setup, and Bop It Game move to v0.20.45; other
small apps unchanged. Kenneth then confirmed removing
the Bop It NVDA add-on from its repo.

## v0.20.46 (2026-12-29): Simon Game

Kenneth ordered next, after Bop It: a Simon game that is
audio. Shipped: Simon Game standalone small app
(nineteenth), second in the Games category and Games
submenu (Classic S inside Games). Four pads with
generated tones, high to low -- 1 Green, 2 Red, 3 Yellow,
4 Blue -- listen to the sequence, play it back, sequence
grows by one every round, R hears it again, no time limit
on your turn, high score saved in
Documents\BrailleMER files\Simon Game. Settings before
Start (Shift+Tab from Start, like Bop It Game): Speed
(Normal or Fast), Speak pad names (on by default; name
spoken before its tone, off is tones only), Speak help at
start, all saved. Audio icon is the four generated Simon
tones in a row, not a copyrighted sample. Description
updated as new things come out (Kenneth's standing
direction, 2026-12-29). Launcher, setup, and Simon Game
move to v0.20.46; other small apps unchanged.

## v0.20.47 (2026-12-29): Simon speeds up

Kenneth, testing Simon Game: "A normal simon speeds up
after several sequences. Try memicing that." Shipped:
playback now speeds up in stages like a normal Simon, at
sequence lengths 5, 9, 13, and 17, and the game announces
"Speeding up" on the first round of each quicker stage.
The Speed setting (Normal or Fast) is the starting pace;
both settings speed up from there, and the spoken pad
name wait eases down with the stages so the speedup is
heard even with Speak pad names on. Description updated
(README and this doc). Launcher, setup, and Simon Game
move to v0.20.47; other small apps unchanged.

## v0.20.48 (2026-12-29): Bop It Audio Game and Audio Simon

Kenneth: "The bop it game is not an official Hasbro game,
but it's a fan project that is an audio only (not physical)
version of the game. Bop it is copyrighted by Hasbro. Put
that in the description. Rename Simon to Audio Simon, and
rename Bop it to Bop it Audio game." Shipped: Bop It Game
renamed Bop It Audio Game and Simon Game renamed Audio
Simon everywhere heard or seen -- launcher Games submenu
(Classic B and S inside Games, unchanged), App installer
list, categories, and search, audio-icon names, window
titles, help, shortcuts, exe and asset names, and the
manifest. The description wording is Kenneth's exact
words: "The bop it game for this launcher is not a game by
Hasbro, and Bop it is copyrighted by Hasbro. This version
is only a fan made version, and is audio only, but not
physical in any way." It is in the README description, the
Games description, and the game's own window and F1 help. Migration: old-name shortcuts are
removed by shortcut repair, installing under the new name
retires the old install folder and shortcuts, settings and
high scores saved under the old name carry over, and
searching or looking up an old name still finds the renamed
app; an older manifest naming the old app files under the
new name instead of listing twice. App installer moves to
v0.20.48 too, so its list carries the new names; launcher,
setup, Bop It Audio Game, and Audio Simon move to v0.20.48;
other small apps unchanged.

## v0.20.49 (2026-12-29): System Utilities, Dominic's idea

Kenneth's online friend Dominic Wysokinski sent ideas and
asked to be credited for them; Kenneth said yes to building
the first one. Dominic's idea: a System Utilities section
(System Utils for short), first item a system scan using
Windows' built-in SFC, Enter runs it silently in the
background and the results are told once finished. Shipped:
System Utilities is a Home submenu after Additional apps
(Classic Y; inside, S System scan) -- it looks after the
computer itself, so it is neither Useful nor Additional.
System scan announces that Windows will ask permission and
the scan can take many minutes, runs `sfc /scannow` elevated
and hidden in the background (output to a file, since an
elevated process cannot pipe it back), keeps the launcher
responsive, refuses a second scan while one runs (Enter
again says how long it has been going), and announces the
result in plain words: healthy, repaired, could not repair,
could not run, or an honest unknown with the exit code. The
full SFC output is saved in Documents\BrailleMER files\
System Utilities\Last system scan.txt. Saying No at the
Windows permission prompt cancels plainly. Audio icons: a
real CC0 ratchet wrench for System Utilities and a real CC0
hard disk working for System scan. Credit to Dominic
Wysokinski in the README, the entry description, and help.
Launcher and setup move to v0.20.49; small apps unchanged.

## v0.20.50 (2026-12-29): Braille Settings add-on downloads itself

Kenneth: "Have the NVDA addon to open braille settings
download when attempting to change those settings from the
launcher." Shipped: in The Control Room, What about
Braille?, Open Braille settings with NVDA chosen now checks
the brailleSettings add-on first. If it is missing or
disabled, Network Launcher downloads Braille Settings
0.1.0 from its GitHub release in the background and opens
the .nvda-addon file so NVDA's own installer prompt speaks
(choose Install; Windows may ask permission first). NVDA
cannot use a new add-on until it restarts, so the launcher
watches for the add-on to land enabled and a new NVDA
process to appear, waits a few seconds for it to load, then
retries NVDA+Alt+Shift+B to open Braille settings. Plain
limits: the install prompt and restart are NVDA's, not the
launcher's; if the download fails, the install is canceled,
the add-on stays disabled, or NVDA is not restarted within
ten minutes, the launcher says so plainly and gives the
manual road (NVDA+N, Preferences, Settings, Braille), and
pressing Enter again retries. Description updated (README
and this doc). Launcher and setup move to v0.20.50; small
apps and manifest unchanged.

## v0.20.51 (2026-12-29): SFC progress window, Dominic's follow-up

Dominic Wysokinski sent a second document: the SFC scan
was done well, but after accepting the User Account
Control prompt a separate window should pop up with a
progress bar, once finished a dialog should display the
final command output/report, and an error should pop up a
dialog too. Kenneth said yes, credited to Dominic.
Shipped: the progress window opens when the elevated scan
actually starts (that is, after permission is accepted),
its bar reads the percent SFC writes into its output file
(indeterminate until SFC first reports), and only the 25,
50, 75, and 90 percent milestones are announced so NVDA
is not chattered at. Closing the progress window does not
stop the scan. On finish the window closes and a dialog
shows the plain-words result with the full final SFC
output in a read-only box the arrow keys read line by
line; failures, a cancelled permission prompt, and scan
errors land in an error dialog. The saved report file
stays. Description updated (README, help, entry
description, this doc). Launcher and setup move to
v0.20.51; small apps and manifest unchanged.

## v0.20.52 (2026-12-29): Bop It Audio Game removed, separate app

Kenneth: "Remove the bop it game, and make it a full windows
app instead. I don't want it included, and if I were going
to make a profit off the BrailleMER, I don't want to get in
trouble." Shipped: Bop It Audio Game removed from Games,
the App installer catalog and manifest, the audio icons,
and this description (its Hasbro fan-made wording now lives
only in the separate app). An older manifest naming it is
filtered out as retired, so App installer cannot bring it
back; App installer moves to v0.20.52 so the launcher
updates it before opening. On startup the launcher removes
the copy it had set up (small-apps install folders and
shortcuts pointing into them; a shortcut to the separate
app is left alone), keeping settings/high-score data in
Documents for the separate app to carry over. Games holds
Audio Simon only, and the Games audio icon is now the
Audio Simon tones. Eighteen small apps. The game itself is
now Bop It Audio Game 1.0.0, a separate full Windows app
in its own repository (BeyondSight22/bop-it-audio-game)
with its own setup program, not part of Network Launcher
or BrailleMER.

## v0.20.53 (2026-12-29): Response, Kenneth's own game

Kenneth asked for the reaction game reworked to be
copyright free, with its own name and commands that have
nothing to do with the old ones. Shipped as **Response**,
its own small Windows app in the Games category with
independent updates (App installer Games, search finds
it; Classic G then R in the launcher Games submenu).
Commands Kenneth picked: Tap, Twist, Tug; Advanced mode
adds Twirl and Toggle. Modes are Basic and Advanced.
Keys: Space Tap, T Twist, U Tug, W Twirl, G Toggle.
Answer each command before time runs out; the time
allowed shrinks as the score climbs, Advanced quicker.
Settings before Start (Shift+Tab from Start): Sound set
(Default or Realistic, sample Tap on change), Mode, and
Speak help at start, all saved in
Documents\BrailleMER files\Response with the high score.
Sounds generated in code. Audio icon is a real CC0
finger-snap recording (chaosportal, Freesound 137105),
credited in docs/audio-icon-sources.md. Description
updated (README, help, entry description, this doc,
repo description): nineteen small apps. Launcher, setup,
App installer, and Response move to v0.20.53; Audio Simon
and the other small apps unchanged.

## v0.20.54 (2026-12-29): Audio Simon renamed Memory Sequence

Kenneth renamed Audio Simon to **Memory Sequence**.
Swept everywhere: Games submenu (Classic G, then M;
S kept from its Audio Simon days), spoken description,
help text, App installer list/categories/search (both
old names, Audio Simon and Simon Game, still find it),
catalog and manifest (Memory-Sequence-v0.20.54-win-x64.zip,
MemorySequence.exe, Games), shortcut name (old Audio
Simon and Simon Game shortcuts removed on repair and on
install/remove), window title and crash messages, audio
icon (MemorySequence.wav, the same four generated tones),
and this description/README/repo description. Settings
and high score carry over from
Documents\BrailleMER files\Audio Simon (or Simon Game)
to Documents\BrailleMER files\Memory Sequence on first
open. An older manifest naming Audio Simon files under
Memory Sequence instead of listing twice. Launcher,
setup, App installer, and Memory Sequence move to
v0.20.54; Response and the other small apps unchanged.
Nineteen small apps.
