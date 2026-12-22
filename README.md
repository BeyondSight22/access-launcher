# Access Launcher

Access Launcher is Kenneth's (BeyondSight22) Braillemer software: a
keyboard-driven, accessibility-first Windows launcher built with WPF
and .NET 8, designed for use with a screen reader such as NVDA, or
with its own built-in voice guidance for people who do not use a
screen reader.

Credit, in plain writing: Access Launcher began from Access Note,
a project by Boo15mario (github.com/Boo15mario/access-note).
Boo15mario created that original project and gets full credit for
it. That project is unchanged and left alone. Everything in this
repository beyond that starting point — the Access Launcher name,
menu, applets, Classic mode, Mail, ACN chat bridge, Braille Practice
Mode, installer, and self-update — is Kenneth's (BeyondSight22)
own work, built here. The Braillemer name idea is credited to
Blake Thompson.

On startup, NVDA says: "Welcome to Braillemer. Access Launcher.
Editor selected."

To be plain about the BrailleMER itself: it is far from a first
physical prototype. This repository is the software direction only.
A first physical prototype will most likely see a release sometime
in 2028.

"You may not copy or distribute this project. You may fork the project, but you cannot make a one to one copy of the project. You may not allow this project to be purchased by anyone. You may build this project from source, but you may not modify or change it without permission from me."

## Home screen

1. Editor — plain text (.txt) files in
   Documents\BrailleMER files\Editor files. In Classic mode, E opens
   Editor from the home screen; inside Editor, N is new file, E is
   edit, D is delete, R is rename, and S is search. Spell check
   lives in the Word Processor only
2. Files — an easy-to-understand file manager with search,
   delete, rename, copy, cut, paste, new folder, and battery status
   (Control B). Pressing Enter on a .docx file opens it in the Word
   Processor instead of Microsoft Word
3. Browser — web pages load inside Access Launcher
4. ACN chat bridge — strictly the bridge to Ability Corner
   Network Message Central by hand-off: detects, launches, or
   downloads the Network's own Windows app; sign-in stays in
   the Network app, and Access Launcher never handles a
   Network password. There is no local chat
5. Calendar — events stored in Documents\BrailleMER files\Calendar data
6. Calculator — type an expression, press Enter
7. Mail — a real mail client inside Access Launcher: folders,
   messages read in view mode with the arrow keys, compose, reply,
   delete, and refresh over IMAP and SMTP, with attachments
   (Control A saves or attaches) and server search of the current
   folder (Control F; Classic F, with E for refresh)
8. Voice Recorder — recordings in
   Documents\BrailleMER files\Recordings
9. Media Player — music and recordings, with seek, volume,
   and track announcements
10. Tools — the Word Processor: .docx documents in
    Documents\BrailleMER files\Access Documents, formatting, find and replace, word
    count, and an F7 spell checker. Control O opens a document from
    anywhere
11. Braille Practice Mode — a practice area for braille input with
    the Access Launcher Braille Input NVDA add-on (NVDA+Alt+B),
    Perkins-style home row keys, F6 key guide, Control S saves the
    practice text as an Editor file
12. Settings — General (screen reader choice), Speech, Braille,
    Wi-Fi, Bluetooth, Airplane Mode, Software Update, Control
    Panel, and About Device. Braille and other screen settings open
    in the chosen screen reader's settings
13. Power and Exit — Shut Down, Lock, Exit to Windows. In Classic
    mode, X opens Power and Exit from the home screen

## Applet settings

Every applet has its own settings, inside the applet: Control comma
in Modern mode, O for options in Classic mode (from the applet's
list screens, so typing screens keep the letter). Left and Right
change an option, Control S saves, Escape cancels. Settings on the
home screen is for device-wide things: screen reader, speech,
Braille, Wi-Fi, Bluetooth, Airplane Mode, updates, Control Panel,
and About Device.

## Voice guidance

People without NVDA, or who prefer not to use a screen reader, can
turn on voice guidance in Settings, Speech Settings. It uses the
built-in Windows speech to speak menus, lists with their position,
announcements, and dialogs. When web content needs reading, it
starts NVDA if it is not running, and prompts to turn NVDA speech
on if it is off. Voice guidance is off by default so it does not
talk over a screen reader.

## Updates

Access Launcher checks this repository's releases at startup and
from Settings, Software Update. An Automatic update check setting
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

Editor files, documents, calendar events, and recordings live as
ordinary files in the local Documents folder in your user profile,
not in OneDrive. Settings are stored locally.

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
Access Launcher, and all work in this repository, is by Kenneth
(BeyondSight22). Braillemer name idea by Blake Thompson.
