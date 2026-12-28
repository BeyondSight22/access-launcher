using System;
using System.IO;
using System.Linq;

namespace AccessLauncher.Tests;

public sealed class SmallAppCatalogTests
{
    [Fact]
    public void Catalog_StartsWithCalculator()
    {
        var calculator = SmallAppCatalog.All[0];
        Assert.Equal("Calculator", calculator.Name);
        Assert.Equal("Calculator.exe", calculator.ExeName);
        Assert.Equal("Calculator", calculator.ShortcutName);
    }

    [Fact]
    public void Catalog_SecondIsVoiceRecorder()
    {
        Assert.Equal(7, SmallAppCatalog.All.Count);
        var recorder = SmallAppCatalog.All[1];
        Assert.Equal("Voice Recorder", recorder.Name);
        Assert.Equal("VoiceRecorder.exe", recorder.ExeName);
        Assert.Equal("Voice Recorder", recorder.ShortcutName);

        var version = new Version(0, 20, 22);
        Assert.Equal("Voice-Recorder-v0.20.22-win-x64.zip",
            recorder.AssetName(version));
        Assert.Equal(
            "https://github.com/BeyondSight22/access-launcher/" +
            "releases/download/v0.20.22/Voice-Recorder-v0.20.22-win-x64.zip",
            recorder.DownloadUrl(version));

        var localAppData = Path.Combine("C:", "Users", "Kenneth",
            "AppData", "Local");
        Assert.Equal(
            Path.Combine(localAppData, "Programs",
                "Network Launcher Small Apps", "Voice Recorder"),
            recorder.InstallDirectory(localAppData));
        Assert.EndsWith("VoiceRecorder.exe",
            recorder.ExePath(localAppData));
        Assert.EndsWith("Voice Recorder.lnk",
            recorder.DesktopShortcutPath(
                Path.Combine("C:", "Users", "Kenneth", "Desktop")));
        Assert.EndsWith("Voice Recorder.lnk",
            recorder.StartMenuShortcutPath(
                Path.Combine(localAppData, "Microsoft", "Windows",
                    "Start Menu", "Programs")));
    }

    [Fact]
    public void DownloadUrl_PointsAtMatchingReleaseAsset()
    {
        var calculator = SmallAppCatalog.All[0];
        var version = new Version(0, 20, 9);

        Assert.Equal("Calculator-v0.20.9-win-x64.zip",
            calculator.AssetName(version));
        Assert.Equal(
            "https://github.com/BeyondSight22/access-launcher/" +
            "releases/download/v0.20.9/Calculator-v0.20.9-win-x64.zip",
            calculator.DownloadUrl(version));
    }

    [Fact]
    public void InstallPaths_ArePerUserWithDesktopAndStartShortcuts()
    {
        var calculator = SmallAppCatalog.All[0];
        var localAppData = Path.Combine("C:", "Users", "Kenneth",
            "AppData", "Local");

        Assert.Equal(
            Path.Combine(localAppData, "Programs",
                "Network Launcher Small Apps", "Calculator"),
            calculator.InstallDirectory(localAppData));
        Assert.EndsWith("Calculator.exe",
            calculator.ExePath(localAppData));
        Assert.EndsWith("Calculator.lnk",
            calculator.DesktopShortcutPath(
                Path.Combine("C:", "Users", "Kenneth", "Desktop")));
        Assert.EndsWith("Calculator.lnk",
            calculator.StartMenuShortcutPath(
                Path.Combine(localAppData, "Microsoft", "Windows",
                    "Start Menu", "Programs")));
    }

