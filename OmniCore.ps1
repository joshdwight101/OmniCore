<#
.SYNOPSIS
    OmniCore - Enterprise-Class System Administration, Diagnostic, & Repair Suite
.DESCRIPTION
    A comprehensive, single-file PowerShell wrapper featuring an embedded C# WPF UI.
    Designed for high-velocity diagnostics, automated remediation, and AI-assisted debugging.
.PARAMETER DebugMode
    Unlocks the AI Context Manager for capturing structured JSON telemetry to the clipboard.
.EXAMPLE
    .\OmniCore.ps1 -DebugMode
#>
param(
    [switch]$DebugMode
)

# ==============================================================================
# 1. PREREQUISITES & CONTEXT AWARENESS
# ==============================================================================
$ErrorActionPreference = "Stop"

# Ensure script is running as Administrator
$WindowsPrincipal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
$IsAdmin = $WindowsPrincipal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $IsAdmin) {
    Write-Warning "OmniCore requires Administrator privileges. Attempting to elevate..."
    Start-Process powershell.exe "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" $(if($DebugMode){'-DebugMode'})" -Verb RunAs
    exit
}

# Add necessary .NET assemblies
Add-Type -AssemblyName PresentationFramework
Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase
Add-Type -AssemblyName System.Windows.Forms

# Environment & Logging Paths
$AppDir = "$env:ProgramData\OmniCore"
$ConfigDir = "$env:APPDATA\OmniCore"
if (!(Test-Path $AppDir)) { New-Item -ItemType Directory -Path $AppDir | Out-Null }
if (!(Test-Path $ConfigDir)) { New-Item -ItemType Directory -Path $ConfigDir | Out-Null }

$Serial = (Get-WmiObject win32_bios).SerialNumber
if ([string]::IsNullOrWhiteSpace($Serial)) { $Serial = "UNKNOWN-PC" }
$LogPath = "$AppDir\Logs"
if (!(Test-Path $LogPath)) { New-Item -ItemType Directory -Path $LogPath | Out-Null }
$LogFile = "$LogPath\$Serial-OmniCore.log"

# Global Synchronized State for Runspaces
$SyncHash = [hashtable]::Synchronized(@{})
$SyncHash.AppDir = $AppDir
$SyncHash.LogFile = $LogFile
$SyncHash.IsDebug = $DebugMode
$SyncHash.ConsoleHistory = [System.Collections.ArrayList]::new()
$SyncHash.HealthScore = 100
$SyncHash.HostSerial = $Serial
$SyncHash.ErrorLog = [System.Collections.ArrayList]::new()

# ==============================================================================
# 2. EMBEDDED C# (INTERACTIVE SORTING & ASYNC PING)
# ==============================================================================
$CSharpCode = @"
using System;
using System.Collections;
using System.ComponentModel;
using System.Windows.Controls;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace OmniCore.Extensions
{
    // C# IComparer for Interactive UI Sorting in WPF
    public class NocItemComparer : IComparer
    {
        public string SortBy { get; set; }
        public ListSortDirection Direction { get; set; }

        public int Compare(object x, object y)
        {
            var propX = x.GetType().GetProperty(SortBy);
            var propY = y.GetType().GetProperty(SortBy);
            if (propX == null || propY == null) return 0;

            var valX = propX.GetValue(x);
            var valY = propY.GetValue(y);

            int result = 0;
            if (valX is IComparable compX && valY is IComparable compY)
            {
                result = compX.CompareTo(compY);
            }
            
            return Direction == ListSortDirection.Ascending ? result : -result;
        }
    }

    // High-Velocity Async Ping Engine
    public class NetworkEngine
    {
        public static async Task<long> PingAsync(string address, int timeout = 1500)
        {
            try
            {
                using (Ping ping = new Ping())
                {
                    PingReply reply = await ping.SendPingAsync(address, timeout);
                    if (reply.Status == IPStatus.Success) return reply.RoundtripTime;
                    return -1; // Offline or Timed Out
                }
            }
            catch { return -1; }
        }
    }
}
"@
Add-Type -TypeDefinition $CSharpCode -Language CSharp

