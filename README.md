# Network Launcher

Network Launcher is Kenneth's (BeyondSight22) Braillemer software: a
keyboard-driven, accessibility-first Windows launcher built with WPF
and .NET 8, designed for use with a screen reader such as NVDA, or
with its own built-in voice guidance for people who do not use a
screen reader.

Credit, in plain writing: Network Launcher began from Access Note,
a project by Boo15mario (github.com/Boo15mario/access-note).
Boo15mario created that original project and gets full credit for
it. That project is unchanged and left alone. Everything in this
repository beyond that starting point — the Network Launcher name,
menu, applets, Classic mode,
installer, and self-update — is Kenneth's (BeyondSight22)
own work, built here. The Braillemer name idea is credited to
Blake Thompson.

On startup, NVDA says: "Welcome to Braillemer. Network Launcher.
My Filing Cabinet selected."

To be plain about the BrailleMER itself: it is far from a first
physical prototype. This repository is the software direction only.
A first physical prototype will most likely see a release sometime
in 2028. Once a BrailleMER prototype exists, Network Launcher is
its launcher.

"You may not copy or distribute this project. You may fork the project, but you cannot make a one to one copy of the project. You may not allow this project to be purchased by anyone. You may build this project from source, but you may not modify or change it without permission from me."

## Home screen

Normal note taker apps sit on the main Home screen. Useful
apps have their own submenu, and apps that are not part of
the main launcher sit under Additional apps. Escape returns
to the Home screen from a submenu.

1. Notepad — opens only the Windows Notepad already installed
   on the computer. Network Launcher does not bundle, download,
   or substitute another editor. In Classic mode, N opens it
2. File Manager — opens the File Manager small Windows app
   (search, delete, rename, copy, cut, paste, new folder,
   battery status); if it is not set up yet, use Download
   small apps first. Pressing Enter on a .docx or .rtf file
   opens it in your chosen Word Processor. In Classic mode,
   F opens it
3. Browser — first use asks which browser you want in the
   launch list: Microsoft Edge, Google Chrome, Mozilla
   Firefox, or Brave. The choice is saved, and later Enter
   opens that browser. Control comma on Browser in Modern
   mode, or O in Classic mode, changes the choice; it can
   also be changed in The Control Room, Which apps should open. In Classic mode, B
   opens Browser
4. Mail — first use asks which mail app you want in the
   launch list: Outlook, Mozilla Thunderbird, or QuickMail
   (free, screen-reader-first). The choice is saved, and
   later Enter opens that mail app. Control comma on Mail in
   Modern mode, or O in Classic mode, changes the choice; it
   can also be changed in The Control Room, Which apps should open. In Classic
   mode, M opens Mail