    [Fact]
    public void IsCurrentVersion_OnlyWhenExeAndMarkerMatch()
    {
        var calculator = SmallAppCatalog.All[0];
        var root = Directory.CreateDirectory(Path.Combine(
            Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        try
        {
            var version = new Version(0, 20, 9);
            Assert.False(calculator.IsInstalled(root.FullName));
            Assert.False(calculator.IsCurrentVersion(root.FullName, version));

            Directory.CreateDirectory(
                calculator.InstallDirectory(root.FullName));
            File.WriteAllText(calculator.ExePath(root.FullName), "exe");
            Assert.True(calculator.IsInstalled(root.FullName));
            Assert.False(calculator.IsCurrentVersion(root.FullName, version));

            File.WriteAllText(
                calculator.VersionMarkerPath(root.FullName), "0.20.8");
            Assert.False(calculator.IsCurrentVersion(root.FullName, version));

            File.WriteAllText(
                calculator.VersionMarkerPath(root.FullName), "0.20.9");
            Assert.True(calculator.IsCurrentVersion(root.FullName, version));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void LaunchAnnouncements_NameNextStepWhenNotSetUp()
    {
        Assert.Equal("Calculator", SmallAppCatalog.Find("calculator")?.Name);
        Assert.Equal("Voice Recorder",
            SmallAppCatalog.Find("Voice Recorder")?.Name);
        Assert.Equal("Calendar", SmallAppCatalog.Find("Calendar")?.Name);
        Assert.Equal("Contacts", SmallAppCatalog.Find("Contacts")?.Name);
        Assert.Equal(
            "Calculator is not set up yet. " +
            "Press Enter on Download small apps first, then try again.",
            SmallAppCatalog.NotSetUpAnnouncement("Calculator"));
        Assert.Equal("Opening Voice Recorder.",
            SmallAppCatalog.OpeningAnnouncement("Voice Recorder"));
    }

    [Fact]
    public void Launcher_NoLongerRegistersProvenApplets()
    {
        var repoRoot = FindRepositoryRoot();
        var root = File.ReadAllText(Path.Combine(repoRoot, "src",
            "AccessLauncher", "Composition",
            "MainWindowCompositionRoot.cs"));
        var project = File.ReadAllText(Path.Combine(repoRoot, "src",
            "AccessLauncher", "AccessLauncher.csproj"));
        var window = File.ReadAllText(Path.Combine(repoRoot, "src",
            "AccessLauncher", "MainWindow.xaml"));

        Assert.DoesNotContain("CalculatorAppletRegistration", root);
        Assert.DoesNotContain("VoiceRecorderAppletRegistration", root);
        Assert.DoesNotContain("Applets.Calculator", project);
        Assert.DoesNotContain("Applets.VoiceRecorder", project);
        Assert.DoesNotContain("CalculatorScreenView", window);
        Assert.DoesNotContain("VoiceRecorderScreenView", window);
    }

    [Fact]
    public void StandaloneCalculatorProject_ExistsAndReusesEvaluator()
    {
        var repoRoot = FindRepositoryRoot();
        var project = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.Calculator",
            "NetworkLauncher.Calculator.csproj"));
        var window = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.Calculator",
            "MainWindow.xaml"));

        Assert.Contains("<AssemblyName>Calculator</AssemblyName>", project);
        Assert.Contains("ExpressionEvaluator.cs", project);
        Assert.Contains("Title=\"Calculator\"", window);
    }

