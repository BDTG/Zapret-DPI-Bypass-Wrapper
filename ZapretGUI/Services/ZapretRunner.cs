using System;
using System.Diagnostics;
using System.IO;

namespace ZapretGUI.Services;

public class ZapretRunner
{
    private Process? _process;
    public string LastError { get; private set; } = string.Empty;

    public event Action<string>? OnLogMessage;
    public event Action? OnProcessExited;

    public bool Start(string executablePath, string arguments)
    {
        try
        {
            if (!File.Exists(executablePath))
            {
                LastError = $"Tệp thực thi không tồn tại: {Path.GetFullPath(executablePath)}";
                return false;
            }

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = Path.GetFullPath(executablePath),
                Arguments = arguments,
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(executablePath)) ?? string.Empty
            };

            _process = new Process();
            _process.StartInfo = startInfo;
            _process.EnableRaisingEvents = true;

            _process.Exited += (sender, args) =>
            {
                OnProcessExited?.Invoke();
            };

            bool started = _process.Start();

            return started;
        }
        catch (System.ComponentModel.Win32Exception w32ex)
        {
            LastError = $"Win32 Error ({w32ex.NativeErrorCode}): {w32ex.Message}\nFile: {Path.GetFullPath(executablePath)}";
            return false;
        }
        catch (Exception ex)
        {
            LastError = $"{ex.GetType().Name}: {ex.Message}";
            return false;
        }
    }

    public void Stop()
    {
        try
        {
            if (_process != null)
            {
                int pid = _process.Id;
                bool hasExited = false;
                try { hasExited = _process.HasExited; } catch { }

                if (!hasExited)
                {
                    try
                    {
                        _process.Kill(true);
                    }
                    catch
                    {
                        // Process elevated → dùng taskkill elevated (fire-and-forget, không chặn UI)
                        try
                        {
                            var killInfo = new ProcessStartInfo
                            {
                                FileName = "taskkill",
                                Arguments = $"/F /PID {pid} /T",
                                UseShellExecute = true,
                                Verb = "runas",
                                WindowStyle = ProcessWindowStyle.Hidden
                            };
                            Process.Start(killInfo);
                        }
                        catch { }
                    }
                }
                try { _process.Dispose(); } catch { }
                _process = null;
            }
        }
        catch { }
    }
}
