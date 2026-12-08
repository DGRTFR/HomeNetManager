using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public partial class ConsoPage : BasePage
{
    protected UsageData Data;
    protected UsageBucket Today, Yesterday, ThisMonth, LastMonth;
    protected List<UsageBucket> Days = new List<UsageBucket>();
    protected List<UsageBucket> Hours = new List<UsageBucket>();
    protected List<UsageBucket> Months = new List<UsageBucket>();
    protected long MaxDay, MaxHour;
    protected string Error;
    protected static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!AppConfig.LiveboxEnabled) { Error = "La Livebox est désactivée dans Web.config"; return; }
        UsageService.EnsureStarted();
        Data = UsageService.Snapshot();
        if (Data.LastTime == DateTime.MinValue)
        {
            UsageService.Sample();
            Data = UsageService.Snapshot();
        }
        if (Data.LastTime == DateTime.MinValue)
        {
            Error = UsageService.LastError ?? "Aucune mesure disponible pour l'instant";
            return;
        }

        DateTime today = DateTime.Today;
        Today = UsageService.Sum(Data.Days.Where(d => d.Start == today), today);
        Yesterday = UsageService.Sum(Data.Days.Where(d => d.Start == today.AddDays(-1)), today.AddDays(-1));
        DateTime month = new DateTime(today.Year, today.Month, 1);
        ThisMonth = UsageService.Month(Data, month);
        LastMonth = UsageService.Month(Data, month.AddMonths(-1));

        for (int i = 30; i >= 0; i--)
        {
            DateTime d = today.AddDays(-i);
            Days.Add(Data.Days.FirstOrDefault(x => x.Start == d) ?? new UsageBucket { Start = d });
        }
        DateTime hour = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, DateTime.Now.Hour, 0, 0);
        for (int i = 23; i >= 0; i--)
        {
            DateTime h = hour.AddHours(-i);
            Hours.Add(Data.Hours.FirstOrDefault(x => x.Start == h) ?? new UsageBucket { Start = h });
        }
        for (int i = 0; i < 12; i++)
        {
            UsageBucket m = UsageService.Month(Data, month.AddMonths(-i));
            if (i == 0 || m.Total > 0) Months.Add(m);
        }
        MaxDay = Math.Max(1, Days.Max(x => x.Total));
        MaxHour = Math.Max(1, Hours.Max(x => x.Total));
    }

    protected static string Pct(long part, long max)
    {
        return (max == 0 ? 0 : 100.0 * part / max).ToString("0.##", CultureInfo.InvariantCulture) + "%";
    }

    protected static string Tip(string label, UsageBucket b)
    {
        return A(label + " : ↓ " + UsageService.Bytes(b.Rx) + "  ↑ " + UsageService.Bytes(b.Tx));
    }
}
