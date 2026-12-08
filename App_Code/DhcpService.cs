using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Runspaces;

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
    static readonly object PoolSync = new object();
    static RunspacePool pool;

    static RunspacePool Pool
    {
        get
        {
            lock (PoolSync)
            {
                if (pool == null || pool.RunspacePoolStateInfo.State != RunspacePoolState.Opened)
                {
                    InitialSessionState iss = InitialSessionState.CreateDefault();
                    iss.ImportPSModule(new[] { "DhcpServer" });
                    RunspacePool p = RunspaceFactory.CreateRunspacePool(iss);
                    p.SetMinRunspaces(1);
                    p.SetMaxRunspaces(4);
                    p.Open();
                    pool = p;
                }
                return pool;
            }
        }
    }

    static Collection<PSObject> Run(string command, params object[] args)
    {
        using (PowerShell ps = PowerShell.Create())
        {
            ps.RunspacePool = Pool;
            object session = null;
            try
            {
                if (AppConfig.DhcpUser.Length > 0)
                {
                    System.Security.SecureString pwd = new System.Security.SecureString();
                    foreach (char c in AppConfig.DhcpPassword) pwd.AppendChar(c);
                    pwd.MakeReadOnly();
                    ps.AddCommand("New-CimSession")
                        .AddParameter("ComputerName", IsLocalServer ? "localhost" : AppConfig.DhcpServer)
                        .AddParameter("Credential", new PSCredential(AppConfig.DhcpUser, pwd))
                        .AddParameter("ErrorAction", "Stop");
                    Collection<PSObject> s = Invoke(ps, "New-CimSession");
                    if (s.Count == 0) throw new InvalidOperationException("New-CimSession : aucune session créée");
                    session = s[0];
                    ps.Commands.Clear();
                }

                ps.AddCommand(command);
                if (session != null) ps.AddParameter("CimSession", session);
                else if (!IsLocalServer) ps.AddParameter("ComputerName", AppConfig.DhcpServer);
                for (int i = 0; i + 1 < args.Length; i += 2)
                {
                    string name = (string)args[i];
                    object value = args[i + 1];
                    if (value == null) continue;
                    if (value is bool)
                    {
                        if ((bool)value) ps.AddParameter(name);
                        continue;
                    }
                    ps.AddParameter(name, value);
                }
                ps.AddParameter("ErrorAction", "Stop");
                return Invoke(ps, command);
            }
            finally
            {
                if (session != null)
                {
                    try
                    {
                        ps.Commands.Clear();
                        ps.Streams.Error.Clear();
                        ps.AddCommand("Remove-CimSession").AddParameter("CimSession", session);
                        ps.Invoke();
                    }
                    catch { }
                }
            }
        }
    }

    static Collection<PSObject> Invoke(PowerShell ps, string command)
    {
        Collection<PSObject> result;
        try
        {
            result = ps.Invoke();
        }
        catch (RuntimeException ex)
        {
            throw new InvalidOperationException(command + " : " + (ex.ErrorRecord != null ? Describe(ex.ErrorRecord) : ex.Message), ex);
        }
        if (ps.HadErrors && ps.Streams.Error.Count > 0)
            throw new InvalidOperationException(command + " : " + string.Join(" ; ", ps.Streams.Error.Select(Describe).ToArray()));
        return result;
    }

    static bool IsLocalServer
    {
        get
        {
            string s = (AppConfig.DhcpServer ?? "").Trim();
            if (s.Length == 0 || s == "." || s.Equals("localhost", StringComparison.OrdinalIgnoreCase) || s == "127.0.0.1") return true;
            string host = s.Split('.')[0];
            return host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase);
        }
    }

    static string Describe(ErrorRecord e)
    {
        List<string> parts = new List<string>();
        parts.Add(e.ToString());
        Exception inner = e.Exception != null ? e.Exception.InnerException : null;
        while (inner != null)
        {
            if (!parts.Contains(inner.Message)) parts.Add(inner.Message);
            inner = inner.InnerException;
        }
        if (e.CategoryInfo != null && e.CategoryInfo.Reason != null) parts.Add("[" + e.CategoryInfo.Reason + "]");
        return string.Join(" → ", parts.ToArray());
    }

    static object Raw(PSObject o, string name)
    {
        PSPropertyInfo p = o.Properties[name];
        if (p == null) return null;
        object v;
        try { v = p.Value; } catch { return null; }
        PSObject inner = v as PSObject;
        return inner != null ? inner.BaseObject : v;
    }

    static string P(PSObject o, string name)
    {
        object v = Raw(o, name);
        return v == null ? "" : v.ToString();
    }

    static DateTime? D(PSObject o, string name)
    {
        object v = Raw(o, name);
        if (v is DateTime) return (DateTime)v;
        return null;
    }

    static double N(PSObject o, string name)
    {
        object v = Raw(o, name);
        if (v == null) return 0;
        try { return Convert.ToDouble(v); } catch { return 0; }
    }

    public static List<DhcpScope> GetScopes()
    {
        return AppCache.Get("hn:dhcp:scopes", delegate
        {
            List<DhcpScope> scopes = new List<DhcpScope>();
            foreach (PSObject o in Run("Get-DhcpServerv4Scope"))
            {
                object ld = Raw(o, "LeaseDuration");
                scopes.Add(new DhcpScope
                {
                    ScopeId = P(o, "ScopeId"),
                    Name = P(o, "Name"),
                    SubnetMask = P(o, "SubnetMask"),
                    StartRange = P(o, "StartRange"),
                    EndRange = P(o, "EndRange"),
                    State = P(o, "State"),
                    LeaseDuration = ld is TimeSpan ? NetTools.FormatDuration((TimeSpan)ld) : P(o, "LeaseDuration")
                });
            }
            try
            {
                foreach (PSObject s in Run("Get-DhcpServerv4ScopeStatistics"))
                {
                    string id = P(s, "ScopeId");
                    DhcpScope sc = scopes.FirstOrDefault(x => x.ScopeId == id);
                    if (sc == null) continue;
                    sc.Free = (int)N(s, "Free");
                    sc.InUse = (int)N(s, "InUse");
                    sc.Reserved = (int)N(s, "Reserved");
                    sc.PercentInUse = N(s, "PercentageInUse");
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
            foreach (DhcpScope sc in GetScopes())
            {
                foreach (PSObject o in Run("Get-DhcpServerv4Lease", "ScopeId", sc.ScopeId, "AllLeases", true))
                {
                    all.Add(new DhcpLease
                    {
                        IPAddress = P(o, "IPAddress"),
                        ScopeId = P(o, "ScopeId"),
                        Mac = NetTools.NormalizeMac(P(o, "ClientId")),
                        HostName = P(o, "HostName"),
                        AddressState = P(o, "AddressState"),
                        Expiry = D(o, "LeaseExpiryTime"),
                        Description = P(o, "Description")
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
            foreach (DhcpScope sc in GetScopes())
            {
                foreach (PSObject o in Run("Get-DhcpServerv4Reservation", "ScopeId", sc.ScopeId))
                {
                    all.Add(new DhcpReservation
                    {
                        IPAddress = P(o, "IPAddress"),
                        ScopeId = P(o, "ScopeId"),
                        Mac = NetTools.NormalizeMac(P(o, "ClientId")),
                        Name = P(o, "Name"),
                        Description = P(o, "Description"),
                        Type = P(o, "Type")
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
        foreach (PSObject o in Run("Get-DhcpServerv4FreeIPAddress", "ScopeId", scopeId, "NumAddress", 1))
        {
            object b = o.BaseObject;
            if (b != null && b.ToString().Length > 0) return b.ToString();
        }
        return "";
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
            Run("Set-DhcpServerv4Reservation", "IPAddress", ip, "Name", name ?? "", "Description", description ?? "");
        }
        else
        {
            if (existing != null) Run("Remove-DhcpServerv4Reservation", "ScopeId", existing.ScopeId, "ClientId", dmac);
            Run("Add-DhcpServerv4Reservation", "ScopeId", scope, "IPAddress", ip, "ClientId", dmac,
                "Name", string.IsNullOrEmpty(name) ? dmac : name, "Description", description ?? "", "Type", "Dhcp");
        }
        AppCache.Invalidate("hn:dhcp:", "hn:snapshot");
    }

    public static void RemoveReservation(string mac)
    {
        DhcpReservation existing = GetReservations().FirstOrDefault(r => r.Mac == NetTools.NormalizeMac(mac));
        if (existing == null) return;
        Run("Remove-DhcpServerv4Reservation", "ScopeId", existing.ScopeId, "ClientId", NetTools.DhcpMac(mac));
        AppCache.Invalidate("hn:dhcp:", "hn:snapshot");
    }

    public static void RemoveLease(string ip)
    {
        Run("Remove-DhcpServerv4Lease", "IPAddress", ip);
        AppCache.Invalidate("hn:dhcp:", "hn:snapshot");
    }

    public static string Test()
    {
        List<DhcpScope> s = GetScopes();
        return s.Count + " étendue(s) sur " + AppConfig.DhcpServer + (IsLocalServer ? " (local)" : "") + ", identité " + (AppConfig.DhcpUser.Length > 0 ? AppConfig.DhcpUser + " (session CIM)" : System.Security.Principal.WindowsIdentity.GetCurrent().Name);
    }
}
