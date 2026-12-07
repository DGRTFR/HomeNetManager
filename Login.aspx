<%@ Page Language="C#" AutoEventWireup="true" CodeFile="Login.aspx.cs" Inherits="LoginPage" %>
<!DOCTYPE html>
<html lang="fr">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <meta name="color-scheme" content="light dark" />
    <script>try { document.querySelector('meta[name="color-scheme"]').content = localStorage.getItem("color-scheme") || "light dark"; } catch (e) { }</script>
    <title><%: AppConfig.AppTitle %> - Connexion</title>
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/windev.css") %>" />
</head>
<body class="wd-login-body">
<form id="form1" runat="server" class="wd-login-form">
<svg xmlns="http://www.w3.org/2000/svg" style="display:none">
    <symbol id="i-app" viewBox="0 0 24 24"><rect x="2" y="3" width="20" height="14" rx="2" fill="#4a90e2"/><rect x="4" y="5" width="16" height="10" fill="#d9ecff"/><path d="M8 21h8M12 17v4" stroke="#2c3e50" stroke-width="2"/><circle cx="8" cy="10" r="1.6" fill="#2b7a2b"/><circle cx="12" cy="10" r="1.6" fill="#e6a700"/><circle cx="16" cy="10" r="1.6" fill="#c0392b"/></symbol>
    <symbol id="i-key" viewBox="0 0 24 24"><circle cx="8" cy="12" r="5" fill="#e6a700" stroke="#9a6b00" stroke-width="1.2"/><circle cx="7" cy="12" r="1.6" fill="#fff"/><path d="M13 11h9v3h-2v2h-2v-2h-5z" fill="#e6a700" stroke="#9a6b00" stroke-width="1.2" stroke-linejoin="round"/></symbol>
    <symbol id="i-warn" viewBox="0 0 24 24"><path d="M12 2l10.5 19h-21z" fill="#f0ad4e"/><path d="M12 9v6" stroke="#fff" stroke-width="2.4"/><circle cx="12" cy="18" r="1.4" fill="#fff"/></symbol>
</svg>

<div class="wd-dialog">
    <div class="wd-titlebar">
        <svg class="wd-ico16" aria-hidden="true"><use href="#i-app"/></svg>
        <span class="wd-title"><%: AppConfig.AppTitle %> - <%: Setup ? "Création du compte" : "Connexion" %></span>
        <span class="wd-winbtns"><i class="x">&#215;</i></span>
    </div>
    <div class="wd-dialog-body">
        <svg class="wd-dialog-icon" aria-hidden="true"><use href="#i-key"/></svg>
        <div class="wd-dialog-content">
            <p class="wd-dialog-intro"><%: Setup ? "Premier lancement : choisis l'identifiant et le mot de passe qui protégeront l'application." : "Saisis ton identifiant et ton mot de passe." %></p>

            <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="wd-msg err" EnableViewState="false">
                <svg class="wd-ico16" aria-hidden="true"><use href="#i-warn"/></svg><span><asp:Literal ID="litError" runat="server" EnableViewState="false" /></span>
            </asp:Panel>

            <asp:Panel ID="pnlLogin" runat="server" DefaultButton="btnLogin">
                <div class="wd-form wd-form-login">
                    <label for="txtUser">Identifiant</label>
                    <asp:TextBox ID="txtUser" runat="server" autocomplete="username" autofocus="autofocus" MaxLength="60" />
                    <label for="txtPassword">Mot de passe</label>
                    <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" autocomplete="current-password" MaxLength="200" />
                    <label></label>
                    <asp:CheckBox ID="chkRemember" runat="server" CssClass="wd-check" Text="Rester connecté 30 jours" />
                </div>
                <div class="wd-buttons wd-dialog-buttons">
                    <asp:Button ID="btnLogin" runat="server" CssClass="wd-btn primary" Text="Se connecter" OnClick="Login_Click" />
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlSetup" runat="server" DefaultButton="btnCreate">
                <div class="wd-form wd-form-login">
                    <label for="txtNewUser">Identifiant</label>
                    <asp:TextBox ID="txtNewUser" runat="server" autocomplete="username" MaxLength="60" />
                    <label for="txtNewPassword">Mot de passe</label>
                    <asp:TextBox ID="txtNewPassword" runat="server" TextMode="Password" autocomplete="new-password" MaxLength="200" />
                    <label for="txtNewPassword2">Confirmation</label>
                    <asp:TextBox ID="txtNewPassword2" runat="server" TextMode="Password" autocomplete="new-password" MaxLength="200" />
                </div>
                <p class="wd-note">8 caractères minimum. Le mot de passe est stocké haché (PBKDF2) dans App_Data\compte.xml.</p>
                <div class="wd-buttons wd-dialog-buttons">
                    <asp:Button ID="btnCreate" runat="server" CssClass="wd-btn primary" Text="Créer le compte" OnClick="Create_Click" />
                </div>
            </asp:Panel>
        </div>
    </div>
    <div class="wd-statusbar">
        <span class="wd-sb-cell grow"><%: Request.UserHostAddress %></span>
        <span class="wd-sb-cell"><%: DateTime.Now.ToString("dddd dd/MM/yyyy HH:mm") %></span>
    </div>
</div>
</form>
</body>
</html>
