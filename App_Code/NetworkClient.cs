using System;
using System.Collections.Generic;
using System.Linq;

public class NetworkClient
{
    public string Mac { get; set; }
    public string Ip { get; set; }
    public string HostName { get; set; }

    public DhcpLease Lease { get; set; }
    public DhcpReservation Reservation { get; set; }
    public AgClient AdGuard { get; set; }
    public string AdGuardAutoName { get; set; }
    public long DnsQueries { get; set; }
    public bool DnsBlocked { get; set; }
    public LbDevice Livebox { get; set; }
    public ClientInfo Info { get; set; }
    public List<NetworkClient> Members { get; set; }

    public NetworkClient() { Mac = ""; Ip = ""; HostName = ""; Members = new List<NetworkClient>(); }

    public IEnumerable<string> AllMacs
    {
        get
        {
            yield return Mac;
            foreach (NetworkClient m in Members) if (m.Mac != Mac) yield return m.Mac;
        }
    }

    public IEnumerable<NetworkClient> Interfaces
    {
        get
        {
            if (Members.Count == 0) { yield return this; yield break; }
            foreach (NetworkClient m in Members) yield return m;
        }
    }

    public NetworkClient Shallow()
    {
        return new NetworkClient
        {
            Mac = Mac, Ip = Ip, HostName = HostName, Lease = Lease, Reservation = Reservation, AdGuard = AdGuard,
            AdGuardAutoName = AdGuardAutoName, DnsQueries = DnsQueries, DnsBlocked = DnsBlocked, Livebox = Livebox, Info = Info
        };
    }

    public string DisplayName
    {
        get
        {
            if (Info != null && !string.IsNullOrEmpty(Info.FriendlyName)) return Info.FriendlyName;
            if (AdGuard != null && !string.IsNullOrEmpty(AdGuard.Name)) return AdGuard.Name;
            if (Reservation != null && !string.IsNullOrEmpty(Reservation.Name) && !NetTools.IsMac(Reservation.Name)) return Reservation.Name;
            if (Livebox != null && !string.IsNullOrEmpty(Livebox.Name) && !NetTools.IsMac(Livebox.Name)) return Livebox.Name;
            if (!string.IsNullOrEmpty(HostName)) return HostName;
            if (!string.IsNullOrEmpty(AdGuardAutoName)) return AdGuardAutoName;
            return "(sans nom)";
        }
    }

    public bool Online
    {
        get
        {
            if (Members.Count > 0) return Members.Any(m => m.Online);
            if (Livebox != null) return Livebox.Active;
            return Lease != null && Lease.IsActive && (!Lease.Expiry.HasValue || Lease.Expiry.Value > DateTime.Now);
        }
    }

    public bool Approved { get { return Info != null && Info.Approved; } }
    public string Category { get { return Info != null ? Info.Category ?? "" : ""; } }
    public string Owner { get { return Info != null ? Info.Owner ?? "" : ""; } }
    public string Location { get { return Info != null ? Info.Location ?? "" : ""; } }

    public string Connection
    {
        get
        {
            if (Livebox == null) return "";
            return Livebox.Wifi ? "Wi-Fi" : "Ethernet";
        }
    }

    public string Sources
    {
        get
        {
            List<string> s = new List<string>();
            if (Lease != null || Reservation != null) s.Add("DHCP");
            if (AdGuard != null || !string.IsNullOrEmpty(AdGuardAutoName) || DnsQueries > 0) s.Add("DNS");
            if (Livebox != null) s.Add("Livebox");
            return string.Join(", ", s.ToArray());
        }
    }

    public DateTime? LastSeen
    {
        get
        {
            if (Online) return DateTime.Now;
            DateTime? best = null;
            if (Livebox != null && Livebox.LastConnection.HasValue) best = Livebox.LastConnection;
            if (Info != null && Info.LastSeen > DateTime.MinValue && (!best.HasValue || Info.LastSeen > best.Value)) best = Info.LastSeen;
            return best;
        }
    }

    public bool RandomMac { get { return NetTools.IsLocallyAdministered(Mac); } }
}

