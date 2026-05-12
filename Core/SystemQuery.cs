// File: Core/SystemQuery.cs
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;

namespace OmniCore.Core
{
    public static class SystemQuery
    {
        private static string GetWmi(string query, string prop)
        {
            try { using (var s = new ManagementObjectSearcher(query)) { foreach (var o in s.Get()) return o[prop]?.ToString() ?? ""; } } catch {}
            return "";
        }

        public static ObservableCollection<SysInfoItem> GetSystemDetails(out string summary)
        {
            var list = new ObservableCollection<SysInfoItem>();
            string osCap = GetWmi("SELECT Caption FROM Win32_OperatingSystem", "Caption");
            string osArch = GetWmi("SELECT OSArchitecture FROM Win32_OperatingSystem", "OSArchitecture");
            string osVer = GetWmi("SELECT Version FROM Win32_OperatingSystem", "Version");
            string osBuild = GetWmi("SELECT BuildNumber FROM Win32_OperatingSystem", "BuildNumber");
            string biosSer = GetWmi("SELECT SerialNumber FROM Win32_BIOS", "SerialNumber");
            if (string.IsNullOrWhiteSpace(biosSer)) biosSer = "UNKNOWN-PC";
            string biosVer = GetWmi("SELECT SMBIOSBIOSVersion FROM Win32_BIOS", "SMBIOSBIOSVersion");
            
            string csDomain = GetWmi("SELECT Domain FROM Win32_ComputerSystem", "Domain");
            string csManuf = GetWmi("SELECT Manufacturer FROM Win32_ComputerSystem", "Manufacturer");
            string csModel = GetWmi("SELECT Model FROM Win32_ComputerSystem", "Model");
            string cpuName = GetWmi("SELECT Name FROM Win32_Processor", "Name");
            string cpuCores = GetWmi("SELECT NumberOfCores FROM Win32_Processor", "NumberOfCores");
            string ramBytes = GetWmi("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem", "TotalPhysicalMemory");
            string ram = double.TryParse(ramBytes, out double mem) ? Math.Round(mem / 1073741824.0, 2) + " GB" : "";
            
            string mbd = GetWmi("SELECT Manufacturer FROM Win32_BaseBoard", "Manufacturer") + " " + GetWmi("SELECT Product FROM Win32_BaseBoard", "Product");
            string video = GetWmi("SELECT Name FROM Win32_VideoController", "Name");

            summary = $"OS: {osCap}\nSerial: {biosSer}";

            list.Add(new SysInfoItem { Property = "Workstation Name", Value = Environment.MachineName });
            list.Add(new SysInfoItem { Property = "Domain / Workgroup", Value = csDomain });
            list.Add(new SysInfoItem { Property = "Manufacturer / Model", Value = $"{csManuf} / {csModel}" });
            list.Add(new SysInfoItem { Property = "Motherboard", Value = mbd });
            list.Add(new SysInfoItem { Property = "Serial Number", Value = biosSer });
            list.Add(new SysInfoItem { Property = "BIOS Version", Value = biosVer });
            list.Add(new SysInfoItem { Property = "Processor", Value = cpuName });
            list.Add(new SysInfoItem { Property = "CPU Cores", Value = $"{cpuCores} Cores" });
            list.Add(new SysInfoItem { Property = "Total RAM", Value = ram });
            list.Add(new SysInfoItem { Property = "GPU / Video Adapter", Value = video });
            list.Add(new SysInfoItem { Property = "Operating System", Value = $"{osCap} {osArch}" });
            list.Add(new SysInfoItem { Property = "OS Version/Build", Value = $"{osVer} / Build {osBuild}" });

            return list;
        }

        public static ObservableCollection<NetInfoItem> GetNetworkAdapters()
        {
            var list = new ObservableCollection<NetInfoItem>();
            try {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up)) {
                    var props = ni.GetIPProperties();
                    string ipv4 = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.Address.ToString() ?? "";
                    if (string.IsNullOrEmpty(ipv4)) continue;
                    
                    list.Add(new NetInfoItem { Property = "--- ADAPTER ---", Value = ni.Description });
                    list.Add(new NetInfoItem { Property = "MAC Address", Value = string.Join(":", ni.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("X2"))) });
                    list.Add(new NetInfoItem { Property = "IPv4 Address", Value = ipv4 });
                    list.Add(new NetInfoItem { Property = "IPv6 Address", Value = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)?.Address.ToString() ?? "" });
                    list.Add(new NetInfoItem { Property = "Default Gateway", Value = props.GatewayAddresses.FirstOrDefault()?.Address.ToString() ?? "" });
                    list.Add(new NetInfoItem { Property = "Subnet Mask", Value = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.IPv4Mask?.ToString() ?? "" });
                }
            } catch { }
            return list;
        }

        public static ObservableCollection<UserSession> GetUsers(int currentSessionId)
        {
            var list = new ObservableCollection<UserSession>();
            try {
                Process p = new Process { StartInfo = new ProcessStartInfo("quser.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true } };
                p.Start(); string outStr = p.StandardOutput.ReadToEnd(); p.WaitForExit();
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
            return list;
        }
    }
}