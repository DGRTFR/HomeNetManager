using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;

public class LbInfo
{
    public string Model { get; set; }
    public string Manufacturer { get; set; }
    public string SoftwareVersion { get; set; }
    public string SerialNumber { get; set; }
    public string UpTime { get; set; }
    public string LinkType { get; set; }
    public string LinkState { get; set; }
    public string WanIp { get; set; }
    public string WanIpv6 { get; set; }
    public string Dns { get; set; }
    public bool WifiEnabled { get; set; }
    public bool GuestEnabled { get; set; }
    public bool GuestKnown { get; set; }
}

public class LbDevice
{
    public string Key { get; set; }
    public string Mac { get; set; }
    public string Name { get; set; }
    public string Ip { get; set; }
    public bool Active { get; set; }
    public string DeviceType { get; set; }
    public string Interface { get; set; }
    public bool Wifi { get; set; }
    public string SignalStrength { get; set; }
    public DateTime? LastConnection { get; set; }
}

public static class LiveboxService
{
    static readonly object Sync = new object();
    static string context;
    static CookieContainer cookies;

    const string ContentType = "application/x-sah-ws-4-call+json";

    static void Login()
    {
        cookies = new CookieContainer();
        Dictionary<string, string> h = new Dictionary<string, string>();
        h["Authorization"] = "X-Sah-Login";
        Dictionary<string, object> body = new Dictionary<string, object>
        {
            { "service", "sah.Device.Information" },
            { "method", "createContext" },
            { "parameters", new Dictionary<string, object>
                {
                    { "applicationName", "webui" },
                    { "username", AppConfig.LiveboxUser },
                    { "password", AppConfig.LiveboxPassword }
                }
            }
        };
        string resp = Http.Send("POST", AppConfig.LiveboxUrl + "/ws", Json.Write(body), ContentType, h, cookies);
        object j = Json.Parse(resp);
        string ctx = Json.Str(j, "data.contextID");
        if (string.IsNullOrEmpty(ctx)) throw new InvalidOperationException("Connexion Livebox refusée (vérifie le mot de passe admin)");
        context = ctx;
    }