# ==============================================================================
# 3. UI/UX: THE XAML BLUEPRINT
# ==============================================================================
$XAML = @"
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="OmniCore | Enterprise Command Center" Height="700" Width="1050"
        Background="#1E1E1E" Foreground="#E0E0E0" WindowStartupLocation="CenterScreen"
        FontFamily="Segoe UI">
    <Window.Resources>
        <Style TargetType="Button">
            <Setter Property="Background" Value="#333337"/>
            <Setter Property="Foreground" Value="White"/>
            <Setter Property="Padding" Value="10,5"/>
            <Setter Property="BorderThickness" Value="0"/>
            <Setter Property="Cursor" Value="Hand"/>
            <Setter Property="Margin" Value="0,5,0,5"/>
        </Style>
        <Style TargetType="TextBlock">
            <Setter Property="Foreground" Value="#E0E0E0"/>
        </Style>
    </Window.Resources>

    <Grid>
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="220"/>
            <ColumnDefinition Width="*"/>
        </Grid.ColumnDefinitions>

        <!-- Sidebar Navigation -->
        <Border Grid.Column="0" Background="#252526" BorderBrush="#3E3E42" BorderThickness="0,0,1,0">
            <StackPanel Margin="15">
                <TextBlock Text="OMNICORE" FontSize="24" FontWeight="Bold" Foreground="#007ACC" Margin="0,0,0,20"/>
                <TextBlock x:Name="TxtHealth" Text="Health Score: CALC..." FontSize="14" FontWeight="SemiBold" Margin="0,0,0,20" Foreground="#28A745"/>
                
                <Button x:Name="BtnNavMaintenance" Content="Maintenance Suite" Height="40" HorizontalAlignment="Stretch"/>
                <Button x:Name="BtnNavNoc" Content="NOC Dashboard" Height="40" HorizontalAlignment="Stretch"/>
                
                <TextBlock Text="System Info (Dbl-Click to Copy)" FontSize="11" Foreground="#858585" Margin="0,30,0,5"/>
                <TextBox x:Name="TxtSysInfo" Background="Transparent" Foreground="#A9A9A9" BorderThickness="0" 
                         TextWrapping="Wrap" IsReadOnly="True" Cursor="Hand" ToolTip="Double-click to copy context"/>

                <!-- Debug Mode Unlocks AI Telemetry -->
                <Button x:Name="BtnAiContext" Content="AI Debug Context (Copy)" Height="40" Margin="0,20,0,0" 
                        Background="#68217A" Visibility="Collapsed"/>
            </StackPanel>
        </Border>

        <!-- Main Content Area -->
        <Grid Grid.Column="1" Margin="20">
            <!-- MAINTENANCE SUITE VIEW -->
            <Grid x:Name="GridMaintenance" Visibility="Visible">
                <Grid.RowDefinitions>
                    <RowDefinition Height="Auto"/>
                    <RowDefinition Height="Auto"/>
                    <RowDefinition Height="*"/>
                    <RowDefinition Height="Auto"/>
                </Grid.RowDefinitions>

                <TextBlock Text="Automated Remediation Sequence" FontSize="20" FontWeight="SemiBold" Margin="0,0,0,15"/>
                
                <WrapPanel Grid.Row="1" Margin="0,0,0,15">
                    <CheckBox x:Name="ChkTask1" Content="1. Windows Update Purge" IsChecked="True" Foreground="White" Width="220" Margin="0,5"/>
                    <CheckBox x:Name="ChkTask2" Content="2. Winget Global Sync" IsChecked="False" Foreground="White" Width="220" Margin="0,5"/>
                    <CheckBox x:Name="ChkTask3" Content="3. Storage Scrubber (Temp/Cache)" IsChecked="True" Foreground="White" Width="220" Margin="0,5"/>
                    <CheckBox x:Name="ChkTask4" Content="4. Omni-Disk Cleanup (Sagerun)" IsChecked="True" Foreground="White" Width="220" Margin="0,5"/>
                    <CheckBox x:Name="ChkTask5" Content="5. Component Integrity (DISM/SFC)" IsChecked="True" Foreground="White" Width="220" Margin="0,5"/>
                    <CheckBox x:Name="ChkTask6" Content="6. Network Stack Reset" IsChecked="False" Foreground="White" Width="220" Margin="0,5"/>
                    <CheckBox x:Name="ChkTask7" Content="7. Print Spooler Recovery" IsChecked="False" Foreground="White" Width="220" Margin="0,5"/>
                    <CheckBox x:Name="ChkTask8" Content="8. Intelligent Optimization" IsChecked="True" Foreground="White" Width="220" Margin="0,5"/>
                    <CheckBox x:Name="ChkTask9" Content="9. Anti-ARSO Reboot" IsChecked="False" Foreground="#FF5E5E" Width="220" Margin="0,5"/>
                </WrapPanel>

                <Border Grid.Row="2" Background="#1E1E1E" BorderBrush="#3E3E42" BorderThickness="1">
                    <TextBox x:Name="TxtConsole" Background="#0C0C0C" Foreground="#00FF00" FontFamily="Consolas" 
                             BorderThickness="0" IsReadOnly="True" TextWrapping="Wrap" VerticalScrollBarVisibility="Auto" 
                             Text="[OmniCore Terminal Initialized...]&#x0a;"/>
                </Border>

                <Grid Grid.Row="3" Margin="0,15,0,0">
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="*"/>
                        <ColumnDefinition Width="150"/>
                    </Grid.ColumnDefinitions>
                    <ProgressBar x:Name="ProgBar" Height="10" Minimum="0" Maximum="100" Margin="0,0,15,0" Foreground="#007ACC" Background="#333337" BorderThickness="0"/>
                    <Button x:Name="BtnExecute" Grid.Column="1" Content="ENGAGE SEQUENCE" FontWeight="Bold" Background="#007ACC"/>
                </Grid>
            </Grid>

            <!-- NOC DASHBOARD VIEW -->
            <Grid x:Name="GridNoc" Visibility="Collapsed">
                <Grid.RowDefinitions>
                    <RowDefinition Height="Auto"/>
                    <RowDefinition Height="*"/>
                </Grid.RowDefinitions>
                
                <StackPanel Orientation="Horizontal" Margin="0,0,0,15">
                    <TextBlock Text="NOC Dashboard" FontSize="20" FontWeight="SemiBold" Margin="0,0,15,0" VerticalAlignment="Center"/>
                    <TextBox x:Name="TxtTarget" Width="200" Height="25" VerticalContentAlignment="Center" Margin="0,0,10,0"/>
                    <Button x:Name="BtnAddTarget" Content="Add Target" Width="90"/>
                    <Button x:Name="BtnStartPing" Content="Start Polling" Width="90" Margin="10,0,0,0" Background="#28A745"/>
                </StackPanel>

                <ListView x:Name="LvNoc" Grid.Row="1" Background="#252526" Foreground="White" BorderBrush="#3E3E42">
                    <ListView.View>
                        <GridView>
                            <GridViewColumn Header="Hostname/IP" Width="200" DisplayMemberBinding="{Binding Host}"/>
                            <GridViewColumn Header="Status" Width="100" DisplayMemberBinding="{Binding Status}"/>
                            <GridViewColumn Header="Latency (ms)" Width="100" DisplayMemberBinding="{Binding Latency}"/>
                        </GridView>
                    </ListView.View>
                </ListView>
            </Grid>
        </Grid>
    </Grid>
