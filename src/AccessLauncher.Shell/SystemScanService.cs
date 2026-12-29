using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace AccessLauncher;

// Runs Dominic Wysokinski's system scan (2026-12-29):
// Windows' built-in SFC (sfc /scannow), silently in the
// background, result announced when it finishes.
//
// SFC needs administrator permission, so it runs elevated:
// Windows shows its permission prompt (UAC) first. An
// elevated process cannot hand its output back through a
// pipe, so a hidden command window runs SFC with its
// output written to a file, and the result is read from
// that file when SFC exits. The launcher stays responsive
// the whole time; pressing Enter on System scan again
// while one runs says how long it has been going instead
// of starting a second scan.
internal sealed class SystemScanService
{
    private readonly Action<string> _announce;
    private int _running;
    private DateTime _startedAt;

    public SystemScanService(Action<string> announce)
    {
        _announce = announce ?? throw new ArgumentNullException(nameof(announce));
    }

    public void Start()
    {
        if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
        {
            var minutes = (int)(DateTime.Now - _startedAt).TotalMinutes;
            AnnounceOnUiThread(minutes < 1
                ? "A system scan is already running. It can take " +
                  "many minutes. The result will be announced " +
                  "when it finishes."
                : $"A system scan is already running, about " +
                  $"{minutes} minute{(minutes == 1 ? "" : "s")} so " +
                  "far. The result will be announced when it finishes.");
            return;
        }

        _startedAt = DateTime.Now;
        AnnounceOnUiThread(
            "Starting system scan. Windows will ask for " +
            "permission; say Yes to let it run. The scan runs " +
            "quietly in the background and can take many " +
            "minutes. You can keep using the launcher; the " +
            "result will be announced when it finishes.");

        _ = Task.Run(RunScan);
    }

    private void RunScan()
    {
        var outputPath = Path.Combine(
            Path.GetTempPath(),
            $"network-launcher-sfc-{Guid.NewGuid():N}.txt");
        try
        {
            // Hidden elevated command window: SFC writes its
            // output to the file, nothing shows on screen.
            var startInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments =
                    $"/c sfc /scannow > \"{outputPath}\" 2>&1",
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException(
                    "Windows did not start the scan.");
            process.WaitForExit();

            var output = File.Exists(outputPath)
                ? File.ReadAllText(outputPath)
                : string.Empty;
            SaveReport(output);
            AnnounceOnUiThread(
                SystemScanResult.Interpret(output, process.ExitCode));
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            // 1223: the user said No at the Windows
            // permission prompt. That is a choice, not an
            // error to scold about.
            AnnounceOnUiThread(
                "System scan cancelled. Windows permission was " +
                "not given, so the scan did not run.");
        }
        catch (Exception ex)
        {
            AnnounceOnUiThread(
                "System scan could not run. " + ex.Message);
        }
        finally
        {
            try
            {
                if (File.Exists(outputPath))
                {
                    File.Delete(outputPath);
                }
            }
            catch
            {
                // A leftover temp file is harmless.
            }

            Interlocked.Exchange(ref _running, 0);
        }
    }

    // The full SFC output, kept where Kenneth's other app
    // data lives, so the plain-words result never hides
    // what Windows actually said.
    private static void SaveReport(string output)
    {
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.MyDocuments),
                "BrailleMER files", "System Utilities");
            Directory.CreateDirectory(folder);
            File.WriteAllText(
                Path.Combine(folder, "Last system scan.txt"),
                $"System scan, {DateTime.Now:f}" +
                Environment.NewLine + Environment.NewLine + output);
        }
        catch
        {
            // The announced result matters more than the copy.
        }
    }

    // Announcements touch the status text, so they must
    // land on the UI thread even though the scan finishes
    // on a background one.
    private void AnnounceOnUiThread(string message)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            _announce(message);
        }
        else
        {
            dispatcher.BeginInvoke(() => _announce(message));
        }
    }
}
