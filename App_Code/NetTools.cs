using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Caching;

public static class NetTools
{
    static readonly Regex HexOnly = new Regex("[^0-9A-Fa-f]");
    static readonly Regex Ipv4 = new Regex(@"^\d{1,3}(\.\d{1,3}){3}$");

    public static string NormalizeMac(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string hex = HexOnly.Replace(raw, "").ToUpperInvariant();
        if (hex.Length != 12) return "";
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < 12; i += 2)
        {
            if (i > 0) sb.Append(':');
            sb.Append(hex, i, 2);
        }
        return sb.ToString();
    }

    public static string DhcpMac(string mac)
    {
        return NormalizeMac(mac).Replace(':', '-').ToLowerInvariant();
    }

    public static bool IsMac(string s)
    {
        return NormalizeMac(s).Length == 17 && !IsIPv4(s);
    }

    public static bool IsIPv4(string s)
    {
        IPAddress ip;
        return !string.IsNullOrEmpty(s) && Ipv4.IsMatch(s.Trim()) && IPAddress.TryParse(s.Trim(), out ip);
    }

    public static long IpKey(string ip)
    {
        IPAddress a;
        if (string.IsNullOrEmpty(ip) || !IPAddress.TryParse(ip, out a) || a.AddressFamily != AddressFamily.InterNetwork) return long.MaxValue;
        byte[] b = a.GetAddressBytes();
        return ((long)b[0] << 24) | ((long)b[1] << 16) | ((long)b[2] << 8) | b[3];
    }

    public static bool IsLocallyAdministered(string mac)
    {
        string m = NormalizeMac(mac);
        if (m.Length == 0) return false;
        int first = int.Parse(m.Substring(0, 2), NumberStyles.HexNumber);
        return (first & 0x02) != 0;
    }

    public static void WakeOnLan(string mac)
    {
        string m = NormalizeMac(mac);
        if (m.Length == 0) throw new ArgumentException("Adresse MAC invalide");
        byte[] macBytes = new byte[6];
        string[] parts = m.Split(':');
        for (int i = 0; i < 6; i++) macBytes[i] = byte.Parse(parts[i], NumberStyles.HexNumber);
        byte[] packet = new byte[102];
        for (int i = 0; i < 6; i++) packet[i] = 0xFF;
        for (int r = 1; r <= 16; r++) Buffer.BlockCopy(macBytes, 0, packet, r * 6, 6);
        using (UdpClient udp = new UdpClient())
        {
            udp.EnableBroadcast = true;
            IPAddress target = IPAddress.Parse(AppConfig.WolBroadcast);
            udp.Send(packet, packet.Length, new IPEndPoint(target, 9));
            udp.Send(packet, packet.Length, new IPEndPoint(target, 7));
        }
    }

    public static string PingSummary(string host, int count)
    {
        if (string.IsNullOrWhiteSpace(host)) return "Aucune adresse IP connue";
        int ok = 0;
        long total = 0;
        string lastStatus = "";
        using (Ping p = new Ping())
        {
            for (int i = 0; i < count; i++)
            {
                try
                {
                    PingReply r = p.Send(host, 1000);
                    lastStatus = r.Status.ToString();
                    if (r.Status == IPStatus.Success) { ok++; total += r.RoundtripTime; }
                }
                catch (Exception ex) { lastStatus = ex.Message; }
            }
        }
        if (ok == 0) return "Pas de réponse de " + host + " (" + lastStatus + ")";
        return host + " répond : " + ok + "/" + count + " paquets, " + (total / ok) + " ms en moyenne";
    }

    public static string FormatDuration(TimeSpan t)
    {
        if (t.TotalDays >= 1) return string.Format("{0} j {1} h", (int)t.TotalDays, t.Hours);
        if (t.TotalHours >= 1) return string.Format("{0} h {1:00} min", (int)t.TotalHours, t.Minutes);
        return string.Format("{0} min", (int)t.TotalMinutes);
    }

    public static string Ago(DateTime? d)
    {
        if (!d.HasValue || d.Value == DateTime.MinValue) return "";
        TimeSpan t = DateTime.Now - d.Value;
        if (t.TotalSeconds < 0) return d.Value.ToString("dd/MM/yyyy HH:mm");
        if (t.TotalMinutes < 1) return "à l'instant";
        return "il y a " + FormatDuration(t);
    }
}

