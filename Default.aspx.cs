using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI.WebControls;

public partial class DefaultPage : BasePage
{
    protected NetworkSnapshot Snap;
    protected List<NetworkClient> NewDevices;
    protected int OnlineCount;
    protected AgStatus Ag;
    protected AgStats Stats;
    protected LbInfo Lb;
    protected List<DhcpScope> Scopes;
    protected string AgError, LbError, DhcpError;
    protected UsageBucket Usage;
    protected List<KeyValuePair<string, List<NetworkClient>>> Rows = new List<KeyValuePair<string, List<NetworkClient>>>();

    protected void Page_Load(object sender, EventArgs e)
    {
        LoadData();
    }

    void LoadData()
    {
        Snap = ClientAggregator.GetSnapshot();
        OnlineCount = Snap.Clients.Count(c => c.Online);
        NewDevices = Snap.Clients.Where(c => c.Online && !c.Approved).ToList();
        Func<IEnumerable<NetworkClient>, List<NetworkClient>> order = list => list
            .Where(c => c.Online || (c.LastSeen.HasValue && c.LastSeen.Value > DateTime.Now.AddDays(-14)) || c.Reservation != null)
            .OrderByDescending(c => c.Online).ThenBy(c => NetTools.IpKey(c.Ip)).ToList();
        Rows.Clear();
        Rows.Add(new KeyValuePair<string, List<NetworkClient>>("Filaire", order(Snap.Clients.Where(c => c.Livebox != null && !c.Livebox.Wifi))));
        Rows.Add(new KeyValuePair<string, List<NetworkClient>>("Wi-Fi", order(Snap.Clients.Where(c => c.Livebox != null && c.Livebox.Wifi))));
        Rows.Add(new KeyValuePair<string, List<NetworkClient>>("Autres", order(Snap.Clients.Where(c => c.Livebox == null))));

        if (AppConfig.AdGuardEnabled)
        {
            try { Ag = AdGuardService.GetStatus(); Stats = AdGuardService.GetStats(); }
            catch (Exception ex) { Ag = null; Stats = null; AgError = ex.Message; }
        }
        if (AppConfig.LiveboxEnabled)
        {
            try { Lb = LiveboxService.GetInfo(); }
            catch (Exception ex) { LbError = ex.Message; }
        }
        if (AppConfig.LiveboxEnabled)
        {
            UsageData u = UsageService.Snapshot();
            if (u.LastTime != DateTime.MinValue) Usage = UsageService.Month(u, new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
        }
        if (AppConfig.DhcpEnabled)
        {
            try { Scopes = DhcpService.GetScopes(); }
            catch (Exception ex) { DhcpError = ex.Message; }
        }
    }

    protected NetworkClient ByIp(string ip)
    {
        return Snap.Clients.FirstOrDefault(c => c.Ip == ip && c.Online) ?? Snap.Clients.FirstOrDefault(c => c.Ip == ip);
    }

    protected void Pause_Click(object sender, EventArgs e)
    {
        long minutes = long.Parse(((LinkButton)sender).CommandArgument);
        Act(delegate { AdGuardService.SetProtection(false, minutes * 60000); }, "Protection AdGuard suspendue pour " + minutes + " minutes");
        LoadData();
    }

    protected void Resume_Click(object sender, EventArgs e)
    {
        Act(delegate { AdGuardService.SetProtection(true, 0); }, "Protection AdGuard réactivée");
        LoadData();
    }
}
