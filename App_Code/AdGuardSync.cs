using System;
using System.Collections.Generic;
using System.Linq;

public static class AdGuardSync
{
    static readonly Dictionary<string, string> CategoryTags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "Ordinateur", "device_pc" },
        { "Portable", "device_laptop" },
        { "Smartphone", "device_phone" },
        { "Tablette", "device_tablet" },
        { "TV / Multimédia", "device_tv" },
        { "Console", "device_gameconsole" },
        { "Serveur", "device_nas" },
        { "NAS", "device_nas" },
        { "Imprimante", "device_printer" },
        { "Caméra", "device_camera" },
        { "Réseau", "device_other" },
        { "Domotique / IoT", "device_other" },
        { "Autre", "device_other" }
    };

    public static List<string> DefaultIds(NetworkClient c)
    {
        List<string> ids = new List<string>();
        foreach (string m in c.AllMacs) if (m.Length > 0 && !ids.Contains(m)) ids.Add(m);
        foreach (string ip in CurrentIps(c)) if (!ids.Contains(ip)) ids.Add(ip);
        if (ids.Count == c.AllMacs.Count() && NetTools.IsIPv4(c.Ip)) ids.Add(c.Ip);
        return ids;
    }

    static List<string> CurrentIps(NetworkClient c)
    {
        List<string> ips = new List<string>();
        foreach (NetworkClient i in c.Interfaces)
        {
            if (i.Online && NetTools.IsIPv4(i.Ip) && !ips.Contains(i.Ip)) ips.Add(i.Ip);
            if (i.Reservation != null && NetTools.IsIPv4(i.Reservation.IPAddress) && !ips.Contains(i.Reservation.IPAddress)) ips.Add(i.Reservation.IPAddress);
        }
        return ips;
    }

    static int linking;
    static DateTime lastLink = DateTime.MinValue;

    public static void ScheduleIpLink(NetworkSnapshot snap)
    {
        if (!AppConfig.AdGuardEnabled || !AppConfig.AdGuardLinkIp) return;
        if ((DateTime.UtcNow - lastLink).TotalSeconds < 60) return;
        if (System.Threading.Interlocked.Exchange(ref linking, 1) == 1) return;
        lastLink = DateTime.UtcNow;
        System.Action<System.Threading.CancellationToken> work = delegate
        {
            try { LinkIps(snap); }
            catch { }
            finally { linking = 0; }
        };
        try { System.Web.Hosting.HostingEnvironment.QueueBackgroundWorkItem(work); }
        catch (InvalidOperationException) { System.Threading.ThreadPool.QueueUserWorkItem(delegate { work(System.Threading.CancellationToken.None); }); }
    }

    public static int LinkIps(NetworkSnapshot snap)
    {
        AgClients all = AdGuardService.GetClients();
        Dictionary<string, List<string>> desired = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, string> owner = new Dictionary<string, string>();
        Dictionary<string, List<string>> macsFor = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (NetworkClient c in snap.Clients)
        {
            if (c.Mac.Length == 0 || !c.Online) continue;
            List<string> macs = c.AllMacs.ToList();
            AgClient a = all.Clients.FirstOrDefault(x => x.Ids.Any(id => !NetTools.IsIPv4(id) && macs.Contains(NetTools.NormalizeMac(id))));
            if (a == null || desired.ContainsKey(a.Name)) continue;
            List<string> ips = CurrentIps(c);
            if (ips.Count == 0) continue;
            desired[a.Name] = ips;
            macsFor[a.Name] = macs;
            foreach (string ip in ips) owner[ip] = a.Name;
        }

        int changed = 0;
        foreach (AgClient a in all.Clients)
        {
            List<string> target;
            List<string> ids;
            if (desired.TryGetValue(a.Name, out target))
            {
                ids = a.Ids.Where(id => !NetTools.IsIPv4(id)).ToList();
                foreach (string m in macsFor[a.Name])
                {
                    if (ids.Any(id => !NetTools.IsIPv4(id) && NetTools.NormalizeMac(id) == m)) continue;
                    if (all.Clients.Any(x => x != a && x.Ids.Any(id => !NetTools.IsIPv4(id) && NetTools.NormalizeMac(id) == m))) continue;
                    ids.Add(m);
                }
                ids.AddRange(target);
            }
            else
            {
                ids = a.Ids.Where(id => !(NetTools.IsIPv4(id) && owner.ContainsKey(id) && owner[id] != a.Name)).ToList();
                if (ids.Count == 0) continue;
            }
            if (ids.OrderBy(x => x).SequenceEqual(a.Ids.OrderBy(x => x))) continue;
            AgClient copy = Copy(a);
            copy.Ids = ids;
            AdGuardService.SaveClient(a.Name, copy);
            changed++;
        }
        return changed;
    }

    static AgClient Copy(AgClient a)
    {
        return new AgClient
        {
            Name = a.Name,
            Ids = new List<string>(a.Ids),
            Tags = new List<string>(a.Tags),
            UseGlobalSettings = a.UseGlobalSettings,
            FilteringEnabled = a.FilteringEnabled,
            ParentalEnabled = a.ParentalEnabled,
            SafeBrowsingEnabled = a.SafeBrowsingEnabled,
            SafeSearchEnabled = a.SafeSearchEnabled,
            UseGlobalBlockedServices = a.UseGlobalBlockedServices,
            BlockedServices = new List<string>(a.BlockedServices),
            Upstreams = new List<string>(a.Upstreams),
            IgnoreQueryLog = a.IgnoreQueryLog,
            IgnoreStatistics = a.IgnoreStatistics,
            Raw = a.Raw
        };
    }

    static string UniqueName(string wanted, string mac, string currentName, AgClients all)
    {
        Func<string, bool> taken = n => all.Clients.Any(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)
            && !x.Name.Equals(currentName ?? "", StringComparison.OrdinalIgnoreCase));
        if (!taken(wanted)) return wanted;
        string suffixed = wanted + " (" + mac.Replace(":", "").Substring(Math.Max(0, mac.Replace(":", "").Length - 4)) + ")";
        return taken(suffixed) ? wanted + " (" + mac + ")" : suffixed;
    }

    public static string Apply(NetworkClient c, ClientInfo info)
    {
        if (!AppConfig.AdGuardEnabled || info == null) return null;
        string name = (info.FriendlyName ?? "").Trim();
        if (name.Length == 0) return null;

        AgClients all = AdGuardService.GetClients();
        AgClient existing = AdGuardService.FindClient(c.Mac, c.Ip);
        AgClient target = existing ?? new AgClient
        {
            Ids = DefaultIds(c),
            Tags = new List<string>(),
            UseGlobalSettings = true,
            FilteringEnabled = true,
            SafeBrowsingEnabled = true,
            UseGlobalBlockedServices = true,
            BlockedServices = new List<string>(),
            Upstreams = new List<string>()
        };
        if (existing != null && c.Mac.Length > 0 && !target.Ids.Any(id => !NetTools.IsIPv4(id) && NetTools.NormalizeMac(id) == c.Mac))
        {
            target = Copy(existing);
            target.Ids.Insert(0, c.Mac);
            if (NetTools.IsIPv4(c.Ip) && !target.Ids.Contains(c.Ip)) target.Ids.Add(c.Ip);
        }
        if (target.Ids.Count == 0) return "AdGuard non mis à jour : aucune adresse MAC ni IP connue";

        string original = existing != null ? existing.Name : null;
        string finalName = UniqueName(name, c.Mac, original, all);

        List<string> tags = new List<string>(target.Tags ?? new List<string>());
        string tag;
        if (CategoryTags.TryGetValue(info.Category ?? "", out tag) && all.SupportedTags.Contains(tag))
        {
            tags.RemoveAll(t => t.StartsWith("device_", StringComparison.Ordinal));
            tags.Add(tag);
        }

        bool changed = existing == null
            || !string.Equals(existing.Name, finalName, StringComparison.Ordinal)
            || !target.Ids.OrderBy(t => t).SequenceEqual(existing.Ids.OrderBy(t => t))
            || !tags.OrderBy(t => t).SequenceEqual(existing.Tags.OrderBy(t => t));
        if (!changed) return null;

        target.Name = finalName;
        target.Tags = tags;
        AdGuardService.SaveClient(original, target);
        return existing == null
            ? "client AdGuard « " + finalName + " » créé"
            : "client AdGuard mis à jour (« " + finalName + " »)";
    }
}
