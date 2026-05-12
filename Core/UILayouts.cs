// File: Core/UILayouts.cs
namespace OmniCore.Core
{
    public static class UILayouts
    {
        public static string GetMainWindowXaml()
        {
            return @"
            <Window xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" 
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" 
                    xmlns:sys=""clr-namespace:System.Windows;assembly=PresentationFramework""
                    Title=""OmniCore Enterprise"" Height=""900"" Width=""1250"" 
                    Background=""#1E1E1E"" Foreground=""#E0E0E0"" WindowStartupLocation=""CenterScreen"" FontFamily=""Segoe UI"">
                <Window.Resources>
                    <SolidColorBrush x:Key=""{x:Static sys:SystemColors.HighlightBrushKey}"" Color=""#007ACC""/>
                    <SolidColorBrush x:Key=""{x:Static sys:SystemColors.HighlightTextBrushKey}"" Color=""White""/>
                    <SolidColorBrush x:Key=""{x:Static sys:SystemColors.InactiveSelectionHighlightBrushKey}"" Color=""#3E3E42""/>
                    <SolidColorBrush x:Key=""{x:Static sys:SystemColors.InactiveSelectionHighlightTextBrushKey}"" Color=""White""/>
                    <SolidColorBrush x:Key=""{x:Static sys:SystemColors.MenuBrushKey}"" Color=""#2D2D30""/>
                    <SolidColorBrush x:Key=""{x:Static sys:SystemColors.MenuTextBrushKey}"" Color=""White""/>
                    
                    <Style TargetType=""Button""><Setter Property=""Background"" Value=""#333337""/><Setter Property=""Foreground"" Value=""White""/><Setter Property=""Padding"" Value=""10,5""/><Setter Property=""BorderThickness"" Value=""0""/><Setter Property=""Cursor"" Value=""Hand""/></Style>
                    <Style TargetType=""TextBlock""><Setter Property=""Foreground"" Value=""#E0E0E0""/></Style>
                    <Style TargetType=""CheckBox""><Setter Property=""Foreground"" Value=""White""/><Setter Property=""Margin"" Value=""0,6""/></Style>
                    <Style TargetType=""RadioButton""><Setter Property=""Foreground"" Value=""White""/><Setter Property=""Margin"" Value=""10,0""/></Style>
                    <Style TargetType=""GridViewColumnHeader""><Setter Property=""Background"" Value=""#333337""/><Setter Property=""Foreground"" Value=""White""/><Setter Property=""Padding"" Value=""5""/></Style>
                    <Style TargetType=""ContextMenu""><Setter Property=""Background"" Value=""#2D2D30""/><Setter Property=""Foreground"" Value=""White""/><Setter Property=""BorderBrush"" Value=""#454545""/><Setter Property=""BorderThickness"" Value=""1""/></Style>
                    <Style TargetType=""MenuItem"">
                        <Setter Property=""Foreground"" Value=""White""/>
                        <Style.Triggers><Trigger Property=""IsHighlighted"" Value=""True""><Setter Property=""Background"" Value=""#007ACC""/><Setter Property=""Foreground"" Value=""White""/></Trigger></Style.Triggers>
                    </Style>
                    <Style TargetType=""ListViewItem"">
                        <Setter Property=""Foreground"" Value=""White""/><Setter Property=""HorizontalContentAlignment"" Value=""Stretch""/>
                        <Style.Triggers><Trigger Property=""IsSelected"" Value=""True""><Setter Property=""Background"" Value=""#007ACC""/><Setter Property=""Foreground"" Value=""White""/></Trigger><Trigger Property=""IsMouseOver"" Value=""True""><Setter Property=""Background"" Value=""#3E3E42""/></Trigger></Style.Triggers>
                    </Style>
                </Window.Resources>
                <DockPanel>
                    <Menu DockPanel.Dock=""Top"" Background=""#2D2D30"" Foreground=""White"" Padding=""5,2"">
                        <MenuItem Header=""File""><MenuItem x:Name=""MenuExit"" Header=""Exit""/></MenuItem>
                        <MenuItem Header=""Options""><MenuItem x:Name=""MenuSettings"" Header=""Settings &amp; Logging""/></MenuItem>
                        <MenuItem Header=""Help""><MenuItem x:Name=""MenuViewHelp"" Header=""View Help Documentation""/><Separator Background=""#555""/><MenuItem x:Name=""MenuAbout"" Header=""About OmniCore""/></MenuItem>
                    </Menu>
                    <Grid>
                        <Grid.ColumnDefinitions><ColumnDefinition Width=""230""/><ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                        <Border Grid.Column=""0"" Background=""#252526"" BorderBrush=""#3E3E42"" BorderThickness=""0,0,1,0"">
                            <StackPanel Margin=""15"">
                                <TextBlock Text=""OMNICORE"" FontSize=""26"" FontWeight=""Bold"" Foreground=""#007ACC"" Margin=""0,0,0,20""/>
                                <ScrollViewer VerticalScrollBarVisibility=""Auto"" Height=""500"">
                                    <StackPanel>
                                        <Button x:Name=""NavMaintenance"" Content=""Maintenance Tasks"" Height=""40"" Margin=""0,0,0,5"" FontWeight=""Bold"" Background=""#007ACC""/>
                                        <Button x:Name=""NavSysInfo"" Content=""System Info"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavNetInfo"" Content=""Network Info"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavNetDiag"" Content=""Network Diagnostics"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavNoc"" Content=""Network Monitor"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavUsers"" Content=""User Management"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavShortcuts"" Content=""Administrative Shortcuts"" Height=""40"" Margin=""0,0,0,5""/>
                                        <Button x:Name=""NavIntegrity"" Content=""System Integrity Check"" Height=""40"" Margin=""0,0,0,5""/>
                                    </StackPanel>
                                </ScrollViewer>
                                <TextBlock Text=""System Info (Dbl-Click to Copy)"" FontSize=""11"" Foreground=""#858585"" Margin=""0,15,0,5""/>
                                <TextBox x:Name=""TxtSysInfoSummary"" Background=""Transparent"" Foreground=""#A9A9A9"" BorderThickness=""0"" TextWrapping=""Wrap"" IsReadOnly=""True"" Cursor=""Hand""/>
                                <Button x:Name=""BtnAiContext"" Content=""AI Debug Context"" Height=""40"" Margin=""0,20,0,0"" Background=""#68217A"" Visibility=""Collapsed""/>
                            </StackPanel>
                        </Border>
                        <Grid Grid.Column=""1"">
                            <Grid.RowDefinitions><RowDefinition Height=""*""/><RowDefinition Height=""Auto""/><RowDefinition Height=""200""/></Grid.RowDefinitions>
                            <Grid Grid.Row=""0"" Margin=""20"">
                                <!-- VIEWS -->
                                <Grid x:Name=""ViewMaintenance"" Visibility=""Visible"">
                                    <Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/><RowDefinition Height=""Auto""/></Grid.RowDefinitions>
                                    <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,10""><TextBlock Text=""Sequential Maintenance Queue"" FontSize=""20"" FontWeight=""SemiBold"" VerticalAlignment=""Center""/><Button x:Name=""BtnSelectAll"" Content=""Select All"" Width=""100"" Margin=""30,0,0,0"" Background=""#3E3E42""/></StackPanel>
                                    <ScrollViewer Grid.Row=""1"" VerticalScrollBarVisibility=""Auto"">
                                        <Grid>
                                            <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""*""/><ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                                            <StackPanel Grid.Column=""0"" Margin=""0,0,10,0"">
                                                <TextBlock Text=""[ Session Updates ]"" FontWeight=""Bold"" Foreground=""#007ACC"" Margin=""0,0,0,5""/>
                                                <CheckBox x:Name=""ChkLogoffOther"" Content=""Logoff All Other Users"" Foreground=""#FF5E5E""/>
                                                <CheckBox x:Name=""ChkGPUpdate"" Content=""Force GPUpdate""/>
                                                <CheckBox x:Name=""ChkIpconfig"" Content=""IPConfig Sweep""/>
                                                <CheckBox x:Name=""ChkRdpAssoc"" Content=""Set RDP Assoc"" Foreground=""#FF5E5E""/>
                                                <CheckBox x:Name=""ChkWU"" Content=""Reset Windows Updates"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkInstallWU"" Content=""Install Windows Updates""/>
                                                <CheckBox x:Name=""ChkWinget"" Content=""Winget Upgrade All""/>
                                                <CheckBox x:Name=""ChkDefQuick"" Content=""Defender: Quick Scan""/>
                                                <CheckBox x:Name=""ChkDefFull"" Content=""Defender: Full Scan""/>
                                                <CheckBox x:Name=""ChkDefOffline"" Content=""Defender: Offline Scan"" Foreground=""#FF5E5E""/>
                                            </StackPanel>
                                            <StackPanel Grid.Column=""1"" Margin=""10,0,10,0"">
                                                <TextBlock Text=""[ Storage Cleanup ]"" FontWeight=""Bold"" Foreground=""#007ACC"" Margin=""0,0,0,5""/>
                                                <CheckBox x:Name=""ChkTemp"" Content=""Clear Temp Directories"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkRecycle"" Content=""Empty Recycle Bins"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkDeliveryOpt"" Content=""Clear Delivery Cache""/>
                                                <CheckBox x:Name=""ChkWinOld"" Content=""Remove Windows.old"" Foreground=""#FF5E5E""/>
                                                <CheckBox x:Name=""ChkDell"" Content=""Clear Dell Remediation"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkCleanMgr"" Content=""Run CleanMgr (Full)"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkSpooler"" Content=""Reset Print Spooler""/>
                                                <CheckBox x:Name=""ChkEvents"" Content=""Clear Event Logs"" Foreground=""#FF5E5E""/>
                                                <CheckBox x:Name=""ChkProfiles"" Content=""Clear User Profiles (>90 Days)"" Foreground=""#FF5E5E""/>
                                            </StackPanel>
                                            <StackPanel Grid.Column=""2"" Margin=""10,0,0,0"">
                                                <TextBlock Text=""[ Integrity Optimization ]"" FontWeight=""Bold"" Foreground=""#007ACC"" Margin=""0,0,0,5""/>
                                                <CheckBox x:Name=""ChkChkdsk"" Content=""CHKDSK Online Scan""/>
                                                <CheckBox x:Name=""ChkDismAnalyze"" Content=""DISM Analyze Store""/>
                                                <CheckBox x:Name=""ChkDismCleanup"" Content=""DISM Cleanup"" Foreground=""#FF5E5E""/>
                                                <CheckBox x:Name=""ChkDismReset"" Content=""DISM ResetBase"" Foreground=""#FF5E5E""/>
                                                <CheckBox x:Name=""ChkDismSfc"" Content=""DISM/SFC Repair"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkDefrag"" Content=""Defrag C: Drive""/>
                                                <CheckBox x:Name=""ChkRetrim"" Content=""ReTrim C: Drive"" IsChecked=""True""/>
                                                <CheckBox x:Name=""ChkSmartOpt"" Content=""Smart Optimize (SSD/HDD)"" Foreground=""#FF5E5E""/>
                                            </StackPanel>
                                        </Grid>
                                    </ScrollViewer>
                                    <StackPanel Grid.Row=""2"" Margin=""0,15,0,0"">
                                        <TextBlock Text=""Post-Maintenance Action"" FontWeight=""Bold"" Margin=""0,0,0,10""/>
                                        <StackPanel Orientation=""Horizontal"" Margin=""0,0,0,15""><RadioButton x:Name=""RadPostNone"" Content=""No Post-Action"" IsChecked=""True""/><RadioButton x:Name=""RadPostReboot"" Content=""Reboot Immediately"" Foreground=""#FF5E5E""/></StackPanel>
                                        <StackPanel Orientation=""Horizontal""><Button x:Name=""BtnRunTasks"" Content=""Run Selected Tasks"" Width=""160"" Height=""40"" Background=""#007ACC"" FontWeight=""Bold""/><Button x:Name=""BtnStopTasks"" Content=""Stop Tasks"" Width=""100"" Height=""40"" Margin=""15,0,0,0"" Background=""#DC3545"" FontWeight=""Bold"" IsEnabled=""False""/></StackPanel>
                                    </StackPanel>
                                </Grid>
                                <Grid x:Name=""ViewSysInfo"" Visibility=""Collapsed""><TextBlock Text=""System Information"" FontSize=""20"" FontWeight=""SemiBold"" Margin=""0,0,0,15"" VerticalAlignment=""Top""/><ListView x:Name=""LvSysInfo"" Background=""#252526"" BorderThickness=""0"" Margin=""0,35,0,0""><ListView.View><GridView><GridViewColumn Header=""Property"" Width=""250"" DisplayMemberBinding=""{Binding Property}""/><GridViewColumn Header=""Value"" Width=""600"" DisplayMemberBinding=""{Binding Value}""/></GridView></ListView.View></ListView></Grid>
                                <Grid x:Name=""ViewNetInfo"" Visibility=""Collapsed""><TextBlock Text=""Network Adapters"" FontSize=""20"" FontWeight=""SemiBold"" Margin=""0,0,0,15"" VerticalAlignment=""Top""/><ListView x:Name=""LvNetInfo"" Background=""#252526"" BorderThickness=""0"" Margin=""0,35,0,0""><ListView.View><GridView><GridViewColumn Header=""Adapter Property"" Width=""250"" DisplayMemberBinding=""{Binding Property}""/><GridViewColumn Header=""Value"" Width=""600"" DisplayMemberBinding=""{Binding Value}""/></GridView></ListView.View></ListView></Grid>
                                <Grid x:Name=""ViewNetDiag"" Visibility=""Collapsed""><Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions><StackPanel Orientation=""Horizontal"" Margin=""0,0,0,20""><TextBlock Text=""Target (IP/Hostname):"" VerticalAlignment=""Center"" Margin=""0,0,10,0""/><TextBox x:Name=""TxtDiagTarget"" Width=""200"" Height=""25"" Background=""#333337"" Foreground=""White""/><TextBlock Text=""TCP Port:"" VerticalAlignment=""Center"" Margin=""20,0,10,0""/><TextBox x:Name=""TxtDiagPort"" Width=""60"" Height=""25"" Text=""443"" Background=""#333337"" Foreground=""White""/></StackPanel><ScrollViewer Grid.Row=""1""><WrapPanel x:Name=""WrapDiag""/></ScrollViewer></Grid>
                                <Grid x:Name=""ViewNoc"" Visibility=""Collapsed""><Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions><StackPanel Margin=""0,0,0,15""><StackPanel Orientation=""Horizontal""><TextBox x:Name=""TxtNocTarget"" Width=""180"" Height=""25"" Background=""#333337"" Foreground=""White""/><Button x:Name=""BtnNocAdd"" Content=""Add"" Width=""70"" Margin=""10,0,0,0"" Background=""#3E3E42""/><Button x:Name=""BtnNocRemove"" Content=""Remove Selected"" Width=""120"" Margin=""10,0,0,0"" Background=""#3E3E42""/><Button x:Name=""BtnNocStart"" Content=""Start Monitor"" Width=""120"" Height=""30"" Margin=""40,0,0,0"" Background=""#28A745"" FontWeight=""Bold""/></StackPanel></StackPanel><ListView x:Name=""LvNoc"" Grid.Row=""1"" Background=""#252526"" BorderThickness=""0""><ListView.View><GridView><GridViewColumn Header=""Target"" Width=""200"" DisplayMemberBinding=""{Binding Target}""/><GridViewColumn Header=""Status"" Width=""100"" DisplayMemberBinding=""{Binding Status}""/><GridViewColumn Header=""Last Checked"" Width=""150"" DisplayMemberBinding=""{Binding LastChecked}""/></GridView></ListView.View></ListView></Grid>
                                <Grid x:Name=""ViewUsers"" Visibility=""Collapsed""><Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions><StackPanel Orientation=""Horizontal"" Margin=""0,0,0,15""><Button x:Name=""BtnUserRefresh"" Content=""Refresh List"" Width=""120"" Height=""35"" Background=""#007ACC"" FontWeight=""Bold""/><Button x:Name=""BtnUserLogoffAll"" Content=""Log Off All Users"" Width=""150"" Height=""35"" Margin=""20,0,0,0"" Background=""#DC3545"" FontWeight=""Bold""/></StackPanel><ListView x:Name=""LvUsers"" Grid.Row=""1"" Background=""#252526"" BorderThickness=""0""><ListView.View><GridView><GridViewColumn Header=""Username"" Width=""150"" DisplayMemberBinding=""{Binding Username}""/><GridViewColumn Header=""Session Name"" Width=""150"" DisplayMemberBinding=""{Binding SessionName}""/><GridViewColumn Header=""ID"" Width=""50"" DisplayMemberBinding=""{Binding ID}""/><GridViewColumn Header=""State"" Width=""100"" DisplayMemberBinding=""{Binding State}""/></GridView></ListView.View></ListView></Grid>
                                <Grid x:Name=""ViewShortcuts"" Visibility=""Collapsed""><Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions><StackPanel Orientation=""Horizontal"" Margin=""0,0,0,15""><TextBlock Text=""Administrative Shortcuts"" FontSize=""20"" FontWeight=""SemiBold"" VerticalAlignment=""Center""/></StackPanel><ListView x:Name=""LvShortcuts"" Grid.Row=""1"" Background=""#252526"" BorderThickness=""0""><ListView.View><GridView><GridViewColumn Header=""Tool Name (Dbl-Click to Launch)"" Width=""230"" DisplayMemberBinding=""{Binding Name}""/><GridViewColumn Header=""Command"" Width=""150"" DisplayMemberBinding=""{Binding Command}""/></GridView></ListView.View></ListView></Grid>
                                <Grid x:Name=""ViewIntegrity"" Visibility=""Collapsed""><Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions><StackPanel Orientation=""Horizontal"" Margin=""0,0,0,15""><Button x:Name=""BtnRunIntegrity"" Content=""Run Comprehensive Scan"" Height=""40"" Background=""#007ACC"" FontWeight=""Bold""/></StackPanel><ListView x:Name=""LvIntegrity"" Grid.Row=""1"" Background=""#252526"" BorderThickness=""0""><ListView.View><GridView><GridViewColumn Header=""Component"" Width=""250"" DisplayMemberBinding=""{Binding Component}""/><GridViewColumn Header=""Status"" Width=""100"" DisplayMemberBinding=""{Binding Status}""/><GridViewColumn Header=""Details"" Width=""450"" DisplayMemberBinding=""{Binding Details}""/></GridView></ListView.View></ListView></Grid>
                            </Grid>
                            <GridSplitter Grid.Row=""1"" Height=""5"" HorizontalAlignment=""Stretch"" Background=""#3E3E42"" Cursor=""SizeNS""/>
                            <Grid Grid.Row=""2"" Background=""#0C0C0C""><Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""*""/></Grid.RowDefinitions><ProgressBar x:Name=""ProgBar"" Grid.Row=""0"" Height=""6"" Minimum=""0"" Maximum=""100"" Foreground=""#007ACC"" Background=""#1E1E1E"" BorderThickness=""0""/><TextBox x:Name=""TxtConsole"" Grid.Row=""1"" Background=""Transparent"" Foreground=""#00FF00"" FontFamily=""Consolas"" FontSize=""12"" BorderThickness=""0"" IsReadOnly=""True"" TextWrapping=""Wrap"" VerticalScrollBarVisibility=""Auto"" Margin=""5"" Text=""[OmniCore Terminal Initialized...]&#x0a;""/>
                            </Grid>
                        </Grid>
                    </Grid>
                </DockPanel>
            </Window>";
        }
    }
}