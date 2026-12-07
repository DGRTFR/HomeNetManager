using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.Text;

public class DhcpScope
{
    public string ScopeId { get; set; }
    public string Name { get; set; }
    public string SubnetMask { get; set; }
    public string StartRange { get; set; }
    public string EndRange { get; set; }
    public string State { get; set; }
    public string LeaseDuration { get; set; }
    public int Free { get; set; }
    public int InUse { get; set; }
    public int Reserved { get; set; }
    public double PercentInUse { get; set; }
}

public class DhcpLease
{
    public string IPAddress { get; set; }
    public string ScopeId { get; set; }
    public string Mac { get; set; }
    public string HostName { get; set; }
    public string AddressState { get; set; }
    public DateTime? Expiry { get; set; }
    public string Description { get; set; }
    public bool IsReservation { get { return AddressState != null && AddressState.IndexOf("Reservation", StringComparison.OrdinalIgnoreCase) >= 0; } }
    public bool IsActive { get { return AddressState != null && AddressState.StartsWith("Active", StringComparison.OrdinalIgnoreCase); } }
}

public class DhcpReservation
{
    public string IPAddress { get; set; }
    public string ScopeId { get; set; }
    public string Mac { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Type { get; set; }
}

public static class DhcpService
{
    static string Quote(object value)
    {
        if (value is int || value is long) return Convert.ToString(value, CultureInfo.InvariantCulture);
        return "'" + (value == null ? "" : value.ToString()).Replace("'", "''") + "'";
    }

    static string Command(string command, object[] args)
    {
        StringBuilder sb = new StringBuilder(command);
        sb.Append(" -ComputerName ").Append(Quote(AppConfig.DhcpServer));
        for (int i = 0; i + 1 < args.Length; i += 2)
        {
            string name = (string)args[i];
            object value = args[i + 1];
            if (value == null) continue;
            if (value is bool)
            {
                if ((bool)value) sb.Append(" -").Append(name);
                continue;
            }
            sb.Append(" -").Append(name).Append(' ').Append(Quote(value));
        }
        sb.Append(" -ErrorAction Stop");
        return sb.ToString();
    }

    static string Exec(string pipeline)
    {
        string script =
            "$ErrorActionPreference='Stop';" +
            "[Console]::OutputEncoding=[Text.Encoding]::UTF8;" +
            "try{Import-Module DhcpServer -ErrorAction Stop;" +
            "$r=@(" + pipeline + ");" +
            "if($r.Count -eq 0){'[]'}else{ConvertTo-Json -InputObject $r -Depth 3 -Compress}" +
            "}catch{[Console]::Error.WriteLine($_.Exception.Message);exit 1}";

        string exe = Environment.ExpandEnvironmentVariables(@"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe");
        if (Environment.Is64BitOperatingSystem && !Environment.Is64BitProcess)
            exe = Environment.ExpandEnvironmentVariables(@"%SystemRoot%\Sysnative\WindowsPowerShell\v1.0\powershell.exe");

        ProcessStartInfo psi = new ProcessStartInfo(exe,
            "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(script)));
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        psi.StandardOutputEncoding = Encoding.UTF8;

        using (Process p = Process.Start(psi))
        {
            System.Threading.Tasks.Task<string> err = p.StandardError.ReadToEndAsync();
            string output = p.StandardOutput.ReadToEnd();
            if (!p.WaitForExit(60000))
            {
                try { p.Kill(); } catch { }
                throw new TimeoutException("PowerShell DHCP : délai dépassé");
            }
            string error = err.Result.Trim();
            if (p.ExitCode != 0)
                throw new InvalidOperationException("DHCP : " + (error.Length > 0 ? error : "PowerShell a échoué (code " + p.ExitCode + ")"));
            return output.Trim();
        }
    }

    static object[] Query(string command, string select, params object[] args)
    {
        string json = Exec(Command(command, args) + (select != null ? " | Select-Object " + select : ""));
        object parsed = Json.Parse(json);
        object[] arr = Json.Arr(parsed);
        if (arr.Length == 0 && Json.Obj(parsed) != null) return new object[] { parsed };
        return arr;
    }

    static void Do(string command, params object[] args)
    {
        Exec(Command(command, args) + " | Out-Null");
    }

    static string S(string name)
    {
        return "@{n='" + name + "';e={[string]$_." + name + "}}";
    }

    static string Fields(params string[] names)
    {
        return string.Join(",", names.Select(S).ToArray());
    }

    static DateTime? D(object o, string name)
    {
        string v = Json.Str(o, name);
        DateTime d;
        if (v.Length > 0 && DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out d))
            return d.Kind == DateTimeKind.Utc ? d.ToLocalTime() : d;
        return null;
    }

