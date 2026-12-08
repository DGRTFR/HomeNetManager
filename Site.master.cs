using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;

public partial class SiteMaster : MasterPage, IAppMaster
{
    public string UserName
    {
        get
        {
            string n = Context.User != null && Context.User.Identity != null ? Context.User.Identity.Name : "";
            return string.IsNullOrEmpty(n) ? Environment.UserName : n;
        }
    }

    public string Active(string pages)
    {
        string current = Path.GetFileNameWithoutExtension(Request.AppRelativeCurrentExecutionFilePath ?? "");
        foreach (string p in pages.Split(','))
            if (p.Equals(current, StringComparison.OrdinalIgnoreCase)) return " active";
        return "";
    }

    public void ShowMessage(string text, bool error)
    {
        pnlMessage.Visible = true;
        pnlMessage.CssClass = "wd-msg " + (error ? "err" : "ok");
        pnlMessage.Attributes["role"] = error ? "alert" : "status";
        if (error) pnlMessage.Attributes.Remove("data-toast");
        else pnlMessage.Attributes["data-toast"] = "1";
        litMessage.Text = "<svg class=\"wd-ico16\"><use href=\"#" + (error ? "i-warn" : "i-info") + "\"/></svg><span>" + HttpUtility.HtmlEncode(text) + "</span>";
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        UsageService.EnsureStarted();
        HttpCookie c = Request.Cookies["hn_flash"];
        if (c != null && !string.IsNullOrEmpty(c.Value) && Response.Cookies.AllKeys.All(k => k != "hn_flash"))
        {
            ShowMessage(HttpUtility.UrlDecode(c.Value), false);
            HttpCookie gone = new HttpCookie("hn_flash", "");
            gone.Expires = DateTime.Now.AddDays(-1);
            gone.Path = Request.ApplicationPath;
            Response.Cookies.Add(gone);
        }
    }

    protected void Page_PreRender(object sender, EventArgs e)
    {
        NetworkSnapshot snap = AppCache.Peek<NetworkSnapshot>("hn:snapshot");
        StringBuilder sb = new StringBuilder();
        Cell(sb, snap, "DHCP", AppConfig.DhcpEnabled);
        Cell(sb, snap, "AdGuard", AppConfig.AdGuardEnabled);
        Cell(sb, snap, "Livebox", AppConfig.LiveboxEnabled);
        litSources.Text = sb.ToString();
        if (snap != null)
        {
            int online = 0;
            foreach (NetworkClient c in snap.Clients) if (c.Online) online++;
            litStatus.Text = HttpUtility.HtmlEncode(snap.Clients.Count + " appareil(s) connu(s), " + online + " en ligne · données lues à " + snap.Taken.ToString("HH:mm:ss"));
        }
        else
        {
            litStatus.Text = "Prêt";
        }
    }

    static void Cell(StringBuilder sb, NetworkSnapshot snap, string name, bool enabled)
    {
        string cls = "idle";
        string title = "Pas encore interrogé";
        if (!enabled) { cls = "off"; title = "Désactivé dans Web.config"; }
        else if (snap != null)
        {
            string err;
            if (snap.Errors.TryGetValue(name, out err)) { cls = "err"; title = err; }
            else { cls = "ok"; title = "Connecté"; }
        }
        sb.Append("<span class=\"wd-sb-cell\" title=\"").Append(HttpUtility.HtmlAttributeEncode(title)).Append("\"><span class=\"wd-led ")
          .Append(cls).Append("\"></span>").Append(name).Append("</span>");
    }

    protected void btnRefresh_Click(object sender, EventArgs e)
    {
        AppCache.Clear();
        Response.Redirect(Request.RawUrl, false);
        Context.ApplicationInstance.CompleteRequest();
    }
}
