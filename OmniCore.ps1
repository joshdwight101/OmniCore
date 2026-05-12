<#
.SYNOPSIS
    OmniCore - Enterprise-Class System Administration, Diagnostic, & Repair Suite
.DESCRIPTION
    A clean, modular PowerShell wrapper that dynamically compiles the Core C# library,
    bypassing all previous file corruption issues.
#>
param([switch]$DebugMode)

$ErrorActionPreference = "Stop"

# ==============================================================================
# 1. ELEVATION & CONTEXT
# ==============================================================================
$WindowsPrincipal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $WindowsPrincipal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Start-Process powershell.exe "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" $(if($DebugMode){'-DebugMode'})" -Verb RunAs
    exit
}

Add-Type -AssemblyName PresentationFramework
Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase
Add-Type -AssemblyName System.Windows.Forms

# ==============================================================================
# 2. DYNAMIC C# COMPILATION
# ==============================================================================
$CoreDir = Join-Path $PSScriptRoot "Core"
if (-not (Test-Path $CoreDir)) {
    [System.Windows.MessageBox]::Show("The 'Core' directory is missing. Please create it and add the .cs modules.", "Boot Error", 0, 16)
    exit
}

# Compile all .cs files from the Core directory into memory
$CoreFiles = Get-ChildItem -Path $CoreDir -Filter "*.cs" | Select-Object -ExpandProperty FullName
if (-not ([System.Management.Automation.PSTypeName]'OmniCore.Core.MaintenanceEngine').Type) {
    Add-Type -Path $CoreFiles -ReferencedAssemblies "System", "System.Management", "System.Net.NetworkInformation", "PresentationFramework", "PresentationCore", "WindowsBase", "System.Windows.Forms"
}

# ==============================================================================
# 3. UI INITIALIZATION
# ==============================================================================
# Fetch the pure XAML from our compiled C# UILayouts class
$XAML = [OmniCore.Core.UILayouts]::GetMainWindowXaml()
$StringReader = New-Object System.IO.StringReader $XAML
$XmlReader = [System.Xml.XmlReader]::Create($StringReader)
$Window = [System.Windows.Markup.XamlReader]::Load($XmlReader)

$SyncHash = [hashtable]::Synchronized(@{})
$SyncHash.Window = $Window
$SyncHash.CancelTasks = $false

# Map WPF Elements
$Controls = @(
    "MenuExit", "NavMaintenance", "NavSysInfo", "NavNetInfo", "NavNetDiag", "NavNoc", "NavUsers", "NavShortcuts", "NavIntegrity",
    "ViewMaintenance", "ViewSysInfo", "ViewNetInfo", "ViewNetDiag", "ViewNoc", "ViewUsers", "ViewShortcuts", "ViewIntegrity",
    "BtnRunTasks", "BtnStopTasks", "BtnSelectAll", "TxtConsole", "ProgBar", "BtnRunIntegrity", "LvIntegrity",
    "LvSysInfo", "TxtSysInfoSummary", "LvNetInfo", "LvUsers", "BtnUserRefresh", "BtnUserLogoffAll"
)

foreach ($Ctrl in $Controls) { 
    Set-Variable -Name $Ctrl -Value $Window.FindName($Ctrl)
    $SyncHash.$Ctrl = $Window.FindName($Ctrl) 
}

# Setup Runspace Pool with WPF Assemblies Pre-Loaded
$iss = [System.Management.Automation.Runspaces.InitialSessionState]::CreateDefault()
$iss.Assemblies.Add("PresentationFramework")
$iss.Assemblies.Add("PresentationCore")
$iss.Assemblies.Add("WindowsBase")
$RunspacePool = [System.Management.Automation.Runspaces.RunspaceFactory]::CreateRunspacePool(1, 15, $iss, $Host)
$RunspacePool.Open()
$SyncHash.Pool = $RunspacePool

# ==============================================================================
# 4. EVENT BINDINGS
# ==============================================================================
$MenuExit.Add_Click({ $Window.Close() })

# Sidebar Navigation
$MapNav = @{
    "NavMaintenance" = $ViewMaintenance; "NavSysInfo" = $ViewSysInfo; "NavNetInfo" = $ViewNetInfo
    "NavNetDiag" = $ViewNetDiag; "NavNoc" = $ViewNoc; "NavUsers" = $ViewUsers; 
    "NavShortcuts" = $ViewShortcuts; "NavIntegrity" = $ViewIntegrity
}

foreach ($navKey in $MapNav.Keys) {
    $btn = $Window.FindName($navKey)
    $btn.Add_Click({ 
        foreach ($k in $MapNav.Keys) { $Window.FindName($k).Background = "Transparent" }
        $this.Background = "#007ACC"
        foreach ($v in $MapNav.Values) { $v.Visibility = "Collapsed" }
        $MapNav[$this.Name].Visibility = "Visible" 
    })
}

