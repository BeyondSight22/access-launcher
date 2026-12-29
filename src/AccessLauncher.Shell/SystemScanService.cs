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
//
// Dominic's follow-up (2026-12-29): once the permission
// prompt is accepted, a separate progress window with a
// progress bar opens (percent read from SFC's output file
// as it grows; only a few milestones are announced, so
// NVDA is not chattered at). When the scan finishes, a
// dialog shows the plain-words result and the full final
// SFC output, arrow-readable; an error gets an error
// dialog instead.
internal sealed class SystemScanService
{
    private readonly Action<string> _announce;
    private int _running;
    private DateTime _startedAt;
    private SystemScanProgressWindow? _progressWindow;
    private int _lastMilestone;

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
        _lastMilestone = 0;
        AnnounceOnUiThread(
            "Starting system scan. Windows will ask for " +
            "permission; say Yes to let it run. A progress " +
            "window opens once permission is given. The scan " +
            "can take many minutes; a dialog with the final " +
            "report appears when it finishes.");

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
            // Process.Start returns only after the Windows
            // permission prompt is accepted, so the progress
            // window opens exactly when Dominic asked for it.
            ShowProgressWindow();
            while (!process.HasExited)
            {
                UpdateProgress(ReadOutputShared(outputPath));
                Thread.Sleep(2000);
            }

            process.WaitForExit();
            var output = ReadOutputShared(outputPath);
            SaveReport(output);
            var summary =
                SystemScanResult.Interpret(output, process.ExitCode);
            AnnounceOnUiThread(summary);
            ShowFinalDialog(
                summary, output,
                SystemScanResult.IsFailure(output, process.ExitCode));
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            // 1223: the user said No at the Windows
            // permission prompt. That is a choice, not an
            // error to scold about.
            const string cancelled =
                "System scan cancelled. Windows permission was " +
                "not given, so the scan did not run.";
            AnnounceOnUiThread(cancelled);
            ShowFinalDialog(cancelled, string.Empty, isError: true);
        }
        catch (Exception ex)
        {
            var failed = "System scan could not run. " + ex.Message;
            AnnounceOnUiThread(failed);
            ShowFinalDialog(failed, string.Empty, isError: true);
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

    // SFC's output file is still being written by the
    // elevated command window; read it shared so progress
    // can be seen without disturbing the writer.
    private static string ReadOutputShared(string outputPath)
    {
        try
        {
            if (!File.Exists(outputPath)) return string.Empty;
            using var stream = new FileStream(
                outputPath, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch
        {
            return string.Empty;
        }
    }

    private void ShowProgressWindow()
    {
        OnUiThread(() =>
        {
            _progressWindow = new SystemScanProgressWindow();
            if (Application.Current?.MainWindow is { } owner)
            {
                _progressWindow.Owner = owner;
            }

            _progressWindow.Closed += (_, _) => _progressWindow = null;
            _progressWindow.Show();
            _progressWindow.Activate();
        });
    }

    private void UpdateProgress(string outputSoFar)
    {
        var percent = SystemScanResult.ParseProgressPercent(outputSoFar);
        // Restrained NVDA progress: speak only the quarter
        // milestones, never every percent.
        if (percent is { } value)
        {
            foreach (var milestone in new[] { 25, 50, 75, 90 })
            {
                if (value >= milestone && _lastMilestone < milestone)
                {
                    _lastMilestone = milestone;
                    AnnounceOnUiThread(
                        $"System scan {milestone} percent complete.");
                }
            }
        }

        var elapsed = DateTime.Now - _startedAt;
        OnUiThread(() => _progressWindow?.UpdateProgress(percent, elapsed));
    }

    private void ShowFinalDialog(
        string summary, string fullOutput, bool isError)
    {
        OnUiThread(() =>
        {
            _progressWindow?.Close();
            _progressWindow = null;
            SystemScanProgressWindow.ShowReportDialog(
                summary, fullOutput, isError);
        });
    }

    private static void OnUiThread(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        if (dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            dispatcher.BeginInvoke(action);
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
