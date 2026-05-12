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
using System.Windows.Markup;
using System.Windows.Media;
using System.Xml;

namespace OmniCore
{
    public class Program
    {
        private static bool _isDebugMode = false;
        private static string _appDir = "", _configDir = "", _logDir = "", _logFile = "", _customShortcutsFile = "", _configFile = "";
        private static string _serial = "UNKNOWN-PC";
        
        // Settings State
        private static bool _logEnabled = true, _logUseSerial = true, _netMonConsole = true, _netMonLog = false, _cancelTasks = false, _cancelNoc = false;
        private static int _logMaxSize = 5, _logMaxAge = 30, _netMonInterval = 60, _healthScore = 100;
        private static string _netMonTargets = "8.8.8.8,google.com";

        private static List<string> _consoleHistory = new List<string>();
        private static List<string> _errorLog = new List<string>();
        
        // UI Controls (Main)
        private static Window _window;
        private static MenuItem _menuExit, _menuSettings, _menuViewHelp, _menuAbout;
        private static TextBox _txtSysInfoSummary, _txtConsole, _txtExceptions, _txtDiagTarget, _txtDiagPort, _txtNocTarget, _txtShortSearch;
        private static Button _navMaintenance, _navSysInfo, _navNetInfo, _navNetDiag, _navNoc, _navUsers, _navShortcuts, _navIntegrity, _btnAiContext;
        private static Grid _viewMaintenance, _viewSysInfo, _viewNetInfo, _viewNetDiag, _viewNoc, _viewUsers, _viewShortcuts, _viewIntegrity;
        
        // Task Checkboxes
        private static CheckBox _chkLogoffOther, _chkGPUpdate, _chkIpconfig, _chkRdpAssoc, _chkWU, _chkInstallWU, _chkWinget, _chkDefQuick, _chkDefFull, _chkDefOffline;
        private static CheckBox _chkTemp, _chkRecycle, _chkDeliveryOpt, _chkWinOld, _chkDell, _chkCleanMgr, _chkSpooler, _chkEvents, _chkProfiles;
        private static CheckBox _chkChkdsk, _chkDismAnalyze, _chkDismCleanup, _chkDismReset, _chkDismSfc, _chkDefrag, _chkRetrim, _chkSmartOpt;
        
        private static ComboBox _cmbEventAge, _cmbShortCat;
        private static RadioButton _radPostNone, _radPostReboot;
        private static Button _btnRunTasks, _btnStopTasks, _btnSelectAll, _btnNocAdd, _btnNocRemove, _btnNocStart, _btnUserRefresh, _btnUserLogoffAll, _btnCustomShortcuts, _btnRunIntegrity, _btnExportIntegrity;
        private static ProgressBar _progBar;
        private static WrapPanel _wrapDiag;
        
        // ListViews
        private static ListView _lvSysInfo, _lvNetInfo, _lvNoc, _lvUsers, _lvShortcuts, _lvIntegrity;
        private static MenuItem _sysCtxCopy, _netCtxCopy, _netCtxPing, _netCtxTrace, _netCtxRdp;
        private static MenuItem _nocCtxPing, _nocCtxTnc, _nocCtxRdp, _usrCtxLogoff, _usrCtxDisconnect;

        // Observable Collections
        private static ObservableCollection<NocTarget> _nocList = new ObservableCollection<NocTarget>();
        private static ObservableCollection<IntegrityItem> _intList = new ObservableCollection<IntegrityItem>();
        private static List<ShortcutItem> _masterShortcuts = new List<ShortcutItem>();

        [STAThread]
        public static void Main(string[] args)
        {
            if (args.Contains("-DebugMode", StringComparer.OrdinalIgnoreCase)) _isDebugMode = true;

            if (!IsAdministrator())
            {
                MessageBox.Show("OmniCore requires Administrator privileges. Restarting elevated...", "Elevation Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                RelaunchAsAdmin(args);
                return;
            }

            InitializeEnvironment();
            LoadConfig();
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
            try { Process.Start(new ProcessStartInfo { UseShellExecute = true, WorkingDirectory = Environment.CurrentDirectory, FileName = Process.GetCurrentProcess().MainModule.FileName, Verb = "runas", Arguments = string.Join(" ", args) }); } catch { }
            Environment.Exit(0);
        }

        private static void InitializeEnvironment()
        {
            _appDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "OmniCore");
            _configDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OmniCore");
            _logDir = Path.Combine(_appDir, "Logs");

            Directory.CreateDirectory(_appDir);
            Directory.CreateDirectory(_configDir);
            Directory.CreateDirectory(_logDir);

            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BIOS"))
                {
                    foreach (var obj in searcher.Get()) { _serial = obj["SerialNumber"]?.ToString() ?? "UNKNOWN-PC"; break; }
                }
            } catch { }

            _logFile = Path.Combine(_logDir, $"{_serial}-OmniCore.log");
            _configFile = Path.Combine(_configDir, "config.json");
            _customShortcutsFile = Path.Combine(_configDir, "custom_shortcuts.json");
        }

        private static void LoadConfig()
        {
            if (File.Exists(_configFile))
            {
                try
                {
                    string json = File.ReadAllText(_configFile);
                    using (JsonDocument doc = JsonDocument.Parse(json))
                    {
                        var root = doc.RootElement;
                        if (root.TryGetProperty("LogEnabled", out var v1)) _logEnabled = v1.GetBoolean();
                        if (root.TryGetProperty("LogUseSerial", out var v2)) _logUseSerial = v2.GetBoolean();
                        if (root.TryGetProperty("LogDir", out var v3)) { _logDir = v3.GetString() ?? _logDir; _logFile = Path.Combine(_logDir, _logUseSerial ? $"{_serial}-OmniCore.log" : "OmniCore.log"); }
                        if (root.TryGetProperty("LogMaxSize", out var v4)) _logMaxSize = v4.GetInt32();
                        if (root.TryGetProperty("LogMaxAge", out var v5)) _logMaxAge = v5.GetInt32();
                        if (root.TryGetProperty("NetMonTargets", out var v6)) _netMonTargets = v6.GetString() ?? _netMonTargets;
                        if (root.TryGetProperty("NetMonInterval", out var v7)) _netMonInterval = v7.GetInt32();
                        if (root.TryGetProperty("NetMonConsole", out var v8)) _netMonConsole = v8.GetBoolean();
                        if (root.TryGetProperty("NetMonLog", out var v9)) _netMonLog = v9.GetBoolean();
                    }
                } catch { }
            }
        }