    public static List<DhcpScope> GetScopes()
    {
        return AppCache.Get("hn:dhcp:scopes", delegate
        {
            List<DhcpScope> scopes = new List<DhcpScope>();
            string sel = Fields("ScopeId", "Name", "SubnetMask", "StartRange", "EndRange", "State") + ",@{n='LeaseSeconds';e={[long]$_.LeaseDuration.TotalSeconds}}";
            foreach (object o in Query("Get-DhcpServerv4Scope", sel))
            {
                long secs = Json.Long(o, "LeaseSeconds");
                scopes.Add(new DhcpScope
                {
                    ScopeId = Json.Str(o, "ScopeId"),
                    Name = Json.Str(o, "Name"),
                    SubnetMask = Json.Str(o, "SubnetMask"),
                    StartRange = Json.Str(o, "StartRange"),
                    EndRange = Json.Str(o, "EndRange"),
                    State = Json.Str(o, "State"),
                    LeaseDuration = secs > 0 ? NetTools.FormatDuration(TimeSpan.FromSeconds(secs)) : ""
                });
            }
            try
            {
                string ssel = Fields("ScopeId") + ",@{n='Free';e={[long]$_.Free}},@{n='InUse';e={[long]$_.InUse}},@{n='Reserved';e={[long]$_.Reserved}},@{n='Pct';e={[double]$_.PercentageInUse}}";
                foreach (object s in Query("Get-DhcpServerv4ScopeStatistics", ssel))
                {
                    string id = Json.Str(s, "ScopeId");
                    DhcpScope sc = scopes.FirstOrDefault(x => x.ScopeId == id);
                    if (sc == null) continue;
                    sc.Free = (int)Json.Long(s, "Free");
                    sc.InUse = (int)Json.Long(s, "InUse");
                    sc.Reserved = (int)Json.Long(s, "Reserved");
                    sc.PercentInUse = Json.Dbl(s, "Pct");
                }
            }
            catch { }
            return scopes;
        });
    }

    public static List<DhcpLease> GetLeases()
    {
        return AppCache.Get("hn:dhcp:leases", delegate
        {
            List<DhcpLease> all = new List<DhcpLease>();
            string sel = Fields("IPAddress", "ScopeId", "ClientId", "HostName", "AddressState", "Description")
                + ",@{n='Expiry';e={if($_.LeaseExpiryTime){$_.LeaseExpiryTime.ToString('o')}else{''}}}";
            foreach (DhcpScope sc in GetScopes())
            {
                foreach (object o in Query("Get-DhcpServerv4Lease", sel, "ScopeId", sc.ScopeId, "AllLeases", true))
                {
                    all.Add(new DhcpLease
                    {
                        IPAddress = Json.Str(o, "IPAddress"),
                        ScopeId = Json.Str(o, "ScopeId"),
                        Mac = NetTools.NormalizeMac(Json.Str(o, "ClientId")),
                        HostName = Json.Str(o, "HostName"),
                        AddressState = Json.Str(o, "AddressState"),
                        Expiry = D(o, "Expiry"),
                        Description = Json.Str(o, "Description")
                    });
                }
            }
            return all;
        });
    }

