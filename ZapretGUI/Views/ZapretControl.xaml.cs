using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;

namespace ZapretGUI.Views;

public partial class ZapretControl : UserControl
{
    private ZapretGUI.Services.ZapretRunner? _runner;
    private readonly ZapretGUI.Services.ProfileManager _profileManager = new();
    private string _currentNetwork = "Ethernet";

    public ZapretControl()
    {
        InitializeComponent();
        this.Loaded += ZapretControl_Loaded;
    }

    private void ZapretControl_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateCommandPreview();
        _currentNetwork = ZapretGUI.Services.ProfileManager.GetCurrentNetworkName();
        CurrentNetworkText.Text = _currentNetwork;
        RefreshProfileList();
    }

    private void Configuration_Changed(object sender, RoutedEventArgs e)
    {
        if (this.IsLoaded)
        {
            UpdateCommandPreview();
        }
    }

    private string BuildArguments()
    {
        var config = new ZapretGUI.Models.ZapretConfig
        {
            ExecutablePath = ExecutablePathTextBox.Text.Trim(),
            UdpPorts = UdpPortsTextBox.Text.Trim(),
            TcpPorts = TcpPortsTextBox.Text.Trim(),
            FilterIpv4 = Ipv4CheckBox.IsChecked ?? false,
            FilterIpv6 = Ipv6CheckBox.IsChecked ?? false,
            EnableFakeUdp = UdpFakeCheckBox.IsChecked ?? false,
            EnableAutoHostlist = HostlistCheckBox.IsChecked ?? false
        };

        return config.GenerateArguments();
    }

    private void UpdateCommandPreview()
    {
        if (CommandPreviewTextBox != null)
        {
            CommandPreviewTextBox.Text = ExecutablePathTextBox.Text.Trim() + " " + BuildArguments();
        }
    }

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        string exePath = ExecutablePathTextBox.Text.Trim();
        if (!File.Exists(exePath))
        {
            MessageBox.Show($"Không tìm thấy tệp thực thi winws.exe tại:\n{exePath}\n\nVui lòng cài đặt Zapret Binaries hoặc sửa lại đường dẫn.", "Lỗi Đường Dẫn", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // Use CommandPreview text (which may contain user-applied blockcheck strategy)
        string fullCommand = CommandPreviewTextBox.Text.Trim();
        string args;
        if (fullCommand.StartsWith(exePath))
        {
            args = fullCommand.Substring(exePath.Length).Trim();
        }
        else
        {
            args = BuildArguments();
        }
        
        _runner = new ZapretGUI.Services.ZapretRunner();

        _runner.OnProcessExited += () =>
        {
            Dispatcher.BeginInvoke(() => SetUIState(false));
        };

        bool success = _runner.Start(exePath, args);
        if (success)
        {
            SetUIState(true);
        }
        else
        {
            MessageBox.Show($"Không thể khởi chạy tiến trình winws:\n\n{_runner.LastError}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void StopButton_Click(object sender, RoutedEventArgs e)
    {
        if (_runner != null)
        {
            _runner.Stop();
            SetUIState(false);
        }
    }

    private void SetUIState(bool isRunning)
    {
        StartButton.IsEnabled = !isRunning;
        StopButton.IsEnabled = isRunning;
        ExecutablePathTextBox.IsEnabled = !isRunning;
        UdpPortsTextBox.IsEnabled = !isRunning;
        TcpPortsTextBox.IsEnabled = !isRunning;
        Ipv4CheckBox.IsEnabled = !isRunning;
        Ipv6CheckBox.IsEnabled = !isRunning;
        UdpFakeCheckBox.IsEnabled = !isRunning;
        HostlistCheckBox.IsEnabled = !isRunning;

        if (isRunning)
        {
            StatusIndicator.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981")); // Green
            StatusText.Text = "Đang chạy (Running)";
        }
        else
        {
            StatusIndicator.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444")); // Red
            StatusText.Text = "Đã dừng (Stopped)";
        }
    }

    private void LockUIForBlockcheck(bool isLocked)
    {
        // Khóa hoặc mở khóa toàn bộ UserControl
        this.IsEnabled = !isLocked;
    }

    private System.Windows.Threading.DispatcherTimer? _blockcheckPollTimer;

    private void RunBlockcheckButton_Click(object sender, RoutedEventArgs e)
    {
        // Nếu đang chạy bypass (winws), tự động dừng trước khi blockcheck
        if (_runner != null)
        {
            _runner.Stop();
            _runner = null;
            SetUIState(false);
        }

        string[] searchPaths = new[] 
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "zapret-win-bundle"),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "zapret-win-bundle"),
            Path.Combine(Environment.CurrentDirectory, "zapret-win-bundle")
        };

        string bundlePath = string.Empty;
        foreach (var path in searchPaths)
        {
            if (Directory.Exists(path))
            {
                bundlePath = Path.GetFullPath(path);
                break;
            }
        }

        if (string.IsNullOrEmpty(bundlePath))
        {
            MessageBox.Show("Không tìm thấy thư mục zapret-win-bundle.\n\nVui lòng đảm bảo bạn đã tải zapret-win-bundle.", "Lỗi Đường Dẫn", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        string bashPath = Path.Combine(bundlePath, "cygwin", "bin", "bash.exe");
        string cygpathExe = Path.Combine(bundlePath, "cygwin", "bin", "cygpath.exe");
        string blockcheckShPath = Path.Combine(bundlePath, "blockcheck", "zapret", "blockcheck.sh");

        if (!File.Exists(bashPath) || !File.Exists(blockcheckShPath))
        {
            MessageBox.Show("Lỗi: Không tìm thấy bash.exe hoặc blockcheck.sh trong bộ công cụ.", "Lỗi File", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        try
        {
            // Resolve cygwin paths
            string cygScriptPath = RunCygpath(cygpathExe, blockcheckShPath);
            string zapretBase = cygScriptPath.Replace("/blockcheck.sh", "");

            string nativeWinws = Path.Combine(bundlePath, "zapret-winws", "winws.exe");
            if (!File.Exists(nativeWinws))
                nativeWinws = Path.Combine(bundlePath, "blockcheck", "zapret", "nfq", "winws.exe");
            string cygWinwsPath = RunCygpath(cygpathExe, nativeWinws);

            // Prepare environment vars
            string domain = BlockcheckDomainTextBox.Text.Trim();
            bool useIpv4 = BlockcheckIpv4CheckBox.IsChecked ?? true;
            bool useIpv6 = BlockcheckIpv6CheckBox.IsChecked ?? false;

            string cygwinBinPath = Path.Combine(bundlePath, "cygwin", "bin");
            string setEnvLines = $"set \"PATH={cygwinBinPath};%PATH%\"\n";
            setEnvLines += $"set \"BATCH=1\"\nset \"WINWS={cygWinwsPath}\"\n";
            setEnvLines += $"set \"MDIG={zapretBase}/mdig/mdig.exe\"\nset \"TPWS={zapretBase}/tpws/tpws.exe\"\n";
            if (!string.IsNullOrEmpty(domain))
                setEnvLines += $"set \"DOMAINS={domain}\"\n";
            if (!useIpv4 && useIpv6)
                setEnvLines += "set \"IPV=6\"\n";
            else if (useIpv4 && !useIpv6)
                setEnvLines += "set \"IPV=4\"\n";

            // Create log directory and file path
            string logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
            if (!Directory.Exists(logDir)) Directory.CreateDirectory(logDir);

            // Clean up old logs (keep 5)
            foreach (var old in new DirectoryInfo(logDir).GetFiles("blockcheck_*.txt").OrderByDescending(f => f.CreationTime).Skip(4))
            { try { old.Delete(); } catch { } }

            string logFile = Path.Combine(logDir, $"blockcheck_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
            string sentinelFile = logFile + ".running";
            File.WriteAllText(sentinelFile, "running");

            // Build batch: show CMD with live output + also tee to log file
            string batchFile = Path.Combine(Path.GetTempPath(), $"zapret_blockcheck_{Guid.NewGuid():N}.cmd");
            string batchContent = 
                $"@echo off\r\n" +
                $"title Zapret Blockcheck - Đang dò tìm...\r\n" +
                $"color 0A\r\n" +
                $"echo ============================================\r\n" +
                $"echo   ZAPRET BLOCKCHECK - DÒ TÌM CẤU HÌNH DPI\r\n" +
                $"echo   Log sẽ được lưu tại: {logFile}\r\n" +
                $"echo ============================================\r\n" +
                $"echo.\r\n" +
                $"{setEnvLines}\r\n" +
                $"\"{bashPath}\" -l -c \"'{cygScriptPath}' 2>&1 | tee '{logFile.Replace("\\", "/")}'\" \r\n" +
                $"echo.\r\n" +
                $"echo ============================================\r\n" +
                $"echo   BLOCKCHECK HOÀN TẤT! Cửa sổ này sẽ tự đóng sau 5 giây.\r\n" +
                $"echo ============================================\r\n" +
                $"del \"{sentinelFile}\" 2>nul\r\n" +
                $"timeout /t 5 /nobreak >nul\r\n" +
                $"del \"%~f0\" 2>nul\r\n";
            File.WriteAllText(batchFile, batchContent);

            // Launch VISIBLE CMD with UAC elevation
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = batchFile,
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = Path.GetDirectoryName(blockcheckShPath) ?? string.Empty
            };

            var cmdProcess = Process.Start(startInfo);

            LockUIForBlockcheck(true);

            // Lightweight timer: check sentinel file AND cmd process
            _blockcheckPollTimer = new System.Windows.Threading.DispatcherTimer();
            _blockcheckPollTimer.Interval = TimeSpan.FromSeconds(3);
            string capturedSentinel = sentinelFile;
            string capturedLogFile = logFile;
            _blockcheckPollTimer.Tick += (s, args) =>
            {
                bool sentinelGone = !File.Exists(capturedSentinel);
                bool processGone = cmdProcess == null || cmdProcess.HasExited;

                if (sentinelGone || processGone)
                {
                    _blockcheckPollTimer?.Stop();
                    _blockcheckPollTimer = null;

                    // Dọn dẹp sentinel nếu CMD bị đóng thủ công
                    try { if (File.Exists(capturedSentinel)) File.Delete(capturedSentinel); } catch { }

                    LockUIForBlockcheck(false);

                    // Auto-parse SUMMARY and populate strategy ComboBox
                    if (File.Exists(capturedLogFile))
                    {
                        ParseAndShowStrategies(capturedLogFile);
                    }
                }
            };
            _blockcheckPollTimer.Start();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            LockUIForBlockcheck(false);
        }
        catch (Exception ex)
        {
            LockUIForBlockcheck(false);
            MessageBox.Show($"Không thể khởi chạy Blockcheck: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string RunCygpath(string cygpathExe, string windowsPath)
    {
        var proc = new Process();
        proc.StartInfo.FileName = cygpathExe;
        proc.StartInfo.Arguments = $"-C OEM -a -u \"{windowsPath}\"";
        proc.StartInfo.UseShellExecute = false;
        proc.StartInfo.RedirectStandardOutput = true;
        proc.StartInfo.CreateNoWindow = true;
        proc.Start();
        string result = proc.StandardOutput.ReadToEnd().Trim();
        proc.WaitForExit();
        return result;
    }

    private void ParseAndShowStrategies(string logFilePath)
    {
        try
        {
            if (!File.Exists(logFilePath)) return;
            string content = File.ReadAllText(logFilePath);
            
            int summaryIdx = content.IndexOf("* SUMMARY");
            if (summaryIdx < 0) return;

            var strategies = new List<string>();
            foreach (var rawLine in content.Substring(summaryIdx).Split('\n'))
            {
                string line = rawLine.Trim().TrimEnd('\r');
                if (!line.Contains(": winws ")) continue;
                if (line.Contains("working without bypass") || line.Contains("test aborted")) continue;
                
                int winwsIdx = line.IndexOf(": winws ");
                if (winwsIdx < 0) continue;
                
                string args = line.Substring(winwsIdx + 8).Trim();
                string testType = line.Substring(0, winwsIdx).Trim();
                
                string label = testType.Contains("http3") ? $"[HTTP3/QUIC] {args}" :
                               testType.Contains("https") ? $"[HTTPS] {args}" :
                               $"[HTTP] {args}";
                strategies.Add(label);
            }

            if (strategies.Count > 0)
            {
                StrategyComboBox.ItemsSource = strategies;
                StrategyComboBox.SelectedIndex = 0;
                StrategyPanel.Visibility = Visibility.Visible;
            }
            else
            {
                MessageBox.Show("Không tìm thấy chiến lược bypass nào trong file log SUMMARY.", "Kết quả Blockcheck", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch { }
    }

    private void ApplyStrategyButton_Click(object sender, RoutedEventArgs e)
    {
        if (StrategyComboBox.SelectedItem is not string selected) return;

        string rawArgs = Regex.Replace(selected, @"^\[(HTTPS|HTTP3/QUIC|HTTP)\]\s*", "");
        CommandPreviewTextBox.Text = ExecutablePathTextBox.Text.Trim() + " " + rawArgs;

        // Lưu profile với domain + mạng hiện tại
        string domain = BlockcheckDomainTextBox.Text.Trim();
        if (!string.IsNullOrEmpty(domain))
        {
            var profile = new ZapretGUI.Models.DomainProfile
            {
                Domain = domain,
                NetworkName = _currentNetwork,
                Strategy = selected,
                RawArgs = rawArgs,
                ScannedAt = DateTime.Now
            };
            _profileManager.SaveProfile(profile);
            RefreshProfileList();
            MessageBox.Show($"Đã áp dụng và lưu profile:\n\nDomain: {domain}\nMạng: {_currentNetwork}\nChiến lược: {rawArgs}\n\nBấm \"Khởi chạy (Start)\" để chạy.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show($"Đã áp dụng chiến lược.\n(Không lưu profile vì chưa nhập domain)", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void ImportLogButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Chọn file log Blockcheck",
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            InitialDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs")
        };

        if (dialog.ShowDialog() == true)
        {
            ParseAndShowStrategies(dialog.FileName);
        }
    }

    private void LoadProfileButton_Click(object sender, RoutedEventArgs e)
    {
        if (ProfileComboBox.SelectedItem is not string selectedText) return;

        // Format: "domain — [TYPE] args..."
        var profiles = _profileManager.GetProfilesForNetwork(_currentNetwork);
        int idx = ProfileComboBox.SelectedIndex;
        if (idx < 0 || idx >= profiles.Count) return;

        var profile = profiles[idx];
        CommandPreviewTextBox.Text = ExecutablePathTextBox.Text.Trim() + " " + profile.RawArgs;
        BlockcheckDomainTextBox.Text = profile.Domain;

        MessageBox.Show($"Đã load profile:\n\nDomain: {profile.Domain}\nChiến lược: {profile.RawArgs}\n\nBấm \"Khởi chạy (Start)\" để chạy.", "Load Profile", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void DeleteProfileButton_Click(object sender, RoutedEventArgs e)
    {
        var profiles = _profileManager.GetProfilesForNetwork(_currentNetwork);
        int idx = ProfileComboBox.SelectedIndex;
        if (idx < 0 || idx >= profiles.Count) return;

        var profile = profiles[idx];
        var result = MessageBox.Show($"Xóa profile cho \"{profile.Domain}\" trên mạng \"{profile.NetworkName}\"?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result == MessageBoxResult.Yes)
        {
            _profileManager.DeleteProfile(profile);
            RefreshProfileList();
        }
    }

    private void RefreshProfileList()
    {
        var profiles = _profileManager.GetProfilesForNetwork(_currentNetwork);
        var items = profiles.Select(p => $"{p.Domain} — {p.Strategy}").ToList();
        ProfileComboBox.ItemsSource = items;
        if (items.Count > 0)
            ProfileComboBox.SelectedIndex = 0;
    }
}