public class NetworkSnapshot
{
    public List<NetworkClient> Clients { get; set; }
    public Dictionary<string, string> Errors { get; set; }
    public DateTime Taken { get; set; }

    public NetworkSnapshot()
    {
        Clients = new List<NetworkClient>();
        Errors = new Dictionary<string, string>();
        Taken = DateTime.Now;
    }

    public string SourceState(string name, bool enabled)
    {
        if (!enabled) return name + " : désactivé";
        string e;
        return Errors.TryGetValue(name, out e) ? name + " : erreur" : name + " : OK";
    }

    public NetworkClient Find(string mac)
    {
        string m = NetTools.NormalizeMac(mac);
        return Clients.FirstOrDefault(c => c.Mac == m) ?? Clients.FirstOrDefault(c => c.Members.Any(x => x.Mac == m));
    }
}

public static class ClientAggregator
{
    public static NetworkSnapshot GetSnapshot()
    {
        return AppCache.Get("hn:snapshot", Build);
    }

    static T Try<T>(NetworkSnapshot snap, string source, bool enabled, Func<T> f) where T : class
    {
        if (!enabled) return null;
        try { return f(); }
        catch (Exception ex)
        {
            lock (snap.Errors) snap.Errors[source] = ex.Message;
            return null;
        }
    }

