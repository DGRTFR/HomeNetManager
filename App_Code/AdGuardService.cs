using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web;

public class AgStatus
{
    public bool Running { get; set; }
    public bool ProtectionEnabled { get; set; }
    public long ProtectionDisabledMs { get; set; }
    public string Version { get; set; }
    public string DnsAddresses { get; set; }
}

public class AgStats
{
    public long Queries { get; set; }
    public long Blocked { get; set; }
    public long BlockedSafeBrowsing { get; set; }
    public long BlockedParental { get; set; }
    public double AvgMs { get; set; }
    public List<KeyValuePair<string, long>> TopDomains { get; set; }
    public List<KeyValuePair<string, long>> TopBlocked { get; set; }
    public List<KeyValuePair<string, long>> TopClients { get; set; }
    public double BlockedPercent { get { return Queries == 0 ? 0 : 100.0 * Blocked / Queries; } }
}

public class AgClient
{
    public string Name { get; set; }
    public List<string> Ids { get; set; }
    public List<string> Tags { get; set; }
    public bool UseGlobalSettings { get; set; }
    public bool FilteringEnabled { get; set; }
    public bool ParentalEnabled { get; set; }
    public bool SafeBrowsingEnabled { get; set; }
    public bool SafeSearchEnabled { get; set; }
    public bool UseGlobalBlockedServices { get; set; }
    public List<string> BlockedServices { get; set; }
    public List<string> Upstreams { get; set; }
    public bool IgnoreQueryLog { get; set; }
    public bool IgnoreStatistics { get; set; }
    public Dictionary<string, object> Raw { get; set; }
}

public class AgAutoClient
{
    public string Ip { get; set; }
    public string Name { get; set; }
    public string Source { get; set; }
}

public class AgClients
{
    public List<AgClient> Clients { get; set; }
    public List<AgAutoClient> AutoClients { get; set; }
    public List<string> SupportedTags { get; set; }
}

public class AgService
{
    public string Id { get; set; }
    public string Name { get; set; }
}

public class AgQuery
{
    public DateTime Time { get; set; }
    public string Domain { get; set; }
    public string Type { get; set; }
    public string Client { get; set; }
    public string ClientName { get; set; }
    public string Reason { get; set; }
    public string Rule { get; set; }
    public double ElapsedMs { get; set; }
    public string Upstream { get; set; }
    public bool Blocked { get { return Reason != null && Reason.StartsWith("Filtered", StringComparison.Ordinal); } }
    public string ReasonLabel
    {
        get
        {
            switch (Reason)
            {
                case "FilteredBlackList": return "Bloqué (liste)";
                case "FilteredSafeBrowsing": return "Bloqué (sécurité)";
                case "FilteredParental": return "Bloqué (parental)";
                case "FilteredBlockedService": return "Bloqué (service)";
                case "FilteredSafeSearch": return "Recherche sécurisée";
                case "FilteredInvalid": return "Invalide";
                case "NotFilteredWhiteList": return "Autorisé (liste blanche)";
                case "Rewrite": case "RewriteEtcHosts": case "RewriteRule": return "Réécrit";
                case "NotFilteredNotFound": return "OK";
                default: return Reason ?? "";
            }
        }
    }
}

public static class AdGuardService
{
    static string Call(string method, string path, object body)
    {
        Dictionary<string, string> h = new Dictionary<string, string>();
        h["Authorization"] = Http.BasicAuth(AppConfig.AdGuardUser, AppConfig.AdGuardPassword);
        return Http.Send(method, AppConfig.AdGuardUrl + path, body == null ? null : Json.Write(body), "application/json", h, null);
    }

    static object GetJson(string path)
    {
        return Json.Parse(Call("GET", path, null));
    }

    static void Post(string path, object body)
    {
        Call("POST", path, body ?? new Dictionary<string, object>());
        AppCache.Invalidate("hn:ag:", "hn:snapshot");
    }

    public static AgStatus GetStatus()
    {
        return AppCache.Get("hn:ag:status", delegate
        {
            object j = GetJson("/control/status");
            return new AgStatus
            {
                Running = Json.Bool(j, "running"),
                ProtectionEnabled = Json.Bool(j, "protection_enabled"),
                ProtectionDisabledMs = Json.Long(j, "protection_disabled_duration"),
                Version = Json.Str(j, "version"),
                DnsAddresses = string.Join(", ", Json.StrList(j, "dns_addresses").ToArray())
            };
        });
    }