    public static List<DhcpReservation> GetReservations()
    {
        return AppCache.Get("hn:dhcp:reservations", delegate
        {
            List<DhcpReservation> all = new List<DhcpReservation>();
            string sel = Fields("IPAddress", "ScopeId", "ClientId", "Name", "Description", "Type");
            foreach (DhcpScope sc in GetScopes())
            {
                foreach (object o in Query("Get-DhcpServerv4Reservation", sel, "ScopeId", sc.ScopeId))
                {
                    all.Add(new DhcpReservation
                    {
                        IPAddress = Json.Str(o, "IPAddress"),
                        ScopeId = Json.Str(o, "ScopeId"),
                        Mac = NetTools.NormalizeMac(Json.Str(o, "ClientId")),
                        Name = Json.Str(o, "Name"),
                        Description = Json.Str(o, "Description"),
                        Type = Json.Str(o, "Type")
                    });
                }
            }
            return all;
        });
    }

    public static string FindScopeFor(string ip)
    {
        long key = NetTools.IpKey(ip);
        foreach (DhcpScope sc in GetScopes())
        {
            long start = NetTools.IpKey(sc.StartRange);
            long end = NetTools.IpKey(sc.EndRange);
            long mask = NetTools.IpKey(sc.SubnetMask);
            long net = NetTools.IpKey(sc.ScopeId);
            if (key >= start && key <= end) return sc.ScopeId;
            if (mask != long.MaxValue && (key & mask) == net) return sc.ScopeId;
        }
        return null;
    }

    public static string SuggestFreeIp(string scopeId)
    {
        string json = Exec(Command("Get-DhcpServerv4FreeIPAddress", new object[] { "ScopeId", scopeId, "NumAddress", 1 }) + " | ForEach-Object { [string]$_ }");
        object[] arr = Json.Arr(Json.Parse(json));
        if (arr.Length > 0 && arr[0] != null) return arr[0].ToString();
        string single = json.Trim('"', ' ');
        return NetTools.IsIPv4(single) ? single : "";
    }

    public static void SaveReservation(string ip, string mac, string name, string description)
    {
        if (!NetTools.IsIPv4(ip)) throw new ArgumentException("Adresse IP invalide : " + ip);
        string dmac = NetTools.DhcpMac(mac);
        if (dmac.Length == 0) throw new ArgumentException("Adresse MAC invalide");
        string scope = FindScopeFor(ip);
        if (scope == null) throw new InvalidOperationException("Aucune étendue DHCP ne contient " + ip);

        DhcpReservation existing = GetReservations().FirstOrDefault(r => r.Mac == NetTools.NormalizeMac(mac));
        if (existing != null && existing.IPAddress == ip)
        {
            Do("Set-DhcpServerv4Reservation", "IPAddress", ip, "Name", string.IsNullOrEmpty(name) ? dmac : name, "Description", description ?? "");
        }
        else
        {
            if (existing != null) Do("Remove-DhcpServerv4Reservation", "ScopeId", existing.ScopeId, "ClientId", dmac);
            Do("Add-DhcpServerv4Reservation", "ScopeId", scope, "IPAddress", ip, "ClientId", dmac,
                "Name", string.IsNullOrEmpty(name) ? dmac : name, "Description", description ?? "", "Type", "Dhcp");
        }
        AppCache.Clear();
    }

    public static void RemoveReservation(string mac)
    {
        DhcpReservation existing = GetReservations().FirstOrDefault(r => r.Mac == NetTools.NormalizeMac(mac));
        if (existing == null) return;
        Do("Remove-DhcpServerv4Reservation", "ScopeId", existing.ScopeId, "ClientId", NetTools.DhcpMac(mac));
        AppCache.Clear();
    }

    public static void RemoveLease(string ip)
    {
        Do("Remove-DhcpServerv4Lease", "IPAddress", ip);
        AppCache.Clear();
    }

    public static string Test()
    {
        List<DhcpScope> s = GetScopes();
        return s.Count + " étendue(s) sur " + AppConfig.DhcpServer;
    }
}
