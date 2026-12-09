<%@ Page Title="Vue d'ensemble" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeFile="Default.aspx.cs" Inherits="DefaultPage" %>
<asp:Content ContentPlaceHolderID="RibbonTitle" runat="server">Tableau de bord</asp:Content>
<asp:Content ContentPlaceHolderID="Main" runat="server">

<section class="hn-bay" aria-labelledby="bayTitle">
    <div class="hn-bay-head">
        <h2 id="bayTitle"><%= OnlineCount %> appareils en ligne</h2>
        <p><%= Snap.Clients.Count %> connus<%= NewDevices.Count > 0 ? ", dont " + NewDevices.Count + " à valider" : "" %><%= Usage != null ? ", " + UsageService.Bytes(Usage.Total) + " échangés ce mois-ci" : "" %></p>
        <div class="hn-topology" aria-label="Chemin du réseau">
            <span><%= Led(Lb != null && Lb.LinkState == "up", "") %>Internet</span><span class="wire cable-wan" aria-hidden="true"></span>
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

<div class="wd-grid wd-cols-3">
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-router"/></svg>Accès Internet (Livebox)</div>
        <div class="wd-window-body">
            <% if (Lb == null) { %>
                <div class="wd-empty"><%= H(LbError ?? "Livebox non configurée") %></div>
            <% } else { %>
            <dl class="wd-kv">
                <dt>Modèle</dt><dd><%= H(Lb.Model) %> <span class="muted"><%= H(Lb.SoftwareVersion) %></span></dd>
                <dt>Lien</dt><dd><%= Led(Lb.LinkState == "up", Lb.LinkState) %> <%= H(Lb.LinkType) %> <%= H(Lb.LinkState) %></dd>
                <dt>IP publique</dt><dd class="mono"><%= H(Lb.WanIp) %></dd>
                <dt>IPv6</dt><dd class="mono"><%= H(Lb.WanIpv6) %></dd>
                <dt>Wi-Fi</dt><dd><%= Led(Lb.WifiEnabled, "") %> <%= Lb.WifiEnabled ? "Activé" : "Désactivé" %></dd>
                <dt>Disponibilité</dt><dd><%= H(Lb.UpTime) %></dd>
            </dl>
            <% } %>
        </div>
    </div>

    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-shield"/></svg>Filtrage DNS (AdGuard Home)</div>
        <div class="wd-window-body">
            <% if (Ag == null) { %>
                <div class="wd-empty"><%= H(AgError ?? "AdGuard non configuré") %></div>
            <% } else { %>
            <dl class="wd-kv">
                <dt>Version</dt><dd><%= H(Ag.Version) %></dd>
                <dt>Protection</dt><dd><%= Led(Ag.ProtectionEnabled, "") %> <%= Ag.ProtectionEnabled ? "Active" : "Désactivée" %></dd>
                <dt>Requêtes</dt><dd><%= Num(Stats.Queries) %></dd>
                <dt>Bloquées</dt><dd><%= Num(Stats.Blocked) %> <span class="muted">(<%= Stats.BlockedPercent.ToString("0.0") %> %)</span></dd>
                <dt>Temps moyen</dt><dd><%= Stats.AvgMs.ToString("0.0") %> ms</dd>
            </dl>
            <div class="wd-buttons">
                <% if (Ag.ProtectionEnabled) { %>
                <asp:LinkButton runat="server" CssClass="wd-btn" OnClick="Pause_Click" CommandArgument="10"><svg aria-hidden="true"><use href="#i-ban"/></svg>Pause 10 min</asp:LinkButton>
                <% } else { %>
                <asp:LinkButton runat="server" CssClass="wd-btn primary" OnClick="Resume_Click"><svg aria-hidden="true"><use href="#i-check"/></svg>Réactiver</asp:LinkButton>
                <% } %>
            </div>
            <% } %>
        </div>
    </div>

    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-dhcp"/></svg>Étendues DHCP</div>
        <div class="wd-window-body">
            <% if (Scopes == null) { %>
                <div class="wd-empty"><%= H(DhcpError ?? "DHCP non configuré") %></div>
            <% } else foreach (DhcpScope s in Scopes) { %>
            <div style="margin-bottom:10px">
                <div style="display:flex;justify-content:space-between"><b><%= H(s.Name) %></b><span class="mono muted"><%= H(s.ScopeId) %></span></div>
                <div class="wd-gauge <%= s.PercentInUse > 90 ? "crit" : s.PercentInUse > 75 ? "warn" : "" %>"><div style="width:<%= Math.Min(100, s.PercentInUse).ToString("0", System.Globalization.CultureInfo.InvariantCulture) %>%"></div></div>
                <div class="muted" style="font-size:12px"><%= s.InUse %> utilisées, <%= s.Free %> libres, <%= s.Reserved %> réservées, <%= s.PercentInUse.ToString("0") %> %</div>
            </div>
            <% } %>
        </div>
    </div>
