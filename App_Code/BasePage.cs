using System;
using System.Globalization;
using System.Web;
using System.Web.UI;

public interface IAppMaster
{
    void ShowMessage(string text, bool error);
}

public class BasePage : Page
{
    protected void Notify(string text, bool error)
    {
        IAppMaster m = Master as IAppMaster;
        if (m != null) m.ShowMessage(text, error);
    }

    protected bool Act(Action action, string success)
    {
        try
        {
            action();
            if (!string.IsNullOrEmpty(success)) Notify(success, false);
            return true;
        }
        catch (Exception ex)
        {
            Exception e = ex;
            while (e.InnerException != null && e.Message.Length == 0) e = e.InnerException;
            Notify(e.Message, true);
            return false;
        }
    }

    protected bool Redirected { get; private set; }

    protected void RedirectTo(string url)
    {
        Redirected = true;
        Response.Redirect(url, false);
        Context.ApplicationInstance.CompleteRequest();
    }

    protected override void Render(System.Web.UI.HtmlTextWriter writer)
    {
        if (!Redirected) base.Render(writer);
    }

    protected void Flash(string message)
    {
        HttpCookie c = new HttpCookie("hn_flash", HttpUtility.UrlEncode(message));
        c.HttpOnly = true;
        c.Path = Request.ApplicationPath;
        Response.Cookies.Add(c);
    }

    protected string Q(string name)
    {
        return Request.QueryString[name] ?? "";
    }

    public static string H(object o)
    {
        return o == null ? "" : HttpUtility.HtmlEncode(o.ToString());
    }

    public static string A(object o)
    {
        return o == null ? "" : HttpUtility.HtmlAttributeEncode(o.ToString());
    }

    public static string U(object o)
    {
        return o == null ? "" : HttpUtility.UrlEncode(o.ToString());
    }

    public static string Num(long n)
    {
        return n.ToString("N0", CultureInfo.GetCultureInfo("fr-FR"));
    }

    public static string Date(DateTime? d)
    {
        if (!d.HasValue || d.Value == DateTime.MinValue) return "";
        return d.Value.ToString("dd/MM/yyyy HH:mm", CultureInfo.GetCultureInfo("fr-FR"));
    }

    public static string SortDate(DateTime? d)
    {
        if (!d.HasValue || d.Value == DateTime.MinValue) return "0";
        return d.Value.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
    }

    public static string Asset(string virtualPath)
    {
        string url = System.Web.VirtualPathUtility.ToAbsolute(virtualPath);
        try
        {
            string file = System.Web.Hosting.HostingEnvironment.MapPath(virtualPath);
            if (file != null && System.IO.File.Exists(file))
                url += "?v=" + System.IO.File.GetLastWriteTimeUtc(file).Ticks.ToString(CultureInfo.InvariantCulture);
        }
        catch { }
        return url;
    }

    public static string Badge(string text, string kind)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return "<span class=\"wd-badge " + kind + "\">" + H(text) + "</span>";
    }

    public static string Led(bool on, string title)
    {
        return "<span class=\"wd-led " + (on ? "on" : "off") + "\" title=\"" + A(title) + "\"></span>";
    }
}
