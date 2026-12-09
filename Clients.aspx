<%@ Page Title="Appareils" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeFile="Clients.aspx.cs" Inherits="ClientsPage" %>
<asp:Content ContentPlaceHolderID="RibbonTitle" runat="server">Clients réseau</asp:Content>
<asp:Content ContentPlaceHolderID="Ribbon" runat="server">
    <div class="wd-rgroup">
        <div class="wd-rgroup-items">
            <a class="wd-rb" href="Client.aspx?new=1"><svg aria-hidden="true"><use href="#i-add"/></svg><span>Nouvel appareil</span></a>
            <asp:LinkButton runat="server" CssClass="wd-rb" OnClick="SyncNames_Click" ToolTip="Appliquer les noms des fiches aux clients AdGuard et aux appareils de la Livebox" data-confirm="Appliquer le nom de chaque fiche nommée à AdGuard (client créé si besoin) et à la Livebox ?"><svg aria-hidden="true"><use href="#i-refresh"/></svg><span>Synchroniser les noms</span></asp:LinkButton>
            <asp:LinkButton runat="server" CssClass="wd-rb" OnClick="Export_Click" ToolTip="Exporter la liste au format CSV (Excel)"><svg aria-hidden="true"><use href="#i-export"/></svg><span>Exporter CSV</span></asp:LinkButton>
        </div>
        <div class="wd-rgroup-label">Clients</div>
    </div>
</asp:Content>
<asp:Content ContentPlaceHolderID="Main" runat="server">
<div class="hn-view" data-tabs="">
    <button type="button" class="wd-tab" data-tab="liste"><svg aria-hidden="true"><use href="#i-log"/></svg>Liste</button>
    <button type="button" class="wd-tab" data-tab="baie"><svg aria-hidden="true"><use href="#i-dash"/></svg>Baie</button>
</div>
<div class="wd-tabpage hn-viewpage" id="tab-liste">
<div class="wd-window">
    <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-users"/></svg>Liste des appareils<span class="right">Double-clic ou Entrée sur une ligne pour ouvrir la fiche</span></div>
    <div class="wd-toolbar">
        <div class="search"><input type="search" data-filter="tblClients" placeholder="Rechercher (nom, IP, MAC, propriétaire…)" autofocus /></div>
        <label>État</label>
        <select data-filter-table="tblClients" data-attr="state">
            <option value="">Tous</option>
            <option value="online">En ligne</option>
            <option value="offline">Hors ligne</option>
        </select>
        <label>Validation</label>
        <select data-filter-table="tblClients" data-attr="valid">
            <option value="">Tous</option>
            <option value="yes">Validés</option>
            <option value="no">Non validés</option>
        </select>
        <label>Source</label>
        <select data-filter-table="tblClients" data-attr="src">
            <option value="">Toutes</option>
            <option value="DHCP">DHCP</option>
            <option value="DNS">AdGuard</option>
            <option value="Livebox">Livebox</option>
            <option value="reserved">Avec réservation</option>
            <option value="dnsblocked">DNS bloqué</option>
        </select>
        <label>Catégorie</label>
        <select data-filter-table="tblClients" data-attr="cat">
            <option value="">Toutes</option>
            <% foreach (string cat in ClientStore.Categories) if (cat.Length > 0) { %>
            <option value="<%= A(Slug(cat)) %>"><%= H(cat) %></option>
            <% } %>
            <option value="none">Non classé</option>
        </select>
    </div>
    <div class="wd-table-wrap">
        <table class="wd-table" id="tblClients">
            <thead>
                <tr>
                    <th data-type="text" style="width:24px"></th>
                    <th data-type="text">Nom</th>
                    <th data-type="text">Catégorie</th>
                    <th data-type="text">Propriétaire</th>
                    <th data-type="ip">Adresse IP</th>
                    <th data-type="text">Adresse MAC</th>
                    <th data-type="text">Nom d'hôte</th>
                    <th data-type="text">Connexion</th>
                    <th data-type="text">Sources</th>
                    <th data-type="num" class="num">Req. DNS</th>
                    <th data-type="date">Dernière activité</th>
                    <th data-type="text">Statut</th>
                </tr>
            </thead>
            <tbody>
            <% foreach (NetworkClient c in Snap.Clients) { string url = "Client.aspx?mac=" + U(c.Mac); %>
                <tr data-href="<%= url %>"
                    data-state="<%= c.Online ? "online" : "offline" %>"
                    data-valid="<%= c.Approved ? "yes" : "no" %>"
                    data-src="<%= A(c.Sources.Replace(", ", " ")) %><%= c.Reservation != null ? " reserved" : "" %><%= c.DnsBlocked ? " dnsblocked" : "" %>"
                    data-cat="<%= c.Category.Length > 0 ? A(Slug(c.Category)) : "none" %>"
                    class="<%= c.Online ? "" : "dim" %> <%= c.DnsBlocked ? "blocked" : "" %>">
                    <td data-sort="<%= c.Online ? "0" : "1" %>"><%= Led(c.Online, c.Online ? "En ligne" : "Hors ligne") %></td>
                    <td><a href="<%= url %>"><%= H(c.DisplayName) %></a></td>
                    <td><%= H(c.Category) %></td>
                    <td><%= H(c.Owner) %></td>
                    <td class="mono"><%= H(c.Ip) %></td>
                    <td class="mono"><%= H(c.Mac) %><% if (c.Members.Count > 1) { %><span hidden><%= H(string.Join(" ", c.AllMacs.ToArray())) %></span><% } %><%= c.Members.Count > 1 ? " <span class=\"wd-badge grey\" title=\"" + A(string.Join(", ", c.AllMacs.ToArray())) + "\">+" + (c.Members.Count - 1) + "</span>" : "" %></td>
                    <td><%= H(c.HostName) %></td>
                    <td><%= H(c.Connection) %><%= c.Livebox != null && c.Livebox.SignalStrength.Length > 0 ? " <span class=\"muted\">" + H(c.Livebox.SignalStrength) + " dBm</span>" : "" %></td>
                    <td><%= H(c.Sources) %></td>
                    <td class="num"><%= c.DnsQueries > 0 ? Num(c.DnsQueries) : "" %></td>
                    <td data-sort="<%= SortDate(c.LastSeen) %>"><%= c.Online ? "En ligne" : H(NetTools.Ago(c.LastSeen)) %></td>
                    <td>
                        <%= c.Approved ? "" : Badge("Non validé", "new") %>
                        <%= c.Reservation != null ? Badge("IP fixe", "info") : "" %>
                        <%= c.AdGuard != null ? Badge("Règles DNS", "ok") : "" %>
                        <%= c.DnsBlocked ? Badge("DNS bloqué", "err") : "" %>
                        <%= c.RandomMac ? Badge("MAC aléatoire", "grey") : "" %>
                    </td>
                </tr>
            <% } %>
            </tbody>
        </table>
        <% if (Snap.Clients.Count == 0) { %><div class="wd-empty">Aucun appareil trouvé. Vérifie les paramètres de connexion.</div><% } %>
    </div>
    <div class="wd-table-footer"><span data-count-for="tblClients"></span><span><%= Snap.Clients.Count(c => c.Online) %> en ligne</span><span><%= Snap.Clients.Count(c => !c.Approved) %> non validé(s)</span></div>
