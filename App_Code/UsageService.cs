using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Hosting;
using System.Xml.Serialization;

public class UsageBucket
{
    public DateTime Start { get; set; }
    public long Rx { get; set; }
    public long Tx { get; set; }
    public long Total { get { return Rx + Tx; } }
}

[XmlRoot("Consommation")]
public class UsageData
{
    public DateTime LastTime { get; set; }
    public long LastRx { get; set; }
    public long LastTx { get; set; }
    public DateTime Since { get; set; }
    public string Interface { get; set; }
    public long LostSeconds { get; set; }
    public List<UsageBucket> Hours { get; set; }
    public List<UsageBucket> Days { get; set; }

    public UsageData()
    {
        Hours = new List<UsageBucket>();
        Days = new List<UsageBucket>();
    }
}

public class UsageCounters
{
    public DateTime Time { get; set; }
    public long Rx { get; set; }
    public long Tx { get; set; }
}

public static class UsageService
{
    static readonly object Sync = new object();
    static Timer timer;
    static UsageData data;
    static string lastError;
    const long Wrap32 = 4294967296L;
    const double MaxGapSeconds = 30;
    const double MaxBytesPerSecond = 2.6e9 / 8;
    static DateTime lastSave = DateTime.MinValue;

    static string FilePath { get { return HostingEnvironment.MapPath("~/App_Data/conso.xml"); } }

    public static string LastError { get { return lastError; } }

    public static void EnsureStarted()
    {
        if (!AppConfig.LiveboxEnabled || timer != null) return;
        lock (Sync)
        {
            if (timer != null) return;
            timer = new Timer(delegate { try { Sample(); } catch { } }, null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(AppConfig.UsageSampleSeconds));
        }
    }

    public static UsageCounters ReadCounters()
    {
        object r = LiveboxService.Call("NeMo.Intf." + AppConfig.LiveboxWanInterface, "getNetDevStats", null);
        object st = Json.Get(r, "status");
        if (Json.Obj(st) == null) st = Json.Get(r, "data");
        if (Json.Obj(st) == null) throw new InvalidOperationException("Compteurs WAN illisibles sur l'interface « " + AppConfig.LiveboxWanInterface + " »");
        return new UsageCounters { Time = DateTime.Now, Rx = Json.Long(st, "RxBytes"), Tx = Json.Long(st, "TxBytes") };
    }

    static UsageData Load()
    {
        if (data != null) return data;
        string path = FilePath;
        if (File.Exists(path))
        {
            try
            {
                XmlSerializer ser = new XmlSerializer(typeof(UsageData));
                using (FileStream fs = File.OpenRead(path)) data = (UsageData)ser.Deserialize(fs);
            }
            catch { data = null; }
        }
        if (data == null) data = new UsageData();
        return data;
    }

    static void Save()
    {
        string path = FilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp = path + ".tmp";
        XmlSerializer ser = new XmlSerializer(typeof(UsageData));
        using (FileStream fs = File.Create(tmp)) ser.Serialize(fs, data);
        if (File.Exists(path)) File.Delete(path);
        File.Move(tmp, path);
    }

    static long Delta(long previous, long current, double seconds)
    {
        double maxBytes = Math.Max(1, seconds) * MaxBytesPerSecond;
        if (current >= previous)
        {
            long d = current - previous;
            return d <= maxBytes ? d : -1;
        }
        if (previous < Wrap32)
        {
            long wrapped = Wrap32 - previous + current;
            if (wrapped <= maxBytes) return wrapped;
        }
        return current <= maxBytes ? current : -1;
    }

    static UsageBucket Bucket(List<UsageBucket> list, DateTime start)
    {
        UsageBucket b = list.FirstOrDefault(x => x.Start == start);
        if (b == null)
        {
            b = new UsageBucket { Start = start };
            list.Add(b);
        }
        return b;
    }