public static class AppCache
{
    class Entry
    {
        public object Value;
        public Exception Error;
        public DateTime FreshUntil;
        public DateTime StaleUntil;
        public int Refreshing;
    }

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Entry> Items =
        new System.Collections.Concurrent.ConcurrentDictionary<string, Entry>();
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, object> Locks =
        new System.Collections.Concurrent.ConcurrentDictionary<string, object>();

    const int ErrorSeconds = 20;
    const int StaleMinutes = 15;

    public static T Peek<T>(string key) where T : class
    {
        Entry e;
        return Items.TryGetValue(key, out e) && e.Error == null && e.StaleUntil > DateTime.UtcNow ? e.Value as T : null;
    }

    static Entry Store(string key, object value)
    {
        DateTime now = DateTime.UtcNow;
        Entry e = new Entry
        {
            Value = value,
            FreshUntil = now.AddSeconds(AppConfig.CacheSeconds),
            StaleUntil = now.AddSeconds(AppConfig.CacheSeconds).AddMinutes(StaleMinutes)
        };
        Items[key] = e;
        return e;
    }

    static void StoreError(string key, Exception ex)
    {
        DateTime now = DateTime.UtcNow;
        Items[key] = new Entry { Error = ex, FreshUntil = now.AddSeconds(ErrorSeconds), StaleUntil = now.AddSeconds(ErrorSeconds) };
    }

    static void Refresh<T>(string key, Entry stale, Func<T> factory) where T : class
    {
        if (System.Threading.Interlocked.Exchange(ref stale.Refreshing, 1) == 1) return;
        System.Action<System.Threading.CancellationToken> work = delegate
        {
            try
            {
                T v = factory();
                if (v != null) Store(key, v);
            }
            catch
            {
                stale.FreshUntil = DateTime.UtcNow.AddSeconds(ErrorSeconds);
            }
            finally
            {
                stale.Refreshing = 0;
            }
        };
        try { System.Web.Hosting.HostingEnvironment.QueueBackgroundWorkItem(work); }
        catch (InvalidOperationException) { System.Threading.ThreadPool.QueueUserWorkItem(delegate { work(System.Threading.CancellationToken.None); }); }
    }

    public static T Get<T>(string key, Func<T> factory) where T : class
    {
        DateTime now = DateTime.UtcNow;
        Entry e;
        if (Items.TryGetValue(key, out e))
        {
            if (e.Error != null && e.FreshUntil > now) throw new InvalidOperationException(e.Error.Message, e.Error);
            if (e.Error == null && e.FreshUntil > now) return e.Value as T;
            if (e.Error == null && e.StaleUntil > now)
            {
                Refresh(key, e, factory);
                return e.Value as T;
            }
        }

        object gate = Locks.GetOrAdd(key, delegate { return new object(); });
        lock (gate)
        {
            if (Items.TryGetValue(key, out e) && e.FreshUntil > DateTime.UtcNow)
            {
                if (e.Error != null) throw new InvalidOperationException(e.Error.Message, e.Error);
                return e.Value as T;
            }
            try
            {
                T v = factory();
                if (v != null) Store(key, v);
                return v;
            }
            catch (Exception ex)
            {
                StoreError(key, ex);
                throw;
            }
        }
    }

    public static void Invalidate(params string[] prefixes)
    {
        foreach (string k in Items.Keys)
        {
            foreach (string p in prefixes)
            {
                if (k.StartsWith(p, StringComparison.Ordinal))
                {
                    Entry removed;
                    Items.TryRemove(k, out removed);
                    break;
                }
            }
        }
    }

    public static void Clear()
    {
        Items.Clear();
    }
}