</div>
</div>
<div class="wd-tabpage hn-viewpage" id="tab-baie">
<section class="hn-bay" aria-labelledby="bayTitle">
    <div class="hn-bay-head">
        <h2 id="bayTitle"><%= Snap.Clients.Count(c => c.Online) %> appareils en ligne</h2>
        <p><%= Snap.Clients.Count %> connus<%= Snap.Clients.Count(c => c.Online && !c.Approved) > 0 ? ", dont " + Snap.Clients.Count(c => c.Online && !c.Approved) + " à valider" : "" %></p>
        <div class="hn-topology" aria-label="Chemin du réseau">
            <span>Internet</span><span class="wire cable-wan" aria-hidden="true"></span>
            <span>Livebox</span><span class="wire cable-dhcp" aria-hidden="true"></span>
            <span><%= H(AppConfig.DhcpServer == "localhost" ? Environment.MachineName : AppConfig.DhcpServer) %></span><span class="wire cable-dns" aria-hidden="true"></span>
            <span>appareils</span>
        </div>
    </div>
    <div class="hn-bay-rows">
        <% foreach (KeyValuePair<string, List<NetworkClient>> row in Rows) { if (row.Value.Count == 0) continue; %>
        <div class="hn-bay-row">
            <p><%= H(row.Key) %></p>
            <div class="hn-ports">
                <% foreach (NetworkClient c in row.Value) { %>
                <a class="hn-port<%= c.Online ? " on" : "" %><%= c.Online && !c.Approved ? " new" : "" %><%= c.Reservation != null ? " cable-dhcp" : "" %>" href="Client.aspx?mac=<%= U(c.Mac) %>" title="<%= A(c.DisplayName + (c.Ip.Length > 0 ? ", " + c.Ip : "") + (c.Online ? ", en ligne" : ", hors ligne") + (c.Online && !c.Approved ? ", non validé" : "")) %>">
                    <span class="hn-port-socket" aria-hidden="true"></span>
                    <span class="hn-port-name"><%= H(c.DisplayName) %></span>
                </a>
                <% } %>
            </div>
        </div>
        <% } %>
    </div>
    <div class="hn-bay-legend">
        <span><i style="background:var(--led-on)"></i>En ligne</span>
        <span><i style="background:var(--led-idle)"></i>En ligne, à valider</span>
        <span><i style="background:var(--cable-dhcp)"></i>Liseré : IP fixe</span>
    </div>
</section>
</div>
<% foreach (KeyValuePair<string, string> err in Snap.Errors) { %>
<div class="wd-msg err" style="margin:0 0 8px"><svg class="wd-ico16" aria-hidden="true"><use href="#i-warn"/></svg><span><b><%= H(err.Key) %></b> : <%= H(err.Value) %></span></div>
<% } %>
</asp:Content>
