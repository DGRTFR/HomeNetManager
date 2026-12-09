<%@ Page Title="Consommation Internet" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeFile="Conso.aspx.cs" Inherits="ConsoPage" %>
<asp:Content ContentPlaceHolderID="RibbonTitle" runat="server">Consommation Internet</asp:Content>
<asp:Content ContentPlaceHolderID="Main" runat="server">
<% if (Error != null) { %>
<div class="wd-window"><div class="wd-window-body"><div class="wd-empty"><svg class="wd-ico16" aria-hidden="true"><use href="#i-warn"/></svg> <%= H(Error) %></div>
<p class="wd-note">Les compteurs sont lus sur l'interface WAN « <%= H(AppConfig.LiveboxWanInterface) %> » de la Livebox (clé <span class="mono">Livebox.WanInterface</span> du Web.config).</p></div></div>
<% } else { %>
<div class="wd-grid wd-cols-4" style="margin-bottom:12px">
    <div class="wd-tile"><svg aria-hidden="true"><use href="#i-chart"/></svg><div><div class="val"><%= UsageService.Bytes(Today.Total) %></div><div class="lbl">aujourd'hui, ↓ <%= UsageService.Bytes(Today.Rx) %> ↑ <%= UsageService.Bytes(Today.Tx) %></div></div></div>
    <div class="wd-tile"><svg aria-hidden="true"><use href="#i-chart"/></svg><div><div class="val"><%= UsageService.Bytes(ThisMonth.Total) %></div><div class="lbl"><%= ThisMonth.Start.ToString("MMMM yyyy", Fr) %>, ↓ <%= UsageService.Bytes(ThisMonth.Rx) %> ↑ <%= UsageService.Bytes(ThisMonth.Tx) %></div></div></div>
    <div class="wd-tile"><svg aria-hidden="true"><use href="#i-log"/></svg><div><div class="val"><%= UsageService.Bytes(LastMonth.Total) %></div><div class="lbl"><%= LastMonth.Start.ToString("MMMM yyyy", Fr) %>, hier <%= UsageService.Bytes(Yesterday.Total) %></div></div></div>
    <div class="wd-tile"><svg aria-hidden="true"><use href="#i-ping"/></svg><div><div class="val" id="liveNow">–</div><div class="lbl" id="liveSub">débit actuel (↓ / ↑ Mbit/s)</div></div></div>
</div>

<div class="wd-window">
    <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-ping"/></svg>Débit en direct<span class="right"><span class="wd-legend rx">Réception</span> <span class="wd-legend tx">Envoi</span><span id="liveStatus">moyenne glissante sur 10 s</span></span></div>
    <div class="wd-window-body">
        <svg id="liveChart" class="wd-live" viewBox="0 0 600 140" preserveAspectRatio="none" role="img" aria-label="Débit Internet des 3 dernières minutes">
            <line x1="0" y1="35" x2="600" y2="35" class="grid" stroke="#7f8c9a" stroke-opacity=".25" /><line x1="0" y1="70" x2="600" y2="70" class="grid" stroke="#7f8c9a" stroke-opacity=".25" /><line x1="0" y1="105" x2="600" y2="105" class="grid" stroke="#7f8c9a" stroke-opacity=".25" />
            <polyline id="liveRx" class="rx" points="" fill="none" stroke="#3f8fd2" stroke-width="2" stroke-linejoin="round" vector-effect="non-scaling-stroke" /><polyline id="liveTx" class="tx" points="" fill="none" stroke="#ec8f2a" stroke-width="2" stroke-linejoin="round" vector-effect="non-scaling-stroke" />
        </svg>
        <div class="wd-live-scale"><span id="liveMax"></span><span>3 dernières minutes</span></div>
    </div>
</div>

<div class="wd-grid wd-cols-2">
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-chart"/></svg>31 derniers jours<span class="right">max <%= UsageService.Bytes(MaxDay) %>/jour</span></div>
        <div class="wd-window-body">
            <div class="wd-bars" role="list">
                <% foreach (UsageBucket d in Days) { %>
                <div class="wd-bar<%= d.Start == DateTime.Today ? " current" : "" %>" role="listitem" title="<%= Tip(d.Start.ToString("ddd dd/MM", Fr), d) %>">
                    <div class="stack" style="height:<%= Pct(d.Total, MaxDay) %>"><span class="tx" style="height:<%= Pct(d.Tx, Math.Max(1, d.Total)) %>"></span><span class="rx" style="height:<%= Pct(d.Rx, Math.Max(1, d.Total)) %>"></span></div>
                    <span class="lbl"><%= d.Start.Day %></span>
                </div>
                <% } %>
            </div>
        </div>
    </div>
    <div class="wd-window">
        <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-chart"/></svg>24 dernières heures<span class="right">max <%= UsageService.Bytes(MaxHour) %>/heure</span></div>
        <div class="wd-window-body">
            <div class="wd-bars" role="list">
                <% foreach (UsageBucket h in Hours) { %>
                <div class="wd-bar<%= h.Start.AddHours(1) > DateTime.Now ? " current" : "" %>" role="listitem" title="<%= Tip(h.Start.ToString("HH'h'", Fr) + "–" + h.Start.AddHours(1).ToString("HH'h'", Fr), h) %>">
                    <div class="stack" style="height:<%= Pct(h.Total, MaxHour) %>"><span class="tx" style="height:<%= Pct(h.Tx, Math.Max(1, h.Total)) %>"></span><span class="rx" style="height:<%= Pct(h.Rx, Math.Max(1, h.Total)) %>"></span></div>
                    <span class="lbl"><%= h.Start.Hour %></span>
                </div>
                <% } %>
            </div>
        </div>
    </div>
</div>

<div class="wd-window">
    <div class="wd-window-title"><svg class="wd-ico16" aria-hidden="true"><use href="#i-log"/></svg>Par mois</div>
    <div class="wd-table-wrap auto">
        <table class="wd-table" id="tblMonths">
            <thead><tr><th data-type="date">Mois</th><th data-type="num" class="num">Réception ↓</th><th data-type="num" class="num">Envoi ↑</th><th data-type="num" class="num">Total</th></tr></thead>
            <tbody>
            <% foreach (UsageBucket m in Months) { %>
            <tr>
                <td data-sort="<%= m.Start.ToString("yyyyMM") %>"><%= m.Start.ToString("MMMM yyyy", Fr) %></td>
                <td class="num" data-sort="<%= m.Rx %>"><%= UsageService.Bytes(m.Rx) %></td>
                <td class="num" data-sort="<%= m.Tx %>"><%= UsageService.Bytes(m.Tx) %></td>
                <td class="num" data-sort="<%= m.Total %>"><b><%= UsageService.Bytes(m.Total) %></b></td>
            </tr>
            <% } %>
            </tbody>
        </table>
    </div>
    <div class="wd-table-footer"><span>Mesures depuis le <%= Date(Data.Since) %></span><span>Dernière mesure : <%= Date(Data.LastTime) %></span><span>Interface Livebox : <span class="mono"><%= H(Data.Interface) %></span></span><% if (Data.LostSeconds > 60) { %><span title="Périodes où l'application ne tournait pas assez souvent pour suivre les compteurs 32 bits de la Livebox">Non mesuré : <%= NetTools.FormatDuration(TimeSpan.FromSeconds(Data.LostSeconds)) %></span><% } %><% if (UsageService.LastError != null) { %><span style="color:var(--wd-err)"><%= H(UsageService.LastError) %></span><% } %></div>
</div>
<script src="<%= BasePage.Asset("~/Scripts/conso.js") %>" defer></script>
<% } %>
</asp:Content>