# Maintenance Execution linked to C# Engine
$BtnStopTasks.Add_Click({ 
    $SyncHash.CancelTasks = $true
    $BtnStopTasks.Content = "Stopping..."
    $BtnStopTasks.IsEnabled = $false 
})

$BtnRunTasks.Add_Click({
    $Tasks = New-Object System.Collections.Generic.List[string]
    if ($Window.FindName("ChkLogoffOther").IsChecked) { $Tasks.Add("LogoffOther") }
    if ($Window.FindName("ChkGPUpdate").IsChecked) { $Tasks.Add("GPUpdate") }
    if ($Window.FindName("ChkIpconfig").IsChecked) { $Tasks.Add("Ipconfig") }
    if ($Window.FindName("ChkWinget").IsChecked) { $Tasks.Add("Winget") }
    if ($Window.FindName("ChkTemp").IsChecked) { $Tasks.Add("Temp") }
    if ($Window.FindName("ChkCleanMgr").IsChecked) { $Tasks.Add("CleanMgr") }
    if ($Window.FindName("ChkDismSfc").IsChecked) { $Tasks.Add("DismSfc") }
    
    if ($Tasks.Count -eq 0) { return }
    
    $BtnRunTasks.IsEnabled = $false
    $BtnStopTasks.IsEnabled = $true
    $BtnStopTasks.Content = "Stop Tasks"
    $SyncHash.CancelTasks = $false
    
    $ExecBlock = {
        param($SyncHash, $TasksToRun)
        
        # Define the C# Action callbacks to update the WPF UI securely
        $logger = [System.Action[string, int]]{
            param($msg, $prog)
            $SyncHash.Window.Dispatcher.Invoke([System.Action]{
                $SyncHash.TxtConsole.AppendText("$msg`n")
                $SyncHash.TxtConsole.ScrollToEnd()
                if ($prog -ge 0) { $SyncHash.ProgBar.Value = $prog }
            })
        }
        $cancelCheck = [System.Func[bool]]{ return $SyncHash.CancelTasks }

        # Execute backend C# Modular Library
        [OmniCore.Core.MaintenanceEngine]::RunMaintenance($TasksToRun, $logger, $cancelCheck, $false)
        
        $SyncHash.Window.Dispatcher.Invoke([System.Action]{
            $SyncHash.BtnRunTasks.IsEnabled = $true
            $SyncHash.BtnStopTasks.IsEnabled = $false
        })
    }

    $PS = [powershell]::Create().AddScript($ExecBlock).AddArgument($SyncHash).AddArgument($Tasks)
    $PS.RunspacePool = $RunspacePool
    $PS.BeginInvoke() | Out-Null
})

# Integrity Scanner Linked to C# Engine
$BtnRunIntegrity.Add_Click({
    $BtnRunIntegrity.IsEnabled = $false
    
    $IntList = New-Object System.Collections.ObjectModel.ObservableCollection[object]
    $LvIntegrity.ItemsSource = $IntList

    $adder = [System.Action[object]]{ param($item) $Window.Dispatcher.Invoke([System.Action]{ $IntList.Add($item) }) }
    $logger = [System.Action[string]]{ param($msg) $Window.Dispatcher.Invoke([System.Action]{ $TxtConsole.AppendText("$msg`n"); $TxtConsole.ScrollToEnd() }) }
    
    $ScanBlock = {
        param($SyncHash, $adder, $logger)
        [OmniCore.Core.IntegrityScanner]::RunScan($adder, $logger)
        $SyncHash.Window.Dispatcher.Invoke([System.Action]{ $SyncHash.BtnRunIntegrity.IsEnabled = $true })
    }

    $PS = [powershell]::Create().AddScript($ScanBlock).AddArgument($SyncHash).AddArgument($adder).AddArgument($logger)
    $PS.RunspacePool = $RunspacePool
    $PS.BeginInvoke() | Out-Null
})

# Load Data Grids
$Window.Add_Loaded({
    $summary = ""
    $LvSysInfo.ItemsSource = [OmniCore.Core.SystemQuery]::GetSystemDetails([ref]$summary)
    $TxtSysInfoSummary.Text = $summary
    $LvNetInfo.ItemsSource = [OmniCore.Core.SystemQuery]::GetNetworkAdapters()
    $LvUsers.ItemsSource = [OmniCore.Core.SystemQuery]::GetUsers([System.Diagnostics.Process]::GetCurrentProcess().SessionId)
})

[void]$Window.ShowDialog()