</div>

<div class="wd-grid wd-cols-2">
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-warn"/></svg>Appareils en ligne non validés<span class="right"><a href="Clients.aspx">Tout voir</a></span></div>
        <div class="wd-window-body flush">
            <% if (NewDevices.Count == 0) { %>
                <div class="wd-empty">Tous les appareils en ligne sont validés.</div>
            <% } else { %>
            <div class="wd-table-wrap short">
            <table class="wd-table" id="tblNew">
                <thead><tr><th data-type="text">Nom</th><th data-type="ip">IP</th><th data-type="text">MAC</th><th data-type="text">Connexion</th><th data-type="date">Vu pour la 1re fois</th></tr></thead>
                <tbody>
                <% foreach (NetworkClient c in NewDevices) { %>
                <tr data-href="Client.aspx?mac=<%= U(c.Mac) %>">
                    <td><a href="Client.aspx?mac=<%= U(c.Mac) %>"><%= H(c.DisplayName) %></a> <%= c.RandomMac ? Badge("MAC aléatoire", "grey") : "" %></td>
                    <td class="mono"><%= H(c.Ip) %></td>
                    <td class="mono"><%= H(c.Mac) %></td>
                    <td><%= H(c.Connection) %></td>
                    <td data-sort="<%= SortDate(c.Info != null ? (DateTime?)c.Info.FirstSeen : null) %>"><%= Date(c.Info != null ? (DateTime?)c.Info.FirstSeen : null) %></td>
                </tr>
                <% } %>
                </tbody>
            </table>
            </div>
            <% } %>
        </div>
    </div>

    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-log"/></svg>Clients les plus actifs (DNS)<span class="right"><a href="AdGuard.aspx">Statistiques</a></span></div>
        <div class="wd-window-body flush">
            <% if (Stats == null || Stats.TopClients.Count == 0) { %>
                <div class="wd-empty">Pas de statistiques disponibles.</div>
            <% } else { %>
            <div class="wd-table-wrap short">
            <table class="wd-table" id="tblTop">
                <thead><tr><th data-type="text">Client</th><th data-type="ip">IP</th><th data-type="num" class="num">Requêtes</th><th style="width:40%"></th></tr></thead>
                <tbody>
                <% long max = Stats.TopClients[0].Value; foreach (KeyValuePair<string, long> kv in Stats.TopClients) { NetworkClient c = ByIp(kv.Key); %>
                <tr <%= c != null ? "data-href=\"Client.aspx?mac=" + U(c.Mac) + "\"" : "" %>>
                    <td><%= c != null ? "<a href=\"Client.aspx?mac=" + U(c.Mac) + "\">" + H(c.DisplayName) + "</a>" : "<span class=\"muted\">inconnu</span>" %></td>
                    <td class="mono"><%= H(kv.Key) %></td>
                    <td class="num"><%= Num(kv.Value) %></td>
                    <td><div class="wd-gauge"><div style="width:<%= (max == 0 ? 0 : 100 * kv.Value / max) %>%"></div></div></td>
                </tr>
                <% } %>
                </tbody>
            </table>
            </div>
            <% } %>
        </div>
    </div>
</div>
</asp:Content>
