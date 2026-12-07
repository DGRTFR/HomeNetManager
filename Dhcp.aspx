<%@ Page Title="Serveur DHCP" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeFile="Dhcp.aspx.cs" Inherits="DhcpPage" %>
<asp:Content ContentPlaceHolderID="RibbonTitle" runat="server">Serveur DHCP · <%: AppConfig.DhcpServer %></asp:Content>
<asp:Content ContentPlaceHolderID="Main" runat="server">
<% if (Error != null) { %>
<div class="wd-window"><div class="wd-window-body"><div class="wd-empty"><svg class="wd-ico16" aria-hidden="true"><use href="#i-warn"/></svg> <%= H(Error) %></div>
<p class="wd-note">Le compte du pool d'applications IIS doit être membre du groupe « Administrateurs DHCP » et le module PowerShell DhcpServer (RSAT) doit être installé sur la machine qui héberge le site.</p></div></div>
<% } else { %>

<div class="wd-window">
    <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-dhcp"/></svg>Étendues IPv4</div>
    <div class="wd-table-wrap auto">
        <table class="wd-table" id="tblScopes">
            <thead><tr><th data-type="ip">Étendue</th><th data-type="text">Nom</th><th data-type="text">Plage</th><th data-type="text">Masque</th><th data-type="text">État</th><th data-type="text">Durée du bail</th><th data-type="num" class="num">Utilisées</th><th data-type="num" class="num">Libres</th><th data-type="num" class="num">Réservées</th><th data-type="num">Occupation</th></tr></thead>
            <tbody>
            <% foreach (DhcpScope s in Scopes) { %>
            <tr data-href="Dhcp.aspx?scope=<%= U(s.ScopeId) %>" class="<%= s.ScopeId == Scope ? "selected" : "" %>">
                <td class="mono"><a href="Dhcp.aspx?scope=<%= U(s.ScopeId) %>"><%= H(s.ScopeId) %></a></td>
                <td><%= H(s.Name) %></td>
                <td class="mono"><%= H(s.StartRange) %> – <%= H(s.EndRange) %></td>
                <td class="mono"><%= H(s.SubnetMask) %></td>
                <td><%= Led(s.State == "Active", s.State) %> <%= H(s.State) %></td>
                <td><%= H(s.LeaseDuration) %></td>
                <td class="num"><%= s.InUse %></td>
                <td class="num"><%= s.Free %></td>
                <td class="num"><%= s.Reserved %></td>
                <td data-sort="<%= s.PercentInUse.ToString(CultureInfo.InvariantCulture) %>"><div class="wd-gauge <%= s.PercentInUse > 90 ? "crit" : s.PercentInUse > 75 ? "warn" : "" %>"><div style="width:<%= Math.Min(100, s.PercentInUse).ToString("0", CultureInfo.InvariantCulture) %>%"></div></div></td>
            </tr>
            <% } %>
            </tbody>
        </table>
    </div>
</div>

<div class="wd-grid wd-cols-2">
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-users"/></svg>Baux<span class="right"><%= H(Scope) %></span></div>
        <div class="wd-toolbar">
            <div class="search"><input type="search" data-filter="tblLeases" placeholder="Rechercher…" /></div>
            <select data-filter-table="tblLeases" data-attr="kind"><option value="">Tous</option><option value="active">Actifs</option><option value="res">Réservations</option><option value="other">Autres états</option></select>
        </div>
        <div class="wd-table-wrap short">
            <table class="wd-table" id="tblLeases">
                <thead><tr><th data-type="ip">IP</th><th data-type="text">Nom d'hôte</th><th data-type="text">MAC</th><th data-type="text">État</th><th data-type="date">Expiration</th><th></th></tr></thead>
                <tbody>
                <% foreach (DhcpLease l in Leases) { %>
                <tr data-href="Client.aspx?mac=<%= U(l.Mac) %>&amp;tab=dhcp" data-kind="<%= l.IsReservation ? "res" : l.IsActive ? "active" : "other" %>" class="<%= l.IsActive ? "" : "dim" %>">
                    <td class="mono"><%= H(l.IPAddress) %></td>
                    <td><a href="Client.aspx?mac=<%= U(l.Mac) %>&amp;tab=dhcp"><%= H(l.HostName) %></a></td>
                    <td class="mono"><%= H(l.Mac) %></td>
                    <td><%= l.IsReservation ? Badge(l.AddressState, "info") : H(l.AddressState) %></td>
                    <td data-sort="<%= SortDate(l.Expiry) %>"><%= l.Expiry.HasValue ? Date(l.Expiry) : "" %></td>
                    <td class="actions">
                        <% if (!l.IsReservation && l.Mac.Length > 0) { %>
                        <button type="submit" class="wd-btn" name="mkres" value="<%= A(l.Mac + "|" + l.IPAddress + "|" + l.HostName) %>" title="Transformer ce bail en réservation">Fixer l'IP</button>
                        <% } %>
                    </td>
                </tr>
                <% } %>
                </tbody>
            </table>
        </div>
        <div class="wd-table-footer"><span data-count-for="tblLeases"></span></div>
    </div>

    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-save"/></svg>Réservations<span class="right"><%= H(Scope) %></span></div>
        <div class="wd-toolbar">
            <div class="search"><input type="search" data-filter="tblRes" placeholder="Rechercher…" /></div>
        </div>
        <div class="wd-table-wrap short">
            <table class="wd-table" id="tblRes">
                <thead><tr><th data-type="ip">IP</th><th data-type="text">Nom</th><th data-type="text">MAC</th><th data-type="text">Description</th><th></th></tr></thead>
                <tbody>
                <% foreach (DhcpReservation r in Reservations) { %>
                <tr data-href="Client.aspx?mac=<%= U(r.Mac) %>&amp;tab=dhcp">
                    <td class="mono"><%= H(r.IPAddress) %></td>
                    <td><a href="Client.aspx?mac=<%= U(r.Mac) %>&amp;tab=dhcp"><%= H(r.Name) %></a></td>
                    <td class="mono"><%= H(r.Mac) %></td>
                    <td><%= H(r.Description) %></td>
                    <td class="actions"><button type="submit" class="wd-btn" name="delres" value="<%= A(r.Mac) %>" data-confirm="Supprimer la réservation <%= A(r.IPAddress) %> ?" data-danger="1" title="Supprimer"><svg aria-hidden="true"><use href="#i-delete"/></svg></button></td>
                </tr>
                <% } %>
                </tbody>
            </table>
        </div>
        <div class="wd-table-footer"><span data-count-for="tblRes"></span></div>
    </div>
</div>
<% } %>
</asp:Content>
