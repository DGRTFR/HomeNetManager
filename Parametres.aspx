<%@ Page Title="Paramètres" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeFile="Parametres.aspx.cs" Inherits="ParametresPage" %>
<asp:Content ContentPlaceHolderID="RibbonTitle" runat="server">Paramètres</asp:Content>
<asp:Content ContentPlaceHolderID="Ribbon" runat="server">
    <div class="wd-rgroup">
        <div class="wd-rgroup-items">
            <asp:LinkButton runat="server" CssClass="wd-rb" OnClick="Test_Click"><svg aria-hidden="true"><use href="#i-ping"/></svg><span>Tester les<br />connexions</span></asp:LinkButton>
            <asp:LinkButton runat="server" CssClass="wd-rb" OnClick="Backup_Click"><svg aria-hidden="true"><use href="#i-export"/></svg><span>Sauvegarder<br />l'inventaire</span></asp:LinkButton>
        </div>
        <div class="wd-rgroup-label">Outils</div>
    </div>
</asp:Content>
<asp:Content ContentPlaceHolderID="Main" runat="server">
<div class="wd-grid wd-cols-2">
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-settings"/></svg>Configuration active<span class="right">Modifiable dans Web.config</span></div>
        <div class="wd-table-wrap auto">
            <table class="wd-table" id="tblCfg">
                <thead><tr><th>Source</th><th>Paramètre</th><th>Valeur</th></tr></thead>
                <tbody>
                    <tr><td rowspan="3"><b>DHCP</b></td><td>Activé</td><td><%= Led(AppConfig.DhcpEnabled, "") %> <%= AppConfig.DhcpEnabled ? "Oui" : "Non" %></td></tr>
                    <tr><td>Serveur</td><td class="mono"><%= H(AppConfig.DhcpServer) %></td></tr>
                    <tr><td>Compte</td><td class="mono"><%= AppConfig.DhcpUser.Length > 0 ? H(AppConfig.DhcpUser) + " / " + H(AppConfig.Mask(AppConfig.DhcpPassword)) : "identité du pool IIS" %></td></tr>
                    <tr><td rowspan="3"><b>AdGuard</b></td><td>Activé</td><td><%= Led(AppConfig.AdGuardEnabled, "") %> <%= AppConfig.AdGuardEnabled ? "Oui" : "Non" %></td></tr>
                    <tr><td>URL</td><td class="mono"><%= H(AppConfig.AdGuardUrl) %></td></tr>
                    <tr><td>Compte</td><td class="mono"><%= H(AppConfig.AdGuardUser) %> / <%= H(AppConfig.Mask(AppConfig.AdGuardPassword)) %></td></tr>
                    <tr><td rowspan="4"><b>Livebox</b></td><td>Activé</td><td><%= Led(AppConfig.LiveboxEnabled, "") %> <%= AppConfig.LiveboxEnabled ? "Oui" : "Non" %></td></tr>
                    <tr><td>URL</td><td class="mono"><%= H(AppConfig.LiveboxUrl) %></td></tr>
                    <tr><td>Compte</td><td class="mono"><%= H(AppConfig.LiveboxUser) %> / <%= H(AppConfig.Mask(AppConfig.LiveboxPassword)) %></td></tr>
                    <tr><td>Filtre appareils</td><td class="mono"><%= H(AppConfig.LiveboxDevicesExpression) %></td></tr>
                    <tr><td rowspan="4"><b>Application</b></td><td>Cache</td><td><%= AppConfig.CacheSeconds %> s</td></tr>
                    <tr><td>Délai HTTP</td><td><%= AppConfig.HttpTimeoutMs %> ms</td></tr>
                    <tr><td>Diffusion WoL</td><td class="mono"><%= H(AppConfig.WolBroadcast) %></td></tr>
                    <tr><td>Inventaire</td><td class="mono"><%= H(AppConfig.DataFile) %> (<%= ClientStore.All().Count %> fiches)</td></tr>
                </tbody>
            </table>
        </div>
    </div>
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-ping"/></svg>Test des connexions</div>
        <div class="wd-window-body">
            <% if (Results == null) { %>
            <div class="wd-empty">Clique sur « Tester les connexions » dans le ruban.</div>
            <% } else { %>
            <table class="wd-table">
                <thead><tr><th style="width:24px"></th><th>Source</th><th>Résultat</th><th class="num">Durée</th></tr></thead>
                <tbody>
                <% foreach (TestResult r in Results) { %>
                <tr><td><%= Led(r.Ok, "") %></td><td><b><%= H(r.Name) %></b></td><td class="wrap"><%= H(r.Message) %></td><td class="num"><%= r.Ms %> ms</td></tr>
                <% } %>
                </tbody>
            </table>
            <% } %>
            <p class="wd-note">Le compte du pool d'applications IIS (<b><%= H(System.Security.Principal.WindowsIdentity.GetCurrent().Name) %></b>) est celui qui interroge le serveur DHCP.</p>
        </div>
    </div>
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-app"/></svg>Affichage</div>
        <div class="wd-window-body">
            <div class="wd-form">
                <label for="themeSelect">Thème</label>
                <select id="themeSelect">
                    <option value="">Système</option>
                    <option value="light">Clair</option>
                    <option value="dark">Sombre</option>
                </select>
            </div>
            <p class="wd-note">Le choix est mémorisé dans ce navigateur. « Système » suit le mode clair ou sombre de l'appareil.</p>
        </div>
    </div>
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-settings"/></svg>Compte de connexion<span class="right"><%= H(AuthStore.UserName) %></span></div>
        <asp:Panel runat="server" CssClass="wd-window-body" DefaultButton="btnChangePwd">
            <div class="wd-form">
                <label for="txtPwdCurrent">Mot de passe actuel</label>
                <asp:TextBox ID="txtPwdCurrent" runat="server" TextMode="Password" autocomplete="current-password" />
                <label for="txtPwdNew">Nouveau mot de passe</label>
                <asp:TextBox ID="txtPwdNew" runat="server" TextMode="Password" autocomplete="new-password" />
                <label for="txtPwdNew2">Confirmation</label>
                <asp:TextBox ID="txtPwdNew2" runat="server" TextMode="Password" autocomplete="new-password" />
            </div>
            <div class="wd-buttons">
                <asp:LinkButton ID="btnChangePwd" runat="server" CssClass="wd-btn primary" OnClick="ChangePassword_Click"><svg aria-hidden="true"><use href="#i-save"/></svg>Changer le mot de passe</asp:LinkButton>
            </div>
        </asp:Panel>
    </div>
</div>
</asp:Content>