    static List<KeyValuePair<string, long>> Top(object j, string key)
    {
        List<KeyValuePair<string, long>> r = new List<KeyValuePair<string, long>>();
        foreach (object item in Json.Arr(Json.Get(j, key)))
        {
            Dictionary<string, object> d = Json.Obj(item);
            if (d == null) continue;
            foreach (KeyValuePair<string, object> kv in d)
            {
                long n = 0;
                try { n = Convert.ToInt64(kv.Value, CultureInfo.InvariantCulture); } catch { }
                r.Add(new KeyValuePair<string, long>(kv.Key, n));
            }
        }
        return r;
    }

    public static AgStats GetStats()
    {
        return AppCache.Get("hn:ag:stats", delegate
        {
            object j = GetJson("/control/stats");
            double avg = Json.Dbl(j, "avg_processing_time");
            return new AgStats
            {
                Queries = Json.Long(j, "num_dns_queries"),
                Blocked = Json.Long(j, "num_blocked_filtering"),
                BlockedSafeBrowsing = Json.Long(j, "num_replaced_safebrowsing"),
                BlockedParental = Json.Long(j, "num_replaced_parental"),
                AvgMs = avg < 1 ? avg * 1000 : avg,
                TopDomains = Top(j, "top_queried_domains"),
                TopBlocked = Top(j, "top_blocked_domains"),
                TopClients = Top(j, "top_clients")
            };
        });
    }

    static AgClient MapClient(Dictionary<string, object> d)
    {
        return new AgClient
        {
            Name = Json.Str(d, "name"),
            Ids = Json.StrList(d, "ids"),
            Tags = Json.StrList(d, "tags"),
            UseGlobalSettings = Json.Bool(d, "use_global_settings"),
            FilteringEnabled = Json.Bool(d, "filtering_enabled"),
            ParentalEnabled = Json.Bool(d, "parental_enabled"),
            SafeBrowsingEnabled = Json.Bool(d, "safebrowsing_enabled"),
            SafeSearchEnabled = Json.Get(d, "safe_search") != null ? Json.Bool(d, "safe_search.enabled") : Json.Bool(d, "safesearch_enabled"),
            UseGlobalBlockedServices = Json.Bool(d, "use_global_blocked_services"),
            BlockedServices = Json.StrList(d, "blocked_services"),
            Upstreams = Json.StrList(d, "upstreams"),
            IgnoreQueryLog = Json.Bool(d, "ignore_querylog"),
            IgnoreStatistics = Json.Bool(d, "ignore_statistics"),
            Raw = d
        };
    }

    public static AgClients GetClients()
    {
        return AppCache.Get("hn:ag:clients", delegate
        {
            object j = GetJson("/control/clients");
            AgClients r = new AgClients { Clients = new List<AgClient>(), AutoClients = new List<AgAutoClient>(), SupportedTags = Json.StrList(j, "supported_tags") };
            foreach (object c in Json.Arr(Json.Get(j, "clients")))
            {
                Dictionary<string, object> d = Json.Obj(c);
                if (d != null) r.Clients.Add(MapClient(d));
            }
            foreach (object c in Json.Arr(Json.Get(j, "auto_clients")))
            {
                r.AutoClients.Add(new AgAutoClient { Ip = Json.Str(c, "ip"), Name = Json.Str(c, "name"), Source = Json.Str(c, "source") });
            }
            return r;
        });
    }

    public static List<AgService> GetServices()
    {
        return AppCache.Get("hn:ag:services", delegate
        {
            List<AgService> list = new List<AgService>();
            try
            {
                object j = GetJson("/control/blocked_services/all");
                foreach (object s in Json.Arr(Json.Get(j, "blocked_services")))
                    list.Add(new AgService { Id = Json.Str(s, "id"), Name = Json.Str(s, "name") });
            }
            catch (HttpException2)
            {
                object j = GetJson("/control/blocked_services/services");
                foreach (object s in Json.Arr(j))
                    list.Add(new AgService { Id = s.ToString(), Name = s.ToString() });
            }
            return list.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToList();
        });
    }

    public static void SetProtection(bool enabled, long durationMs)
    {
        Dictionary<string, object> b = new Dictionary<string, object>();
        b["enabled"] = enabled;
        if (!enabled && durationMs > 0) b["duration"] = durationMs;
        Post("/control/protection", b);
    }

    public static AgClient FindClient(string mac, string ip)
    {
        string nmac = NetTools.NormalizeMac(mac);
        foreach (AgClient c in GetClients().Clients)
        {
            foreach (string id in c.Ids)
            {
                if (nmac.Length > 0 && NetTools.NormalizeMac(id) == nmac && !NetTools.IsIPv4(id)) return c;
                if (!string.IsNullOrEmpty(ip) && id == ip) return c;
            }
        }
        return null;
    }