    static object CallOnce(string service, string method, object parameters)
    {
        Dictionary<string, string> h = new Dictionary<string, string>();
        h["Authorization"] = "X-Sah " + context;
        h["X-Context"] = context;
        Dictionary<string, object> body = new Dictionary<string, object>
        {
            { "service", service },
            { "method", method },
            { "parameters", parameters ?? new Dictionary<string, object>() }
        };
        string resp = Http.Send("POST", AppConfig.LiveboxUrl + "/ws", Json.Write(body), ContentType, h, cookies);
        object j = Json.Parse(resp);
        object errors = Json.Get(j, "errors");
        if (errors == null) errors = Json.Get(j, "result.errors");
        object[] errs = Json.Arr(errors);
        if (errs.Length > 0)
        {
            string desc = Json.Str(errs[0], "description");
            string info = Json.Str(errs[0], "info");
            long code = Json.Long(errs[0], "error");
            if (code == 13 || code == 196618 || desc.IndexOf("Permission", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new UnauthorizedAccessException(desc);
            throw new InvalidOperationException(service + "." + method + " : " + desc + (info.Length > 0 ? " (" + info + ")" : ""));
        }
        Dictionary<string, object> d = Json.Obj(j);
        if (d != null && d.ContainsKey("result")) return Json.Get(j, "result");
        return j;
    }

    public static object Call(string service, string method, object parameters)
    {
        lock (Sync)
        {
            if (context == null) Login();
            try
            {
                return CallOnce(service, method, parameters);
            }
            catch (Exception ex)
            {
                HttpException2 he = ex as HttpException2;
                if (ex is UnauthorizedAccessException || (he != null && (he.Status == 401 || he.Status == 403)))
                {
                    Login();
                    return CallOnce(service, method, parameters);
                }
                throw;
            }
        }
    }

    static object Status(object r)
    {
        object s = Json.Get(r, "status");
        return s ?? Json.Get(r, "data");
    }

    public static LbInfo GetInfo()
    {
        return AppCache.Get("hn:lb:info", delegate
        {
            LbInfo info = new LbInfo();
            object di = Status(Call("DeviceInfo", "get", null));
            info.Model = Json.Str(di, "ModelName");
            info.Manufacturer = Json.Str(di, "Manufacturer");
            info.SoftwareVersion = Json.Str(di, "SoftwareVersion");
            info.SerialNumber = Json.Str(di, "SerialNumber");
            long up = Json.Long(di, "UpTime");
            info.UpTime = up > 0 ? NetTools.FormatDuration(TimeSpan.FromSeconds(up)) : "";

            object wan = Json.Get(Call("NMC", "getWANStatus", null), "data");
            info.LinkType = Json.Str(wan, "LinkType");
            info.LinkState = Json.Str(wan, "LinkState");
            info.WanIp = Json.Str(wan, "IPAddress");
            info.WanIpv6 = Json.Str(wan, "IPv6Address");
            info.Dns = Json.Str(wan, "DNSServers");
            if (info.WanIp.Length == 0) info.WanIp = Json.Str(di, "ExternalIPAddress");

            try { info.WifiEnabled = Json.Bool(Status(Call("NMC.Wifi", "get", null)), "Enable"); } catch { }
            try
            {
                info.GuestEnabled = Json.Bool(Status(Call("NMC.Guest", "get", null)), "Enable");
                info.GuestKnown = true;
            }
            catch { }
            return info;
        });
    }

    public static List<LbDevice> GetDevices()
    {
        return AppCache.Get("hn:lb:devices", delegate
        {
            object r = Call("Devices", "get", new Dictionary<string, object> { { "expression", AppConfig.LiveboxDevicesExpression } });
            List<LbDevice> list = new List<LbDevice>();
            foreach (object d in Json.Arr(Status(r)))
            {
                string mac = NetTools.NormalizeMac(Json.Str(d, "PhysAddress"));
                if (mac.Length == 0) mac = NetTools.NormalizeMac(Json.Str(d, "Key"));
                if (mac.Length == 0) continue;
                string ip = Json.Str(d, "IPAddress");
                if (ip.Length == 0)
                {
                    object[] v4 = Json.Arr(Json.Get(d, "IPv4Address"));
                    if (v4.Length > 0) ip = Json.Str(v4[0], "Address");
                }
                string iface = Json.Str(d, "InterfaceName");
                if (iface.Length == 0) iface = Json.Str(d, "Layer2Interface");
                string type = Json.Str(d, "DeviceType");
                bool wifi = iface.IndexOf("wl", StringComparison.OrdinalIgnoreCase) >= 0
                    || iface.IndexOf("wifi", StringComparison.OrdinalIgnoreCase) >= 0
                    || iface.IndexOf("vap", StringComparison.OrdinalIgnoreCase) >= 0
                    || Json.Get(d, "SignalStrength") != null;
                DateTime lc;
                DateTime? last = null;
                if (DateTime.TryParse(Json.Str(d, "LastConnection"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out lc) && lc.Year > 2000)
                    last = lc.ToLocalTime();
                list.Add(new LbDevice
                {
                    Key = Json.Str(d, "Key"),
                    Mac = mac,
                    Name = Json.Str(d, "Name"),
                    Ip = ip,
                    Active = Json.Bool(d, "Active"),
                    DeviceType = type,
                    Interface = iface,
                    Wifi = wifi,
                    SignalStrength = Json.Str(d, "SignalStrength"),
                    LastConnection = last
                });
            }
            return list;
        });
    }

    public static void Rename(string key, string name)
    {
        Call("Devices.Device." + key, "setName", new Dictionary<string, object> { { "name", name }, { "source", "webui" } });
        AppCache.Invalidate("hn:lb:", "hn:snapshot");
    }

    public static void SetInternetAccess(string mac, bool allowed)
    {
        string m = NetTools.NormalizeMac(mac);
        try
        {
            Call("Scheduler", "addSchedule", new Dictionary<string, object>
            {
                { "type", "ToD" },
                { "info", new Dictionary<string, object>
                    {
                        { "base", "Weekly" }, { "def", "Enable" }, { "ID", m },
                        { "schedule", new object[0] }, { "enable", true }, { "override", "" }
                    }
                }
            });
        }
        catch { }
        Call("Scheduler", "overrideSchedule", new Dictionary<string, object>
        {
            { "type", "ToD" }, { "ID", m }, { "override", allowed ? "Enable" : "Disable" }
        });
        AppCache.Invalidate("hn:lb:", "hn:snapshot");
    }

    class BlockState
    {
        public bool? Value;
    }

    public static bool? GetInternetBlocked(string mac)
    {
        string m = NetTools.NormalizeMac(mac);
        return AppCache.Get("hn:lb:block:" + m, delegate { return new BlockState { Value = ReadInternetBlocked(m) }; }).Value;
    }

    static bool? ReadInternetBlocked(string mac)
    {
        try
        {
            object r = Call("Scheduler", "getSchedule", new Dictionary<string, object> { { "type", "ToD" }, { "ID", NetTools.NormalizeMac(mac) } });
            object data = Json.Get(r, "data.scheduleInfo") ?? Json.Get(r, "data") ?? Status(r);
            string ov = Json.Str(data, "override");
            return ov.Equals("Disable", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return null;
        }
    }

    public static void SetWifi(bool enabled)
    {
        Call("NMC.Wifi", "set", new Dictionary<string, object> { { "Enable", enabled }, { "Status", enabled } });
        AppCache.Invalidate("hn:lb:", "hn:snapshot");
    }

    public static void SetGuestWifi(bool enabled)
    {
        Call("NMC.Guest", "set", new Dictionary<string, object> { { "Enable", enabled } });
        AppCache.Invalidate("hn:lb:", "hn:snapshot");
    }

    public static void Reboot()
    {
        Call("NMC", "reboot", new Dictionary<string, object> { { "reason", "WebUI reboot" } });
        lock (Sync) context = null;
        AppCache.Invalidate("hn:lb:", "hn:snapshot");
    }

    public static string Test()
    {
        lock (Sync) context = null;
        LbInfo i = GetInfo();
        return i.Model + " " + i.SoftwareVersion + ", WAN " + i.LinkState + " " + i.WanIp;
    }
}