</Window>
"@

# Read XAML
$Reader = (New-Object System.Xml.XmlNodeReader ([xml]$XAML))
$Window = [System.Windows.Markup.XamlReader]::Load($Reader)

# Map WPF Elements to Variables
$Controls = @("TxtHealth", "TxtSysInfo", "BtnNavMaintenance", "BtnNavNoc", "GridMaintenance", "GridNoc", 
              "ChkTask1", "ChkTask2", "ChkTask3", "ChkTask4", "ChkTask5", "ChkTask6", "ChkTask7", "ChkTask8", "ChkTask9",
              "TxtConsole", "ProgBar", "BtnExecute", "TxtTarget", "BtnAddTarget", "BtnStartPing", "LvNoc", "BtnAiContext")

foreach ($Ctrl in $Controls) {
    Set-Variable -Name $Ctrl -Value $Window.FindName($Ctrl)
    $SyncHash.$Ctrl = $Window.FindName($Ctrl) # Attach to SyncHash for Thread access
}

# Add Window to SyncHash
$SyncHash.Window = $Window

# ==============================================================================
# 4. INTELLIGENT HEURISTICS (PRE-FLIGHT GUARDIAN ENGINE)
# ==============================================================================
function Invoke-PreFlightAnalysis {
    $SyncHash.Window.Dispatcher.Invoke({
        $SyncHash.TxtHealth.Text = "Health Score: Analyzing..."
    })

    $Score = 100
    $Issues = @()

    # 1. Check Storage Capacity (C: < 10% Free)
    $Disk = Get-CimInstance Win32_LogicalDisk -Filter "DeviceID='C:'"
    if ($Disk) {
        $PercentFree = [math]::Round(($Disk.FreeSpace / $Disk.Size) * 100, 2)
        if ($PercentFree -lt 10) {
            $Score -= 20
            $Issues += "CRITICAL: C: Drive Space Low ($PercentFree% Free)"
        }
    }

    # 2. Check WMI Repository Integrity
    try {
        $WmiStatus = (winmgmt /verifyrepository 2>&1) -join " "
        if ($WmiStatus -notmatch "INCONSISTENT") {
            # Good
        } else {
            $Score -= 30
            $Issues += "CRITICAL: WMI Repository Inconsistent"
        }
    } catch { }

    # 3. Hardware Integrity via Event Logs (Event ID 129, 153, 51)
    try {
        $Events = Get-WinEvent -FilterHashtable @{LogName='System'; Id=@(129,153,51)} -MaxEvents 5 -ErrorAction SilentlyContinue
        if ($Events.Count -gt 0) {
            $Score -= 25
            $Issues += "WARNING: Disk IO/Paging hardware errors detected in Event Log."
        }
    } catch { }

    $SyncHash.HealthScore = $Score

    # Update UI Thread
    $SyncHash.Window.Dispatcher.Invoke({
        $SyncHash.TxtHealth.Text = "Health Score: $Score/100"
        if ($Score -le 50) {
            $SyncHash.TxtHealth.Foreground = [System.Windows.Media.Brushes]::Red
            $SyncHash.TxtHealth.Text += "`nTechnician Advisory: Reinstall Recommended"
        } elseif ($Score -lt 80) {
            $SyncHash.TxtHealth.Foreground = [System.Windows.Media.Brushes]::Orange
        }
    })
}

