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
        if (c.Mac.Length > 0) ids.Add(c.Mac);
        string fixedIp = c.Reservation != null ? c.Reservation.IPAddress : "";
        if (fixedIp.Length > 0) ids.Add(fixedIp);
        return ids;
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
