using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Xml;
using Microsoft.Win32;

namespace OmniCore
{
    public class Program
    {
        private static bool _isDebugMode = false;
        private static string _appDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "OmniCore");
        private static string _configDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OmniCore");
        private static string _logFile = "";
        private static string _serial = "UNKNOWN-PC";
        private static int _healthScore = 100;
        private static List<string> _consoleHistory = new List<string>();
        private static List<string> _errorLog = new List<string>();
        private static string _sysInfoText = "";

        // UI Elements
        private static Window _window;
        private static TextBlock _txtHealth, _txtSysInfo;
        private static Button _btnNavMaintenance, _btnNavNoc, _btnExecute, _btnAddTarget, _btnStartPing, _btnAiContext;
        private static Grid _gridMaintenance, _gridNoc;
        private static CheckBox _chkTask1, _chkTask2, _chkTask3, _chkTask4, _chkTask5, _chkTask6, _chkTask7, _chkTask8, _chkTask9;
        private static TextBox _txtConsole, _txtTarget;
        private static ProgressBar _progBar;
        private static ListView _lvNoc;

        private static ObservableCollection<NocTarget> _nocTargets = new ObservableCollection<NocTarget>();

        [STAThread]
        public static void Main(string[] args)
        {
            if (args.Contains("-DebugMode", StringComparer.OrdinalIgnoreCase))
                _isDebugMode = true;

            if (!IsAdministrator())
            {
                MessageBox.Show("OmniCore requires Administrator privileges. Restarting elevated...", "Elevation Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                RelaunchAsAdmin(args);
                return;
            }

            InitializeEnvironment();
            RunWpfApp();
        }

        private static bool IsAdministrator()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        private static void RelaunchAsAdmin(string[] args)
        {
            ProcessStartInfo proc = new ProcessStartInfo
            {
                UseShellExecute = true,
                WorkingDirectory = Environment.CurrentDirectory,
                FileName = Process.GetCurrentProcess().MainModule.FileName,
                Verb = "runas",
                Arguments = string.Join(" ", args)
            };
            try { Process.Start(proc); } catch { /* User cancelled UAC */ }
            Environment.Exit(0);
        }

        private static void InitializeEnvironment()
        {
            Directory.CreateDirectory(_appDir);
            Directory.CreateDirectory(_configDir);
            Directory.CreateDirectory(Path.Combine(_appDir, "Logs"));

            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BIOS"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        _serial = obj["SerialNumber"]?.ToString() ?? "UNKNOWN-PC";
                        break;
                    }
                }
            }
            catch { }

            _logFile = Path.Combine(_appDir, "Logs", $"{_serial}-OmniCore.log");

            string osCaption = "Unknown OS";
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Caption FROM Win32_OperatingSystem"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        osCaption = obj["Caption"]?.ToString();
                        break;
                    }
                }
            }
            catch { }

            string ip = "Unknown IP";
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if ((ni.Name.Contains("Wi-Fi") || ni.Name.Contains("Ethernet")) && ni.OperationalStatus == OperationalStatus.Up)
                    {
                        var ipProps = ni.GetIPProperties().UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                        if (ipProps != null) { ip = ipProps.Address.ToString(); break; }
                    }
                }
            }
            catch { }

            _sysInfoText = $"OS: {osCaption}\nSerial: {_serial}\nIP: {ip}";
        }

        private static void RunWpfApp()
        {
            Application app = new Application();
            
            string xaml = @"
            <Window xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
                    Title=""OmniCore | Enterprise Command Center (C# Edition)"" Height=""700"" Width=""1050""
                    Background=""#1E1E1E"" Foreground=""#E0E0E0"" WindowStartupLocation=""CenterScreen""
                    FontFamily=""Segoe UI"">
                <Window.Resources>
                    <Style TargetType=""Button"">
                        <Setter Property=""Background"" Value=""#333337""/>
                        <Setter Property=""Foreground"" Value=""White""/>
                        <Setter Property=""Padding"" Value=""10,5""/>
                        <Setter Property=""BorderThickness"" Value=""0""/>
                        <Setter Property=""Cursor"" Value=""Hand""/>
                        <Setter Property=""Margin"" Value=""0,5,0,5""/>
                    </Style>
                    <Style TargetType=""TextBlock"">
                        <Setter Property=""Foreground"" Value=""#E0E0E0""/>
                    </Style>
                </Window.Resources>
                <Grid>
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width=""220""/>
                        <ColumnDefinition Width=""*""/>
                    </Grid.ColumnDefinitions>
                    <Border Grid.Column=""0"" Background=""#252526"" BorderBrush=""#3E3E42"" BorderThickness=""0,0,1,0"">
                        <StackPanel Margin=""15"">
                            <TextBlock Text=""OMNICORE"" FontSize=""24"" FontWeight=""Bold"" Foreground=""#007ACC"" Margin=""0,0,0,20""/>
                            <TextBlock x:Name=""TxtHealth"" Text=""Health Score: CALC..."" FontSize=""14"" FontWeight=""SemiBold"" Margin=""0,0,0,20"" Foreground=""#28A745""/>
                            <Button x:Name=""BtnNavMaintenance"" Content=""Maintenance Suite"" Height=""40"" HorizontalAlignment=""Stretch""/>
                            <Button x:Name=""BtnNavNoc"" Content=""NOC Dashboard"" Height=""40"" HorizontalAlignment=""Stretch""/>
                            <TextBlock Text=""System Info (Dbl-Click to Copy)"" FontSize=""11"" Foreground=""#858585"" Margin=""0,30,0,5""/>
                            <TextBox x:Name=""TxtSysInfo"" Background=""Transparent"" Foreground=""#A9A9A9"" BorderThickness=""0"" 
                                     TextWrapping=""Wrap"" IsReadOnly=""True"" Cursor=""Hand"" ToolTip=""Double-click to copy context""/>
                            <Button x:Name=""BtnAiContext"" Content=""AI Debug Context (Copy)"" Height=""40"" Margin=""0,20,0,0"" 
                                    Background=""#68217A"" Visibility=""Collapsed""/>
                        </StackPanel>
                    </Border>
                    <Grid Grid.Column=""1"" Margin=""20"">
                        <Grid x:Name=""GridMaintenance"" Visibility=""Visible"">
                            <Grid.RowDefinitions>
                                <RowDefinition Height=""Auto""/>
                                <RowDefinition Height=""Auto""/>
                                <RowDefinition Height=""*""/>
                                <RowDefinition Height=""Auto""/>
                            </Grid.RowDefinitions>
                            <TextBlock Text=""Automated Remediation Sequence"" FontSize=""20"" FontWeight=""SemiBold"" Margin=""0,0,0,15""/>
                            <WrapPanel Grid.Row=""1"" Margin=""0,0,0,15"">
                                <CheckBox x:Name=""ChkTask1"" Content=""1. Windows Update Purge"" IsChecked=""True"" Foreground=""White"" Width=""220"" Margin=""0,5""/>
                                <CheckBox x:Name=""ChkTask2"" Content=""2. Winget Global Sync"" IsChecked=""False"" Foreground=""White"" Width=""220"" Margin=""0,5""/>
                                <CheckBox x:Name=""ChkTask3"" Content=""3. Storage Scrubber (Temp/Cache)"" IsChecked=""True"" Foreground=""White"" Width=""220"" Margin=""0,5""/>
                                <CheckBox x:Name=""ChkTask4"" Content=""4. Omni-Disk Cleanup (Sagerun)"" IsChecked=""True"" Foreground=""White"" Width=""220"" Margin=""0,5""/>
                                <CheckBox x:Name=""ChkTask5"" Content=""5. Component Integrity (DISM/SFC)"" IsChecked=""True"" Foreground=""White"" Width=""220"" Margin=""0,5""/>
                                <CheckBox x:Name=""ChkTask6"" Content=""6. Network Stack Reset"" IsChecked=""False"" Foreground=""White"" Width=""220"" Margin=""0,5""/>
                                <CheckBox x:Name=""ChkTask7"" Content=""7. Print Spooler Recovery"" IsChecked=""False"" Foreground=""White"" Width=""220"" Margin=""0,5""/>
                                <CheckBox x:Name=""ChkTask8"" Content=""8. Intelligent Optimization"" IsChecked=""True"" Foreground=""White"" Width=""220"" Margin=""0,5""/>
                                <CheckBox x:Name=""ChkTask9"" Content=""9. Anti-ARSO Reboot"" IsChecked=""False"" Foreground=""#FF5E5E"" Width=""220"" Margin=""0,5""/>
                            </WrapPanel>
                            <Border Grid.Row=""2"" Background=""#1E1E1E"" BorderBrush=""#3E3E42"" BorderThickness=""1"">
                                <TextBox x:Name=""TxtConsole"" Background=""#0C0C0C"" Foreground=""#00FF00"" FontFamily=""Consolas"" 
                                         BorderThickness=""0"" IsReadOnly=""True"" TextWrapping=""Wrap"" VerticalScrollBarVisibility=""Auto"" 
                                         Text=""[OmniCore Terminal Initialized...]&#x0a;""/>
                            </Border>
                            <Grid Grid.Row=""3"" Margin=""0,15,0,0"">
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width=""*""/>
                                    <ColumnDefinition Width=""150""/>
                                </Grid.ColumnDefinitions>
                                <ProgressBar x:Name=""ProgBar"" Height=""10"" Minimum=""0"" Maximum=""100"" Margin=""0,0,15,0"" Foreground=""#007ACC"" Background=""#333337"" BorderThickness=""0""/>
                                <Button x:Name=""BtnExecute"" Grid.Column=""1"" Content=""ENGAGE SEQUENCE"" FontWeight=""Bold"" Background=""#007ACC""/>
                            </Grid>
                        </Grid>
                        <Grid x:Name=""GridNoc"" Visibility=""Collapsed"">
                            <Grid.RowDefinitions>
                                <RowDefinition Height=""Auto""/>
                                <RowDefinition Height=""*""/>
                            </Grid.RowDefinitions>
                            <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,15"">
                                <TextBlock Text=""NOC Dashboard"" FontSize=""20"" FontWeight=""SemiBold"" Margin=""0,0,15,0"" VerticalAlignment=""Center""/>
                                <TextBox x:Name=""TxtTarget"" Width=""200"" Height=""25"" VerticalContentAlignment=""Center"" Margin=""0,0,10,0""/>
                                <Button x:Name=""BtnAddTarget"" Content=""Add Target"" Width=""90""/>
                                <Button x:Name=""BtnStartPing"" Content=""Start Polling"" Width=""90"" Margin=""10,0,0,0"" Background=""#28A745""/>
                            </StackPanel>
                            <ListView x:Name=""LvNoc"" Grid.Row=""1"" Background=""#252526"" Foreground=""White"" BorderBrush=""#3E3E42"">
                                <ListView.View>
                                    <GridView>
                                        <GridViewColumn Header=""Hostname/IP"" Width=""200"" DisplayMemberBinding=""{Binding Host}""/>
                                        <GridViewColumn Header=""Status"" Width=""100"" DisplayMemberBinding=""{Binding Status}""/>
                                        <GridViewColumn Header=""Latency (ms)"" Width=""100"" DisplayMemberBinding=""{Binding Latency}""/>
                                    </GridView>
                                </ListView.View>
                            </ListView>
                        </Grid>
                    </Grid>
                </Grid>
            </Window>";

            StringReader stringReader = new StringReader(xaml);
            XmlReader xmlReader = XmlReader.Create(stringReader);
            _window = (Window)XamlReader.Load(xmlReader);

            MapControls();
            BindEvents();
            LoadState();

            _txtSysInfo.Text = _sysInfoText;
            if (_isDebugMode) _btnAiContext.Visibility = Visibility.Visible;

            _lvNoc.ItemsSource = _nocTargets;
            _nocTargets.Add(new NocTarget { Host = "8.8.8.8", Status = "Pending", Latency = "-" });
            _nocTargets.Add(new NocTarget { Host = "1.1.1.1", Status = "Pending", Latency = "-" });

            Task.Run(() => InvokePreFlightAnalysis());

            app.Run(_window);
        }

        private static void MapControls()
        {
            _txtHealth = (TextBlock)_window.FindName("TxtHealth");
            _txtSysInfo = (TextBlock)_window.FindName("TxtSysInfo");
            _btnNavMaintenance = (Button)_window.FindName("BtnNavMaintenance");
            _btnNavNoc = (Button)_window.FindName("BtnNavNoc");
            _gridMaintenance = (Grid)_window.FindName("GridMaintenance");
            _gridNoc = (Grid)_window.FindName("GridNoc");
            _chkTask1 = (CheckBox)_window.FindName("ChkTask1");
            _chkTask2 = (CheckBox)_window.FindName("ChkTask2");
            _chkTask3 = (CheckBox)_window.FindName("ChkTask3");
            _chkTask4 = (CheckBox)_window.FindName("ChkTask4");
            _chkTask5 = (CheckBox)_window.FindName("ChkTask5");
            _chkTask6 = (CheckBox)_window.FindName("ChkTask6");
            _chkTask7 = (CheckBox)_window.FindName("ChkTask7");
            _chkTask8 = (CheckBox)_window.FindName("ChkTask8");
            _chkTask9 = (CheckBox)_window.FindName("ChkTask9");
            _txtConsole = (TextBox)_window.FindName("TxtConsole");
            _txtTarget = (TextBox)_window.FindName("TxtTarget");
            _btnExecute = (Button)_window.FindName("BtnExecute");
            _btnAddTarget = (Button)_window.FindName("BtnAddTarget");
            _btnStartPing = (Button)_window.FindName("BtnStartPing");
            _btnAiContext = (Button)_window.FindName("BtnAiContext");
            _progBar = (ProgressBar)_window.FindName("ProgBar");
            _lvNoc = (ListView)_window.FindName("LvNoc");
        }

        private static void BindEvents()
        {
            _window.Closing += (s, e) => SaveState();

            _btnNavMaintenance.Click += (s, e) => { _gridMaintenance.Visibility = Visibility.Visible; _gridNoc.Visibility = Visibility.Collapsed; };
            _btnNavNoc.Click += (s, e) => { _gridMaintenance.Visibility = Visibility.Collapsed; _gridNoc.Visibility = Visibility.Visible; };

            _txtSysInfo.MouseDoubleClick += (s, e) => { Clipboard.SetText(_txtSysInfo.Text); _txtSysInfo.ToolTip = "Copied to Clipboard!"; };

            _btnAddTarget.Click += (s, e) =>
            {
                var target = _txtTarget.Text.Trim();
                if (!string.IsNullOrEmpty(target))
                {
                    _nocTargets.Add(new NocTarget { Host = target, Status = "Pending", Latency = "-" });
                    _txtTarget.Clear();
                }
            };

            _btnStartPing.Click += async (s, e) =>
            {
                _btnStartPing.IsEnabled = false;
                _btnStartPing.Content = "Polling...";
                
                var tasks = _nocTargets.Select(async target =>
                {
                    long lat = await PingAsync(target.Host);
                    _window.Dispatcher.Invoke(() =>
                    {
                        target.Status = lat == -1 ? "Offline" : "Online";
                        target.Latency = lat == -1 ? "Timeout" : lat.ToString();
                        // WPF Hack to force refresh ListView without INotifyPropertyChanged on NocTarget
                        _lvNoc.Items.Refresh();
                    });
                }).ToArray();

                await Task.WhenAll(tasks);
                _btnStartPing.IsEnabled = true;
                _btnStartPing.Content = "Start Polling";
            };

            ContextMenu rdpMenu = new ContextMenu();
            MenuItem rdpItem = new MenuItem { Header = "Connect via RDP" };
            rdpItem.Click += (s, e) => {
                if (_lvNoc.SelectedItem is NocTarget t) Process.Start("mstsc.exe", $"/v:{t.Host}");
            };
            rdpMenu.Items.Add(rdpItem);
            _lvNoc.ContextMenu = rdpMenu;

            _lvNoc.MouseDoubleClick += (s, e) => {
                if (_lvNoc.SelectedItem is NocTarget t) Process.Start("mstsc.exe", $"/v:{t.Host}");
            };

            _btnAiContext.Click += (s, e) =>
            {
                try
                {
                    var payload = new
                    {
                        OmniCoreVersion = "1.0",
                        Timestamp = DateTime.Now.ToString("o"),
                        HealthScore = _healthScore,
                        HardwareProfile = _sysInfoText,
                        Variables = new { IsAdmin = true, IsCsharpEnvironment = true },
                        Exceptions = _errorLog,
                        ConsoleTail = _consoleHistory.Skip(Math.Max(0, _consoleHistory.Count - 100)).ToList()
                    };
                    Clipboard.SetText(JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
                    MessageBox.Show("AI Debug Context copied to clipboard! Paste into Gemini Canvas.", "AI Context Manager", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex) { MessageBox.Show($"Failed: {ex.Message}"); }
            };

            _btnExecute.Click += (s, e) =>
            {
                List<string> tasksToRun = new List<string>();
                if (_chkTask1.IsChecked == true) tasksToRun.Add("Task1");
                if (_chkTask2.IsChecked == true) tasksToRun.Add("Task2");
                if (_chkTask3.IsChecked == true) tasksToRun.Add("Task3");
                if (_chkTask4.IsChecked == true) tasksToRun.Add("Task4");
                if (_chkTask5.IsChecked == true) tasksToRun.Add("Task5");
                if (_chkTask6.IsChecked == true) tasksToRun.Add("Task6");
                if (_chkTask7.IsChecked == true) tasksToRun.Add("Task7");
                if (_chkTask8.IsChecked == true) tasksToRun.Add("Task8");
                if (_chkTask9.IsChecked == true) tasksToRun.Add("Task9");

                if (tasksToRun.Count == 0) { MessageBox.Show("Please select at least one task."); return; }
                Task.Run(() => ExecuteMaintenanceSuite(tasksToRun));
            };
        }

        private static void InvokePreFlightAnalysis()
        {
            _window.Dispatcher.Invoke(() => _txtHealth.Text = "Health Score: Analyzing...");
            int score = 100;

            try
            {
                DriveInfo cDrive = new DriveInfo("C");
                if (cDrive.IsReady)
                {
                    double percentFree = Math.Round((double)cDrive.AvailableFreeSpace / cDrive.TotalSize * 100, 2);
                    if (percentFree < 10) score -= 20;
                }
            } catch { }

            try
            {
                Process p = new Process { StartInfo = new ProcessStartInfo("winmgmt", "/verifyrepository") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } };
                p.Start();
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                if (output.Contains("INCONSISTENT")) score -= 30;
            } catch { }

            try
            {
                EventLog systemLog = new EventLog("System");
                var recentEntries = systemLog.Entries.Cast<EventLogEntry>()
                                    .Reverse().Take(500)
                                    .Where(e => e.InstanceId == 129 || e.InstanceId == 153 || e.InstanceId == 51).ToList();
                if (recentEntries.Any()) score -= 25;
            } catch { }

            _healthScore = score;
            _window.Dispatcher.Invoke(() =>
            {
                _txtHealth.Text = $"Health Score: {score}/100";
                if (score <= 50)
                {
                    _txtHealth.Foreground = Brushes.Red;
                    _txtHealth.Text += "\nTechnician Advisory: Reinstall Recommended";
                }
                else if (score < 80) _txtHealth.Foreground = Brushes.Orange;
            });
        }

        private static void LogToConsole(string message, int progress = -1)
        {
            string logLine = $"[{DateTime.Now:HH:mm:ss}] {message}";
            lock (_consoleHistory) { _consoleHistory.Add(logLine); }
            try { File.AppendAllText(_logFile, logLine + Environment.NewLine); } catch { }

            _window.Dispatcher.Invoke(() =>
            {
                _txtConsole.AppendText(logLine + "\n");
                _txtConsole.ScrollToEnd();
                if (progress >= 0 && progress <= 100) _progBar.Value = progress;
            });
        }

        private static void InvokeCleanProcess(string filePath, string arguments)
        {
            LogToConsole($"Executing: {filePath} {arguments}");
            Process p = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = filePath,
                    Arguments = arguments,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            p.Start();
            StreamReader reader = p.StandardOutput;
            StringBuilder sb = new StringBuilder();
            int b;

            while ((b = reader.Read()) >= 0)
            {
                char c = (char)b;
                if (c == '\b' || c == '\r') continue; // Scrub Control Chars

                if (c == '\n')
                {
                    string finalLine = sb.ToString();
                    if (!string.IsNullOrWhiteSpace(finalLine))
                    {
                        int progVal = -1;
                        Match m = Regex.Match(finalLine, @"(\d+\.\d+)%|(\d+)%");
                        if (m.Success)
                        {
                            double val = 0;
                            if (double.TryParse(m.Groups[1].Value, out double d1)) val = d1;
                            else if (double.TryParse(m.Groups[2].Value, out double d2)) val = d2;
                            progVal = (int)Math.Round(val);
                            if (progVal == 62) finalLine += " (Note: DISM commonly pauses at 62.3%. Do not interrupt.)";
                        }
                        LogToConsole(finalLine, progVal);
                    }
                    sb.Clear();
                }
                else { sb.Append(c); }
            }
            p.WaitForExit();
            LogToConsole($"Process Exited with Code: {p.ExitCode}");
        }

        private static void ExecuteMaintenanceSuite(List<string> tasksToRun)
        {
            _window.Dispatcher.Invoke(() => { _btnExecute.IsEnabled = false; _progBar.Value = 0; });
            try
            {
                int totalTasks = tasksToRun.Count;
                int currentTask = 0;

                foreach (string task in tasksToRun)
                {
                    currentTask++;
                    int progBase = (int)Math.Round(((double)currentTask / totalTasks) * 100);
                    LogToConsole($"=== Starting Phase: {task} ===", progBase);

                    switch (task)
                    {
                        case "Task1":
                            LogToConsole("Stopping WU Services...");
                            InvokeCleanProcess("cmd.exe", "/c net stop wuauserv & net stop bits & net stop cryptsvc");
                            LogToConsole("Purging SoftwareDistribution...");
                            try { Directory.Delete($@"{Environment.GetEnvironmentVariable("windir")}\SoftwareDistribution\Download", true); } catch { }
                            LogToConsole("Restarting WU Services...");
                            InvokeCleanProcess("cmd.exe", "/c net start wuauserv & net start bits & net start cryptsvc");
                            break;
                        case "Task2":
                            InvokeCleanProcess("winget.exe", "upgrade --all --include-unknown --accept-package-agreements --accept-source-agreements");
                            break;
                        case "Task3":
                            string[] paths = { $@"{Environment.GetEnvironmentVariable("TEMP")}", $@"{Environment.GetEnvironmentVariable("windir")}\Temp", @"C:\ProgramData\Dell\SARemediation\SystemRepair" };
                            foreach (var path in paths)
                            {
                                LogToConsole($"Cleaning {path}...");
                                try
                                {
                                    if (Directory.Exists(path))
                                    {
                                        foreach (string file in Directory.GetFiles(path)) try { File.Delete(file); } catch { }
                                        foreach (string dir in Directory.GetDirectories(path)) try { Directory.Delete(dir, true); } catch { }
                                    }
                                } catch { }
                            }
                            break;
                        case "Task4":
                            LogToConsole("Injecting StateFlags0001 into Registry for cleanmgr...");
                            try
                            {
                                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches", true))
                                {
                                    if (key != null)
                                    {
                                        foreach (string sub in key.GetSubKeyNames())
                                        {
                                            using (RegistryKey subKey = key.OpenSubKey(sub, true))
                                                subKey?.SetValue("StateFlags0001", 2, RegistryValueKind.DWord);
                                        }
                                    }
                                }
                            } catch { }
                            InvokeCleanProcess("cleanmgr.exe", "/sagerun:1");
                            break;
                        case "Task5":
                            LogToConsole("Running DISM CheckHealth...");
                            InvokeCleanProcess("dism.exe", "/Online /Cleanup-Image /CheckHealth");
                            LogToConsole("Running DISM ScanHealth...");
                            InvokeCleanProcess("dism.exe", "/Online /Cleanup-Image /ScanHealth");
                            LogToConsole("Running DISM RestoreHealth...");
                            InvokeCleanProcess("dism.exe", "/Online /Cleanup-Image /RestoreHealth");
                            LogToConsole("Running SFC Scan...");
                            InvokeCleanProcess("sfc.exe", "/scannow");
                            break;
                        case "Task6":
                            InvokeCleanProcess("ipconfig.exe", "/release");
                            InvokeCleanProcess("ipconfig.exe", "/flushdns");
                            InvokeCleanProcess("ipconfig.exe", "/renew");
                            InvokeCleanProcess("netsh.exe", "winsock reset");
                            break;
                        case "Task7":
                            LogToConsole("Stopping Spooler...");
                            InvokeCleanProcess("cmd.exe", "/c net stop Spooler");
                            LogToConsole("Purging Spool\\PRINTERS...");
                            try { Directory.Delete($@"{Environment.GetEnvironmentVariable("windir")}\System32\spool\PRINTERS", true); } catch { }
                            LogToConsole("Starting Spooler...");
                            InvokeCleanProcess("cmd.exe", "/c net start Spooler");
                            break;
                        case "Task8":
                            bool isSsd = false;
                            try
                            {
                                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT MediaType FROM MSFT_PhysicalDisk"))
                                {
                                    // Requires Root\Microsoft\Windows\Storage namespace usually, standard MSFT_PhysicalDisk fallback here for demo
                                    foreach(ManagementObject obj in searcher.Get()) { if (obj["MediaType"]?.ToString() == "4") isSsd = true; }
                                }
                            } catch { }
                            if (isSsd) { LogToConsole("SSD Detected. Running ReTrim..."); InvokeCleanProcess("defrag.exe", "C: /L"); }
                            else { LogToConsole("HDD/Unknown Detected. Running Optimization..."); InvokeCleanProcess("defrag.exe", "C: /O"); }
                            break;
                        case "Task9":
                            LogToConsole("Initiating Anti-ARSO Reboot Sequence in 60s...");
                            Process.Start("logoff.exe");
                            Process.Start("shutdown.exe", "/r /t 60 /c \"OmniCore Scheduled Reboot\"");
                            break;
                    }
                }
                LogToConsole("=== ALL TASKS COMPLETED ===", 100);
            }
            catch (Exception ex)
            {
                _errorLog.Add(ex.Message);
                LogToConsole($"FATAL ERROR: {ex.Message}");
            }
            finally { _window.Dispatcher.Invoke(() => _btnExecute.IsEnabled = true); }
        }

        private static async Task<long> PingAsync(string address, int timeout = 1500)
        {
            try
            {
                using (Ping ping = new Ping())
                {
                    PingReply reply = await ping.SendPingAsync(address, timeout);
                    return reply.Status == IPStatus.Success ? reply.RoundtripTime : -1;
                }
            }
            catch { return -1; }
        }

        private static void LoadState()
        {
            string cfgPath = Path.Combine(_configDir, "config.json");
            if (File.Exists(cfgPath))
            {
                try
                {
                    string json = File.ReadAllText(cfgPath);
                    using (JsonDocument doc = JsonDocument.Parse(json))
                    {
                        var root = doc.RootElement;
                        _chkTask1.IsChecked = root.GetProperty("ChkTask1").GetBoolean();
                        _chkTask2.IsChecked = root.GetProperty("ChkTask2").GetBoolean();
                        _chkTask3.IsChecked = root.GetProperty("ChkTask3").GetBoolean();
                        _chkTask4.IsChecked = root.GetProperty("ChkTask4").GetBoolean();
                        _chkTask5.IsChecked = root.GetProperty("ChkTask5").GetBoolean();
                        _chkTask6.IsChecked = root.GetProperty("ChkTask6").GetBoolean();
                        _chkTask7.IsChecked = root.GetProperty("ChkTask7").GetBoolean();
                        _chkTask8.IsChecked = root.GetProperty("ChkTask8").GetBoolean();
                        _chkTask9.IsChecked = root.GetProperty("ChkTask9").GetBoolean();
                        if (root.TryGetProperty("Width", out var w)) _window.Width = w.GetDouble();
                        if (root.TryGetProperty("Height", out var h)) _window.Height = h.GetDouble();
                    }
                } catch { }
            }
        }

        private static void SaveState()
        {
            try
            {
                var state = new
                {
                    ChkTask1 = _chkTask1.IsChecked,
                    ChkTask2 = _chkTask2.IsChecked,
                    ChkTask3 = _chkTask3.IsChecked,
                    ChkTask4 = _chkTask4.IsChecked,
                    ChkTask5 = _chkTask5.IsChecked,
                    ChkTask6 = _chkTask6.IsChecked,
                    ChkTask7 = _chkTask7.IsChecked,
                    ChkTask8 = _chkTask8.IsChecked,
                    ChkTask9 = _chkTask9.IsChecked,
                    Width = _window.Width,
                    Height = _window.Height
                };
                File.WriteAllText(Path.Combine(_configDir, "config.json"), JsonSerializer.Serialize(state));
            } catch { }
        }
    }

    public class NocTarget
    {
        public string Host { get; set; }
        public string Status { get; set; }
        public string Latency { get; set; }
    }
}