    static NetworkSnapshot Build()
    {
        NetworkSnapshot snap = new NetworkSnapshot();
        Dictionary<string, NetworkClient> byMac = new Dictionary<string, NetworkClient>();
        Func<string, NetworkClient> get = delegate(string mac)
        {
            NetworkClient c;
            if (!byMac.TryGetValue(mac, out c)) { c = new NetworkClient { Mac = mac }; byMac[mac] = c; }
            return c;
        };

        List<DhcpLease> leases = null;
        List<DhcpReservation> reservations = null;
        List<LbDevice> devices = null;
        AgClients ag = null;
        AgStats stats = null;
        List<string> disallowed = null;
        System.Threading.Tasks.Task.WaitAll(
            System.Threading.Tasks.Task.Run(delegate
            {
                leases = Try(snap, "DHCP", AppConfig.DhcpEnabled, DhcpService.GetLeases);
                reservations = Try(snap, "DHCP", AppConfig.DhcpEnabled, DhcpService.GetReservations);
            }),
            System.Threading.Tasks.Task.Run(delegate
            {
                devices = Try(snap, "Livebox", AppConfig.LiveboxEnabled, LiveboxService.GetDevices);
            }),
            System.Threading.Tasks.Task.Run(delegate
            {
                ag = Try(snap, "AdGuard", AppConfig.AdGuardEnabled, AdGuardService.GetClients);
                stats = Try(snap, "AdGuard", AppConfig.AdGuardEnabled, AdGuardService.GetStats);
                disallowed = Try(snap, "AdGuard", AppConfig.AdGuardEnabled, AdGuardService.GetDisallowedClients);
            }));

        if (leases != null)
        {
            foreach (DhcpLease l in leases.Where(x => x.Mac.Length > 0))
            {
                NetworkClient c = get(l.Mac);
                c.Lease = l;
                c.Ip = l.IPAddress;
                if (!string.IsNullOrEmpty(l.HostName)) c.HostName = l.HostName.Split('.')[0];
            }
        }
        if (reservations != null)
        {
            foreach (DhcpReservation r in reservations.Where(x => x.Mac.Length > 0))
            {
                NetworkClient c = get(r.Mac);
                c.Reservation = r;
                if (c.Ip.Length == 0) c.Ip = r.IPAddress;
            }
        }
        if (devices != null)
        {
            foreach (LbDevice d in devices)
            {
                NetworkClient c = get(d.Mac);
                c.Livebox = d;
                if (c.Ip.Length == 0 || (d.Active && d.Ip.Length > 0 && NetTools.IsIPv4(d.Ip))) c.Ip = NetTools.IsIPv4(d.Ip) ? d.Ip : c.Ip;
            }
        }

        foreach (ClientInfo info in ClientStore.All())
        {
            if (!byMac.ContainsKey(info.Mac))
            {
                NetworkClient c = get(info.Mac);
                c.Ip = info.LastIp ?? "";
            }
            byMac[info.Mac].Info = info;
        }

        Dictionary<string, NetworkClient> alias = new Dictionary<string, NetworkClient>();
        foreach (NetworkClient primary in byMac.Values.Where(c => c.Info != null && c.Info.Aliases != null && c.Info.Aliases.Count > 0).ToList())
        {
            List<NetworkClient> parts = new List<NetworkClient> { primary.Shallow() };
            foreach (string a in primary.Info.Aliases)
            {
                NetworkClient other;
                if (!byMac.TryGetValue(a, out other) || other == primary) continue;
                parts.Add(other);
                byMac.Remove(a);
                alias[a] = primary;
            }
            if (parts.Count < 2) continue;
            NetworkClient best = parts.Where(x => x.Online).OrderByDescending(x => x.Livebox != null && !x.Livebox.Wifi).FirstOrDefault() ?? parts[0];
            primary.Members = parts;
            primary.Ip = best.Ip.Length > 0 ? best.Ip : parts.Select(x => x.Ip).FirstOrDefault(x => x.Length > 0) ?? "";
            primary.Livebox = best.Livebox ?? parts.Select(x => x.Livebox).FirstOrDefault(x => x != null);
            primary.Lease = best.Lease ?? parts.Select(x => x.Lease).FirstOrDefault(x => x != null);
            primary.Reservation = primary.Reservation ?? parts.Select(x => x.Reservation).FirstOrDefault(x => x != null);
            if (primary.HostName.Length == 0) primary.HostName = parts.Select(x => x.HostName).FirstOrDefault(x => x.Length > 0) ?? "";
        }

        Dictionary<string, NetworkClient> byIp = new Dictionary<string, NetworkClient>();
        foreach (NetworkClient c in byMac.Values)
            foreach (NetworkClient i in c.Interfaces)
                if (i.Ip.Length > 0 && (!byIp.ContainsKey(i.Ip) || i.Online)) byIp[i.Ip] = c;

        if (ag != null)
        {
            foreach (AgClient a in ag.Clients)
            {
                foreach (string id in a.Ids)
                {
                    NetworkClient c = null;
                    if (NetTools.IsIPv4(id)) byIp.TryGetValue(id, out c);
                    else if (NetTools.IsMac(id) && !byMac.TryGetValue(NetTools.NormalizeMac(id), out c)) alias.TryGetValue(NetTools.NormalizeMac(id), out c);
                    if (c != null && c.AdGuard == null) c.AdGuard = a;
                }
            }
            foreach (AgAutoClient a in ag.AutoClients)
            {
                NetworkClient c;
                if (byIp.TryGetValue(a.Ip, out c) && string.IsNullOrEmpty(c.AdGuardAutoName)) c.AdGuardAutoName = a.Name;
            }
        }
        if (stats != null)
        {
            foreach (KeyValuePair<string, long> kv in stats.TopClients)
            {
                NetworkClient c;
                if (byIp.TryGetValue(kv.Key, out c)) c.DnsQueries += kv.Value;
            }
        }
        if (disallowed != null)
        {
            foreach (NetworkClient c in byMac.Values)
            {
                NetworkClient cc = c;
                c.DnsBlocked = disallowed.Any(d => cc.Interfaces.Any(i => d == i.Ip) || (NetTools.IsMac(d) && cc.AllMacs.Contains(NetTools.NormalizeMac(d)))
                    || (cc.AdGuard != null && d == cc.AdGuard.Name));
            }
        }

        snap.Clients = byMac.Values.OrderBy(c => NetTools.IpKey(c.Ip)).ThenBy(c => c.DisplayName).ToList();
        try { ClientStore.Touch(snap.Clients); } catch { }
        if (!snap.Errors.ContainsKey("AdGuard") && !snap.Errors.ContainsKey("DHCP")) AdGuardSync.ScheduleIpLink(snap);
        return snap;
    }
}
