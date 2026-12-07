using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI.WebControls;

public partial class AdGuardPage : BasePage
{
    protected AgStatus Status;
    protected AgStats Stats;
    protected List<AgQuery> Log = new List<AgQuery>();
    protected string Error;
    Dictionary<string, NetworkClient> byIp;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!AppConfig.AdGuardEnabled) { Error = "AdGuard Home est désactivé dans Web.config"; return; }
        if (!IsPostBack && Q("q").Length > 0) txtSearch.Text = Q("q");
    }

    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (!AppConfig.AdGuardEnabled) return;
        try
        {
            Status = AdGuardService.GetStatus();
            Stats = AdGuardService.GetStats();
            Log = AdGuardService.GetQueryLog(txtSearch.Text.Trim(), chkBlocked.Checked, int.Parse(ddlLimit.SelectedValue));
            byIp = new Dictionary<string, NetworkClient>();
            foreach (NetworkClient c in ClientAggregator.GetSnapshot().Clients.Where(x => x.Ip.Length > 0).OrderBy(x => x.Online))
                byIp[c.Ip] = c;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }

    protected NetworkClient ClientFor(string ip)
    {
        NetworkClient c;
        return byIp != null && ip != null && byIp.TryGetValue(ip, out c) ? c : null;
    }

    protected void Protection_Click(object sender, EventArgs e)
    {
        string arg = ((LinkButton)sender).CommandArgument;
        if (arg == "on") Act(delegate { AdGuardService.SetProtection(true, 0); }, "Protection activée");
        else if (arg == "off") Act(delegate { AdGuardService.SetProtection(false, 0); }, "Protection désactivée");
        else
        {
            long minutes = long.Parse(arg);
            Act(delegate { AdGuardService.SetProtection(false, minutes * 60000); }, "Protection suspendue pour " + minutes + " minutes");
        }
    }

    protected void Search_Click(object sender, EventArgs e)
    {
    }
}
