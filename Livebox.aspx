<%@ Page Title="Livebox" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeFile="Livebox.aspx.cs" Inherits="LiveboxPage" %>
<asp:Content ContentPlaceHolderID="RibbonTitle" runat="server">Livebox</asp:Content>
<asp:Content ContentPlaceHolderID="Ribbon" runat="server">
    <div class="wd-rgroup">
        <div class="wd-rgroup-items">
            <asp:LinkButton runat="server" CssClass="wd-rb" OnClick="Wifi_Click" CommandArgument="on"><svg aria-hidden="true"><use href="#i-wifi"/></svg><span>Wi-Fi<br />activé</span></asp:LinkButton>
            <asp:LinkButton runat="server" CssClass="wd-rb" OnClick="Wifi_Click" CommandArgument="off" data-confirm="Couper le Wi-Fi de la Livebox ? Les appareils sans fil seront déconnectés."><svg aria-hidden="true"><use href="#i-ban"/></svg><span>Wi-Fi<br />coupé</span></asp:LinkButton>
            <asp:LinkButton runat="server" CssClass="wd-rb" OnClick="Guest_Click" CommandArgument="on"><svg aria-hidden="true"><use href="#i-users"/></svg><span>Wi-Fi invité<br />activé</span></asp:LinkButton>
            <asp:LinkButton runat="server" CssClass="wd-rb" OnClick="Guest_Click" CommandArgument="off"><svg aria-hidden="true"><use href="#i-ban"/></svg><span>Wi-Fi invité<br />coupé</span></asp:LinkButton>
        </div>
        <div class="wd-rgroup-label">Sans fil</div>
    </div>
    <div class="wd-rgroup">
        <div class="wd-rgroup-items">
            <asp:LinkButton runat="server" CssClass="wd-rb danger" OnClick="Reboot_Click" data-confirm="Redémarrer la Livebox ? Internet sera coupé pendant 2 à 3 minutes."><svg aria-hidden="true"><use href="#i-power"/></svg><span>Redémarrer<br />la Livebox</span></asp:LinkButton>
            <a class="wd-rb" href="<%= A(AppConfig.LiveboxUrl) %>" target="_blank" rel="noopener"><svg aria-hidden="true"><use href="#i-router"/></svg><span>Interface<br />Livebox</span></a>
        </div>
        <div class="wd-rgroup-label">Système</div>
    </div>
</asp:Content>
<asp:Content ContentPlaceHolderID="Main" runat="server">
<% if (Error != null) { %>
<div class="wd-window"><div class="wd-window-body"><div class="wd-empty"><svg class="wd-ico16" aria-hidden="true"><use href="#i-warn"/></svg> <%= H(Error) %></div></div></div>
<% } else { %>
<div class="wd-grid wd-cols-3">
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-router"/></svg>Équipement</div>
        <div class="wd-window-body">
            <dl class="wd-kv">
                <dt>Modèle</dt><dd><%= H(Info.Manufacturer) %> <%= H(Info.Model) %></dd>
                <dt>Logiciel</dt><dd><%= H(Info.SoftwareVersion) %></dd>
                <dt>N° de série</dt><dd class="mono"><%= H(Info.SerialNumber) %></dd>
                <dt>Disponibilité</dt><dd><%= H(Info.UpTime) %></dd>
            </dl>
        </div>
    </div>
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-ping"/></svg>Connexion Internet</div>
        <div class="wd-window-body">
            <dl class="wd-kv">
                <dt>État</dt><dd><%= Led(Info.LinkState == "up", Info.LinkState) %> <%= H(Info.LinkState) %></dd>
                <dt>Type</dt><dd><%= H(Info.LinkType) %></dd>
                <dt>IPv4</dt><dd class="mono"><%= H(Info.WanIp) %></dd>
                <dt>IPv6</dt><dd class="mono"><%= H(Info.WanIpv6) %></dd>
                <dt>DNS</dt><dd class="mono"><%= H(Info.Dns) %></dd>
            </dl>
        </div>
    </div>
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-wifi"/></svg>Wi-Fi</div>
        <div class="wd-window-body">
            <dl class="wd-kv">
                <dt>Wi-Fi principal</dt><dd><%= Led(Info.WifiEnabled, "") %> <%= Info.WifiEnabled ? "Activé" : "Désactivé" %></dd>
                <dt>Wi-Fi invité</dt><dd><%= Info.GuestKnown ? Led(Info.GuestEnabled, "") + (Info.GuestEnabled ? " Activé" : " Désactivé") : "<span class=\"muted\">non disponible</span>" %></dd>
                <dt>Appareils Wi-Fi</dt><dd><%= Devices.Count(d => d.Active && d.Wifi) %> connecté(s)</dd>
                <dt>Appareils filaires</dt><dd><%= Devices.Count(d => d.Active && !d.Wifi) %> connecté(s)</dd>
            </dl>
        </div>
    </div>
</div>

<div class="wd-window">
    <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-users"/></svg>Appareils connus de la Livebox</div>
    <div class="wd-toolbar">
        <div class="search"><input type="search" data-filter="tblLb" placeholder="Rechercher…" /></div>
        <select data-filter-table="tblLb" data-attr="state"><option value="">Tous</option><option value="online">Connectés</option><option value="offline">Déconnectés</option></select>
        <select data-filter-table="tblLb" data-attr="link"><option value="">Wi-Fi + filaire</option><option value="wifi">Wi-Fi</option><option value="eth">Filaire</option></select>
    </div>
    <div class="wd-table-wrap">
        <table class="wd-table" id="tblLb">
            <thead><tr><th data-type="text" style="width:24px"></th><th data-type="text">Nom Livebox</th><th data-type="text">Fiche</th><th data-type="ip">IP</th><th data-type="text">MAC</th><th data-type="text">Type</th><th data-type="text">Interface</th><th data-type="num" class="num">Signal</th><th data-type="date">Dernière connexion</th></tr></thead>
            <tbody>
            <% foreach (LbDevice d in Devices) { NetworkClient c = Snap.Find(d.Mac); %>
            <tr data-href="Client.aspx?mac=<%= U(d.Mac) %>&amp;tab=livebox" data-state="<%= d.Active ? "online" : "offline" %>" data-link="<%= d.Wifi ? "wifi" : "eth" %>" class="<%= d.Active ? "" : "dim" %>">
                <td data-sort="<%= d.Active ? "0" : "1" %>"><%= Led(d.Active, "") %></td>
                <td><%= H(d.Name) %></td>
                <td><a href="Client.aspx?mac=<%= U(d.Mac) %>"><%= c != null ? H(c.DisplayName) : "ouvrir" %></a> <%= c != null && !c.Approved ? Badge("Non validé", "new") : "" %></td>
                <td class="mono"><%= H(d.Ip) %></td>
                <td class="mono"><%= H(d.Mac) %></td>
                <td><%= H(d.DeviceType) %></td>
                <td><%= d.Wifi ? "Wi-Fi" : "Ethernet" %> <span class="muted"><%= H(d.Interface) %></span></td>
                <td class="num"><%= H(d.SignalStrength) %></td>
                <td data-sort="<%= SortDate(d.LastConnection) %>"><%= Date(d.LastConnection) %></td>
            </tr>
            <% } %>
            </tbody>
        </table>
    </div>
    <div class="wd-table-footer"><span data-count-for="tblLb"></span></div>
</div>
<% } %>
</asp:Content>