# ==============================================================================
# 5. EXECUTION & THREADING LOGIC (MAINTENANCE SUITE)
# ==============================================================================

# Custom logger for the Clean-Stream logic
$LogToConsole = {
    param([string]$Message, [int]$Progress = -1)
    
    $Timestamp = (Get-Date -Format "HH:mm:ss")
    $LogLine = "[$Timestamp] $Message"
    
    # Store to History
    $SyncHash.ConsoleHistory.Add($LogLine) | Out-Null
    
    # Write to File
    Add-Content -Path $SyncHash.LogFile -Value $LogLine -ErrorAction SilentlyContinue

    $SyncHash.Window.Dispatcher.Invoke({
        $SyncHash.TxtConsole.AppendText("$LogLine`n")
        $SyncHash.TxtConsole.ScrollToEnd()
        if ($Progress -ge 0 -and $Progress -le 100) {
            $SyncHash.ProgBar.Value = $Progress
        }
    })
}

$ExecuteMaintenanceRunspace = {
    param($SyncHash, $TasksToRun)

    # Re-map the logger inside the runspace
    $LogToConsole = {
        param([string]$Message, [int]$Progress = -1)
        $Timestamp = (Get-Date -Format "HH:mm:ss")
        $LogLine = "[$Timestamp] $Message"
        $SyncHash.ConsoleHistory.Add($LogLine) | Out-Null
        Add-Content -Path $SyncHash.LogFile -Value $LogLine -ErrorAction SilentlyContinue
        $SyncHash.Window.Dispatcher.Invoke({
            $SyncHash.TxtConsole.AppendText("$LogLine`n")
            $SyncHash.TxtConsole.ScrollToEnd()
            if ($Progress -ge 0 -and $Progress -le 100) { $SyncHash.ProgBar.Value = $Progress }
        })
    }

    # The Clean-Stream Engine implementation
    function Invoke-CleanProcess {
        param([string]$FilePath, [string]$Arguments)
        
        &$LogToConsole "Executing: $FilePath $Arguments"
        
        $pinfo = New-Object System.Diagnostics.ProcessStartInfo
        $pinfo.FileName = $FilePath
        $pinfo.Arguments = $Arguments
        $pinfo.RedirectStandardOutput = $true
        $pinfo.RedirectStandardError = $true
        $pinfo.UseShellExecute = $false
        $pinfo.CreateNoWindow = $true

        $p = New-Object System.Diagnostics.Process
        $p.StartInfo = $pinfo
        $p.Start() | Out-Null

        [char[]]$buffer = New-Object char[] 1
        $stringBuilder = New-Object System.Text.StringBuilder
        
        while (-not $p.HasExited) {
            while ($p.StandardOutput.EndOfStream -eq $false) {
                $bytesRead = $p.StandardOutput.Read($buffer, 0, 1)
                if ($bytesRead -gt 0) {
                    $c = $buffer[0]
                    # Scrub backspace (8) and CR (13)
                    if ($c -eq [char]8 -or $c -eq [char]13) { continue }
                    
                    if ($c -eq [char]10) {
                        # Flush on Newline
                        $finalLine = $stringBuilder.ToString()
                        if (-not [string]::IsNullOrWhiteSpace($finalLine)) {
                            
                            # DISM Hang Prevention & Percentage extraction
                            $percMatch = [regex]::Match($finalLine, "(\d+\.\d+)%|(\d+)%")
                            $progressVal = -1
                            if ($percMatch.Success) {
                                $progressVal = [math]::Round([decimal]$percMatch.Groups[1].Value + $percMatch.Groups[2].Value)
                                if ($progressVal -eq 62) {
                                    $finalLine += " (Note: DISM commonly pauses at 62.3%. Do not interrupt.)"
                                }
                            }
                            &$LogToConsole $finalLine $progressVal
                        }
                        $stringBuilder.Clear() | Out-Null
                    } else {
                        $stringBuilder.Append($c) | Out-Null
                    }
                }
            }
            Start-Sleep -Milliseconds 100
        }
        $p.WaitForExit()
        &$LogToConsole "Process Exited with Code: $($p.ExitCode)"
    }

    try {
        $SyncHash.Window.Dispatcher.Invoke({
            $SyncHash.BtnExecute.IsEnabled = $false
            $SyncHash.ProgBar.Value = 0
        })

        $TotalTasks = $TasksToRun.Count
        $CurrentTask = 0

        foreach ($Task in $TasksToRun) {
            $CurrentTask++
            $ProgressBase = [math]::Round(($CurrentTask / $TotalTasks) * 100)
            &$LogToConsole "=== Starting Phase: $Task ===" $ProgressBase

            switch ($Task) {
                "Task1" {
                    # Windows Update Logic Purge
                    &$LogToConsole "Stopping WU Services..."
                    Stop-Service -Name wuauserv, bits, cryptsvc -Force -ErrorAction SilentlyContinue
                    &$LogToConsole "Purging SoftwareDistribution..."
                    Remove-Item -Path "$env:windir\SoftwareDistribution\Download\*" -Recurse -Force -ErrorAction SilentlyContinue
                    &$LogToConsole "Restarting WU Services..."
                    Start-Service -Name wuauserv, bits, cryptsvc -ErrorAction SilentlyContinue
                }
                "Task2" {
                    # Winget Global Sync
                    Invoke-CleanProcess -FilePath "winget.exe" -Arguments "upgrade --all --include-unknown --accept-package-agreements --accept-source-agreements"
                }
                "Task3" {
                    # Parallel Storage Scrubber
                    $Paths = @(
                        "$env:TEMP\*", 
                        "$env:windir\Temp\*", 
                        "C:\ProgramData\Dell\SARemediation\SystemRepair\*"
                    )
                    foreach ($Path in $Paths) {
                        &$LogToConsole "Cleaning $Path..."
                        Remove-Item -Path $Path -Recurse -Force -ErrorAction SilentlyContinue
                    }
                }
                "Task4" {
                    # Omni-Disk Cleanup
                    &$LogToConsole "Injecting StateFlags0001 into Registry for cleanmgr..."
                    $RegPath = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches"
                    Get-ChildItem -Path $RegPath | ForEach-Object {
                        Set-ItemProperty -Path $_.PSPath -Name "StateFlags0001" -Value 2 -ErrorAction SilentlyContinue
                    }
                    Invoke-CleanProcess -FilePath "cleanmgr.exe" -Arguments "/sagerun:1"
                }
                "Task5" {
                    # Component Integrity (DISM/SFC)
                    &$LogToConsole "Running DISM CheckHealth..."
                    Invoke-CleanProcess -FilePath "dism.exe" -Arguments "/Online /Cleanup-Image /CheckHealth"
                    &$LogToConsole "Running DISM ScanHealth..."
                    Invoke-CleanProcess -FilePath "dism.exe" -Arguments "/Online /Cleanup-Image /ScanHealth"
                    &$LogToConsole "Running DISM RestoreHealth..."
                    Invoke-CleanProcess -FilePath "dism.exe" -Arguments "/Online /Cleanup-Image /RestoreHealth"
                    &$LogToConsole "Running SFC Scan..."
                    Invoke-CleanProcess -FilePath "sfc.exe" -Arguments "/scannow"
                }
                "Task6" {
                    # Network Stack Reset
                    Invoke-CleanProcess -FilePath "ipconfig.exe" -Arguments "/release"
                    Invoke-CleanProcess -FilePath "ipconfig.exe" -Arguments "/flushdns"
                    Invoke-CleanProcess -FilePath "ipconfig.exe" -Arguments "/renew"
                    Invoke-CleanProcess -FilePath "netsh.exe" -Arguments "winsock reset"
                }
                "Task7" {
                    # Print Spooler Recovery
                    &$LogToConsole "Stopping Spooler..."
                    Stop-Service -Name Spooler -Force -ErrorAction SilentlyContinue
                    &$LogToConsole "Purging Spool\PRINTERS..."
                    Remove-Item -Path "$env:windir\System32\spool\PRINTERS\*" -Recurse -Force -ErrorAction SilentlyContinue
                    &$LogToConsole "Starting Spooler..."
                    Start-Service -Name Spooler -ErrorAction SilentlyContinue
                }
                "Task8" {
                    # Intelligent Optimization
                    $SSD = Get-PhysicalDisk | Where-Object MediaType -eq 'SSD'
                    if ($SSD) {
                        &$LogToConsole "SSD Detected. Running ReTrim..."
                        Invoke-CleanProcess -FilePath "defrag.exe" -Arguments "C: /L"
                    } else {
                        &$LogToConsole "HDD Detected. Running Optimization..."
                        Invoke-CleanProcess -FilePath "defrag.exe" -Arguments "C: /O"
                    }
                }
                "Task9" {
                    # Anti-ARSO Reboot
                    &$LogToConsole "Initiating Anti-ARSO Reboot Sequence in 60s..."
                    # Force logoff current user and queue shutdown
                    Start-Process "logoff.exe" -NoNewWindow
                    Start-Process "shutdown.exe" -ArgumentList "/r /t 60 /c `"OmniCore Scheduled Reboot`"" -NoNewWindow
                }
            }
        }
        
        &$LogToConsole "=== ALL TASKS COMPLETED ===" 100

    } catch {
        $SyncHash.ErrorLog.Add($_.Exception.Message) | Out-Null
        &$LogToConsole "FATAL ERROR: $($_.Exception.Message)"
    } finally {
        $SyncHash.Window.Dispatcher.Invoke({
            $SyncHash.BtnExecute.IsEnabled = $true
        })
    }
}

# ==============================================================================
# 6. UI EVENT HANDLERS & BINDINGS
# ==============================================================================

# Setup Runspace Pool for Multithreading
$RunspacePool = [runspacefactory]::CreateRunspacePool(1, [int]$env:NUMBER_OF_PROCESSORS)
$RunspacePool.Open()

# System Info Setup
$SysInfoText = "OS: $((Get-CimInstance Win32_OperatingSystem).Caption)`nSerial: $Serial`nIP: $((Get-NetIPAddress -AddressFamily IPv4 -InterfaceAlias 'Wi-Fi','Ethernet' -ErrorAction SilentlyContinue | Select-Object -ExpandProperty IPAddress -First 1))"
$TxtSysInfo.Text = $SysInfoText

$TxtSysInfo.Add_MouseDoubleClick({
    [System.Windows.Clipboard]::SetText($TxtSysInfo.Text)
    $TxtSysInfo.ToolTip = "Copied to Clipboard!"
})

# Navigation
$BtnNavMaintenance.Add_Click({
    $GridMaintenance.Visibility = "Visible"
    $GridNoc.Visibility = "Collapsed"
})

$BtnNavNoc.Add_Click({
    $GridMaintenance.Visibility = "Collapsed"
    $GridNoc.Visibility = "Visible"
})

# Execution Button
$BtnExecute.Add_Click({
    $TasksToRun = @()
    if ($ChkTask1.IsChecked) { $TasksToRun += "Task1" }
    if ($ChkTask2.IsChecked) { $TasksToRun += "Task2" }
    if ($ChkTask3.IsChecked) { $TasksToRun += "Task3" }
    if ($ChkTask4.IsChecked) { $TasksToRun += "Task4" }
    if ($ChkTask5.IsChecked) { $TasksToRun += "Task5" }
    if ($ChkTask6.IsChecked) { $TasksToRun += "Task6" }
    if ($ChkTask7.IsChecked) { $TasksToRun += "Task7" }
    if ($ChkTask8.IsChecked) { $TasksToRun += "Task8" }
    if ($ChkTask9.IsChecked) { $TasksToRun += "Task9" }

    if ($TasksToRun.Count -eq 0) {
        [System.Windows.MessageBox]::Show("Please select at least one task.")
        return
    }

    $PS = [powershell]::Create().AddScript($ExecuteMaintenanceRunspace)
    $PS.AddArgument($SyncHash).AddArgument($TasksToRun) | Out-Null
    $PS.RunspacePool = $RunspacePool
    $PS.BeginInvoke() | Out-Null
})

# ==============================================================================
# 7. NOC DASHBOARD LOGIC
# ==============================================================================
$NocTargets = New-Object System.Collections.ObjectModel.ObservableCollection[Object]
$LvNoc.ItemsSource = $NocTargets

$BtnAddTarget.Add_Click({
    $Target = $TxtTarget.Text.Trim()
    if (-not [string]::IsNullOrEmpty($Target)) {
        $Item = [PSCustomObject]@{
            Host = $Target
            Status = "Pending"
            Latency = "-"
        }
        $NocTargets.Add($Item)
        $TxtTarget.Clear()
    }
})

# Add Defaults
$NocTargets.Add([PSCustomObject]@{ Host = "8.8.8.8"; Status = "Pending"; Latency = "-" })
$NocTargets.Add([PSCustomObject]@{ Host = "1.1.1.1"; Status = "Pending"; Latency = "-" })

$BtnStartPing.Add_Click({
    $BtnStartPing.IsEnabled = $false
    $BtnStartPing.Content = "Polling..."
    
    # Async Background Polling
    $PingScript = {
        param($SyncHash, $Targets)
        foreach ($T in $Targets) {
            # Use embedded C# Async method wrapper via Task waiting for speed
            $Lat = [OmniCore.Extensions.NetworkEngine]::PingAsync($T.Host).GetAwaiter().GetResult()
            
            $SyncHash.Window.Dispatcher.Invoke({
                if ($Lat -eq -1) {
                    $T.Status = "Offline"
                    $T.Latency = "Timeout"
                } else {
                    $T.Status = "Online"
                    $T.Latency = $Lat
                }
                # Trigger UI Refresh
                $SyncHash.LvNoc.Items.Refresh()
            })
        }
        $SyncHash.Window.Dispatcher.Invoke({
            $SyncHash.BtnStartPing.IsEnabled = $true
            $SyncHash.BtnStartPing.Content = "Start Polling"
        })
    }

    $PS = [powershell]::Create().AddScript($PingScript)
    $PS.AddArgument($SyncHash).AddArgument($NocTargets) | Out-Null
    $PS.RunspacePool = $RunspacePool
    $PS.BeginInvoke() | Out-Null
})

# RDP Context Menu for NOC ListView
$RdpMenu = New-Object System.Windows.Controls.ContextMenu
$RdpMenuItem = New-Object System.Windows.Controls.MenuItem
$RdpMenuItem.Header = "Connect via RDP"
$RdpMenuItem.Add_Click({
    if ($LvNoc.SelectedItem) {
        Start-Process "mstsc.exe" -ArgumentList "/v:$($LvNoc.SelectedItem.Host)"
    }
})
$RdpMenu.Items.Add($RdpMenuItem) | Out-Null
$LvNoc.ContextMenu = $RdpMenu

$LvNoc.Add_MouseDoubleClick({
    if ($LvNoc.SelectedItem) {
        Start-Process "mstsc.exe" -ArgumentList "/v:$($LvNoc.SelectedItem.Host)"
    }
})

# ==============================================================================
# 8. AI-INTEROPERABILITY & CONTEXT MANAGER (DEBUG MODE)
# ==============================================================================
if ($DebugMode) {
    $BtnAiContext.Visibility = "Visible"
    $BtnAiContext.Add_Click({
        try {
            $Payload = @{
                OmniCoreVersion = "1.0"
                Timestamp = (Get-Date).ToString("o")
                HealthScore = $SyncHash.HealthScore
                HardwareProfile = $SysInfoText
                Variables = @{
                    IsAdmin = $IsAdmin
                    RunspaceThreads = $RunspacePool.GetAvailableRunspaces()
                }
                Exceptions = $SyncHash.ErrorLog
                ConsoleTail = $SyncHash.ConsoleHistory | Select-Object -Last 100
            }
            
            $JsonStr = $Payload | ConvertTo-Json -Depth 5
            [System.Windows.Clipboard]::SetText($JsonStr)
            [System.Windows.MessageBox]::Show("AI Debug Context copied to clipboard! Paste into Gemini Canvas.", "AI Context Manager", 0, [System.Windows.MessageBoxImage]::Information)
        } catch {
            [System.Windows.MessageBox]::Show("Failed to serialize AI context: $($_.Exception.Message)")
        }
    })
}

# ==============================================================================
# 9. STATE PERSISTENCE (LOAD/SAVE) & EXECUTION
# ==============================================================================
$ConfigFile = "$ConfigDir\config.json"

$Window.Add_Loaded({
    # Run Pre-Flight Async
    $PS = [powershell]::Create().AddScript(${function:Invoke-PreFlightAnalysis})
    $PS.RunspacePool = $RunspacePool
    $PS.BeginInvoke() | Out-Null

    # Load State
    if (Test-Path $ConfigFile) {
        try {
            $Config = Get-Content $ConfigFile | ConvertFrom-Json
            $ChkTask1.IsChecked = $Config.ChkTask1
            $ChkTask2.IsChecked = $Config.ChkTask2
            $ChkTask3.IsChecked = $Config.ChkTask3
            $ChkTask4.IsChecked = $Config.ChkTask4
            $ChkTask5.IsChecked = $Config.ChkTask5
            $ChkTask6.IsChecked = $Config.ChkTask6
            $ChkTask7.IsChecked = $Config.ChkTask7
            $ChkTask8.IsChecked = $Config.ChkTask8
            $ChkTask9.IsChecked = $Config.ChkTask9
            if ($Config.Width) { $Window.Width = $Config.Width }
            if ($Config.Height) { $Window.Height = $Config.Height }
        } catch { }
    }
})

$Window.Add_Closing({
    # Save State
    $Config = @{
        ChkTask1 = [bool]$ChkTask1.IsChecked
        ChkTask2 = [bool]$ChkTask2.IsChecked
        ChkTask3 = [bool]$ChkTask3.IsChecked
        ChkTask4 = [bool]$ChkTask4.IsChecked
        ChkTask5 = [bool]$ChkTask5.IsChecked
        ChkTask6 = [bool]$ChkTask6.IsChecked
        ChkTask7 = [bool]$ChkTask7.IsChecked
        ChkTask8 = [bool]$ChkTask8.IsChecked
        ChkTask9 = [bool]$ChkTask9.IsChecked
        Width = $Window.Width
        Height = $Window.Height
    }
    $Config | ConvertTo-Json | Set-Content $ConfigFile -Force
    
    # Clean up Runspaces
    $RunspacePool.Close()
    $RunspacePool.Dispose()
})

# Show Application (Blocks until closed)
[void]$Window.ShowDialog()
# SIG # Begin signature block
# MIIFiwYJKoZIhvcNAQcCoIIFfDCCBXgCAQExCzAJBgUrDgMCGgUAMGkGCisGAQQB
# gjcCAQSgWzBZMDQGCisGAQQBgjcCAR4wJgIDAQAABBAfzDtgWUsITrck0sYpfvNR
# AgEAAgEAAgEAAgEAAgEAMCEwCQYFKw4DAhoFAAQU3h6+stOA4WJIkLCNzoH0d4Qi
# SgegggMcMIIDGDCCAgCgAwIBAgIQdTnGUb3fnrZCF1K2xTtGMjANBgkqhkiG9w0B
# AQsFADAkMSIwIAYDVQQDDBlDSEVTSS1KRENvZGUtU2lnbmluZy0yMDI2MB4XDTI2
# MDMwNjE0NDY0NVoXDTI3MDMwNjE0NDY0NVowJDEiMCAGA1UEAwwZQ0hFU0ktSkRD
# b2RlLVNpZ25pbmctMjAyNjCCASIwDQYJKoZIhvcNAQEBBQADggEPADCCAQoCggEB
# AMIvE+cjfWSthiMrydvmvgrd9ucGb77R+W5jS2EfE73xAMxLBjZBbfTdh8Ig1Oj2
# aZuTWPwXoETEdh4ocXbtyYX0WDXqnNwSzDGDLKNiMzQ2bJEgfeegSGazOCUXchya
# x82YR81WyxGd4sIqBBC3JpFxr+O6MZHHtqUHkkHyUY1Q8phH40X6UOH+l7AIB3yC
# zxqyEJ68RNQFh4UhD2dS4DneN0xyPlQ/VhXcMF4dONwQz7lSIIgD+iiJzXo9Ka7F
# ZOGm1jtq7i/p3XwLuq3zMxgeHh3VcVWh2QbO2PODgIxtchRMFBkW5BtiBjV5nSs7
# D879uPSkhTEGk2UAHDDsbKkCAwEAAaNGMEQwDgYDVR0PAQH/BAQDAgeAMBMGA1Ud
# JQQMMAoGCCsGAQUFBwMDMB0GA1UdDgQWBBQGI/EgF0UkEE5pOr6J/upQmqqo2jAN
# BgkqhkiG9w0BAQsFAAOCAQEABPRv9v2ibkmhWvzlXApwWNScLZ2c6r1ErdcIYEDf
# UHMPwiWV8ztOT9cK6NunF9VjPSb/dCxu2OU+F+HGl1utqoTtPMV+95p9ctwu12KR
# 20/JxfmfoGu1dTYQYZZeWapbBNOwwPg3GEti2PNHMCI+QBSN3MbnfABwVFs9T2X+
# 7tQaOdAhY1kqp8siaCoCpwcoGWlhDdO6+hCrI3Qz5oWN/hMCrL6Sm3afgDoh8xzB
# fxnNdcwQq2+etj+JM9Gcz+C8fUnlZmKPn+wEsMS+oZqfEUt5HEzEIe8LVuuub/Ah
# 8eTO2IA6ouL9V9TyN0aWtV2l0qoqyoY+odq6v1QPInnLfDGCAdkwggHVAgEBMDgw
# JDEiMCAGA1UEAwwZQ0hFU0ktSkRDb2RlLVNpZ25pbmctMjAyNgIQdTnGUb3fnrZC
# F1K2xTtGMjAJBgUrDgMCGgUAoHgwGAYKKwYBBAGCNwIBDDEKMAigAoAAoQKAADAZ
# BgkqhkiG9w0BCQMxDAYKKwYBBAGCNwIBBDAcBgorBgEEAYI3AgELMQ4wDAYKKwYB
# BAGCNwIBFTAjBgkqhkiG9w0BCQQxFgQUyfOD7HUgQ/Dtl6eYY/lxADWptJYwDQYJ
# KoZIhvcNAQEBBQAEggEAmiebP8+I+rq1Q5Bth1xRxJMC+WE6gQ1OFk0Ojd7Xipj/
# rqRT5LmydqM1zcQen+T++nUs/JieJbnfv2Ia6qHuVHhSPCzTzBulVpB3amdukoMm
# 3ObY58vkELBLUGhMt8DAl9q0L1KafVFt+pcj/3907IT9CoxjeXPJCS3nU0ylM5gV
# xZvONOyr9HFCKkSkV5RPacLCO0sr0JySYRCG8zTwePOx5vON3dHqp0CZAZQ2RLRQ
# lVPYrM1aot53vMFDY09NssV2w95HcUD8J0mwdg9tVUIfFBPyQGjpZKW8t3BeaQBD
# 7CxMtvvtSuWf2UHpphMPTBnLt6Cql6RUBWhHn/DMLw==
# SIG # End signature block
