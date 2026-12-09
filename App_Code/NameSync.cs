using System;
using System.Collections.Generic;
using System.Linq;

public static class NameSync
{
    public static string LiveboxName(string name)
    {
        string n = (name ?? "").Trim();
        return n.Length > 60 ? n.Substring(0, 60) : n;
    }

    public static int PushLivebox(NetworkClient c, string name)
    {
        if (!AppConfig.LiveboxEnabled) return 0;
        string n = LiveboxName(name);
        if (n.Length == 0) return 0;
        int done = 0;
        HashSet<string> keys = new HashSet<string>();
        foreach (NetworkClient i in c.Interfaces)
        {
            LbDevice d = i.Livebox;
            if (d == null || string.IsNullOrEmpty(d.Key) || !keys.Add(d.Key)) continue;
            if (string.Equals(d.Name, n, StringComparison.Ordinal)) continue;
            LiveboxService.Call("Devices.Device." + d.Key, "setName", new Dictionary<string, object> { { "name", n }, { "source", "webui" } });
            done++;
        }
        return done;
    }

    public static List<string> Push(NetworkClient c, ClientInfo info)
    {
        List<string> parts = new List<string>();
        string name = info != null ? (info.FriendlyName ?? "").Trim() : "";
        if (name.Length == 0) return parts;

        if (AppConfig.AdGuardEnabled)
        {
            try
            {
                string ag = AdGuardSync.Apply(c, info);
                if (ag != null) parts.Add(ag);
            }
            catch (Exception ex) { parts.Add("AdGuard non mis à jour : " + ex.Message); }
        }
        if (AppConfig.LiveboxEnabled)
        {
            try
            {
                int n = PushLivebox(c, name);
                if (n > 0) parts.Add("nom appliqué sur la Livebox");
            }
            catch (Exception ex) { parts.Add("Livebox non mise à jour : " + ex.Message); }
        }
        if (parts.Count > 0) AppCache.Invalidate("hn:ag:", "hn:lb:", "hn:snapshot");
        return parts;
    }

    public static string PushAll()
    {
        NetworkSnapshot snap = ClientAggregator.GetSnapshot();
        int devices = 0, errors = 0;
        string firstError = null;
        foreach (NetworkClient c in snap.Clients.Where(x => x.Info != null && !string.IsNullOrEmpty(x.Info.FriendlyName)))
        {
            List<string> r = Push(c, c.Info);
            if (r.Count == 0) continue;
            List<string> fails = r.Where(x => x.Contains("non mis")).ToList();
            if (fails.Count > 0) { errors++; if (firstError == null) firstError = c.DisplayName + " : " + fails[0]; }
            if (fails.Count < r.Count) devices++;
        }
        AppCache.Invalidate("hn:ag:", "hn:lb:", "hn:snapshot");
        string msg = devices == 0 ? "Les noms étaient déjà à jour dans AdGuard et sur la Livebox" : devices + " appareil(s) mis à jour dans AdGuard et/ou sur la Livebox";
        if (errors > 0) msg += ". " + errors + " échec(s), dont " + firstError;
        return msg;
    }
}
