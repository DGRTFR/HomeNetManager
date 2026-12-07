using System;
using System.Web.Security;

public partial class LoginPage : BasePage
{
    protected bool Setup;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (Q("logout") == "1")
        {
            FormsAuthentication.SignOut();
            Session.Abandon();
            Response.Redirect(FormsAuthentication.LoginUrl, false);
            Context.ApplicationInstance.CompleteRequest();
            return;
        }
        if (User != null && User.Identity.IsAuthenticated && AuthStore.IsConfigured && !IsPostBack)
        {
            Response.Redirect(FormsAuthentication.DefaultUrl, false);
            Context.ApplicationInstance.CompleteRequest();
            return;
        }
        Refresh();
    }

    void Refresh()
    {
        Setup = !AuthStore.IsConfigured;
        pnlLogin.Visible = !Setup;
        pnlSetup.Visible = Setup;
        string locked = AuthStore.LockMessage(Request.UserHostAddress);
        if (!Setup && locked != null) Error(locked);
    }

    void Error(string message)
    {
        pnlError.Visible = true;
        litError.Text = H(message);
    }

    protected void Login_Click(object sender, EventArgs e)
    {
        string user = txtUser.Text.Trim();
        if (AuthStore.Verify(Request.UserHostAddress, user, txtPassword.Text))
        {
            FormsAuthentication.SetAuthCookie(AuthStore.UserName, chkRemember.Checked);
            string url = FormsAuthentication.GetRedirectUrl(user, chkRemember.Checked);
            Response.Redirect(string.IsNullOrEmpty(url) || url.IndexOf("Login.aspx", StringComparison.OrdinalIgnoreCase) >= 0 ? FormsAuthentication.DefaultUrl : url, false);
            Context.ApplicationInstance.CompleteRequest();
            return;
        }
        Error(AuthStore.LockMessage(Request.UserHostAddress) ?? "Identifiant ou mot de passe incorrect");
    }

    protected void Create_Click(object sender, EventArgs e)
    {
        try
        {
            AuthStore.Create(txtNewUser.Text, txtNewPassword.Text, txtNewPassword2.Text);
            FormsAuthentication.SetAuthCookie(AuthStore.UserName, false);
            Response.Redirect(FormsAuthentication.DefaultUrl, false);
            Context.ApplicationInstance.CompleteRequest();
        }
        catch (Exception ex)
        {
            Refresh();
            Error(ex.Message);
        }
    }
}
