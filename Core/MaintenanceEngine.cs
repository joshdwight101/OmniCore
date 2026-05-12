// File: Core/MaintenanceEngine.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace OmniCore.Core
{
    public static class MaintenanceEngine
    {
        public static void RunMaintenance(List<string> tasks, Action<string, int> logCallback, Func<bool> checkCancel, bool doReboot)
        {
            logCallback("=== INITIALIZING MAINTENANCE SEQUENCE ===", 0);
            int total = tasks.Count; int curr = 0;

            foreach (var task in tasks)
            {
                if (checkCancel()) { logCallback("--- ABORTED BY USER ---", -1); break; }
                curr++;
                logCallback($"=== Phase: {task} ===", (int)Math.Round(((double)curr / total) * 100));

                try {
                    switch (task) {
                        case "LogoffOther":
                            int csid = Process.GetCurrentProcess().SessionId;
                            Process pQuser = new Process { StartInfo = new ProcessStartInfo("quser.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } };
                            pQuser.Start(); string qOut = pQuser.StandardOutput.ReadToEnd(); pQuser.WaitForExit();
                            if (!string.IsNullOrEmpty(qOut) && !qOut.Contains("No User exists")) {
                                foreach(var line in qOut.Split(new[] {'\r','\n'}, StringSplitOptions.RemoveEmptyEntries).Skip(1)) {
                                    var parts = line.Replace(">","").Trim().Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries);
                                    string id = parts.Length >= 3 ? (Regex.IsMatch(parts[1], @"^\d+$") ? parts[1] : parts[2]) : null;
                                    if (id != null && int.TryParse(id, out int parsedId) && parsedId != csid) {
                                        Process.Start(new ProcessStartInfo("logoff.exe", id) { CreateNoWindow = true, UseShellExecute = false });
                                    }
                                }
                            }
                            break;
                        case "GPUpdate": InvokeClean("cmd.exe", "/c echo N | gpupdate.exe /force", logCallback, checkCancel); break;
                        case "Ipconfig": InvokeClean("ipconfig.exe", "/release", logCallback, checkCancel); InvokeClean("ipconfig.exe", "/flushdns", logCallback, checkCancel); InvokeClean("ipconfig.exe", "/renew", logCallback, checkCancel); break;
                        case "RdpAssoc": InvokeClean("cmd.exe", "/c assoc .rdp=RemoteDesktop.Connection", logCallback, checkCancel); break;
                        case "WU": InvokeClean("cmd.exe", "/c net stop wuauserv & net stop bits & net stop cryptsvc", logCallback, checkCancel); try { Directory.Delete($@"{Environment.GetEnvironmentVariable("windir")}\SoftwareDistribution\Download", true); } catch {} InvokeClean("cmd.exe", "/c net start wuauserv", logCallback, checkCancel); break;
                        case "InstallWU": InvokeClean("UsoClient.exe", "StartInteractiveScan", logCallback, checkCancel); break;
                        case "Winget": InvokeClean("winget.exe", "upgrade --all --include-unknown --accept-package-agreements", logCallback, checkCancel); break;
                        case "DefQuick": InvokeClean("powershell.exe", "-c Start-MpScan -ScanType QuickScan", logCallback, checkCancel); break;
                        case "DefFull": InvokeClean("powershell.exe", "-c Start-MpScan -ScanType FullScan", logCallback, checkCancel); break;
                        case "DefOffline": InvokeClean("powershell.exe", "-c Start-MpWDOScan", logCallback, checkCancel); break;
                        case "Temp": try { foreach(var f in Directory.GetFiles($@"{Environment.GetEnvironmentVariable("TEMP")}")) File.Delete(f); } catch {} break;
                        case "Recycle": InvokeClean("powershell.exe", "-c Clear-RecycleBin -Force", logCallback, checkCancel); break;
                        case "DeliveryOpt": try { Directory.Delete($@"{Environment.GetEnvironmentVariable("windir")}\SoftwareDistribution\DeliveryOptimization", true); } catch {} break;
                        case "WinOld": try { Directory.Delete(@"C:\Windows.old", true); } catch {} break;
                        case "Dell": try { Directory.Delete(@"C:\ProgramData\Dell\SARemediation\SystemRepair", true); } catch {} break;
                        case "CleanMgr": InvokeClean("cleanmgr.exe", "/sagerun:1", logCallback, checkCancel); break;
                        case "Spooler": InvokeClean("cmd.exe", "/c net stop Spooler", logCallback, checkCancel); try { Directory.Delete($@"{Environment.GetEnvironmentVariable("windir")}\System32\spool\PRINTERS", true); } catch {} InvokeClean("cmd.exe", "/c net start Spooler", logCallback, checkCancel); break;
                        case "Events": InvokeClean("powershell.exe", "-c \"wevtutil el | ForEach-Object { wevtutil cl $_ 2>$null }\"", logCallback, checkCancel); break;
                        case "Chkdsk": InvokeClean("chkdsk.exe", "C: /scan", logCallback, checkCancel); break;
                        case "DismAnalyze": InvokeClean("dism.exe", "/Online /Cleanup-Image /AnalyzeComponentStore", logCallback, checkCancel); break;
                        case "DismCleanup": InvokeClean("dism.exe", "/Online /Cleanup-Image /StartComponentCleanup", logCallback, checkCancel); break;
                        case "DismReset": InvokeClean("dism.exe", "/Online /Cleanup-Image /StartComponentCleanup /ResetBase", logCallback, checkCancel); break;
                        case "DismSfc": InvokeClean("dism.exe", "/Online /Cleanup-Image /RestoreHealth", logCallback, checkCancel); InvokeClean("sfc.exe", "/scannow", logCallback, checkCancel); break;
                        case "Defrag": InvokeClean("defrag.exe", "C: /O /H /U /V", logCallback, checkCancel); break;
                        case "Retrim": InvokeClean("defrag.exe", "C: /L /U /V", logCallback, checkCancel); break;
                        case "SmartOpt": InvokeClean("powershell.exe", "-c Optimize-Volume -DriveLetter C -ReTrim -Verbose", logCallback, checkCancel); break;
                    }
                } catch (Exception ex) { logCallback($"ERROR during {task}: {ex.Message}", -1); }
            }

            if (!checkCancel()) { logCallback("=== ALL TASKS COMPLETED ===", 100); }
            if (!checkCancel() && doReboot) { logCallback("Rebooting in 60s...", -1); Process.Start("shutdown.exe", "/r /t 60"); }
        }

        private static void InvokeClean(string exe, string args, Action<string, int> log, Func<bool> checkCancel)
        {
            log($"Executing: {exe} {args}", -1);
            Process p = new Process { StartInfo = new ProcessStartInfo(exe, args) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } };
            p.Start();
            while (!p.HasExited) {
                if (checkCancel()) { try { p.Kill(); } catch { } log("--- PROCESS TERMINATED ---", -1); break; }
                Thread.Sleep(100);
            }
        }
    }
}