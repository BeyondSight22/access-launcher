# Network Launcher — Kenneth's software direction

Software only. Hardware / physical specifications are out of scope here.

Network Launcher is the menu software for Braillemer, Kenneth's braille
note taker concept running Windows 11 with NVDA. It bypasses the Windows
Start menu. On startup NVDA should say: "Welcome to Braillemer. Access
Launcher Network." Then the main menu opens.

Status, plainly: the BrailleMER is far from a first physical
prototype. Work here is the software direction only. A first
physical prototype will most likely see a release sometime
in 2028. (Kenneth, 2026-12-17.)

This is not related to HumanWare's BrailleNote Evolve menu structure.

## Home screen (12 items, in order)

1. Editor
2. Files
3. Browser
4. Calendar
5. Calculator
6. Mail
7. Voice Recorder
8. Media Player
9. Tools
10. Download small apps
11. Settings
12. Power and Exit

LibreOffice is included as a bonus for advanced note taking and spell
check (may need a separate spell-check module if not built in).

## Settings

- Speech Settings (built-in Windows speech only)
- Braille (braille input/output: typing, dot firmness, keyboard echo)
- Wi-Fi
- Bluetooth (connect / re-pair devices)
- Airplane Mode
- Software Update (updates the device software, not Windows itself;
  Windows updates stay in Windows Settings)
- Control Panel (opens other settings, including Windows Settings)
- About Device (dialog with the device software version)

## Power and Exit

- Shut Down (dot 8)
- Lock (dot 8)
- Exit to Windows (dot 8)

## Notes

- Access Notes: notepad-style note taking.

## Files

- Access Files: an easy-to-understand file manager for navigating the
  device file system. Battery status should be checkable.

## Other notes from Kenneth

- YouTube via the YouTube Web App installed from Edge: Tab (dots 4-5
  chord) to the install button, dot 8 to install.
- Name idea credit: Blake Thompson.

## Status in this codebase (2026-12-16)

- Title changed from Access Note to Access Launcher.
- Main menu rebuilt to the 12 items above, in order.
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
  GitHub Releases (BeyondSight22/access-launcher) at startup and from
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
  strictly the Ability Corner Network hand-off: open or
  download the Network's own Windows app, sign-in only there.
  Classic C still opens it from the home screen; inside, Enter
  activates, O opens the Network, D downloads it. Existing
  local chat files on disk are left untouched.

- Network Launcher (2026-12-27, v0.20.8): Kenneth renamed
  Access Launcher to Network Launcher. The BrailleMER is
  still on, in a different direction: applets are to become
  separate Windows apps in a later slice (not in v0.20.8). The
  ACN chat bridge was removed completely; Ability Corner stays
  separate. Executable name, install folder, settings/data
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