    static void Distribute(DateTime from, DateTime to, long rx, long tx)
    {
        double total = (to - from).TotalSeconds;
        if (total <= 0) { from = to.AddSeconds(-1); total = 1; }
        long doneRx = 0, doneTx = 0;
        DateTime cursor = from;
        while (cursor < to)
        {
            DateTime hour = new DateTime(cursor.Year, cursor.Month, cursor.Day, cursor.Hour, 0, 0);
            DateTime end = hour.AddHours(1) < to ? hour.AddHours(1) : to;
            bool last = end >= to;
            double share = (end - cursor).TotalSeconds / total;
            long partRx = last ? rx - doneRx : (long)Math.Round(rx * share);
            long partTx = last ? tx - doneTx : (long)Math.Round(tx * share);
            doneRx += partRx;
            doneTx += partTx;
            UsageBucket h = Bucket(data.Hours, hour);
            h.Rx += partRx;
            h.Tx += partTx;
            UsageBucket d = Bucket(data.Days, hour.Date);
            d.Rx += partRx;
            d.Tx += partTx;
            cursor = end;
        }
    }

    public static void Sample()
    {
        UsageCounters c;
        try
        {
            c = ReadCounters();
            lastError = null;
        }
        catch (Exception ex)
        {
            lastError = ex.Message;
            return;
        }
        lock (Sync)
        {
            Load();
            if (data.LastTime != DateTime.MinValue && c.Time > data.LastTime)
            {
                double seconds = (c.Time - data.LastTime).TotalSeconds;
                bool small = data.LastRx < Wrap32 && c.Rx < Wrap32 && data.LastTx < Wrap32 && c.Tx < Wrap32;
                long rx = Delta(data.LastRx, c.Rx, seconds);
                long tx = Delta(data.LastTx, c.Tx, seconds);
                if (rx < 0 || tx < 0 || (small && seconds > MaxGapSeconds))
                    data.LostSeconds += (long)seconds;
                else
                    Distribute(data.LastTime, c.Time, rx, tx);
            }
            if (data.Since == DateTime.MinValue) data.Since = c.Time;
            data.LastTime = c.Time;
            data.LastRx = c.Rx;
            data.LastTx = c.Tx;
            data.Interface = AppConfig.LiveboxWanInterface;
            DateTime hourLimit = DateTime.Now.AddHours(-72);
            data.Hours.RemoveAll(h => h.Start < hourLimit);
            DateTime dayLimit = DateTime.Today.AddDays(-800);
            data.Days.RemoveAll(d => d.Start < dayLimit);
            if ((DateTime.UtcNow - lastSave).TotalSeconds >= 60)
            {
                Save();
                lastSave = DateTime.UtcNow;
            }
        }
    }

    public static UsageData Snapshot()
    {
        lock (Sync)
        {
            UsageData d = Load();
            return new UsageData
            {
                LastTime = d.LastTime,
                LastRx = d.LastRx,
                LastTx = d.LastTx,
                Since = d.Since,
                Interface = d.Interface,
                LostSeconds = d.LostSeconds,
                Hours = d.Hours.Select(h => new UsageBucket { Start = h.Start, Rx = h.Rx, Tx = h.Tx }).OrderBy(h => h.Start).ToList(),
                Days = d.Days.Select(h => new UsageBucket { Start = h.Start, Rx = h.Rx, Tx = h.Tx }).OrderBy(h => h.Start).ToList()
            };
        }
    }

    public static UsageBucket Sum(IEnumerable<UsageBucket> buckets, DateTime start)
    {
        UsageBucket r = new UsageBucket { Start = start };
        foreach (UsageBucket b in buckets) { r.Rx += b.Rx; r.Tx += b.Tx; }
        return r;
    }

    public static UsageBucket Month(UsageData d, DateTime monthStart)
    {
        DateTime next = monthStart.AddMonths(1);
        return Sum(d.Days.Where(x => x.Start >= monthStart && x.Start < next), monthStart);
    }

    public static string Bytes(long b)
    {
        CultureInfo fr = CultureInfo.GetCultureInfo("fr-FR");
        if (b >= 1000000000000L) return (b / 1e12).ToString("0.00", fr) + " To";
        if (b >= 1000000000L) return (b / 1e9).ToString(b >= 100000000000L ? "0" : "0.0", fr) + " Go";
        if (b >= 1000000L) return (b / 1e6).ToString("0", fr) + " Mo";
        if (b >= 1000L) return (b / 1e3).ToString("0", fr) + " ko";
        return b.ToString(fr) + " o";
    }
}
