// File: Core/Models.cs
using System;

namespace OmniCore.Core
{
    public class SysInfoItem { public string Property { get; set; } public string Value { get; set; } }
    public class NetInfoItem { public string Property { get; set; } public string Value { get; set; } }
    public class UserSession { public string Username { get; set; } public string SessionName { get; set; } public string ID { get; set; } public string State { get; set; } public string LogonTime { get; set; } }
    public class ShortcutItem { public string Name { get; set; } public string Command { get; set; } public string Category { get; set; } public string Description { get; set; } }
    public class IntegrityItem { public string Component { get; set; } public string Status { get; set; } public string Details { get; set; } }
    public class NocTarget { public string Target { get; set; } public string Resolved { get; set; } public string Status { get; set; } public string LastChecked { get; set; } }
    public class MaintenanceTask { public string Id { get; set; } public string Name { get; set; } }
}