    public static void SaveClient(string originalName, AgClient c)
    {
        Dictionary<string, object> d = c.Raw != null ? new Dictionary<string, object>(c.Raw) : new Dictionary<string, object>();
        d["name"] = c.Name;
        d["ids"] = c.Ids.ToArray();
        d["tags"] = (c.Tags ?? new List<string>()).ToArray();
        d["use_global_settings"] = c.UseGlobalSettings;
        d["filtering_enabled"] = c.FilteringEnabled;
        d["parental_enabled"] = c.ParentalEnabled;
        d["safebrowsing_enabled"] = c.SafeBrowsingEnabled;
        Dictionary<string, object> ss = Json.Obj(Json.Get(d, "safe_search"));
        ss = ss != null ? new Dictionary<string, object>(ss) : new Dictionary<string, object>
        {
            { "bing", true }, { "duckduckgo", true }, { "ecosia", true }, { "google", true }, { "pixabay", true }, { "yandex", true }, { "youtube", true }
        };
        ss["enabled"] = c.SafeSearchEnabled;
        d["safe_search"] = ss;
        d["use_global_blocked_services"] = c.UseGlobalBlockedServices;
        d["blocked_services"] = (c.BlockedServices ?? new List<string>()).ToArray();
        if (!d.ContainsKey("blocked_services_schedule"))
            d["blocked_services_schedule"] = new Dictionary<string, object> { { "time_zone", "Local" } };
        d["upstreams"] = (c.Upstreams ?? new List<string>()).ToArray();
        d["ignore_querylog"] = c.IgnoreQueryLog;
        d["ignore_statistics"] = c.IgnoreStatistics;

        if (string.IsNullOrEmpty(originalName))
        {
            Post("/control/clients/add", d);
        }
        else
        {
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["name"] = originalName;
            body["data"] = d;
            Post("/control/clients/update", body);
        }
    }

    public static void DeleteClient(string name)
    {
        Post("/control/clients/delete", new Dictionary<string, object> { { "name", name } });
    }

    public static List<string> GetDisallowedClients()
    {
        return AppCache.Get("hn:ag:access", delegate
        {
            object j = GetJson("/control/access/list");
            return Json.StrList(j, "disallowed_clients");
        });
    }

    public static void SetDnsBlocked(IEnumerable<string> ids, bool blocked)
    {
        Dictionary<string, object> j = Json.Obj(GetJson("/control/access/list")) ?? new Dictionary<string, object>();
        List<string> allowed = Json.StrList(j, "allowed_clients");
        List<string> disallowed = Json.StrList(j, "disallowed_clients");
        List<string> hosts = Json.StrList(j, "blocked_hosts");
        foreach (string id in ids.Where(x => !string.IsNullOrEmpty(x)))
        {
            disallowed.RemoveAll(x => x.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (blocked) disallowed.Add(id);
        }
        Dictionary<string, object> b = new Dictionary<string, object>();
        b["allowed_clients"] = allowed.ToArray();
        b["disallowed_clients"] = disallowed.ToArray();
        b["blocked_hosts"] = hosts.ToArray();
        Post("/control/access/set", b);
    }

    public static List<AgQuery> GetClientLog(string ip)
    {
        return AppCache.Get("hn:ag:log:" + ip, delegate
        {
            return GetQueryLog(ip, false, 150).Where(q => q.Client == ip).ToList();
        });
    }

    public static List<AgQuery> GetQueryLog(string search, bool blockedOnly, int limit)
    {
        string qs = "?limit=" + limit;
        if (!string.IsNullOrEmpty(search)) qs += "&search=" + HttpUtility.UrlEncode(search);
        if (blockedOnly) qs += "&response_status=blocked";
        object j = GetJson("/control/querylog" + qs);
        List<AgQuery> r = new List<AgQuery>();
        foreach (object e in Json.Arr(Json.Get(j, "data")))
        {
            DateTime t;
            DateTime.TryParse(Json.Str(e, "time"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out t);
            string rule = "";
            object[] rules = Json.Arr(Json.Get(e, "rules"));
            if (rules.Length > 0) rule = Json.Str(rules[0], "text");
            if (rule.Length == 0) rule = Json.Str(e, "rule");
            r.Add(new AgQuery
            {
                Time = t == DateTime.MinValue ? t : t.ToLocalTime(),
                Domain = Json.Str(e, "question.name"),
                Type = Json.Str(e, "question.type"),
                Client = Json.Str(e, "client"),
                ClientName = Json.Str(e, "client_info.name"),
                Reason = Json.Str(e, "reason"),
                Rule = rule,
                ElapsedMs = Json.Dbl(e, "elapsedMs"),
                Upstream = Json.Str(e, "upstream")
            });
        }
        return r;
    }

    public static string Test()
    {
        AgStatus s = GetStatus();
        return "AdGuard Home " + s.Version + (s.ProtectionEnabled ? ", protection active" : ", protection désactivée");
    }
}