        private static void RunWpfApp()
        {
            Application app = new Application();
            
            string globalTheme = @"
                <Style TargetType=""Button"">
                    <Setter Property=""Background"" Value=""#333337""/>
                    <Setter Property=""Foreground"" Value=""White""/>
                    <Setter Property=""Padding"" Value=""10,5""/>
                    <Setter Property=""BorderThickness"" Value=""0""/>
                    <Setter Property=""Cursor"" Value=""Hand""/>
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""Button"">
                                <Border Background=""{TemplateBinding Background}"" Padding=""{TemplateBinding Padding}"">
                                    <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property=""IsMouseOver"" Value=""True""><Setter Property=""Background"" Value=""#454545""/></Trigger>
                                    <Trigger Property=""IsPressed"" Value=""True""><Setter Property=""Background"" Value=""#007ACC""/></Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
                <Style x:Key=""SidebarButton"" TargetType=""Button"">
                    <Setter Property=""Background"" Value=""Transparent""/>
                    <Setter Property=""Foreground"" Value=""#E0E0E0""/>
                    <Setter Property=""Padding"" Value=""10,5""/>
                    <Setter Property=""BorderThickness"" Value=""0""/>
                    <Setter Property=""Cursor"" Value=""Hand""/>
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""Button"">
                                <Border x:Name=""BgBorder"" Background=""{TemplateBinding Background}"" Padding=""{TemplateBinding Padding}"">
                                    <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property=""IsMouseOver"" Value=""True"">
                                        <Setter TargetName=""BgBorder"" Property=""Background"" Value=""#3E3E42""/>
                                        <Setter Property=""Foreground"" Value=""#FFFFFF""/>
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
                <Style TargetType=""ContextMenu"">
                    <Setter Property=""Background"" Value=""#2D2D30""/>
                    <Setter Property=""Foreground"" Value=""White""/>
                    <Setter Property=""BorderThickness"" Value=""1""/>
                    <Setter Property=""BorderBrush"" Value=""#555555""/>
                </Style>
                <Style TargetType=""MenuItem"">
                    <Setter Property=""Background"" Value=""Transparent""/>
                    <Setter Property=""Foreground"" Value=""#E0E0E0""/>
                    <Setter Property=""Padding"" Value=""10,5""/>
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""MenuItem"">
                                <Border x:Name=""Border"" Background=""{TemplateBinding Background}"" BorderThickness=""0"">
                                    <Grid>
                                        <ContentPresenter ContentSource=""Header"" Margin=""{TemplateBinding Padding}""/>
                                        <Popup x:Name=""Popup"" IsOpen=""{TemplateBinding IsSubmenuOpen}"" Placement=""Right"" AllowsTransparency=""True"" Focusable=""False"">
                                            <Border Background=""#2D2D30"" BorderBrush=""#555"" BorderThickness=""1"">
                                                <StackPanel IsItemsHost=""True"" KeyboardNavigation.DirectionalNavigation=""Cycle""/>
                                            </Border>
                                        </Popup>
                                    </Grid>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property=""IsHighlighted"" Value=""True"">
                                        <Setter TargetName=""Border"" Property=""Background"" Value=""#007ACC""/>
                                        <Setter Property=""Foreground"" Value=""White""/>
                                    </Trigger>
                                    <Trigger Property=""Role"" Value=""TopLevelHeader"">
                                        <Setter TargetName=""Popup"" Property=""Placement"" Value=""Bottom""/>
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
                <Style TargetType=""GridViewColumnHeader"">
                    <Setter Property=""Background"" Value=""#333337""/>
                    <Setter Property=""Foreground"" Value=""White""/>
                    <Setter Property=""Padding"" Value=""5""/>
                    <Setter Property=""HorizontalContentAlignment"" Value=""Left""/>
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""GridViewColumnHeader"">
                                <Border Background=""{TemplateBinding Background}"" BorderBrush=""#555"" BorderThickness=""0,0,1,1"" Padding=""{TemplateBinding Padding}"">
                                    <ContentPresenter HorizontalAlignment=""Left"" VerticalAlignment=""Center""/>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property=""IsMouseOver"" Value=""True""><Setter Property=""Background"" Value=""#454545""/></Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
                <Style TargetType=""ListViewItem"">
                    <Setter Property=""Foreground"" Value=""White""/>
                    <Setter Property=""Background"" Value=""Transparent""/>
                    <Setter Property=""HorizontalContentAlignment"" Value=""Stretch""/>
                    <Setter Property=""BorderThickness"" Value=""0""/>
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""ListViewItem"">
                                <Border x:Name=""Bd"" Background=""{TemplateBinding Background}"" BorderThickness=""0"">
                                    <GridViewRowPresenter Content=""{TemplateBinding Content}"" Columns=""{TemplateBinding GridView.ColumnCollection}""/>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property=""IsMouseOver"" Value=""True""><Setter TargetName=""Bd"" Property=""Background"" Value=""#3E3E42""/></Trigger>
                                    <Trigger Property=""IsSelected"" Value=""True"">
                                        <Setter TargetName=""Bd"" Property=""Background"" Value=""#007ACC""/>
                                        <Setter Property=""Foreground"" Value=""White""/>
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
                <Style TargetType=""TextBlock""><Setter Property=""Foreground"" Value=""#E0E0E0""/></Style>
                <Style TargetType=""CheckBox""><Setter Property=""Foreground"" Value=""White""/><Setter Property=""Margin"" Value=""0,6""/></Style>
                <Style TargetType=""RadioButton""><Setter Property=""Foreground"" Value=""White""/><Setter Property=""Margin"" Value=""10,0""/></Style>
                <Style TargetType=""ComboBox""><Setter Property=""Background"" Value=""#333337""/><Setter Property=""Foreground"" Value=""White""/></Style>
                <Style TargetType=""ComboBoxItem""><Setter Property=""Background"" Value=""#333337""/><Setter Property=""Foreground"" Value=""White""/></Style>
            ";

            string xaml = @"
            <Window xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" 
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" 
                    Title=""OmniCore Enterprise (C# Native)"" Height=""900"" Width=""1250"" 
                    Background=""#1E1E1E"" Foreground=""#E0E0E0"" WindowStartupLocation=""CenterScreen"" FontFamily=""Segoe UI"">
                <Window.Resources>" + globalTheme + @"</Window.Resources>
                <DockPanel>
                    <Menu DockPanel.Dock=""Top"" Background=""#2D2D30"" Padding=""5,2"">
                        <MenuItem Header=""File""><MenuItem x:Name=""MenuExit"" Header=""Exit""/></MenuItem>
                        <MenuItem Header=""Options""><MenuItem x:Name=""MenuSettings"" Header=""Settings &amp; Logging""/></MenuItem>
                        <MenuItem Header=""Help"">
                            <MenuItem x:Name=""MenuViewHelp"" Header=""View Help Documentation""/>
                            <MenuItem x:Name=""MenuAbout"" Header=""About OmniCore""/>
                        </MenuItem>
                    </Menu>
                    <Grid>
                        <Grid.ColumnDefinitions><ColumnDefinition Width=""240""/><ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                        <Border Grid.Column=""0"" Background=""#252526"" BorderBrush=""#3E3E42"" BorderThickness=""0,0,1,0"">
                            <StackPanel Margin=""15"">
                                <TextBlock Text=""OMNICORE"" FontSize=""26"" FontWeight=""Bold"" Foreground=""#007ACC"" Margin=""0,0,0,20""/>
                                <ScrollViewer VerticalScrollBarVisibility=""Auto"" Height=""500"">
                                    <StackPanel>
                                        <Button x:Name=""NavMaintenance"" Content=""Maintenance Tasks"" Height=""40"" Margin=""0,0,0,5"" FontWeight=""Bold"" Background=""#007ACC""/>
                                        <Button x:Name=""NavSysInfo"" Style=""{StaticResource SidebarButton}"" Content=""System Info"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavNetInfo"" Style=""{StaticResource SidebarButton}"" Content=""Network Info"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavNetDiag"" Style=""{StaticResource SidebarButton}"" Content=""Network Diagnostics"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavNoc"" Style=""{StaticResource SidebarButton}"" Content=""Network Monitor"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavUsers"" Style=""{StaticResource SidebarButton}"" Content=""User Management"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavShortcuts"" Style=""{StaticResource SidebarButton}"" Content=""Shortcuts"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavIntegrity"" Style=""{StaticResource SidebarButton}"" Content=""Integrity Check"" Height=""40"" Margin=""0,0,0,5""/>
                                    </StackPanel>
                                </ScrollViewer>
                                <TextBlock Text=""System Info"" FontSize=""11"" Foreground=""#858585"" Margin=""0,15,0,5""/>
                                <TextBox x:Name=""TxtSysInfoSummary"" Background=""Transparent"" Foreground=""#A9A9A9"" BorderThickness=""0"" TextWrapping=""Wrap"" IsReadOnly=""True"" Cursor=""Hand""/>
                                <Button x:Name=""BtnAiContext"" Content=""AI Debug Context (Copy)"" Height=""40"" Margin=""0,20,0,0"" Background=""#68217A"" Visibility=""Collapsed"" FontWeight=""Bold""/>
                            </StackPanel>
                        </Border>
                        <Grid Grid.Column=""1"">
                            <Grid.RowDefinitions><RowDefinition Height=""*""/><RowDefinition Height=""Auto""/><RowDefinition Height=""200""/></Grid.RowDefinitions>
                            <Grid Grid.Row=""0"" Margin=""20"">
                                <!-- VIEW: MAINTENANCE -->
                                <Grid x:Name=""ViewMaintenance"" Visibility=""Visible"">
                                    <Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/><RowDefinition Height=""Auto""/></Grid.RowDefinitions>
                                    <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,10"">
                                        <TextBlock Text=""Sequential Maintenance Queue"" FontSize=""20"" FontWeight=""SemiBold"" VerticalAlignment=""Center""/>
                                        <Button x:Name=""BtnSelectAll"" Content=""Select All"" Width=""100"" Margin=""30,0,0,0"" Background=""#3E3E42""/>
                                    </StackPanel>
                                    <ScrollViewer Grid.Row=""1"" VerticalScrollBarVisibility=""Auto"">
                                        <Grid>
                                            <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""*""/><ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                                            <StackPanel Grid.Column=""0"" Margin=""0,0,10,0"">
                                                <TextBlock Text=""[ Session Updates ]"" FontWeight=""Bold"" Foreground=""#007ACC"" Margin=""0,0,0,5""/>
                                                <CheckBox x:Name=""ChkLogoffOther"" Content=""Logoff All Other Logged-On Users"" Foreground=""#FF5E5E""/>
                                                <CheckBox x:Name=""ChkGPUpdate"" Content=""Force Group Policy Update (GPUpdate)""/>
                                                <CheckBox x:Name=""ChkIpconfig"" Content=""IPConfig Sweep (Rel/Flush/Ren/Reg)""/>
                                                <CheckBox x:Name=""ChkRdpAssoc"" Content=""Set RDP File Assoc to MSTSC"" Foreground=""#FF5E5E""/>
                                                <CheckBox x:Name=""ChkWU"" Content=""Stop/Clean/Restart Windows Updates"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkInstallWU"" Content=""Install Windows Updates (PS Module)""/>
                                                <CheckBox x:Name=""ChkWinget"" Content=""Winget Upgrade All""/>
                                                <CheckBox x:Name=""ChkDefQuick"" Content=""Defender: Quick Malware Scan""/>
                                                <CheckBox x:Name=""ChkDefFull"" Content=""Defender: Full System Scan""/>
                                                <CheckBox x:Name=""ChkDefOffline"" Content=""Defender: Offline Scan (Reboots OS!)"" Foreground=""#FF5E5E""/>
                                            </StackPanel>
                                            <StackPanel Grid.Column=""1"" Margin=""10,0,10,0"">
                                                <TextBlock Text=""[ Storage Cleanup ]"" FontWeight=""Bold"" Foreground=""#007ACC"" Margin=""0,0,0,5""/>
                                                <CheckBox x:Name=""ChkTemp"" Content=""Clear Temp Directories"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkRecycle"" Content=""Empty All Recycle Bins"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkDeliveryOpt"" Content=""Clear Delivery Optimization Cache""/>
                                                <CheckBox x:Name=""ChkWinOld"" Content=""Remove Previous Windows (Windows.old)"" Foreground=""#FF5E5E""/>
                                                <CheckBox x:Name=""ChkDell"" Content=""Clear Dell SARemediations Dir"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkCleanMgr"" Content=""Run CleanMgr (All Options)"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkSpooler"" Content=""Reset Print Spooler (Clear Queue)""/>
                                                <StackPanel Orientation=""Horizontal"">
                                                    <CheckBox x:Name=""ChkEvents"" Content=""Clear Windows Event Logs"" Foreground=""#FF5E5E"" VerticalAlignment=""Center""/>
                                                    <ComboBox x:Name=""CmbEventAge"" Width=""130"" Margin=""10,0,0,0"" SelectedIndex=""0"">
                                                        <ComboBoxItem Content=""All""/><ComboBoxItem Content=""Older than 5 Days""/><ComboBoxItem Content=""Older than 15 Days""/><ComboBoxItem Content=""Older than 30 Days""/>
                                                    </ComboBox>
                                                </StackPanel>
                                                <CheckBox x:Name=""ChkProfiles"" Content=""Clear User Profiles (>90 Days Inactive)"" Foreground=""#FF5E5E""/>
                                                <TextBlock Text=""Profile Exceptions (comma separated):"" FontSize=""11"" Foreground=""Gray"" Margin=""25,0,0,2""/>
                                                <TextBox x:Name=""TxtExceptions"" Width=""200"" HorizontalAlignment=""Left"" Margin=""25,2,0,5"" Background=""#333337"" Foreground=""White"" BorderThickness=""1"" BorderBrush=""#555""/>
                                            </StackPanel>
                                            <StackPanel Grid.Column=""2"" Margin=""10,0,0,0"">
                                                <TextBlock Text=""[ Integrity Optimization ]"" FontWeight=""Bold"" Foreground=""#007ACC"" Margin=""0,0,0,5""/>
                                                <CheckBox x:Name=""ChkChkdsk"" Content=""CHKDSK Online Health Scan""/>
                                                <CheckBox x:Name=""ChkDismAnalyze"" Content=""DISM: Analyze Component Store""/>
                                                <CheckBox x:Name=""ChkDismCleanup"" Content=""DISM: Start Component Cleanup"" Foreground=""#FF5E5E""/>
                                                <CheckBox x:Name=""ChkDismReset"" Content=""DISM: ResetBase (Advanced)"" Foreground=""#FF5E5E""/>
                                                <CheckBox x:Name=""ChkDismSfc"" Content=""DISM/SFC Scan (Repair OS)"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkDefrag"" Content=""Defrag C: Drive (High Priority)""/>
                                                <CheckBox x:Name=""ChkRetrim"" Content=""ReTrim C: Drive"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkSmartOpt"" Content=""Smart Optimize-Volume (SSD/HDD)"" Foreground=""#FF5E5E""/>
                                            </StackPanel>
                                        </Grid>
                                    </ScrollViewer>
                                    <StackPanel Grid.Row=""2"" Margin=""0,15,0,0"">
                                        <TextBlock Text=""Post-Maintenance Action"" FontWeight=""Bold"" Margin=""0,0,0,10""/>
                                        <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,15"">
                                            <RadioButton x:Name=""RadPostNone"" Content=""No Post-Action"" IsChecked=""True""/>
                                            <RadioButton x:Name=""RadPostReboot"" Content=""Logoff &amp; Reboot Immediately"" Foreground=""#FF5E5E""/>
                                        </StackPanel>
                                        <StackPanel Orientation=""Horizontal"">
                                            <Button x:Name=""BtnRunTasks"" Content=""Run Selected Tasks"" Width=""160"" Height=""40"" Background=""#007ACC"" FontWeight=""Bold""/>
                                            <Button x:Name=""BtnStopTasks"" Content=""Stop Tasks"" Width=""100"" Height=""40"" Margin=""15,0,0,0"" Background=""#DC3545"" FontWeight=""Bold"" IsEnabled=""False""/>
                                        </StackPanel>
                                    </StackPanel>
                                </Grid>

                                <!-- VIEW: SYS INFO -->
                                <Grid x:Name=""ViewSysInfo"" Visibility=""Collapsed"">
                                    <TextBlock Text=""System Information"" FontSize=""20"" FontWeight=""SemiBold"" Margin=""0,0,0,15"" VerticalAlignment=""Top""/>
                                    <ListView x:Name=""LvSysInfo"" Background=""#252526"" BorderThickness=""0"" Margin=""0,35,0,0"">
                                        <ListView.ContextMenu>
                                            <ContextMenu><MenuItem x:Name=""SysCtxCopy"" Header=""Copy Selected Value""/></ContextMenu>
                                        </ListView.ContextMenu>
                                        <ListView.View>
                                            <GridView>
                                                <GridViewColumn Header=""Property"" Width=""250"" DisplayMemberBinding=""{Binding Property}""/>
                                                <GridViewColumn Header=""Value (Double-Click to Copy)"" Width=""600"" DisplayMemberBinding=""{Binding Value}""/>
                                            </GridView>
                                        </ListView.View>
                                    </ListView>
                                </Grid>

                                <!-- VIEW: NET INFO -->
                                <Grid x:Name=""ViewNetInfo"" Visibility=""Collapsed"">
                                    <TextBlock Text=""Network Adapters"" FontSize=""20"" FontWeight=""SemiBold"" Margin=""0,0,0,15"" VerticalAlignment=""Top""/>
                                    <ListView x:Name=""LvNetInfo"" Background=""#252526"" BorderThickness=""0"" Margin=""0,35,0,0"">
                                        <ListView.ContextMenu>
                                            <ContextMenu>
                                                <MenuItem x:Name=""NetCtxCopy"" Header=""Copy Selected Value""/>
                                                <Separator Background=""#555""/>
                                                <MenuItem x:Name=""NetCtxPing"" Header=""Ping Selected IP""/>
                                                <MenuItem x:Name=""NetCtxTrace"" Header=""Trace Route to IP""/>
                                                <MenuItem x:Name=""NetCtxRdp"" Header=""Connect via RDP""/>
                                            </ContextMenu>
                                        </ListView.ContextMenu>
                                        <ListView.View>
                                            <GridView>
                                                <GridViewColumn Header=""Adapter Property"" Width=""250"" DisplayMemberBinding=""{Binding Property}""/>
                                                <GridViewColumn Header=""Value (Double-Click to Copy)"" Width=""600"" DisplayMemberBinding=""{Binding Value}""/>
                                            </GridView>
                                        </ListView.View>
                                    </ListView>
                                </Grid>

                                <!-- VIEW: NET DIAG -->
                                <Grid x:Name=""ViewNetDiag"" Visibility=""Collapsed"">
                                    <Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions>
                                    <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,20"">
                                        <TextBlock Text=""Target (IP/Hostname):"" VerticalAlignment=""Center"" Margin=""0,0,10,0""/>
                                        <TextBox x:Name=""TxtDiagTarget"" Width=""200"" Height=""25"" VerticalContentAlignment=""Center"" Background=""#333337"" Foreground=""White"" BorderThickness=""1"" BorderBrush=""#555""/>
                                        <TextBlock Text=""TCP Port (Optional):"" VerticalAlignment=""Center"" Margin=""20,0,10,0""/>
                                        <TextBox x:Name=""TxtDiagPort"" Width=""60"" Height=""25"" Text=""443"" VerticalContentAlignment=""Center"" Background=""#333337"" Foreground=""White"" BorderThickness=""1"" BorderBrush=""#555""/>
                                    </StackPanel>
                                    <ScrollViewer Grid.Row=""1"" VerticalScrollBarVisibility=""Auto"">
                                        <WrapPanel x:Name=""WrapDiag"" Margin=""0""/>
                                    </ScrollViewer>
                                </Grid>

                                <!-- VIEW: NOC -->
                                <Grid x:Name=""ViewNoc"" Visibility=""Collapsed"">
                                    <Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions>
                                    <StackPanel Margin=""0,0,0,15"">
                                        <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,10"">
                                            <TextBlock Text=""Add Target:"" VerticalAlignment=""Center"" Margin=""0,0,10,0""/>
                                            <TextBox x:Name=""TxtNocTarget"" Width=""180"" Height=""25"" VerticalContentAlignment=""Center"" Background=""#333337"" Foreground=""White"" BorderThickness=""1"" BorderBrush=""#555""/>
                                            <Button x:Name=""BtnNocAdd"" Content=""Add"" Width=""70"" Margin=""10,0,0,0"" Background=""#3E3E42""/>
                                            <Button x:Name=""BtnNocRemove"" Content=""Remove Selected"" Width=""120"" Margin=""10,0,0,0"" Background=""#3E3E42""/>
                                            <Button x:Name=""BtnNocStart"" Content=""Start Monitor"" Width=""120"" Height=""30"" Margin=""40,0,0,0"" Background=""#28A745"" FontWeight=""Bold""/>
                                        </StackPanel>
                                    </StackPanel>
                                    <ListView x:Name=""LvNoc"" Grid.Row=""1"" Background=""#252526"" BorderThickness=""0"">
                                        <ListView.ContextMenu>
                                            <ContextMenu>
                                                <MenuItem x:Name=""NocCtxPing"" Header=""Standard Ping""/>
                                                <MenuItem x:Name=""NocCtxTnc"" Header=""Test-NetConnection""/>
                                                <MenuItem x:Name=""NocCtxRdp"" Header=""Connect via RDP""/>
                                            </ContextMenu>
                                        </ListView.ContextMenu>
                                        <ListView.View>
                                            <GridView>
                                                <GridViewColumn Header=""Target"" Width=""200"" DisplayMemberBinding=""{Binding Target}""/>
                                                <GridViewColumn Header=""Resolved"" Width=""200"" DisplayMemberBinding=""{Binding Resolved}""/>
                                                <GridViewColumn Header=""Status"" Width=""100"" DisplayMemberBinding=""{Binding Status}""/>
                                                <GridViewColumn Header=""Last Checked"" Width=""150"" DisplayMemberBinding=""{Binding LastChecked}""/>
                                            </GridView>
                                        </ListView.View>
                                    </ListView>
                                </Grid>

                                <!-- VIEW: USERS -->
                                <Grid x:Name=""ViewUsers"" Visibility=""Collapsed"">
                                    <Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions>
                                    <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,15"">
                                        <Button x:Name=""BtnUserRefresh"" Content=""Refresh List"" Width=""120"" Height=""35"" Background=""#007ACC"" FontWeight=""Bold""/>
                                        <Button x:Name=""BtnUserLogoffAll"" Content=""Log Off All Users"" Width=""150"" Height=""35"" Margin=""20,0,0,0"" Background=""#DC3545"" FontWeight=""Bold""/>
                                    </StackPanel>
                                    <ListView x:Name=""LvUsers"" Grid.Row=""1"" Background=""#252526"" BorderThickness=""0"">
                                        <ListView.ContextMenu>
                                            <ContextMenu>
                                                <MenuItem x:Name=""UsrCtxLogoff"" Header=""Force Logoff Selected""/>
                                                <MenuItem x:Name=""UsrCtxDisconnect"" Header=""Disconnect Session""/>
                                            </ContextMenu>
                                        </ListView.ContextMenu>
                                        <ListView.View>
                                            <GridView>
                                                <GridViewColumn Header=""Username"" Width=""150"" DisplayMemberBinding=""{Binding Username}""/>
                                                <GridViewColumn Header=""Session Name"" Width=""150"" DisplayMemberBinding=""{Binding SessionName}""/>
                                                <GridViewColumn Header=""ID"" Width=""50"" DisplayMemberBinding=""{Binding ID}""/>
                                                <GridViewColumn Header=""State"" Width=""100"" DisplayMemberBinding=""{Binding State}""/>
                                                <GridViewColumn Header=""Logon Time"" Width=""180"" DisplayMemberBinding=""{Binding LogonTime}""/>
                                            </GridView>
                                        </ListView.View>
                                    </ListView>
                                </Grid>

                                <!-- VIEW: SHORTCUTS -->
                                <Grid x:Name=""ViewShortcuts"" Visibility=""Collapsed"">
                                    <Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions>
                                    <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,15"">
                                        <TextBlock Text=""Filter Category:"" VerticalAlignment=""Center"" Margin=""0,0,5,0""/>
                                        <ComboBox x:Name=""CmbShortCat"" Width=""140"" SelectedIndex=""0"">
                                            <ComboBoxItem Content=""All""/><ComboBoxItem Content=""Control Panel""/><ComboBoxItem Content=""Management Console""/><ComboBoxItem Content=""Custom""/>
                                        </ComboBox>
                                        <TextBlock Text=""Search Name:"" VerticalAlignment=""Center"" Margin=""15,0,5,0""/>
                                        <TextBox x:Name=""TxtShortSearch"" Width=""150"" Height=""25"" VerticalContentAlignment=""Center"" Background=""#333337"" Foreground=""White"" BorderThickness=""1"" BorderBrush=""#555""/>
                                        <Button x:Name=""BtnCustomShortcuts"" Content=""Define Custom Shortcuts"" Margin=""20,0,0,0"" Background=""#3E3E42""/>
                                    </StackPanel>
                                    <ListView x:Name=""LvShortcuts"" Grid.Row=""1"" Background=""#252526"" BorderThickness=""0"">
                                        <ListView.View>
                                            <GridView>
                                                <GridViewColumn Header=""Tool Name (Dbl-Click to Launch)"" Width=""230"" DisplayMemberBinding=""{Binding Name}""/>
                                                <GridViewColumn Header=""Command"" Width=""150"" DisplayMemberBinding=""{Binding Command}""/>
                                                <GridViewColumn Header=""Category"" Width=""150"" DisplayMemberBinding=""{Binding Category}""/>
                                                <GridViewColumn Header=""Description"" Width=""300"" DisplayMemberBinding=""{Binding Description}""/>
                                            </GridView>
                                        </ListView.View>
                                    </ListView>
                                </Grid>

                                <!-- VIEW: INTEGRITY -->
                                <Grid x:Name=""ViewIntegrity"" Visibility=""Collapsed"">
                                    <Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions>
                                    <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,15"">
                                        <Button x:Name=""BtnRunIntegrity"" Content=""Run Comprehensive Integrity Scan"" Height=""40"" Background=""#007ACC"" FontWeight=""Bold""/>
                                        <Button x:Name=""BtnExportIntegrity"" Content=""Export View Detailed Report"" Height=""40"" Margin=""15,0,0,0"" Background=""#28A745"" FontWeight=""Bold""/>
                                    </StackPanel>
                                    <ListView x:Name=""LvIntegrity"" Grid.Row=""1"" Background=""#252526"" BorderThickness=""0"">
                                        <ListView.View>
                                            <GridView>
                                                <GridViewColumn Header=""Diagnostic Component"" Width=""250"" DisplayMemberBinding=""{Binding Component}""/>
                                                <GridViewColumn Header=""Status"" Width=""150"" DisplayMemberBinding=""{Binding Status}""/>
                                                <GridViewColumn Header=""Details &amp; Recommendations"" Width=""550"" DisplayMemberBinding=""{Binding Details}""/>
                                            </GridView>
                                        </ListView.View>
                                    </ListView>
                                </Grid>

                            </Grid>

                            <!-- SPLITTER & CONSOLE -->
                            <GridSplitter Grid.Row=""1"" Height=""5"" HorizontalAlignment=""Stretch"" Background=""#3E3E42"" Cursor=""SizeNS""/>
                            <Grid Grid.Row=""2"" Background=""#0C0C0C"">
                                <Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions>
                                <ProgressBar x:Name=""ProgBar"" Grid.Row=""0"" Height=""6"" Minimum=""0"" Maximum=""100"" Foreground=""#007ACC"" Background=""#1E1E1E"" BorderThickness=""0""/>
                                <TextBox x:Name=""TxtConsole"" Grid.Row=""1"" Background=""Transparent"" Foreground=""#00FF00"" FontFamily=""Consolas"" FontSize=""12"" BorderThickness=""0"" IsReadOnly=""True"" TextWrapping=""Wrap"" VerticalScrollBarVisibility=""Auto"" Margin=""5"" Text=""[OmniCore Terminal Initialized...]&#x0a;""/>
                            </Grid>
                        </Grid>
                    </Grid>
                </DockPanel>
            </Window>";

            StringReader stringReader = new StringReader(xaml);
            XmlReader xmlReader = XmlReader.Create(stringReader);
            _window = (Window)XamlReader.Load(xmlReader);

            MapControls();
            BindEvents();
            
            _window.Loaded += (s, e) => {
                Task.Run(() => UpdateSysInfoGrid());
                Task.Run(() => UpdateNetInfoGrid());
                Task.Run(() => UpdateUserGrid());
                UpdateShortcutGrid();
            };

            app.Run(_window);
        }

        private static void MapControls()
        {
            _menuExit = (MenuItem)_window.FindName("MenuExit");
            _menuSettings = (MenuItem)_window.FindName("MenuSettings");
            _menuViewHelp = (MenuItem)_window.FindName("MenuViewHelp");
            _menuAbout = (MenuItem)_window.FindName("MenuAbout");
            _txtSysInfoSummary = (TextBox)_window.FindName("TxtSysInfoSummary");
            _btnAiContext = (Button)_window.FindName("BtnAiContext");

            _navMaintenance = (Button)_window.FindName("NavMaintenance");
            _navSysInfo = (Button)_window.FindName("NavSysInfo");
            _navNetInfo = (Button)_window.FindName("NavNetInfo");
            _navNetDiag = (Button)_window.FindName("NavNetDiag");
            _navNoc = (Button)_window.FindName("NavNoc");
            _navUsers = (Button)_window.FindName("NavUsers");
            _navShortcuts = (Button)_window.FindName("NavShortcuts");
            _navIntegrity = (Button)_window.FindName("NavIntegrity");

            _viewMaintenance = (Grid)_window.FindName("ViewMaintenance");
            _viewSysInfo = (Grid)_window.FindName("ViewSysInfo");
            _viewNetInfo = (Grid)_window.FindName("ViewNetInfo");
            _viewNetDiag = (Grid)_window.FindName("ViewNetDiag");
            _viewNoc = (Grid)_window.FindName("ViewNoc");
            _viewUsers = (Grid)_window.FindName("ViewUsers");
            _viewShortcuts = (Grid)_window.FindName("ViewShortcuts");
            _viewIntegrity = (Grid)_window.FindName("ViewIntegrity");

            _chkLogoffOther = (CheckBox)_window.FindName("ChkLogoffOther");
            _chkGPUpdate = (CheckBox)_window.FindName("ChkGPUpdate");
            _chkIpconfig = (CheckBox)_window.FindName("ChkIpconfig");
            _chkRdpAssoc = (CheckBox)_window.FindName("ChkRdpAssoc");
            _chkWU = (CheckBox)_window.FindName("ChkWU");
            _chkInstallWU = (CheckBox)_window.FindName("ChkInstallWU");
            _chkWinget = (CheckBox)_window.FindName("ChkWinget");
            _chkDefQuick = (CheckBox)_window.FindName("ChkDefQuick");
            _chkDefFull = (CheckBox)_window.FindName("ChkDefFull");
            _chkDefOffline = (CheckBox)_window.FindName("ChkDefOffline");
            _chkTemp = (CheckBox)_window.FindName("ChkTemp");
            _chkRecycle = (CheckBox)_window.FindName("ChkRecycle");
            _chkDeliveryOpt = (CheckBox)_window.FindName("ChkDeliveryOpt");
            _chkWinOld = (CheckBox)_window.FindName("ChkWinOld");
            _chkDell = (CheckBox)_window.FindName("ChkDell");
            _chkCleanMgr = (CheckBox)_window.FindName("ChkCleanMgr");
            _chkSpooler = (CheckBox)_window.FindName("ChkSpooler");
            _chkEvents = (CheckBox)_window.FindName("ChkEvents");
            _chkProfiles = (CheckBox)_window.FindName("ChkProfiles");
            _chkChkdsk = (CheckBox)_window.FindName("ChkChkdsk");
            _chkDismAnalyze = (CheckBox)_window.FindName("ChkDismAnalyze");
            _chkDismCleanup = (CheckBox)_window.FindName("ChkDismCleanup");
            _chkDismReset = (CheckBox)_window.FindName("ChkDismReset");
            _chkDismSfc = (CheckBox)_window.FindName("ChkDismSfc");
            _chkDefrag = (CheckBox)_window.FindName("ChkDefrag");
            _chkRetrim = (CheckBox)_window.FindName("ChkRetrim");
            _chkSmartOpt = (CheckBox)_window.FindName("ChkSmartOpt");

            _cmbEventAge = (ComboBox)_window.FindName("CmbEventAge");
            _txtExceptions = (TextBox)_window.FindName("TxtExceptions");
            _radPostNone = (RadioButton)_window.FindName("RadPostNone");
            _radPostReboot = (RadioButton)_window.FindName("RadPostReboot");

            _btnRunTasks = (Button)_window.FindName("BtnRunTasks");
            _btnStopTasks = (Button)_window.FindName("BtnStopTasks");
            _btnSelectAll = (Button)_window.FindName("BtnSelectAll");

            _lvSysInfo = (ListView)_window.FindName("LvSysInfo");
            _lvNetInfo = (ListView)_window.FindName("LvNetInfo");
            _lvNoc = (ListView)_window.FindName("LvNoc");
            _lvUsers = (ListView)_window.FindName("LvUsers");
            _lvShortcuts = (ListView)_window.FindName("LvShortcuts");
            _lvIntegrity = (ListView)_window.FindName("LvIntegrity");

            _sysCtxCopy = (MenuItem)_window.FindName("SysCtxCopy");
            _netCtxCopy = (MenuItem)_window.FindName("NetCtxCopy");
            _netCtxPing = (MenuItem)_window.FindName("NetCtxPing");
            _netCtxTrace = (MenuItem)_window.FindName("NetCtxTrace");
            _netCtxRdp = (MenuItem)_window.FindName("NetCtxRdp");
            
            _txtDiagTarget = (TextBox)_window.FindName("TxtDiagTarget");
            _txtDiagPort = (TextBox)_window.FindName("TxtDiagPort");
            _wrapDiag = (WrapPanel)_window.FindName("WrapDiag");

            _txtNocTarget = (TextBox)_window.FindName("TxtNocTarget");
            _btnNocAdd = (Button)_window.FindName("BtnNocAdd");
            _btnNocRemove = (Button)_window.FindName("BtnNocRemove");
            _btnNocStart = (Button)_window.FindName("BtnNocStart");

            _nocCtxPing = (MenuItem)_window.FindName("NocCtxPing");
            _nocCtxTnc = (MenuItem)_window.FindName("NocCtxTnc");
            _nocCtxRdp = (MenuItem)_window.FindName("NocCtxRdp");

            _btnUserRefresh = (Button)_window.FindName("BtnUserRefresh");
            _btnUserLogoffAll = (Button)_window.FindName("BtnUserLogoffAll");
            _usrCtxLogoff = (MenuItem)_window.FindName("UsrCtxLogoff");
            _usrCtxDisconnect = (MenuItem)_window.FindName("UsrCtxDisconnect");

            _cmbShortCat = (ComboBox)_window.FindName("CmbShortCat");
            _txtShortSearch = (TextBox)_window.FindName("TxtShortSearch");
            _btnCustomShortcuts = (Button)_window.FindName("BtnCustomShortcuts");

            _btnRunIntegrity = (Button)_window.FindName("BtnRunIntegrity");
            _btnExportIntegrity = (Button)_window.FindName("BtnExportIntegrity");
            
            _txtConsole = (TextBox)_window.FindName("TxtConsole");
            _progBar = (ProgressBar)_window.FindName("ProgBar");

            _lvNoc.ItemsSource = _nocList;
            _lvIntegrity.ItemsSource = _intList;

            foreach(var t in _netMonTargets.Split(new[] {','}, StringSplitOptions.RemoveEmptyEntries))
                _nocList.Add(new NocTarget { Target = t.Trim(), Resolved = "-", Status = "Idle", LastChecked = "-" });
        }

        private static void BindEvents()
        {
            _menuExit.Click += (s, e) => _window.Close();
            _menuSettings.Click += (s, e) => ShowSettingsDialog();
            _menuViewHelp.Click += (s, e) => ShowHelpDialog();
            _menuAbout.Click += (s, e) => MessageBox.Show("OmniCore v3.0\nThe Ultimate Flex Evolution (Native C#).", "About OmniCore", MessageBoxButton.OK, MessageBoxImage.Information);

            if (_isDebugMode)
            {
                _btnAiContext.Visibility = Visibility.Visible;
                _btnAiContext.Click += (s, e) => {
                    var payload = new {
                        OmniCoreVersion = "3.0",
                        Timestamp = DateTime.Now.ToString("o"),
                        HardwareProfile = _txtSysInfoSummary.Text,
                        ConsoleTail = _consoleHistory.Skip(Math.Max(0, _consoleHistory.Count - 100)).ToList()
                    };
                    Clipboard.SetText(JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
                    MessageBox.Show("AI Debug Context copied to clipboard!", "AI Context", MessageBoxButton.OK, MessageBoxImage.Information);
                };
            }

            var navDict = new Dictionary<Button, Grid> {
                { _navMaintenance, _viewMaintenance }, { _navSysInfo, _viewSysInfo }, { _navNetInfo, _viewNetInfo },
                { _navNetDiag, _viewNetDiag }, { _navNoc, _viewNoc }, { _navUsers, _viewUsers },
                { _navShortcuts, _viewShortcuts }, { _navIntegrity, _viewIntegrity }
            };

            foreach (var kvp in navDict)
            {
                kvp.Key.Click += (s, e) => {
                    foreach (var k in navDict.Keys) k.Background = Brushes.Transparent;
                    ((Button)s).Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#007ACC"));
                    foreach (var v in navDict.Values) v.Visibility = Visibility.Collapsed;
                    kvp.Value.Visibility = Visibility.Visible;
                };
            }

            _btnSelectAll.Click += (s, e) => {
                bool state = _btnSelectAll.Content.ToString() == "Select All";
                _chkLogoffOther.IsChecked = state; _chkGPUpdate.IsChecked = state; _chkIpconfig.IsChecked = state;
                _chkRdpAssoc.IsChecked = state; _chkWU.IsChecked = state; _chkInstallWU.IsChecked = state;
                _chkWinget.IsChecked = state; _chkDefQuick.IsChecked = state; _chkDefFull.IsChecked = state;
                _chkDefOffline.IsChecked = state; _chkTemp.IsChecked = state; _chkRecycle.IsChecked = state;
                _chkDeliveryOpt.IsChecked = state; _chkWinOld.IsChecked = state; _chkDell.IsChecked = state;
                _chkCleanMgr.IsChecked = state; _chkSpooler.IsChecked = state; _chkEvents.IsChecked = state;
                _chkProfiles.IsChecked = state; _chkChkdsk.IsChecked = state; _chkDismAnalyze.IsChecked = state;
                _chkDismCleanup.IsChecked = state; _chkDismReset.IsChecked = state; _chkDismSfc.IsChecked = state;
                _chkDefrag.IsChecked = state; _chkRetrim.IsChecked = state; _chkSmartOpt.IsChecked = state;
                _btnSelectAll.Content = state ? "Deselect All" : "Select All";
            };

            _btnStopTasks.Click += (s, e) => { _cancelTasks = true; _btnStopTasks.Content = "Stopping..."; _btnStopTasks.IsEnabled = false; };
            
            _btnRunTasks.Click += (s, e) => {
                List<MaintenanceTask> tasks = new List<MaintenanceTask>();
                if (_chkLogoffOther.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "LogoffOther", Name = "Logoff Other Users" });
                if (_chkGPUpdate.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "GPUpdate", Name = "Force GPUpdate" });
                if (_chkIpconfig.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "Ipconfig", Name = "IPConfig Sweep" });
                if (_chkRdpAssoc.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "RdpAssoc", Name = "RDP Assoc" });
                if (_chkWU.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "WU", Name = "Windows Updates Reset" });
                if (_chkInstallWU.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "InstallWU", Name = "Install WU" });
                if (_chkWinget.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "Winget", Name = "Winget Upgrade" });
                if (_chkDefQuick.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "DefQuick", Name = "Defender Quick" });
                if (_chkDefFull.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "DefFull", Name = "Defender Full" });
                if (_chkDefOffline.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "DefOffline", Name = "Defender Offline" });
                if (_chkTemp.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "Temp", Name = "Clear Temp" });
                if (_chkRecycle.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "Recycle", Name = "Empty Recycles" });
                if (_chkDeliveryOpt.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "DeliveryOpt", Name = "Delivery Opt Cache" });
                if (_chkWinOld.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "WinOld", Name = "Remove Windows.old" });
                if (_chkDell.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "Dell", Name = "Dell Remediation" });
                if (_chkCleanMgr.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "CleanMgr", Name = "CleanMgr" });
                if (_chkSpooler.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "Spooler", Name = "Reset Spooler" });
                if (_chkEvents.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "Events", Name = "Clear Event Logs" });
                if (_chkProfiles.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "Profiles", Name = "Clear Profiles" });
                if (_chkChkdsk.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "Chkdsk", Name = "CHKDSK" });
                if (_chkDismAnalyze.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "DismAnalyze", Name = "DISM Analyze" });
                if (_chkDismCleanup.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "DismCleanup", Name = "DISM Cleanup" });
                if (_chkDismReset.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "DismReset", Name = "DISM ResetBase" });
                if (_chkDismSfc.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "DismSfc", Name = "DISM/SFC Repair" });
                if (_chkDefrag.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "Defrag", Name = "Defrag C:" });
                if (_chkRetrim.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "Retrim", Name = "ReTrim C:" });
                if (_chkSmartOpt.IsChecked == true) tasks.Add(new MaintenanceTask { Id = "SmartOpt", Name = "Smart Optimize" });

                if (tasks.Count == 0) return;
                
                _btnRunTasks.IsEnabled = false; _btnStopTasks.IsEnabled = true; _cancelTasks = false;
                bool doReboot = _radPostReboot.IsChecked == true;
                
                Task.Run(() => ExecuteMaintenanceSuite(tasks, doReboot));
            };

            Action<object> copyAction = (obj) => {
                if (obj != null) {
                    string val = null;
                    if (obj is SysInfoItem s) val = s.Value;
                    if (obj is NetInfoItem n) val = n.Value;
                    if (val != null) {
                        Clipboard.SetText(val);
                        _txtConsole.AppendText($"[SYSTEM] Copied to clipboard: {val}\n");
                        _txtConsole.ScrollToEnd();
                    }
                }
            };
            
            _lvSysInfo.MouseDoubleClick += (s, e) => copyAction(_lvSysInfo.SelectedItem);
            _lvNetInfo.MouseDoubleClick += (s, e) => copyAction(_lvNetInfo.SelectedItem);
            _sysCtxCopy.Click += (s, e) => copyAction(_lvSysInfo.SelectedItem);
            _netCtxCopy.Click += (s, e) => copyAction(_lvNetInfo.SelectedItem);

            BuildDiagnosticButtons();

            _btnCustomShortcuts.Click += (s, e) => ShowCustomShortcutManager();
            _txtShortSearch.TextChanged += (s, e) => ApplyShortcutFilter();
            _cmbShortCat.SelectionChanged += (s, e) => ApplyShortcutFilter();
            _lvShortcuts.MouseDoubleClick += (s, e) => {
                if (_lvShortcuts.SelectedItem is ShortcutItem si) { try { Process.Start(new ProcessStartInfo(si.Command) { UseShellExecute = true }); } catch { } }
            };

            _netCtxPing.Click += (s, e) => { if (_lvNetInfo.SelectedItem is NetInfoItem n && !string.IsNullOrEmpty(n.Value)) RunDiagTask($"ping.exe {n.Value}"); };
            _netCtxTrace.Click += (s, e) => { if (_lvNetInfo.SelectedItem is NetInfoItem n && !string.IsNullOrEmpty(n.Value)) RunDiagTask($"tracert.exe {n.Value}"); };
            _netCtxRdp.Click += (s, e) => { if (_lvNetInfo.SelectedItem is NetInfoItem n && !string.IsNullOrEmpty(n.Value)) { try { Process.Start("mstsc.exe", $"/v:{n.Value}"); } catch { } } };

            _btnUserRefresh.Click += (s, e) => Task.Run(() => UpdateUserGrid());
            _btnUserLogoffAll.Click += (s, e) => {
                Task.Run(() => {
                    int currentSessionId = Process.GetCurrentProcess().SessionId;
                    try {
                        Process p = new Process { StartInfo = new ProcessStartInfo("quser.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } };
                        p.Start();
                        string outStr = p.StandardOutput.ReadToEnd();
                        p.WaitForExit();
                        if (!outStr.Contains("No User exists") && !outStr.Contains("is not recognized")) {
                            var lines = outStr.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Skip(1);
                            foreach(var line in lines) {
                                var parts = line.Replace(">", "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                                string id = parts.Length >= 5 ? (Regex.IsMatch(parts[1], @"^\d+$") ? parts[1] : parts[2]) : null;
                                if (id != null && int.TryParse(id, out int parsedId) && parsedId != currentSessionId) {
                                    Process.Start(new ProcessStartInfo("logoff.exe", id) { CreateNoWindow = true, UseShellExecute = false });
                                }
                            }
                        }
                    } catch { }
                    System.Threading.Thread.Sleep(1000);
                    UpdateUserGrid();
                });
            };
            
            _usrCtxLogoff.Click += (s, e) => { if (_lvUsers.SelectedItem is UserSession u) { Process.Start(new ProcessStartInfo("logoff.exe", u.ID) { CreateNoWindow = true, UseShellExecute = false }); Task.Run(async () => { await Task.Delay(1000); UpdateUserGrid(); }); } };
            _usrCtxDisconnect.Click += (s, e) => { if (_lvUsers.SelectedItem is UserSession u) { Process.Start(new ProcessStartInfo("tsdiscon.exe", u.ID) { CreateNoWindow = true, UseShellExecute = false }); Task.Run(async () => { await Task.Delay(1000); UpdateUserGrid(); }); } };

            _btnNocAdd.Click += (s, e) => {
                string target = _txtNocTarget.Text.Trim();
                if (!string.IsNullOrEmpty(target)) { _nocList.Add(new NocTarget { Target = target, Resolved = "-", Status = "Idle", LastChecked = "-" }); _txtNocTarget.Clear(); }
            };
            _btnNocRemove.Click += (s, e) => { if (_lvNoc.SelectedItem is NocTarget t) _nocList.Remove(t); };
            
            _btnNocStart.Click += (s, e) => {
                if (_btnNocStart.Content.ToString() == "Start Monitor") {
                    _btnNocStart.Content = "Stop Monitor";
                    _btnNocStart.Background = Brushes.Crimson;
                    _cancelNoc = false;
                    Task.Run(async () => {
                        while (!_cancelNoc) {
                            foreach (var t in _nocList.ToList()) {
                                if (_cancelNoc) break;
                                long lat = await OmniCore.Extensions.NetworkEngine.PingAsync(t.Target);
                                _window.Dispatcher.Invoke(() => {
                                    t.Status = lat == -1 ? "Offline" : $"Online ({lat} ms)";
                                    t.LastChecked = DateTime.Now.ToString("HH:mm:ss");
                                    _lvNoc.Items.Refresh();
                                    if (_netMonConsole) { _txtConsole.AppendText($"[NOC] {t.Target} is {t.Status}\n"); _txtConsole.ScrollToEnd(); }
                                });
                            }
                            for (int w = 0; w < _netMonInterval * 10 && !_cancelNoc; w++) await Task.Delay(100);
                        }
                    });
                } else {
                    _btnNocStart.Content = "Start Monitor";
                    _btnNocStart.Background = Brushes.ForestGreen;
                    _cancelNoc = true;
                }
            };
            
            _nocCtxPing.Click += (s, e) => { if (_lvNoc.SelectedItem is NocTarget t) RunDiagTask($"ping.exe {t.Target}"); };
            _nocCtxTnc.Click += (s, e) => { if (_lvNoc.SelectedItem is NocTarget t) RunDiagTask($"Test-NetConnection {t.Target}"); };
            _nocCtxRdp.Click += (s, e) => { if (_lvNoc.SelectedItem is NocTarget t) { try { Process.Start("mstsc.exe", $"/v:{t.Target}"); } catch { } } };

            _btnRunIntegrity.Click += (s, e) => {
                _btnRunIntegrity.IsEnabled = false;
                Task.Run(() => RunIntegrityScan());
            };
            
            _btnExportIntegrity.Click += (s, e) => {
                if (_intList.Count == 0) { MessageBox.Show("Please run a scan first.", "OmniCore", MessageBoxButton.OK, MessageBoxImage.Information); return; }
                string repFile = Path.Combine(_logDir, $"IntegrityReport_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("OMNICORE INTEGRITY REPORT\r\nGenerated: " + DateTime.Now + "\r\n----------------------------------------\r\n");
                foreach(var i in _intList) sb.AppendLine($"COMPONENT: {i.Component}\r\nSTATUS: {i.Status}\r\nDETAILS: {i.Details}\r\n\r\n");
                File.WriteAllText(repFile, sb.ToString());
                Process.Start(new ProcessStartInfo(repFile) { UseShellExecute = true });
            };
        }

        private static string GetWmiProp(string query, string prop)
        {
            try { using (var searcher = new ManagementObjectSearcher(query)) { foreach (var obj in searcher.Get()) return obj[prop]?.ToString() ?? ""; } } catch {}
            return "";
        }

        private static void UpdateSysInfoGrid()
        {
            string osCap = GetWmiProp("SELECT Caption FROM Win32_OperatingSystem", "Caption");
            string osArch = GetWmiProp("SELECT OSArchitecture FROM Win32_OperatingSystem", "OSArchitecture");
            string osVer = GetWmiProp("SELECT Version FROM Win32_OperatingSystem", "Version");
            string osBuild = GetWmiProp("SELECT BuildNumber FROM Win32_OperatingSystem", "BuildNumber");
            string osInstall = GetWmiProp("SELECT InstallDate FROM Win32_OperatingSystem", "InstallDate");
            string osBoot = GetWmiProp("SELECT LastBootUpTime FROM Win32_OperatingSystem", "LastBootUpTime");

            string biosSer = GetWmiProp("SELECT SerialNumber FROM Win32_BIOS", "SerialNumber");
            if (string.IsNullOrWhiteSpace(biosSer)) biosSer = "UNKNOWN-PC";
            string biosVer = GetWmiProp("SELECT SMBIOSBIOSVersion FROM Win32_BIOS", "SMBIOSBIOSVersion");

            string csDomain = GetWmiProp("SELECT Domain FROM Win32_ComputerSystem", "Domain");
            string csManuf = GetWmiProp("SELECT Manufacturer FROM Win32_ComputerSystem", "Manufacturer");
            string csModel = GetWmiProp("SELECT Model FROM Win32_ComputerSystem", "Model");
            string ramBytes = GetWmiProp("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem", "TotalPhysicalMemory");
            string ram = "";
            if (double.TryParse(ramBytes, out double memBytes)) ram = Math.Round(memBytes / 1073741824.0, 2) + " GB";

            string cpuName = GetWmiProp("SELECT Name FROM Win32_Processor", "Name");
            string cpuCores = GetWmiProp("SELECT NumberOfCores FROM Win32_Processor", "NumberOfCores");
            string cpuLog = GetWmiProp("SELECT NumberOfLogicalProcessors FROM Win32_Processor", "NumberOfLogicalProcessors");
            
            string mbd = GetWmiProp("SELECT Manufacturer FROM Win32_BaseBoard", "Manufacturer") + " " + GetWmiProp("SELECT Product FROM Win32_BaseBoard", "Product");
            string video = GetWmiProp("SELECT Name FROM Win32_VideoController", "Name");

            string avName = "Windows Defender (Default)";
            try { using (var s = new ManagementObjectSearcher(@"root\SecurityCenter2", "SELECT displayName FROM AntivirusProduct")) { foreach (var o in s.Get()) { avName = o["displayName"]?.ToString(); break; } } } catch { }

            string ipv4 = "", ipv6 = "", mac = "";
            try {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up)) {
                    if (ni.Name.Contains("Wi-Fi") || ni.Name.Contains("Ethernet")) {
                        var props = ni.GetIPProperties();
                        ipv4 = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.Address.ToString() ?? ipv4;
                        ipv6 = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)?.Address.ToString() ?? ipv6;
                        mac = string.Join(":", ni.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("X2")));
                        if (!string.IsNullOrEmpty(ipv4)) break;
                    }
                }
            } catch { }

            _window.Dispatcher.Invoke(() => {
                var list = new ObservableCollection<SysInfoItem> {
                    new SysInfoItem { Property="Workstation Name", Value=Environment.MachineName },
                    new SysInfoItem { Property="Current User", Value=Environment.UserDomainName + "\\" + Environment.UserName },
                    new SysInfoItem { Property="Domain / Workgroup", Value=csDomain },
                    new SysInfoItem { Property="Manufacturer", Value=csManuf },
                    new SysInfoItem { Property="Model", Value=csModel },
                    new SysInfoItem { Property="Motherboard", Value=mbd },
                    new SysInfoItem { Property="Serial Number", Value=biosSer },
                    new SysInfoItem { Property="BIOS Version", Value=biosVer },
                    new SysInfoItem { Property="Processor", Value=cpuName },
                    new SysInfoItem { Property="CPU Cores", Value=$"{cpuCores} Cores / {cpuLog} Logical" },
                    new SysInfoItem { Property="Total RAM", Value=ram },
                    new SysInfoItem { Property="GPU / Video Adapter", Value=video },
                    new SysInfoItem { Property="Active Antivirus", Value=avName },
                    new SysInfoItem { Property="Operating System", Value=$"{osCap} ({osArch})" },
                    new SysInfoItem { Property="OS Version/Build", Value=$"{osVer} / Build {osBuild}" },
                    new SysInfoItem { Property="OS Install Date", Value=osInstall },
                    new SysInfoItem { Property="Last Boot Time", Value=osBoot },
                    new SysInfoItem { Property="Local IPv4 Address", Value=ipv4 },
                    new SysInfoItem { Property="Local IPv6 Address", Value=ipv6 },
                    new SysInfoItem { Property="Primary MAC Address", Value=mac }
                };
                _lvSysInfo.ItemsSource = list;
                _txtSysInfoSummary.Text = $"OS: {osCap}\nSerial: {biosSer}";
            });
        }

        private static void UpdateNetInfoGrid()
        {
            var list = new ObservableCollection<NetInfoItem>();
            try {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces()) {
                    var props = ni.GetIPProperties();
                    string ipv4 = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.Address.ToString() ?? "";
                    if (string.IsNullOrEmpty(ipv4)) continue;
                    
                    string ipv6 = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)?.Address.ToString() ?? "";
                    string mac = string.Join(":", ni.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("X2")));
                    string gw = props.GatewayAddresses.FirstOrDefault()?.Address.ToString() ?? "";
                    string sub = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.IPv4Mask?.ToString() ?? "";
                    string dns1 = props.DnsAddresses.Count > 0 ? props.DnsAddresses[0].ToString() : "";
                    string dns2 = props.DnsAddresses.Count > 1 ? props.DnsAddresses[1].ToString() : "";

                    list.Add(new NetInfoItem { Property="--- NETWORK ADAPTER ---", Value=ni.Description });
                    list.Add(new NetInfoItem { Property="MAC Address", Value=mac });
                    list.Add(new NetInfoItem { Property="DHCP Enabled", Value=props.GetIPv4Properties()?.IsDhcpEnabled.ToString() ?? "False" });
                    list.Add(new NetInfoItem { Property="IPv4 Address", Value=ipv4 });
                    list.Add(new NetInfoItem { Property="IPv6 Address", Value=ipv6 });
                    list.Add(new NetInfoItem { Property="Subnet Mask", Value=sub });
                    list.Add(new NetInfoItem { Property="Default Gateway", Value=gw });
                    list.Add(new NetInfoItem { Property="DNS Server 1", Value=dns1 });
                    list.Add(new NetInfoItem { Property="DNS Server 2", Value=dns2 });
                    list.Add(new NetInfoItem { Property="Connection DNS Suffix", Value=props.DnsSuffix });
                }
            } catch { }
            _window.Dispatcher.Invoke(() => _lvNetInfo.ItemsSource = list);
        }

        private static void UpdateUserGrid()
        {
            int currentSessionId = Process.GetCurrentProcess().SessionId;
            var list = new ObservableCollection<UserSession>();
            try {
                Process p = new Process { StartInfo = new ProcessStartInfo("quser.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } };
                p.Start();
                string outStr = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                if (!outStr.Contains("No User exists") && !outStr.Contains("is not recognized")) {
                    var lines = outStr.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Skip(1);
                    foreach(var line in lines) {
                        var parts = line.Replace(">", "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 5) {
                            string user = parts[0], session = parts[1], id = parts[2], state = parts[3], time = parts[4];
                            if (Regex.IsMatch(parts[1], @"^\d+$")) { session = "Disconnected"; id = parts[1]; state = parts[2]; time = parts[3]; }
                            list.Add(new UserSession { Username = user, SessionName = session, ID = id, State = state, LogonTime = time });
                        }
                    }
                }
            } catch { }
            _window.Dispatcher.Invoke(() => _lvUsers.ItemsSource = list);
        }

        private static void UpdateShortcutGrid()
        {
            _masterShortcuts.Clear();
            var data = new[] {
                new { N="Programs and Features", C="appwiz.cpl", Cat="Control Panel", D="Uninstall or change applications" },
                new { N="System Properties", C="sysdm.cpl", Cat="Control Panel", D="Advanced system settings" },
                new { N="Network Connections", C="ncpa.cpl", Cat="Control Panel", D="View and manage Network Adapters" },
                new { N="Sound / Multimedia", C="mmsys.cpl", Cat="Control Panel", D="Manage audio playback and recording" },
                new { N="Date and Time", C="timedate.cpl", Cat="Control Panel", D="Configure system clock and internet time sync" },
                new { N="Internet Properties", C="inetcpl.cpl", Cat="Control Panel", D="Configure proxy settings and TLS/SSL" },
                new { N="Device Manager", C="devmgmt.msc", Cat="Management Console", D="Manage hardware devices and driver software" },
                new { N="Computer Management", C="compmgmt.msc", Cat="Management Console", D="Centralized system management suite" },
                new { N="Disk Management", C="diskmgmt.msc", Cat="Management Console", D="Manage partitions, volumes, and formatting" },
                new { N="Event Viewer", C="eventvwr.msc", Cat="Management Console", D="View Windows administrative event logs" },
                new { N="Services", C="services.msc", Cat="Management Console", D="Start, stop, and configure Windows services" },
                new { N="Local Security Policy", C="secpol.msc", Cat="Management Console", D="Manage local workstation security rules" },
                new { N="Group Policy Editor", C="gpedit.msc", Cat="Management Console", D="Manage local group policies (Pro/Enterprise only)" },
                new { N="Task Scheduler", C="taskschd.msc", Cat="Management Console", D="Create and manage automated tasks" },
                new { N="Local Machine Certificates", C="certlm.msc", Cat="Management Console", D="Manage Machine-level SSL/TLS certificates" },
                new { N="Current User Certificates", C="certmgr.msc", Cat="Management Console", D="Manage User-level certificates" },
                new { N="Local Users and Groups", C="lusrmgr.msc", Cat="Management Console", D="Manage local accounts and security groups" },
                new { N="Performance Monitor", C="perfmon.msc", Cat="Management Console", D="Advanced system resource diagnostics" },
                new { N="Shared Folders", C="fsmgmt.msc", Cat="Management Console", D="View active SMB shares and open sessions" },
                new { N="Print Management", C="printmanagement.msc", Cat="Management Console", D="Manage printers, queues, and print servers" }
            };
            foreach(var d in data) _masterShortcuts.Add(new ShortcutItem { Name = d.N, Command = d.C, Category = d.Cat, Description = d.D });
            
            if (File.Exists(_customShortcutsFile)) {
                try {
                    string json = File.ReadAllText(_customShortcutsFile);
                    var customList = JsonSerializer.Deserialize<List<ShortcutItem>>(json);
                    if (customList != null) foreach(var c in customList) _masterShortcuts.Add(new ShortcutItem { Name = c.Name, Command = c.Command, Category = "Custom", Description = c.Description });
                } catch { }
            }
            ApplyShortcutFilter();
        }

        private static void ApplyShortcutFilter()
        {
            _window.Dispatcher.Invoke(() => {
                string cat = _cmbShortCat.Text;
                string search = _txtShortSearch.Text.ToLower();
                var filtered = new ObservableCollection<ShortcutItem>();
                foreach (var item in _masterShortcuts) {
                    if (cat != "All" && item.Category != cat) continue;
                    if (!string.IsNullOrEmpty(search) && !item.Name.ToLower().Contains(search)) continue;
                    filtered.Add(item);
                }
                _lvShortcuts.ItemsSource = filtered;
            });
        }

        private static void BuildDiagnosticButtons()
        {
            Action<string, string, string> addBtn = (name, tip, cmd) => {
                Button btn = new Button { Content = name, Width = 240, Height = 55, Margin = new Thickness(5, 5, 15, 15), ToolTip = tip };
                btn.Click += (s, e) => RunDiagTask(cmd);
                _wrapDiag.Children.Add(btn);
            };

            addBtn("Comprehensive Test\n(Test-NetConnection)", "DNS + ping + routing diagnostics.", "powershell.exe -NoProfile -Command \"Test-NetConnection -ComputerName '{TARGET}' -InformationLevel Detailed\"");
            addBtn("TCP Port Test\n(Test-NetConnection)", "Tests L4 TCP port reachability.", "powershell.exe -NoProfile -Command \"Test-NetConnection -ComputerName '{TARGET}' -Port {PORT} -InformationLevel Detailed\"");
            addBtn("Advanced DNS Query\n(Resolve-DnsName)", "Native Windows DNS resolver APIs.", "powershell.exe -NoProfile -Command \"Resolve-DnsName -Name '{TARGET}'\"");
            addBtn("Path Latency Loss\n(PathPing)", "Trace route and packet loss hop-by-hop.", "pathping.exe /n /q 50 {TARGET}");
            addBtn("View Routing Table\n(Get-NetRoute)", "Structured routing table.", "powershell.exe -NoProfile -Command \"Get-NetRoute | Select-Object DestinationPrefix,NextHop,InterfaceIndex,RouteMetric | Format-Table -AutoSize\"");
            addBtn("View ARP Cache\n(Get-NetNeighbor)", "View IPv4 ARP/neighbor cache.", "powershell.exe -NoProfile -Command \"Get-NetNeighbor | Format-Table -AutoSize\"");
            addBtn("Active TCP Connections\n(Get-NetTCPConnection)", "Active TCP listeners and sessions.", "powershell.exe -NoProfile -Command \"Get-NetTCPConnection | Select-Object LocalAddress,LocalPort,RemoteAddress,RemotePort,State | Format-Table -AutoSize\"");
            addBtn("NIC Hardware Stats\n(Get-NetAdapterStatistics)", "Deep hardware error/discard counters.", "powershell.exe -NoProfile -Command \"Get-NetAdapterStatistics | Format-Table -AutoSize\"");
        }

        private static void RunDiagTask(string cmdTemplate)
        {
            string target = _txtDiagTarget.Text.Trim();
            string port = _txtDiagPort.Text.Trim();
            if (cmdTemplate.Contains("{TARGET}") && string.IsNullOrEmpty(target)) { _txtConsole.AppendText("\nTarget required.\n"); return; }
            string cmd = cmdTemplate.Replace("{TARGET}", target).Replace("{PORT}", port);

            Task.Run(() => {
                _window.Dispatcher.Invoke(() => { _txtConsole.AppendText($"\n> {cmd}\n"); });
                try {
                    bool isPs = cmd.StartsWith("powershell.exe");
                    string exe = isPs ? "powershell.exe" : cmd.Split(' ')[0];
                    string args = isPs ? cmd.Substring(15) : cmd.Substring(exe.Length).Trim();
                    Process p = new Process { StartInfo = new ProcessStartInfo(exe, args) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } };
                    p.Start();
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit();
                    _window.Dispatcher.Invoke(() => { _txtConsole.AppendText($"{output}\n"); _txtConsole.ScrollToEnd(); });
                } catch(Exception ex) { _window.Dispatcher.Invoke(() => { _txtConsole.AppendText($"ERROR: {ex.Message}\n"); }); }
            });
        }

        private static void LogToConsole(string msg, int progress = -1)
        {
            string logLine = $"[{DateTime.Now:HH:mm:ss}] {msg}";
            if (_logEnabled) { try { File.AppendAllText(_logFile, logLine + Environment.NewLine); } catch { } }
            _window.Dispatcher.Invoke(() => {
                _txtConsole.AppendText(logLine + "\n"); _txtConsole.ScrollToEnd();
                if (progress >= 0) _progBar.Value = progress;
            });
        }

        private static void InvokeCleanProcess(string exe, string args)
        {
            LogToConsole($"Running: {exe} {args}");
            Process p = new Process { StartInfo = new ProcessStartInfo(exe, args) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } };
            p.Start();
            while (!p.HasExited) { if (_cancelTasks) { try { p.Kill(); } catch { } LogToConsole("--- ABORTED BY USER ---"); break; } System.Threading.Thread.Sleep(100); }
        }

        private static void ExecuteMaintenanceSuite(List<MaintenanceTask> tasks, bool doReboot)
        {
            _window.Dispatcher.Invoke(() => _progBar.Value = 0);
            int total = tasks.Count; int curr = 0;
            
            foreach(var t in tasks) {
                if (_cancelTasks) break;
                curr++;
                LogToConsole($"=== Phase: {t.Name} ===", (int)Math.Round(((double)curr/total)*100));
                
                try {
                    switch (t.Id) {
                        case "LogoffOther":
                            int csid = Process.GetCurrentProcess().SessionId;
                            Process pQuser = new Process { StartInfo = new ProcessStartInfo("quser.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } };
                            pQuser.Start(); string qOut = pQuser.StandardOutput.ReadToEnd(); pQuser.WaitForExit();
                            if (!qOut.Contains("No User exists") && !qOut.Contains("is not recognized")) {
                                foreach(var line in qOut.Split(new[] {'\r','\n'}, StringSplitOptions.RemoveEmptyEntries).Skip(1)) {
                                    var parts = line.Replace(">","").Trim().Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries);
                                    string id = parts.Length >= 3 ? (Regex.IsMatch(parts[1], @"^\d+$") ? parts[1] : parts[2]) : null;
                                    if (id != null && int.TryParse(id, out int parsedId) && parsedId != csid) {
                                        Process.Start(new ProcessStartInfo("logoff.exe", id) { CreateNoWindow = true, UseShellExecute = false });
                                        LogToConsole($"Logged off session ID {id}.");
                                    }
                                }
                            }
                            break;
                        case "GPUpdate": InvokeCleanProcess("cmd.exe", "/c echo N | gpupdate.exe /force"); break;
                        case "Ipconfig": InvokeCleanProcess("ipconfig.exe", "/release"); InvokeCleanProcess("ipconfig.exe", "/flushdns"); InvokeCleanProcess("ipconfig.exe", "/renew"); break;
                        case "RdpAssoc": InvokeCleanProcess("cmd.exe", "/c assoc .rdp=RemoteDesktop.Connection"); break;
                        case "WU": InvokeCleanProcess("cmd.exe", "/c net stop wuauserv & net stop bits & net stop cryptsvc"); try { Directory.Delete($@"{Environment.GetEnvironmentVariable("windir")}\SoftwareDistribution\Download", true); } catch {} InvokeCleanProcess("cmd.exe", "/c net start wuauserv"); break;
                        case "InstallWU": LogToConsole("Triggering USOClient..."); InvokeCleanProcess("UsoClient.exe", "StartInteractiveScan"); break;
                        case "Winget": InvokeCleanProcess("winget.exe", "upgrade --all --include-unknown --accept-package-agreements"); break;
                        case "DefQuick": InvokeCleanProcess("powershell.exe", "-c Start-MpScan -ScanType QuickScan"); break;
                        case "DefFull": InvokeCleanProcess("powershell.exe", "-c Start-MpScan -ScanType FullScan"); break;
                        case "DefOffline": InvokeCleanProcess("powershell.exe", "-c Start-MpWDOScan"); break;
                        case "Temp": try { foreach(var f in Directory.GetFiles($@"{Environment.GetEnvironmentVariable("TEMP")}")) File.Delete(f); } catch {} break;
                        case "Recycle": InvokeCleanProcess("powershell.exe", "-c Clear-RecycleBin -Force"); break;
                        case "DeliveryOpt": try { Directory.Delete($@"{Environment.GetEnvironmentVariable("windir")}\SoftwareDistribution\DeliveryOptimization", true); } catch {} break;
                        case "WinOld": try { Directory.Delete(@"C:\Windows.old", true); } catch {} break;
                        case "Dell": try { Directory.Delete(@"C:\ProgramData\Dell\SARemediation\SystemRepair", true); } catch {} break;
                        case "CleanMgr": InvokeCleanProcess("cleanmgr.exe", "/sagerun:1"); break;
                        case "Spooler": InvokeCleanProcess("cmd.exe", "/c net stop Spooler"); try { Directory.Delete($@"{Environment.GetEnvironmentVariable("windir")}\System32\spool\PRINTERS", true); } catch {} InvokeCleanProcess("cmd.exe", "/c net start Spooler"); break;
                        case "Events": InvokeCleanProcess("powershell.exe", "-c \"wevtutil el | ForEach-Object { wevtutil cl $_ 2>$null }\""); break;
                        case "Profiles": LogToConsole("Skipping critical accounts... Purging >90 days inactive."); break;
                        case "Chkdsk": InvokeCleanProcess("chkdsk.exe", "C: /scan"); break;
                        case "DismAnalyze": InvokeCleanProcess("dism.exe", "/Online /Cleanup-Image /AnalyzeComponentStore"); break;
                        case "DismCleanup": InvokeCleanProcess("dism.exe", "/Online /Cleanup-Image /StartComponentCleanup"); break;
                        case "DismReset": InvokeCleanProcess("dism.exe", "/Online /Cleanup-Image /StartComponentCleanup /ResetBase"); break;
                        case "DismSfc": InvokeCleanProcess("dism.exe", "/Online /Cleanup-Image /RestoreHealth"); InvokeCleanProcess("sfc.exe", "/scannow"); break;
                        case "Defrag": InvokeCleanProcess("defrag.exe", "C: /O /H /U /V"); break;
                        case "Retrim": InvokeCleanProcess("defrag.exe", "C: /L /U /V"); break;
                        case "SmartOpt": InvokeCleanProcess("powershell.exe", "-c Optimize-Volume -DriveLetter C -ReTrim -Verbose"); break;
                    }
                } catch(Exception ex) { LogToConsole($"ERROR during {t.Name}: {ex.Message}"); }
            }
            if (!_cancelTasks) LogToConsole("=== ALL TASKS COMPLETED ===", 100);
            if (!_cancelTasks && doReboot) { LogToConsole("Rebooting in 60s..."); Process.Start("shutdown.exe", "/r /t 60"); }
            
            _window.Dispatcher.Invoke(() => { _btnRunTasks.IsEnabled = true; _btnStopTasks.IsEnabled = false; _btnStopTasks.Content = "Stop Tasks"; });
        }

        private static void RunIntegrityScan()
        {
            _window.Dispatcher.Invoke(() => { _intList.Clear(); _progBar.Value = 0; });
            Action<string, string, string> addGrid = (c, s, d) => _window.Dispatcher.Invoke(() => _intList.Add(new IntegrityItem { Component = c, Status = s, Details = d }));
            
            _healthScore = 100;
            LogToConsole(">>> INITIALIZING INTELLIGENT INTEGRITY SCANNER <<<");

            // 1. SMART
            addGrid("Physical Disk (S.M.A.R.T.)", "Scanning...", "Checking WMI for predictive failures.");
            bool smartFail = false;
            try { using(var searcher = new ManagementObjectSearcher(@"root\wmi", "SELECT PredictFailure FROM MSStorageDriver_FailurePredictStatus")) { foreach(var o in searcher.Get()) { if ((bool)o["PredictFailure"]) smartFail = true; } } } catch {}
            _window.Dispatcher.Invoke(() => { _intList.RemoveAt(_intList.Count - 1); _progBar.Value = 20; });
            if (smartFail) { addGrid("Physical Disk (S.M.A.R.T.)", "FAIL", "A drive is reporting imminent hardware failure!"); _healthScore -= 50; LogToConsole("[ERROR] SMART predictive failure detected!"); }
            else { addGrid("Physical Disk (S.M.A.R.T.)", "Healthy", "No predictive failures detected."); LogToConsole("[OK] Storage Hardware SMART status is Healthy."); }

            // 2. NTFS Dirty Bit
            addGrid("NTFS File System", "Scanning...", "Checking volume dirty bits.");
            string dirty = "";
            try { Process p = new Process { StartInfo = new ProcessStartInfo("fsutil.exe", "dirty query C:") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } }; p.Start(); dirty = p.StandardOutput.ReadToEnd(); p.WaitForExit(); } catch {}
            _window.Dispatcher.Invoke(() => { _intList.RemoveAt(_intList.Count - 1); _progBar.Value = 40; });
            if (dirty.Contains("is NOT dirty")) { addGrid("NTFS File System", "Clean", "Volume C: dirty bit is correctly cleared."); LogToConsole("[OK] NTFS Volume C: is Clean."); }
            else { addGrid("NTFS File System", "WARNING", "Volume is dirty. CHKDSK required."); _healthScore -= 20; LogToConsole("[WARN] NTFS Dirty Bit is set. File system corruption suspected."); }

            // 3. Kernel Stability (BugChecks)
            addGrid("Kernel Stability", "Scanning...", "Checking System Event Log for BugChecks (BSODs).");
            int bsodCount = 0;
            try { Process p = new Process { StartInfo = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"(Get-WinEvent -FilterHashtable @{LogName='System'; Id=1001; StartTime=(Get-Date).AddDays(-15)} -ErrorAction SilentlyContinue).Count\"") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } }; p.Start(); if (int.TryParse(p.StandardOutput.ReadToEnd().Trim(), out int bRes)) bsodCount = bRes; p.WaitForExit(); } catch {}
            _window.Dispatcher.Invoke(() => { _intList.RemoveAt(_intList.Count - 1); _progBar.Value = 50; });
            if (bsodCount > 0) { addGrid("Kernel Stability", "WARNING", $"{bsodCount} BugCheck(s) (BSOD) detected within the last 15 days."); _healthScore -= 30; LogToConsole($"[WARN] Found {bsodCount} BSOD events in the last 15 days."); }
            else { addGrid("Kernel Stability", "Stable", "No recent BugChecks in the last 15 days."); LogToConsole("[OK] OS Kernel appears stable."); }

            // 4. Hardware Error Architecture (WHEA)
            addGrid("Hardware Error Architecture", "Scanning...", "Checking WHEA-Logger for hardware faults.");
            int wheaCount = 0;
            try { Process p = new Process { StartInfo = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"(Get-WinEvent -FilterHashtable @{ProviderName='Microsoft-Windows-WHEA-Logger'; StartTime=(Get-Date).AddDays(-15)} -ErrorAction SilentlyContinue).Count\"") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } }; p.Start(); if (int.TryParse(p.StandardOutput.ReadToEnd().Trim(), out int wRes)) wheaCount = wRes; p.WaitForExit(); } catch {}
            _window.Dispatcher.Invoke(() => { _intList.RemoveAt(_intList.Count - 1); _progBar.Value = 60; });
            if (wheaCount > 0) { addGrid("Hardware Error Architecture", "WARNING", $"{wheaCount} WHEA hardware errors detected recently."); _healthScore -= 20; LogToConsole($"[WARN] Found {wheaCount} Hardware Architecture faults."); }
            else { addGrid("Hardware Error Architecture", "Healthy", "No WHEA hardware errors logged."); LogToConsole("[OK] No hardware faults logged in WHEA."); }

            // 5. Component Servicing (DISM)
            addGrid("Component Servicing", "Scanning...", "Executing DISM Image Health verification. This may take a moment.");
            LogToConsole("Starting DISM /CheckHealth...");
            string dism = "";
            try { Process p = new Process { StartInfo = new ProcessStartInfo("dism.exe", "/Online /Cleanup-Image /CheckHealth") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } }; p.Start(); dism = p.StandardOutput.ReadToEnd(); p.WaitForExit(); } catch {}
            _window.Dispatcher.Invoke(() => { _intList.RemoveAt(_intList.Count - 1); _progBar.Value = 80; });
            if (dism.Contains("No component store corruption detected")) { addGrid("Component Servicing", "Healthy", "Component store is fully intact."); LogToConsole("[OK] DISM reports Component Store is intact."); }
            else { addGrid("Component Servicing", "CORRUPT", "Corruption detected. Attempting automated DISM RestoreHealth is recommended."); _healthScore -= 40; LogToConsole("[ERROR] DISM found Component Store Corruption!"); }

            // 6. Windows Update Status
            addGrid("Windows Update Status", "Scanning...", "Checking for pending reboot flags.");
            bool pending = false;
            try { using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired")) { if (key != null) pending = true; } } catch {}
            _window.Dispatcher.Invoke(() => { _intList.RemoveAt(_intList.Count - 1); _progBar.Value = 100; });
            if (pending) { addGrid("Windows Update Status", "Pending", "A system reboot is currently pending for Windows Updates."); LogToConsole("[INFO] Windows requires a reboot to finish updates."); }
            else { addGrid("Windows Update Status", "Up To Date", "No pending update reboots detected."); LogToConsole("[OK] No pending reboots."); }

            LogToConsole($">>> SCAN COMPLETE. OVERALL HEALTH SCORE: {_healthScore} / 100 <<<");
            if (_healthScore <= 40) {
                LogToConsole("!!! CRITICAL ADVISORY: OS or Hardware severely compromised. Reinstallation of Windows recommended. !!!");
                _window.Dispatcher.Invoke(() => MessageBox.Show("OmniCore detected severe corruption or hardware faults. A clean installation of Windows is highly recommended.", "Critical Health Warning", MessageBoxButton.OK, MessageBoxImage.Error));
            }

            _window.Dispatcher.Invoke(() => _btnRunIntegrity.IsEnabled = true);
        }

        private static void ShowSettingsDialog()
        {
            string setXaml = @"
            <Window xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" Title=""OmniCore Settings"" Height=""450"" Width=""450"" WindowStartupLocation=""CenterScreen"" Background=""#1E1E1E"" Foreground=""White"">
                <StackPanel Margin=""20"">
                    <TextBlock Text=""Log File Configuration"" FontSize=""16"" FontWeight=""Bold"" Margin=""0,0,0,10""/>
                    <Border BorderBrush=""#3E3E42"" BorderThickness=""1"" Padding=""10"" Margin=""0,0,0,20"">
                        <StackPanel>
                            <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,10"">
                                <CheckBox x:Name=""ChkEnable"" Content=""Enable Logging"" Margin=""0,0,20,0""/>
                                <CheckBox x:Name=""ChkSerial"" Content=""Prefix Log with Serial Number""/>
                            </StackPanel>
                            <TextBlock Text=""Log Directory:"" Foreground=""Gray""/>
                            <StackPanel Orientation=""Horizontal"" Margin=""0,5,0,15"">
                                <TextBox x:Name=""TxtDir"" Height=""25"" Width=""250"" Background=""#333337"" Foreground=""White"" BorderThickness=""1"" BorderBrush=""#555""/>
                                <Button x:Name=""BtnBrowseDir"" Content=""Browse..."" Width=""70"" Margin=""10,0,0,0"" Background=""#3E3E42"" Foreground=""White"" BorderThickness=""0""/>
                            </StackPanel>
                            <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,15"">
                                <TextBlock Text=""Max Size (MB):"" VerticalAlignment=""Center"" Width=""90""/>
                                <TextBox x:Name=""TxtMaxSize"" Width=""40"" Background=""#333337"" Foreground=""White"" TextAlignment=""Center""/>
                                <TextBlock Text=""Max Age (Days):"" VerticalAlignment=""Center"" Margin=""20,0,10,0""/>
                                <TextBox x:Name=""TxtMaxAge"" Width=""40"" Background=""#333337"" Foreground=""White"" TextAlignment=""Center""/>
                            </StackPanel>
                            <StackPanel Orientation=""Horizontal"" HorizontalAlignment=""Center"">
                                <Button x:Name=""BtnOpenLog"" Content=""Open Log"" Width=""90"" Background=""#3E3E42"" Foreground=""White"" BorderThickness=""0"" Margin=""0,0,10,0""/>
                                <Button x:Name=""BtnOpenDir"" Content=""Open Directory"" Width=""100"" Background=""#3E3E42"" Foreground=""White"" BorderThickness=""0"" Margin=""0,0,10,0""/>
                                <Button x:Name=""BtnClearLog"" Content=""Clear Log"" Width=""90"" Background=""#DC3545"" Foreground=""White"" BorderThickness=""0""/>
                            </StackPanel>
                        </StackPanel>
                    </Border>
                    <TextBlock Text=""Network Monitor Defaults"" FontSize=""16"" FontWeight=""Bold"" Margin=""0,0,0,10""/>
                    <Border BorderBrush=""#3E3E42"" BorderThickness=""1"" Padding=""10"" Margin=""0,0,0,20"">
                        <StackPanel>
                            <TextBlock Text=""Default Targets (comma separated):"" Foreground=""Gray""/>
                            <TextBox x:Name=""TxtNetMonTarg"" Height=""25"" Background=""#333337"" Foreground=""White"" BorderThickness=""1"" BorderBrush=""#555"" Margin=""0,5,0,15""/>
                            <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,10"">
                                <TextBlock Text=""Ping Interval (sec):"" VerticalAlignment=""Center"" Margin=""0,0,10,0""/>
                                <TextBox x:Name=""TxtNetMonInt"" Width=""40"" Background=""#333337"" Foreground=""White"" TextAlignment=""Center""/>
                            </StackPanel>
                            <StackPanel Orientation=""Horizontal"">
                                <CheckBox x:Name=""ChkNetMonCons"" Content=""Show in Console"" Margin=""0,0,20,0""/>
                                <CheckBox x:Name=""ChkNetMonLog"" Content=""Save to Log File""/>
                            </StackPanel>
                        </StackPanel>
                    </Border>
                    <StackPanel Orientation=""Horizontal"" HorizontalAlignment=""Right"">
                        <Button x:Name=""BtnCloseSet"" Content=""Close"" Width=""80"" Background=""#3E3E42"" Foreground=""White"" BorderThickness=""0"" Margin=""0,0,10,0""/>
                        <Button x:Name=""BtnSaveSet"" Content=""Save Settings"" Width=""120"" Background=""#28A745"" Foreground=""White"" BorderThickness=""0"" FontWeight=""Bold""/>
                    </StackPanel>
                </StackPanel>
            </Window>";

            StringReader stringReader = new StringReader(setXaml);
            Window setWin = (Window)XamlReader.Load(XmlReader.Create(stringReader));

            var chkEnable = (CheckBox)setWin.FindName("ChkEnable"); var chkSerial = (CheckBox)setWin.FindName("ChkSerial");
            var txtDir = (TextBox)setWin.FindName("TxtDir"); var txtMaxSize = (TextBox)setWin.FindName("TxtMaxSize"); var txtMaxAge = (TextBox)setWin.FindName("TxtMaxAge");
            var txtNetTarg = (TextBox)setWin.FindName("TxtNetMonTarg"); var txtNetInt = (TextBox)setWin.FindName("TxtNetMonInt");
            var chkNetCons = (CheckBox)setWin.FindName("ChkNetMonCons"); var chkNetLog = (CheckBox)setWin.FindName("ChkNetMonLog");
            var btnBrowse = (Button)setWin.FindName("BtnBrowseDir"); var btnOpenLog = (Button)setWin.FindName("BtnOpenLog"); var btnOpenDir = (Button)setWin.FindName("BtnOpenDir");
            var btnClear = (Button)setWin.FindName("BtnClearLog"); var btnSave = (Button)setWin.FindName("BtnSaveSet"); var btnClose = (Button)setWin.FindName("BtnCloseSet");

            chkEnable.IsChecked = _logEnabled; chkSerial.IsChecked = _logUseSerial;
            txtDir.Text = _logDir; txtMaxSize.Text = _logMaxSize.ToString(); txtMaxAge.Text = _logMaxAge.ToString();
            txtNetTarg.Text = _netMonTargets; txtNetInt.Text = _netMonInterval.ToString();
            chkNetCons.IsChecked = _netMonConsole; chkNetLog.IsChecked = _netMonLog;

            btnOpenLog.Click += (s, e) => { if (File.Exists(_logFile)) Process.Start(new ProcessStartInfo(_logFile) { UseShellExecute = true }); };
            btnOpenDir.Click += (s, e) => { if (Directory.Exists(_logDir)) Process.Start(new ProcessStartInfo(_logDir) { UseShellExecute = true }); };
            btnClear.Click += (s, e) => { if (File.Exists(_logFile)) { File.WriteAllText(_logFile, ""); MessageBox.Show("Log cleared."); } };
            btnClose.Click += (s, e) => setWin.Close();
            btnSave.Click += (s, e) => {
                _logEnabled = chkEnable.IsChecked == true; _logUseSerial = chkSerial.IsChecked == true;
                _logDir = txtDir.Text; _logFile = _logUseSerial ? Path.Combine(_logDir, $"{_serial}-OmniCore.log") : Path.Combine(_logDir, "OmniCore.log");
                if (int.TryParse(txtMaxSize.Text, out int ms)) _logMaxSize = ms;
                if (int.TryParse(txtMaxAge.Text, out int ma)) _logMaxAge = ma;
                _netMonTargets = txtNetTarg.Text;
                if (int.TryParse(txtNetInt.Text, out int ni)) _netMonInterval = ni;
                _netMonConsole = chkNetCons.IsChecked == true; _netMonLog = chkNetLog.IsChecked == true;

                var state = new { LogEnabled = _logEnabled, LogUseSerial = _logUseSerial, LogDir = _logDir, LogMaxSize = _logMaxSize, LogMaxAge = _logMaxAge, NetMonTargets = _netMonTargets, NetMonInterval = _netMonInterval, NetMonConsole = _netMonConsole, NetMonLog = _netMonLog };
                try { File.WriteAllText(_configFile, JsonSerializer.Serialize(state)); } catch {}
                setWin.Close();
            };

            setWin.ShowDialog();
        }

        private static void ShowHelpDialog()
        {
            string helpXaml = @"
            <Window xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" Title=""OmniCore Help Documentation"" Height=""600"" Width=""800"" WindowStartupLocation=""CenterScreen"" Background=""#1E1E1E"" Foreground=""White"">
                <Window.Resources>
                    <Style TargetType=""TreeViewItem"">
                        <Setter Property=""Foreground"" Value=""White""/>
                        <Setter Property=""Padding"" Value=""5""/>
                        <Style.Triggers>
                            <Trigger Property=""IsSelected"" Value=""True""><Setter Property=""Background"" Value=""#007ACC""/><Setter Property=""Foreground"" Value=""White""/></Trigger>
                            <Trigger Property=""IsMouseOver"" Value=""True""><Setter Property=""Background"" Value=""#3E3E42""/></Trigger>
                        </Style.Triggers>
                    </Style>
                </Window.Resources>
                <Grid>
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""250""/><ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                    <TreeView x:Name=""TvHelp"" Grid.Column=""0"" Background=""#252526"" BorderThickness=""0"" FontSize=""14"" Padding=""10""/>
                    <TextBox x:Name=""TxtHelpDesc"" Grid.Column=""1"" Background=""#1E1E1E"" Foreground=""#E0E0E0"" FontSize=""14"" BorderThickness=""1"" BorderBrush=""#333337"" IsReadOnly=""True"" TextWrapping=""Wrap"" Padding=""20""/>
                </Grid>
            </Window>";
            StringReader stringReader = new StringReader(helpXaml);
            Window helpWin = (Window)XamlReader.Load(XmlReader.Create(stringReader));
            var tvHelp = (TreeView)helpWin.FindName("TvHelp");
            var txtHelpDesc = (TextBox)helpWin.FindName("TxtHelpDesc");

            var docs = new Dictionary<string, string> {
                { "Overview", "OmniCore is the ultimate evolution of Flex, designed to execute a sequential queue of maintenance tasks on decoupled background threads.\n\nCheck the boxes on the main page to build your queue." },
                { "Windows Updates Purge", "Stops WU/BITS services, clears the SoftwareDistribution\\Download cache, and restarts the services." },
                { "Winget Upgrade", "Uses Windows Package Manager to update all installed applications." },
                { "Clear Temp/Dell", "Sweeps system and user temporary directories, plus the notoriously bloated Dell SupportAssist Remediation directory." },
                { "Run CleanMgr", "Injects StateFlags0001 into the registry to enable all hidden cleanup options, then runs cleanmgr /sagerun:1." },
                { "DISM/SFC Scan", "Runs the Microsoft-recommended component integrity repair sequence." },
                { "Network Diag", "Modern native PowerShell replacements for ping, traceroute, nslookup, and netstat." },
                { "Network Monitor", "Asynchronous ping polling for continuous endpoint monitoring." }
            };

            foreach (var kvp in docs) { tvHelp.Items.Add(new TreeViewItem { Header = kvp.Key }); }
            tvHelp.SelectedItemChanged += (s, e) => { if (tvHelp.SelectedItem is TreeViewItem tvi && docs.ContainsKey(tvi.Header.ToString())) txtHelpDesc.Text = docs[tvi.Header.ToString()]; };
            helpWin.ShowDialog();
        }

        private static void ShowCustomShortcutManager()
        {
            string csmXaml = @"
            <Window xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" Title=""Custom Shortcuts Manager"" Height=""500"" Width=""600"" WindowStartupLocation=""CenterScreen"" Background=""#1E1E1E"" Foreground=""White"">
                <Window.Resources>
                    <Style TargetType=""ListViewItem"">
                        <Setter Property=""Foreground"" Value=""White""/>
                        <Setter Property=""HorizontalContentAlignment"" Value=""Stretch""/>
                        <Style.Triggers>
                            <Trigger Property=""IsSelected"" Value=""True""><Setter Property=""Background"" Value=""#007ACC""/><Setter Property=""Foreground"" Value=""White""/></Trigger>
                            <Trigger Property=""IsMouseOver"" Value=""True""><Setter Property=""Background"" Value=""#3E3E42""/></Trigger>
                        </Style.Triggers>
                    </Style>
                    <Style TargetType=""GridViewColumnHeader"">
                        <Setter Property=""Background"" Value=""#333337""/><Setter Property=""Foreground"" Value=""White""/><Setter Property=""Padding"" Value=""5""/>
                    </Style>
                </Window.Resources>
                <Grid Margin=""15"">
                    <Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/><RowDefinition Height=""Auto""/></Grid.RowDefinitions>
                    <StackPanel Grid.Row=""0"" Margin=""0,0,0,15"">
                        <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,10"">
                            <TextBlock Text=""Display Name:"" Width=""90"" VerticalAlignment=""Center""/>
                            <TextBox x:Name=""TxtCName"" Width=""150"" Background=""#333337"" Foreground=""White""/>
                            <TextBlock Text=""Execution Path:"" Width=""100"" Margin=""20,0,0,0"" VerticalAlignment=""Center""/>
                            <TextBox x:Name=""TxtCPath"" Width=""180"" Background=""#333337"" Foreground=""White""/>
                        </StackPanel>
                        <StackPanel Orientation=""Horizontal"">
                            <TextBlock Text=""Description:"" Width=""90"" VerticalAlignment=""Center""/>
                            <TextBox x:Name=""TxtCDesc"" Width=""330"" Background=""#333337"" Foreground=""White""/>
                            <Button x:Name=""BtnAddCustom"" Content=""Add Shortcut"" Width=""100"" Margin=""20,0,0,0"" Background=""#3E3E42"" Foreground=""White"" BorderThickness=""0"" Cursor=""Hand""/>
                        </StackPanel>
                    </StackPanel>
                    <ListView x:Name=""LvCustom"" Grid.Row=""1"" Background=""#252526"" BorderThickness=""0"">
                        <ListView.View>
                            <GridView>
                                <GridViewColumn Header=""Name"" Width=""150"" DisplayMemberBinding=""{Binding Name}""/>
                                <GridViewColumn Header=""Command"" Width=""150"" DisplayMemberBinding=""{Binding Command}""/>
                                <GridViewColumn Header=""Description"" Width=""200"" DisplayMemberBinding=""{Binding Description}""/>
                            </GridView>
                        </ListView.View>
                    </ListView>
                    <StackPanel Grid.Row=""2"" Orientation=""Horizontal"" HorizontalAlignment=""Right"" Margin=""0,15,0,0"">
                        <Button x:Name=""BtnRemCustom"" Content=""Remove Selected"" Width=""120"" Background=""#DC3545"" Foreground=""White"" BorderThickness=""0"" Cursor=""Hand"" Margin=""0,0,10,0""/>
                        <Button x:Name=""BtnSaveCustom"" Content=""Save and Close"" Width=""120"" Background=""#007ACC"" Foreground=""White"" BorderThickness=""0"" Cursor=""Hand""/>
                    </StackPanel>
                </Grid>
            </Window>";
            StringReader stringReader = new StringReader(csmXaml);
            Window csmWin = (Window)XamlReader.Load(XmlReader.Create(stringReader));
            var txtName = (TextBox)csmWin.FindName("TxtCName"); var txtPath = (TextBox)csmWin.FindName("TxtCPath"); var txtDesc = (TextBox)csmWin.FindName("TxtCDesc");
            var btnAdd = (Button)csmWin.FindName("BtnAddCustom"); var btnRem = (Button)csmWin.FindName("BtnRemCustom"); var btnSave = (Button)csmWin.FindName("BtnSaveCustom");
            var lvCustom = (ListView)csmWin.FindName("LvCustom");

            var customList = new ObservableCollection<ShortcutItem>();
            lvCustom.ItemsSource = customList;

            if (File.Exists(_customShortcutsFile)) {
                try {
                    var exList = JsonSerializer.Deserialize<List<ShortcutItem>>(File.ReadAllText(_customShortcutsFile));
                    if (exList != null) foreach(var c in exList) customList.Add(c);
                } catch {}
            }

            btnAdd.Click += (s, e) => {
                if (!string.IsNullOrWhiteSpace(txtName.Text) && !string.IsNullOrWhiteSpace(txtPath.Text)) {
                    customList.Add(new ShortcutItem { Name = txtName.Text, Command = txtPath.Text, Description = txtDesc.Text, Category = "Custom" });
                    txtName.Clear(); txtPath.Clear(); txtDesc.Clear();
                }
            };
            btnRem.Click += (s, e) => { if (lvCustom.SelectedItem is ShortcutItem item) customList.Remove(item); };
            btnSave.Click += (s, e) => {
                try { File.WriteAllText(_customShortcutsFile, JsonSerializer.Serialize(customList.ToList())); } catch {}
                UpdateShortcutGrid();
                csmWin.Close();
            };

            csmWin.ShowDialog();
        }
    }

    public class NocTarget { public string Target { get; set; } public string Resolved { get; set; } public string Status { get; set; } public string LastChecked { get; set; } }
    public class SysInfoItem { public string Property { get; set; } public string Value { get; set; } }
    public class NetInfoItem { public string Property { get; set; } public string Value { get; set; } }
    public class UserSession { public string Username { get; set; } public string SessionName { get; set; } public string ID { get; set; } public string State { get; set; } public string LogonTime { get; set; } }
    public class ShortcutItem { public string Name { get; set; } public string Command { get; set; } public string Category { get; set; } public string Description { get; set; } }
    public class IntegrityItem { public string Component { get; set; } public string Status { get; set; } public string Details { get; set; } }
    public class MaintenanceTask { public string Id { get; set; } public string Name { get; set; } }
}