<%@ Page Title="AdGuard Home" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeFile="AdGuard.aspx.cs" Inherits="AdGuardPage" %>
<asp:Content ContentPlaceHolderID="RibbonTitle" runat="server">AdGuard Home</asp:Content>
<asp:Content ContentPlaceHolderID="Ribbon" runat="server">
    <div class="wd-rgroup">
        <div class="wd-rgroup-items">
            <asp:LinkButton runat="server" CssClass="wd-rb" OnClick="Protection_Click" CommandArgument="on"><svg aria-hidden="true"><use href="#i-check"/></svg><span>Activer la<br />protection</span></asp:LinkButton>
            <asp:LinkButton runat="server" CssClass="wd-rb" OnClick="Protection_Click" CommandArgument="10"><svg aria-hidden="true"><use href="#i-ban"/></svg><span>Pause<br />10 min</span></asp:LinkButton>
            <asp:LinkButton runat="server" CssClass="wd-rb" OnClick="Protection_Click" CommandArgument="60"><svg aria-hidden="true"><use href="#i-ban"/></svg><span>Pause<br />1 heure</span></asp:LinkButton>
            <asp:LinkButton runat="server" CssClass="wd-rb danger" OnClick="Protection_Click" CommandArgument="off" data-confirm="Désactiver la protection AdGuard jusqu'à réactivation manuelle ?"><svg aria-hidden="true"><use href="#i-power"/></svg><span>Désactiver<br />&nbsp;</span></asp:LinkButton>
        </div>
        <div class="wd-rgroup-label">Protection</div>
    </div>
    <div class="wd-rgroup">
        <div class="wd-rgroup-items">
            <a class="wd-rb" href="<%= A(AppConfig.AdGuardUrl) %>" target="_blank" rel="noopener"><svg aria-hidden="true"><use href="#i-shield"/></svg><span>Console<br />AdGuard</span></a>
        </div>
        <div class="wd-rgroup-label">Liens</div>
    </div>
