using System;
using System.Configuration;
using System.Web;
using System.Web.Hosting;

public static class AppConfig
{
    static string S(string key, string def)
    {
        string v = ConfigurationManager.AppSettings[key];
        return string.IsNullOrEmpty(v) ? def : v;
    }

    static int I(string key, int def)
    {
        int v;
        return int.TryParse(ConfigurationManager.AppSettings[key], out v) ? v : def;
    }

    static bool B(string key, bool def)
    {
        bool v;
        return bool.TryParse(ConfigurationManager.AppSettings[key], out v) ? v : def;
    }

    public static string AppTitle { get { return S("App.Title", "HomeNet Manager"); } }
    public static int CacheSeconds { get { return I("App.CacheSeconds", 20); } }
    public static string DataFile { get { return HostingEnvironment.MapPath("~/App_Data/inventaire.xml"); } }

    public static bool DhcpEnabled { get { return B("Dhcp.Enabled", true); } }
    public static string DhcpServer { get { return S("Dhcp.Server", "localhost"); } }
    public static string DhcpUser { get { return S("Dhcp.User", ""); } }
    public static string DhcpPassword { get { return S("Dhcp.Password", ""); } }

    public static bool AdGuardEnabled { get { return B("AdGuard.Enabled", true); } }
    public static string AdGuardUrl { get { return S("AdGuard.Url", "http://192.168.1.2:3000").TrimEnd('/'); } }
    public static string AdGuardUser { get { return S("AdGuard.User", "admin"); } }
    public static bool AdGuardLinkIp { get { return B("AdGuard.LinkIp", true); } }
    public static string AdGuardPassword { get { return S("AdGuard.Password", ""); } }

    public static bool LiveboxEnabled { get { return B("Livebox.Enabled", true); } }
    public static string LiveboxUrl { get { return S("Livebox.Url", "http://192.168.1.1").TrimEnd('/'); } }
    public static string LiveboxUser { get { return S("Livebox.User", "admin"); } }
    public static string LiveboxPassword { get { return S("Livebox.Password", ""); } }
    public static string LiveboxWanInterface { get { return S("Livebox.WanInterface", "data"); } }
    public static int UsageSampleSeconds { get { return Math.Min(30, Math.Max(5, I("Usage.SampleSeconds", 10))); } }
    public static string LiveboxDevicesExpression { get { return S("Livebox.DevicesExpression", "lan and not self"); } }

    public static int HttpTimeoutMs { get { return I("Http.TimeoutMs", 8000); } }
    public static string WolBroadcast { get { return S("Wol.Broadcast", "255.255.255.255"); } }

    public static string Mask(string secret)
    {
        if (string.IsNullOrEmpty(secret)) return "(vide)";
        return new string('•', Math.Min(secret.Length, 10));
    }
}
