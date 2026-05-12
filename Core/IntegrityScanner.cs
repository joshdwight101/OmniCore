// File: Core/IntegrityScanner.cs
using System;
using System.Diagnostics;
using System.Management;

namespace OmniCore.Core
{
    public static class IntegrityScanner
    {
        public static void RunScan(Action<IntegrityItem> addItem, Action<string> log)
        {
            log(">>> INITIALIZING INTELLIGENT INTEGRITY SCANNER <<<");
            int score = 100;

            // 1. SMART
            bool smartFail = false;
            try { using(var searcher = new ManagementObjectSearcher(@"root\wmi", "SELECT PredictFailure FROM MSStorageDriver_FailurePredictStatus")) { foreach(var o in searcher.Get()) { if ((bool)o["PredictFailure"]) smartFail = true; } } } catch {}
            if (smartFail) { addItem(new IntegrityItem { Component="Physical Disk (S.M.A.R.T.)", Status="FAIL", Details="A drive is reporting imminent hardware failure!" }); score -= 50; log("[ERROR] SMART predictive failure detected!"); }
            else { addItem(new IntegrityItem { Component="Physical Disk (S.M.A.R.T.)", Status="Healthy", Details="No predictive failures detected." }); log("[OK] Storage Hardware SMART status is Healthy."); }

            // 2. NTFS
            string dirty = "";
            try { Process p = new Process { StartInfo = new ProcessStartInfo("fsutil.exe", "dirty query C:") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } }; p.Start(); dirty = p.StandardOutput.ReadToEnd(); p.WaitForExit(); } catch {}
            if (dirty.Contains("is NOT dirty")) { addItem(new IntegrityItem { Component="NTFS File System", Status="Clean", Details="Volume C: dirty bit is correctly cleared." }); log("[OK] NTFS Volume C: is Clean."); }
            else { addItem(new IntegrityItem { Component="NTFS File System", Status="WARNING", Details="Volume is dirty. CHKDSK required." }); score -= 20; log("[WARN] NTFS Dirty Bit is set."); }

            // 3. Component Servicing
            log("Starting DISM /CheckHealth...");
            string dism = "";
            try { Process p = new Process { StartInfo = new ProcessStartInfo("dism.exe", "/Online /Cleanup-Image /CheckHealth") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } }; p.Start(); dism = p.StandardOutput.ReadToEnd(); p.WaitForExit(); } catch {}
            if (dism.Contains("No component store corruption detected")) { addItem(new IntegrityItem { Component="Component Servicing", Status="Healthy", Details="Component store is fully intact." }); log("[OK] DISM reports Component Store is intact."); }
            else { addItem(new IntegrityItem { Component="Component Servicing", Status="CORRUPT", Details="Corruption detected. Attempting automated DISM RestoreHealth is recommended." }); score -= 40; log("[ERROR] DISM found Component Store Corruption!"); }

            log($">>> SCAN COMPLETE. OVERALL HEALTH SCORE: {score} / 100 <<<");
        }
    }
}