</asp:Content>
<asp:Content ContentPlaceHolderID="Main" runat="server">
<% if (Error != null) { %>
<div class="wd-window"><div class="wd-window-body"><div class="wd-empty"><svg class="wd-ico16" aria-hidden="true"><use href="#i-warn"/></svg> <%= H(Error) %></div></div></div>
<% } else { %>
<div class="wd-grid wd-cols-4" style="margin-bottom:10px">
    <div class="wd-tile"><svg aria-hidden="true"><use href="#<%= Status.ProtectionEnabled ? "i-shield" : "i-warn" %>"/></svg><div><div class="val"><%= Status.ProtectionEnabled ? "Active" : "Désactivée" %></div><div class="lbl">Protection<%= !Status.ProtectionEnabled && Status.ProtectionDisabledMs > 0 ? " · reprise dans " + NetTools.FormatDuration(TimeSpan.FromMilliseconds(Status.ProtectionDisabledMs)) : "" %> · v<%= H(Status.Version.TrimStart('v')) %></div></div></div>
    <div class="wd-tile"><svg aria-hidden="true"><use href="#i-log"/></svg><div><div class="val"><%= Num(Stats.Queries) %></div><div class="lbl">requêtes DNS</div></div></div>
    <div class="wd-tile"><svg aria-hidden="true"><use href="#i-ban"/></svg><div><div class="val"><%= Num(Stats.Blocked) %></div><div class="lbl">bloquées (<%= Stats.BlockedPercent.ToString("0.0") %> %)</div></div></div>
    <div class="wd-tile"><svg aria-hidden="true"><use href="#i-ping"/></svg><div><div class="val"><%= Stats.AvgMs.ToString("0.0") %> ms</div><div class="lbl">temps de traitement moyen</div></div></div>
</div>

<div class="wd-grid wd-cols-2">
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-check"/></svg>Domaines les plus demandés</div>
        <div class="wd-table-wrap short">
            <table class="wd-table" id="tblTopQ">
                <thead><tr><th data-type="text">Domaine</th><th data-type="num" class="num">Requêtes</th></tr></thead>
                <tbody><% foreach (KeyValuePair<string, long> kv in Stats.TopDomains) { %><tr><td class="mono"><%= H(kv.Key) %></td><td class="num"><%= Num(kv.Value) %></td></tr><% } %></tbody>
            </table>
        </div>
    </div>
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-ban"/></svg>Domaines les plus bloqués</div>
        <div class="wd-table-wrap short">
            <table class="wd-table" id="tblTopB">
                <thead><tr><th data-type="text">Domaine</th><th data-type="num" class="num">Blocages</th></tr></thead>
                <tbody><% foreach (KeyValuePair<string, long> kv in Stats.TopBlocked) { %><tr><td class="mono"><%= H(kv.Key) %></td><td class="num"><%= Num(kv.Value) %></td></tr><% } %></tbody>
            </table>
        </div>
    </div>
</div>

<div class="wd-window">
    <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-log"/></svg>Journal des requêtes</div>
    <asp:Panel runat="server" CssClass="wd-toolbar" DefaultButton="btnSearch">
        <label>Recherche</label>
        <asp:TextBox ID="txtSearch" runat="server" placeholder="Domaine ou IP client" style="width:240px" />
        <asp:CheckBox ID="chkBlocked" runat="server" CssClass="wd-check" Text="Bloquées uniquement" />
        <asp:DropDownList ID="ddlLimit" runat="server">
            <asp:ListItem Value="100">100 lignes</asp:ListItem>
            <asp:ListItem Value="300" Selected="True">300 lignes</asp:ListItem>
            <asp:ListItem Value="1000">1000 lignes</asp:ListItem>
        </asp:DropDownList>
        <asp:LinkButton ID="btnSearch" runat="server" CssClass="wd-btn primary" OnClick="Search_Click">Interroger</asp:LinkButton>
        <span class="spacer"></span>
        <div class="search"><input type="search" data-filter="tblLog" placeholder="Filtrer l'affichage…" /></div>
    </asp:Panel>
    <div class="wd-table-wrap">
        <table class="wd-table" id="tblLog">
            <thead><tr><th data-type="date">Heure</th><th data-type="text">Client</th><th data-type="ip">IP</th><th data-type="text">Domaine</th><th data-type="text">Type</th><th data-type="text">Résultat</th><th data-type="text">Règle / amont</th><th data-type="num" class="num">ms</th></tr></thead>
            <tbody>
            <% foreach (AgQuery q in Log) { NetworkClient c = ClientFor(q.Client); %>
            <tr class="<%= q.Blocked ? "blocked" : "" %>" <%= c != null ? "data-href=\"Client.aspx?mac=" + U(c.Mac) + "&amp;tab=dns\"" : "" %>>
                <td data-sort="<%= SortDate(q.Time) %>"><%= q.Time.ToString("dd/MM HH:mm:ss") %></td>
                <td><%= c != null ? "<a href=\"Client.aspx?mac=" + U(c.Mac) + "\">" + H(c.DisplayName) + "</a>" : H(q.ClientName) %></td>
                <td class="mono"><%= H(q.Client) %></td>
                <td class="mono"><%= H(q.Domain) %></td>
                <td><%= H(q.Type) %></td>
                <td><%= q.Blocked ? Badge(q.ReasonLabel, "err") : H(q.ReasonLabel) %></td>
                <td class="mono muted"><%= H(q.Rule.Length > 0 ? q.Rule : q.Upstream) %></td>
                <td class="num"><%= q.ElapsedMs.ToString("0.0") %></td>
            </tr>
            <% } %>
            </tbody>
        </table>
    </div>
    <div class="wd-table-footer"><span data-count-for="tblLog"></span></div>
</div>
<% } %>
</asp:Content>
