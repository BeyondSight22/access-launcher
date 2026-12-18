# Access Launcher

Access Launcher is Kenneth's (BeyondSight22) Braillemer software: a
keyboard-driven, accessibility-first Windows launcher built with WPF
and .NET 8, designed for use with a screen reader such as NVDA, or
with its own built-in voice guidance for people who do not use a
screen reader.

It is built on the Access Note codebase originally from
github.com/Boo15mario/access-note, with thanks. That project is
unchanged; all Access Launcher work happens here. The Braillemer
name idea is credited to Blake Thompson.

On startup, NVDA says: "Welcome to Braillemer. Access Launcher."

To be plain about the BrailleMER itself: it is far from a first
physical prototype. This repository is the software direction only.
A first physical prototype will most likely see a release sometime
in 2028.

## Main menu

1. Notes — plain notepad-style notes, saved as text files in
   Documents\BrailleMER files\Access Notes
2. Files — an easy-to-understand file manager with search,
   delete, rename, copy, cut, paste, new folder, and battery status
   (Control B). Pressing Enter on a .docx file opens it in the Word
   Processor instead of Microsoft Word
3. Browser — web pages load inside Access Launcher
4. Chat — bridge to Ability Corner Network Message Central by
   hand-off: detects, launches, or downloads the Network's own
   Windows app; sign-in stays in the Network app. Local
   conversations live below the bridge in
   Documents\BrailleMER files\Chat
5. Calendar — events stored in Documents\BrailleMER files\Access Calendar
6. Calculator — type an expression, press Enter
7. Mail — a real mail client inside Access Launcher: folders,
   messages read in view mode with the arrow keys, compose, reply,
   delete, and refresh over IMAP and SMTP
8. Voice Recorder — recordings in
   Documents\BrailleMER files\Access Launcher Recordings
9. Media Player — music and recordings, with seek, volume,
   and track announcements
10. Tools — the Word Processor: .docx documents in
    Documents\BrailleMER files\Access Documents, formatting, find and replace, word
    count, and an F7 spell checker. Control O opens a document from
    anywhere
11. Braille Display Mode — locked for now
12. Settings — General (screen reader choice), Speech, Braille,
    Wi-Fi, Bluetooth, Airplane Mode, Software Update, Control
    Panel, and About Device. Braille and other screen settings open
    in the chosen screen reader's settings
13. Power and Exit — Shut Down, Lock, Exit to Windows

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
from Settings, Software Update. It prompts before installing, then
downloads, installs, and relaunches itself. No separate download is
needed.

## Install

Download the setup zip from the latest release, run the installer,
and press Enter on Install. It installs per-user, without admin
rights, to %LocalAppData%\Programs\Access Launcher, with Start Menu
and desktop shortcuts. The installer is not code-signed, so Windows
SmartScreen may warn.

## Data

Notes, documents, calendar events, and recordings live as ordinary
files in the local Documents folder in your user profile, not in
OneDrive. Settings are stored locally.

## Build

Requires Windows and the .NET 8 SDK.

```powershell
dotnet build src/AccessNote/AccessNote.csproj
dotnet run --project src/AccessNote/AccessNote.csproj
dotnet test tests/AccessNote.Tests/AccessNote.Tests.csproj
```

## Credit

Built on Access Note by Boo15mario
(github.com/Boo15mario/access-note). Braillemer name idea by Blake
Thompson.