5. Word Processor — first use asks which word processor fits
   your needs: Network Word Processor (recommended, free,
   built in, Kenneth's own small app), Microsoft Word,
   LibreOffice Writer (free), ONLYOFFICE Documents (free),
   or QUILL for All (free, screen-reader-first, from
   Community Access). Network Word Processor writes
   .docx, .rtf, and .txt documents in Documents\BrailleMER
   files, with spell check (F7), find, word count, bold,
   italic, underline, and headings; Download small apps
   sets it up. The choice is saved, and later Enter opens
   that word processor. Control comma on Word Processor in
   Modern mode, or O in Classic mode, changes the choice; it
   can also be changed in The Control Room, Which apps should open. In Classic
   mode, W opens Word Processor
6. Useful apps — apps that are useful and let people do
   things like taking important notes, each with a spoken
   description of what it is really for: Calendar (days,
   events, and appointments), The Calculation Machine (numbers, money,
   and everyday math), Contacts (people's names, phone
   numbers, and email addresses), and My Memos
   (record important notes and memos by voice, and play
   them back later; recordings in Documents\BrailleMER
   files\Recordings). Each is its own small Windows app; if
   one is not set up yet, use Download small apps first.
   Calendar events live in Documents\BrailleMER
   files\Calendar data. In Classic mode, U opens Useful
   apps; inside, L Calendar, K The Calculation Machine, C Contacts,
   V My Memos
7. Additional apps — apps that are not part of the main
   launcher, and shall not be applets: My Player (its
   own small Windows app; Kenneth proved the standalone
   and the in-launcher applet was removed in v0.20.25), Date and Time, and How's My Computer. Date and
   Time is not an applet: Enter on it announces the
   current date and time and stays on the list (v0.20.26).
   How's My Computer is its own small app (renamed from System Monitor by Kenneth) (v0.20.27): plain-language health summary first, then battery, processor, memory, disk, uptime, network; S/B/C/M/D/U/N jump, F5 refresh, Control C copy report. App Launcher and MIDI Player are removed.
   Podcasts, Internet Radio, and Braille TV belong here
   only once beta comes out, so they are not listed yet.
   Browser, Mail, and Word Processor entries rename to
   the chosen app once chosen (Google Chrome, QuickMail,
   Network Word Processor); before a choice they keep the
   generic name. Classic letters B, M, and W still open
   them. In Classic mode, A opens Additional apps; inside,
   P My Player, T Date and Time, H How's My Computer
8. Download small apps — downloads and sets up all the small
   Windows apps (Calculator, My Memos, Calendar,
   Contacts, File Manager, Word Processor, Media
   Player, and How's My Computer), with Desktop and Start menu shortcuts. In
   Classic mode, D opens it from the home screen
9. The Control Room — rewritten as plain questions (v0.20.29):
    How should it talk? How should it look and feel?
    Which apps should open? (Default apps: Browser, Mail,
    Word Processor, My Memos, My Player, and Editor
    choices), What about Braille? How do I get online?
    (Wi-Fi, Bluetooth, Airplane Mode), Are there updates?
    What about Windows itself? About this computer. Each
    setting speaks its name, current value, and what it is
    for; Left and Right or Enter or Space changes it,
    Escape goes back. Braille and other screen settings
    open in the chosen screen reader's settings. In
    Classic mode, C opens The Control Room. The editor entry under
    Useful apps is a choice too (v0.20.30: only there, not also on Home): Control comma on it
    (O in Classic) switches between Notetastic and the
    installed Notepad, and the entry reads as the chosen
    editor
10. Power and Exit — Shut Down, Lock, Exit to Windows. In
    Classic mode, X opens Power and Exit from the home screen

If a chosen Browser, Mail app, or Word Processor is not
installed, Network Launcher downloads and installs the
official package with winget. QUILL for All is the
exception: its official installer (Quill-for-All-Setup,
older Quill-Setup naming) downloads from the Community
Access GitHub releases at
github.com/Community-Access/quill and runs with its own
prompts; nothing is bundled. The installer or Windows may
show a prompt, including a permission prompt, and Outlook
or Microsoft Word may ask for Microsoft sign-in or
activation. Microsoft Word is part of Microsoft 365 or
Office. If winget is unavailable or the install fails, the
official download page opens and the failure is announced;
the saved choice stays saved. No third-party app binaries
are bundled with Network Launcher.

The launcher has a button that downloads and sets up all the
small Windows apps: Download small apps on the home screen.
Calculator was the first small app (v0.20.9, proven by
Kenneth), My Memos the second (v0.20.10, proven by
Kenneth), Calendar the third (v0.20.13, proven by
Kenneth), Contacts the fourth (v0.20.16, now under Useful
apps), File Manager the fifth (v0.20.17, proven by
Kenneth; applet replaced v0.20.19), Word Processor the
sixth (v0.20.22, after QUILL for All installed but did
not work for Kenneth), My Player the seventh
(v0.20.22; Kenneth proved the standalone and the
in-launcher applet was removed in v0.20.25). Contacts live in the same shared database the
launcher used, so existing contacts carry over; there is
no in-launcher Contacts applet. Calendar events live in
Documents\BrailleMER files\Calendar data, in the standalone app. Applets are replaced by small apps as each one is
proven: since v0.20.12 the Calculator and My Memos
applets are gone from the launcher, since v0.20.14 the
Calendar applet too, and their home screen
entries open the installed small apps, or say plainly to use
Download small apps first. My Memos recordings live in
Documents\BrailleMER files\Recordings. Each release carries
the small-app zips the button fetches, named like
Word-Processor-v0.20.24-win-x64.zip. Since v0.20.24 the
small apps update independently from the launcher: each app
has its own version, every release carries
small-apps-manifest.json naming each app's version and the
release holding its zip, and Download small apps fetches
the manifest and downloads only the apps whose own version
changed -- not all seven every release. Unchanged apps keep
their zip in the release where they last changed. Since
v0.20.11 every
zip is many small files, never one huge single-file exe:
the single-file shape could fail to open in silence.

## Applet settings

Every remaining applet has its own settings, inside the applet:
Control comma in Modern mode, O for options in Classic mode
(from the applet's list screens, so typing screens keep the
letter). Left and Right change an option, Control S saves,
Escape cancels. On Editor, Browser, Mail, Word Processor, My Memos, or
My Player, Control comma in Modern mode or O in Classic
mode changes which app opens. The Control Room on the home screen
stays launcher-specific, as plain questions: how it
talks, how it looks and feels, which apps open, Braille,
getting online, updates, Windows itself, and about this
computer.

## Voice guidance

People without NVDA, or who prefer not to use a screen reader, can
turn on voice guidance in The Control Room, How should it talk? It uses the
built-in Windows speech to speak menus, lists with their position,
announcements, and dialogs. Voice guidance is off by default so
it does not talk over a screen reader.

## Updates

Network Launcher checks this repository's releases at startup and
from The Control Room, Are there updates? An Automatic update check setting
there (Hourly, Daily, or Weekly; Daily by default) also checks
while the app runs, so the prompt can come up without a restart.
It prompts before installing, then downloads, installs, and
relaunches itself. No separate download is needed.

## Install

Download the setup zip from the latest release, run the installer,
and press Enter on Install. It installs per-user, without admin
rights, to %LocalAppData%\Programs\Access Launcher, with Start Menu
and desktop shortcuts. The installer is not code-signed, so Windows
SmartScreen may warn.

## Data

Existing text files and documents, calendar events, and
recordings live as ordinary files in the local Documents folder
in your user profile, not in OneDrive. Settings, including the
Browser, Mail, and Word Processor choices, are stored locally.

## Build

Requires Windows and the .NET 8 SDK.

```powershell
dotnet build src/AccessLauncher/AccessLauncher.csproj
dotnet run --project src/AccessLauncher/AccessLauncher.csproj
dotnet test tests/AccessLauncher.Tests/AccessLauncher.Tests.csproj
```

## Credit

Access Note, the original project this began from, was created by
Boo15mario: github.com/Boo15mario/access-note. Thank you.
Network Launcher, and all work in this repository, is by Kenneth
(BeyondSight22). Braillemer name idea by Blake Thompson.
