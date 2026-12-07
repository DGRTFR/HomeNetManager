using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

public class TestResult
{
    public string Name { get; set; }
    public bool Ok { get; set; }
    public string Message { get; set; }
    public long Ms { get; set; }
}

public partial class ParametresPage : BasePage
{
    protected List<TestResult> Results;

    static TestResult Run(string name, bool enabled, Func<string> test)
    {
        TestResult r = new TestResult { Name = name };
        if (!enabled) { r.Message = "Désactivé"; return r; }
        Stopwatch sw = Stopwatch.StartNew();
        try { r.Message = test(); r.Ok = true; }
        catch (Exception ex) { r.Message = ex.Message; }
        r.Ms = sw.ElapsedMilliseconds;
        return r;
    }

    protected void Test_Click(object sender, EventArgs e)
    {
        AppCache.Clear();
        Results = new List<TestResult>
        {
            Run("DHCP", AppConfig.DhcpEnabled, DhcpService.Test),
            Run("AdGuard Home", AppConfig.AdGuardEnabled, AdGuardService.Test),
            Run("Livebox", AppConfig.LiveboxEnabled, LiveboxService.Test)
        };
    }

    protected void ChangePassword_Click(object sender, EventArgs e)
    {
        Act(delegate { AuthStore.ChangePassword(txtPwdCurrent.Text, txtPwdNew.Text, txtPwdNew2.Text); }, "Mot de passe modifié");
    }

    protected void Backup_Click(object sender, EventArgs e)
    {
        string path = AppConfig.DataFile;
        if (!File.Exists(path)) { Notify("L'inventaire est encore vide", true); return; }
        Response.Clear();
        Response.ContentType = "application/xml";
        Response.AddHeader("Content-Disposition", "attachment; filename=inventaire-" + DateTime.Now.ToString("yyyyMMdd") + ".xml");
        Response.TransmitFile(path);
        Response.Flush();
        Response.SuppressContent = true;
        Context.ApplicationInstance.CompleteRequest();
    }
}