    [Fact]
    public void StandaloneVoiceRecorderProject_ExistsAndReusesModule()
    {
        var repoRoot = FindRepositoryRoot();
        var project = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.VoiceRecorder",
            "NetworkLauncher.VoiceRecorder.csproj"));
        var window = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.VoiceRecorder",
            "MainWindow.xaml"));
        var code = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.VoiceRecorder",
            "MainWindow.xaml.cs"));

        Assert.Contains("<AssemblyName>VoiceRecorder</AssemblyName>", project);
        Assert.Contains("AccessLauncher.Applets.VoiceRecorder", project);
        Assert.Contains("Title=\"Voice Recorder\"", window);
        Assert.Contains("VoiceRecorderModule", code);
        Assert.Contains("NoteStorage.GetDefaultDatabasePath()", code);
    }

    [Fact]
    public void Catalog_ThirdIsCalendar()
    {
        var calendar = SmallAppCatalog.All[2];
        Assert.Equal("Calendar", calendar.Name);
        Assert.Equal("Calendar.exe", calendar.ExeName);
        Assert.Equal("Calendar", calendar.ShortcutName);

        var version = new Version(0, 20, 22);
        Assert.Equal("Calendar-v0.20.22-win-x64.zip",
            calendar.AssetName(version));
        Assert.Equal(
            "https://github.com/BeyondSight22/access-launcher/" +
            "releases/download/v0.20.22/Calendar-v0.20.22-win-x64.zip",
            calendar.DownloadUrl(version));

        var localAppData = Path.Combine("C:", "Users", "Kenneth",
            "AppData", "Local");
        Assert.Equal(
            Path.Combine(localAppData, "Programs",
                "Network Launcher Small Apps", "Calendar"),
            calendar.InstallDirectory(localAppData));
        Assert.EndsWith("Calendar.exe",
            calendar.ExePath(localAppData));
        Assert.EndsWith("Calendar.lnk",
            calendar.DesktopShortcutPath(
                Path.Combine("C:", "Users", "Kenneth", "Desktop")));
        Assert.EndsWith("Calendar.lnk",
            calendar.StartMenuShortcutPath(
                Path.Combine(localAppData, "Microsoft", "Windows",
                    "Start Menu", "Programs")));
    }

    [Fact]
    public void StandaloneCalendarProject_ExistsAndReusesModule()
    {
        var repoRoot = FindRepositoryRoot();
        var project = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.Calendar",
            "NetworkLauncher.Calendar.csproj"));
        var window = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.Calendar",
            "MainWindow.xaml"));
        var code = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.Calendar",
            "MainWindow.xaml.cs"));

        Assert.Contains("<AssemblyName>Calendar</AssemblyName>", project);
        Assert.Contains("<PublishSingleFile>false</PublishSingleFile>", project);
        Assert.Contains("AccessLauncher.Applets.Calendar", project);
        Assert.Contains("Title=\"Calendar\"", window);
        Assert.Contains("CalendarModule", code);
        Assert.Contains("CalendarEventStorage", code);
        Assert.Contains("NoteStorage.GetDefaultDatabasePath()", code);
        Assert.Contains("standalone: true", code);
    }

    [Fact]
    public void Launcher_NoLongerRegistersCalendarOrBraillePracticeApplets()
    {
        var repoRoot = FindRepositoryRoot();
        var root = File.ReadAllText(Path.Combine(repoRoot, "src",
            "AccessLauncher", "Composition",
            "MainWindowCompositionRoot.cs"));
        Assert.DoesNotContain("CalendarAppletRegistration", root);
        Assert.DoesNotContain("BrailleAppletRegistration", root);
        Assert.False(Directory.Exists(Path.Combine(repoRoot, "src",
            "AccessLauncher.Applets.Braille")));
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "plan.md")) &&
                Directory.Exists(Path.Combine(current.FullName, "src")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Repository root not found from test base directory.");
    }

    [Fact]
    public void Catalog_FourthIsContacts()
    {
        var contacts = SmallAppCatalog.All[3];
        Assert.Equal("Contacts", contacts.Name);
        Assert.Equal("Contacts.exe", contacts.ExeName);
        Assert.Equal("Contacts", contacts.ShortcutName);

        var version = new Version(0, 20, 22);
        Assert.Equal("Contacts-v0.20.22-win-x64.zip",
            contacts.AssetName(version));
        Assert.Equal(
            "https://github.com/BeyondSight22/access-launcher/" +
            "releases/download/v0.20.22/Contacts-v0.20.22-win-x64.zip",
            contacts.DownloadUrl(version));

        var localAppData = Path.Combine("C:", "Users", "Kenneth",
            "AppData", "Local");
        Assert.Equal(
            Path.Combine(localAppData, "Programs",
                "Network Launcher Small Apps", "Contacts"),
            contacts.InstallDirectory(localAppData));
        Assert.EndsWith("Contacts.exe",
            contacts.ExePath(localAppData));
        Assert.EndsWith("Contacts.lnk",
            contacts.DesktopShortcutPath(
                Path.Combine("C:", "Users", "Kenneth", "Desktop")));
        Assert.EndsWith("Contacts.lnk",
            contacts.StartMenuShortcutPath(
                Path.Combine(localAppData, "Microsoft", "Windows",
                    "Start Menu", "Programs")));
        Assert.Equal(
            "Contacts is not set up yet. " +
            "Press Enter on Download small apps first, then try again.",
            SmallAppCatalog.NotSetUpAnnouncement("Contacts"));
        Assert.Equal("Opening Contacts.",
            SmallAppCatalog.OpeningAnnouncement("Contacts"));
    }

    [Fact]
    public void StandaloneContactsProject_ExistsAndReusesModule()
    {
        var repoRoot = FindRepositoryRoot();
        var project = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.Contacts",
            "NetworkLauncher.Contacts.csproj"));
        var window = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.Contacts",
            "MainWindow.xaml"));
        var code = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.Contacts",
            "MainWindow.xaml.cs"));
        var app = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.Contacts",
            "App.xaml.cs"));

        Assert.Contains("<AssemblyName>Contacts</AssemblyName>", project);
        Assert.Contains("<PublishSingleFile>false</PublishSingleFile>", project);
        Assert.Contains("AccessLauncher.Applets.Contacts", project);
        Assert.Contains("Title=\"Contacts\"", window);
        Assert.Contains("ContactsModule", code);
        Assert.Contains("ContactStorage", code);
        Assert.Contains("NoteStorage.GetDefaultDatabasePath()", code);
        Assert.Contains("contacts-crash.log", app);
    }

    [Fact]
    public void Launcher_NoLongerRegistersContactsOrAppLauncherApplets()
    {
        var repoRoot = FindRepositoryRoot();
        var root = File.ReadAllText(Path.Combine(repoRoot, "src",
            "AccessLauncher", "Composition",
            "MainWindowCompositionRoot.cs"));
        var project = File.ReadAllText(Path.Combine(repoRoot, "src",
            "AccessLauncher", "AccessLauncher.csproj"));
        var window = File.ReadAllText(Path.Combine(repoRoot, "src",
            "AccessLauncher", "MainWindow.xaml"));

        Assert.DoesNotContain("ContactsAppletRegistration", root);
        Assert.DoesNotContain("AppLauncherAppletRegistration", root);
        Assert.DoesNotContain("Applets.Contacts", project);
        Assert.DoesNotContain("Applets.AppLauncher", project);
        Assert.DoesNotContain("ContactsScreenView", window);
        Assert.DoesNotContain("AppLauncherScreenView", window);
        Assert.False(Directory.Exists(Path.Combine(repoRoot, "src",
            "AccessLauncher.Applets.AppLauncher")));
        Assert.False(File.Exists(Path.Combine(repoRoot, "src",
            "AccessLauncher.Applets.Contacts",
            "ContactsApplet.cs")));
        Assert.False(File.Exists(Path.Combine(repoRoot, "src",
            "AccessLauncher.Applets.Contacts",
            "ContactsAppletRegistration.cs")));
    }

    [Fact]
    public void Catalog_FifthIsFileManager()
    {
        var fileManager = SmallAppCatalog.All[4];
        Assert.Equal("File Manager", fileManager.Name);
        Assert.Equal("FileManager.exe", fileManager.ExeName);
        Assert.Equal("File Manager", fileManager.ShortcutName);

        var version = new Version(0, 20, 22);
        Assert.Equal("File-Manager-v0.20.22-win-x64.zip",
            fileManager.AssetName(version));
        Assert.Equal(
            "https://github.com/BeyondSight22/access-launcher/" +
            "releases/download/v0.20.22/File-Manager-v0.20.22-win-x64.zip",
            fileManager.DownloadUrl(version));

        var localAppData = Path.Combine("C:", "Users", "Kenneth",
            "AppData", "Local");
        Assert.Equal(
            Path.Combine(localAppData, "Programs",
                "Network Launcher Small Apps", "File Manager"),
            fileManager.InstallDirectory(localAppData));
        Assert.EndsWith("FileManager.exe",
            fileManager.ExePath(localAppData));
        Assert.EndsWith("File Manager.lnk",
            fileManager.DesktopShortcutPath(
                Path.Combine("C:", "Users", "Kenneth", "Desktop")));
        Assert.EndsWith("File Manager.lnk",
            fileManager.StartMenuShortcutPath(
                Path.Combine(localAppData, "Microsoft", "Windows",
                    "Start Menu", "Programs")));
    }

    [Fact]
    public void StandaloneFileManagerProject_ExistsAndReusesModule()
    {
        var repoRoot = FindRepositoryRoot();
        var project = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.FileManager",
            "NetworkLauncher.FileManager.csproj"));
        var window = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.FileManager",
            "MainWindow.xaml"));
        var code = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.FileManager",
            "MainWindow.xaml.cs"));
        var app = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.FileManager",
            "App.xaml.cs"));

        Assert.Contains("<AssemblyName>FileManager</AssemblyName>", project);
        Assert.Contains("<PublishSingleFile>false</PublishSingleFile>", project);
        Assert.Contains("AccessLauncher.Applets.Files", project);
        Assert.Contains("Title=\"File Manager\"", window);
        Assert.Contains("FilesModule", code);
        Assert.Contains("ChoiceAppCategory.WordProcessor", code);
        Assert.Contains("NoteStorage.GetDefaultDatabasePath()", code);
        Assert.Contains("file-manager-crash.log", app);
    }

    [Fact]
    public void Launcher_NoLongerRegistersFileManagerApplet()
    {
        // Kenneth proved the standalone File Manager
        // (2026-12-27) and directed replacing the in-app
        // applet; Home File Manager launches the small app.
        var repoRoot = FindRepositoryRoot();
        var root = File.ReadAllText(Path.Combine(repoRoot, "src",
            "AccessLauncher", "Composition",
            "MainWindowCompositionRoot.cs"));
        var launcherProject = File.ReadAllText(Path.Combine(
            repoRoot, "src", "AccessLauncher",
            "AccessLauncher.csproj"));
        Assert.DoesNotContain("FilesAppletRegistration", root);
        Assert.DoesNotContain("AccessLauncher.Applets.Files", launcherProject);
    }

    [Fact]
    public void Catalog_SixthIsWordProcessor()
    {
        var wordProcessor = SmallAppCatalog.All[5];
        Assert.Equal("Word Processor", wordProcessor.Name);
        Assert.Equal("WordProcessor.exe", wordProcessor.ExeName);
        Assert.Equal("Word Processor", wordProcessor.ShortcutName);

        var version = new Version(0, 20, 22);
        Assert.Equal("Word-Processor-v0.20.22-win-x64.zip",
            wordProcessor.AssetName(version));
        Assert.Equal(
            "https://github.com/BeyondSight22/access-launcher/" +
            "releases/download/v0.20.22/Word-Processor-v0.20.22-win-x64.zip",
            wordProcessor.DownloadUrl(version));

        var localAppData = Path.Combine("C:", "Users", "Kenneth",
            "AppData", "Local");
        Assert.Equal(
            Path.Combine(localAppData, "Programs",
                "Network Launcher Small Apps", "Word Processor"),
            wordProcessor.InstallDirectory(localAppData));
        Assert.EndsWith("WordProcessor.exe",
            wordProcessor.ExePath(localAppData));
        Assert.EndsWith("Word Processor.lnk",
            wordProcessor.DesktopShortcutPath(
                Path.Combine("C:", "Users", "Kenneth", "Desktop")));
    }

    [Fact]
    public void StandaloneWordProcessorProject_Exists()
    {
        var repoRoot = FindRepositoryRoot();
        var project = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.WordProcessor",
            "NetworkLauncher.WordProcessor.csproj"));
        var window = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.WordProcessor",
            "MainWindow.xaml"));
        var code = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.WordProcessor",
            "MainWindow.xaml.cs"));
        var app = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.WordProcessor",
            "App.xaml.cs"));

        Assert.Contains("<AssemblyName>WordProcessor</AssemblyName>", project);
        Assert.Contains("<PublishSingleFile>false</PublishSingleFile>", project);
        Assert.Contains("DocumentFormat.OpenXml", project);
        Assert.Contains("Title=\"Word Processor\"", window);
        Assert.Contains("SpellCheck.IsEnabled", window);
        Assert.Contains("DocxConverter", code);
        Assert.Contains("CheckSpelling", code);
        Assert.Contains("word-processor-crash.log", app);
    }

    [Fact]
    public void WordProcessorText_CountsAndFinds()
    {
        Assert.Equal(0, WordProcessorText.CountWords("  "));
        Assert.Equal(3, WordProcessorText.CountWords("one two\nthree"));
        Assert.Equal(4, WordProcessorText.FindNext(
            "cat dog cat", "DOG", 0));
        Assert.Equal(8, WordProcessorText.FindNext(
            "cat dog cat", "cat", 1));
        Assert.Equal(0, WordProcessorText.FindNext(
            "cat dog cat", "cat", 9));
        Assert.Equal(-1, WordProcessorText.FindNext(
            "cat dog", "fish", 0));
    }

    [Fact]
    public void Catalog_SeventhIsMediaPlayer()
    {
        var mediaPlayer = SmallAppCatalog.All[6];
        Assert.Equal("Media Player", mediaPlayer.Name);
        Assert.Equal("MediaPlayer.exe", mediaPlayer.ExeName);
        var version = new Version(0, 20, 22);
        Assert.Equal("Media-Player-v0.20.22-win-x64.zip",
            mediaPlayer.AssetName(version));
        Assert.Equal(
            "https://github.com/BeyondSight22/access-launcher/" +
            "releases/download/v0.20.22/Media-Player-v0.20.22-win-x64.zip",
            mediaPlayer.DownloadUrl(version));
    }

    [Fact]
    public void StandaloneMediaPlayerProject_ExistsAndReusesModule()
    {
        var repoRoot = FindRepositoryRoot();
        var project = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.MediaPlayer",
            "NetworkLauncher.MediaPlayer.csproj"));
        var code = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.MediaPlayer",
            "MainWindow.xaml.cs"));
        var app = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.MediaPlayer",
            "App.xaml.cs"));
        Assert.Contains("<AssemblyName>MediaPlayer</AssemblyName>", project);
        Assert.Contains("<PublishSingleFile>false</PublishSingleFile>", project);
        Assert.Contains("AccessLauncher.Applets.MediaPlayer", project);
        Assert.Contains("MediaPlayerModule", code);
        Assert.Contains("media-player-crash.log", app);
    }

    [Fact]
    public void MidiPlayer_IsRemoved()
    {
        // Kenneth corrected himself 2026-12-27: MIDI Player
        // goes, Media Player stays.
        var repoRoot = FindRepositoryRoot();
        Assert.False(Directory.Exists(Path.Combine(
            repoRoot, "src", "AccessLauncher.Applets.MidiPlayer")));
        var contracts = File.ReadAllText(Path.Combine(
            repoRoot, "src", "AccessLauncher.Shell",
            "AppletContracts.cs"));
        Assert.DoesNotContain("MidiPlayer", contracts);
    }
}
