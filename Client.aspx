<%@ Page Title="Fiche appareil" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeFile="Client.aspx.cs" Inherits="ClientPage" %>
<asp:Content ContentPlaceHolderID="RibbonTitle" runat="server">Fiche appareil</asp:Content>
<asp:Content ContentPlaceHolderID="Ribbon" runat="server">
    <div class="wd-rgroup">
        <div class="wd-rgroup-items">
            <a class="wd-rb" href="Clients.aspx"><svg aria-hidden="true"><use href="#i-back"/></svg><span>Retour liste</span></a>
            <asp:LinkButton ID="btnSave" runat="server" CssClass="wd-rb" OnClick="Save_Click" ToolTip="Enregistrer la fiche (inventaire local)"><svg aria-hidden="true"><use href="#i-save"/></svg><span>Enregistrer</span></asp:LinkButton>
            <asp:LinkButton ID="btnApprove" runat="server" CssClass="wd-rb" OnClick="Approve_Click"><svg aria-hidden="true"><use href="#i-check"/></svg><span>Valider l'appareil</span></asp:LinkButton>
            <asp:LinkButton ID="btnForget" runat="server" CssClass="wd-rb danger" OnClick="Forget_Click" data-confirm="Supprimer cet appareil de l'inventaire local ? (DHCP, AdGuard et Livebox ne sont pas modifiés)"><svg aria-hidden="true"><use href="#i-delete"/></svg><span>Supprimer la fiche</span></asp:LinkButton>
        </div>
        <div class="wd-rgroup-label">Fiche</div>
    </div>
    <div class="wd-rgroup">
        <div class="wd-rgroup-items">
            <asp:LinkButton ID="btnPing" runat="server" CssClass="wd-rb" OnClick="Ping_Click"><svg aria-hidden="true"><use href="#i-ping"/></svg><span>Ping</span></asp:LinkButton>
            <asp:LinkButton ID="btnWake" runat="server" CssClass="wd-rb" OnClick="Wake_Click" ToolTip="Envoyer un paquet magique Wake-on-LAN"><svg aria-hidden="true"><use href="#i-wake"/></svg><span>Réveiller (WoL)</span></asp:LinkButton>
        </div>
        <div class="wd-rgroup-label">Outils</div>
    </div>
</asp:Content>
<asp:Content ContentPlaceHolderID="Main" runat="server">
<asp:HiddenField ID="hfTab" runat="server" />

<div class="wd-window">
    <div class="wd-identity">
        <div style="flex:1;min-width:240px">
            <div class="sub" style="font-size:13.5px;color:var(--ink-soft)"><%= Led(C.Online, C.Online ? "En ligne" : "Hors ligne") %>&ensp;<%= H(C.Mac) %><%= C.Ip.Length > 0 ? "&ensp;" + H(C.Ip) : "" %><%= C.HostName.Length > 0 ? "&ensp;" + H(C.HostName) : "" %></div>
        </div>
        <div>
            <%= C.Online ? Badge("En ligne", "ok") : Badge("Hors ligne " + NetTools.Ago(C.LastSeen), "grey") %>
            <%= C.Approved ? Badge("Validé", "ok") : Badge("Non validé", "new") %>
            <%= C.Reservation != null ? Badge("IP fixe " + C.Reservation.IPAddress, "info") : "" %>
            <%= C.DnsBlocked ? Badge("DNS bloqué", "err") : "" %>
            <%= C.RandomMac ? Badge("MAC aléatoire", "grey") : "" %>
        </div>
    </div>

    <div class="wd-tabs" data-tabs="hfTab">
        <button type="button" class="wd-tab" data-tab="general"><svg aria-hidden="true"><use href="#i-edit"/></svg>Général</button>
        <button type="button" class="wd-tab" data-tab="dhcp"><svg aria-hidden="true"><use href="#i-dhcp"/></svg>DHCP</button>
        <button type="button" class="wd-tab" data-tab="adguard"><svg aria-hidden="true"><use href="#i-shield"/></svg>Filtrage DNS</button>
        <button type="button" class="wd-tab" data-tab="livebox"><svg aria-hidden="true"><use href="#i-router"/></svg>Livebox</button>
        <button type="button" class="wd-tab" data-tab="dns"><svg aria-hidden="true"><use href="#i-log"/></svg>Journal DNS</button>
    </div>

    <div class="wd-tabpage" id="tab-general">
        <div class="wd-grid wd-cols-2">
            <fieldset class="wd-group">
                <legend>Identification</legend>
                <div class="wd-form">
                    <label for="txtMac">Adresse MAC</label>
                    <asp:TextBox ID="txtMac" runat="server" CssClass="mono" placeholder="AA:BB:CC:DD:EE:FF" />
                    <label for="txtName">Nom convivial</label>
                    <asp:TextBox ID="txtName" runat="server" MaxLength="80" />
                    <label for="ddlCategory">Catégorie</label>
                    <asp:DropDownList ID="ddlCategory" runat="server" />
                    <label for="txtOwner">Propriétaire</label>
                    <asp:TextBox ID="txtOwner" runat="server" MaxLength="80" />
                    <label for="txtLocation">Emplacement</label>
                    <asp:TextBox ID="txtLocation" runat="server" MaxLength="80" />
                    <label></label>
                    <asp:CheckBox ID="chkApproved" runat="server" CssClass="wd-check" Text="Appareil validé (connu et autorisé)" />
                    <label></label>
                    <span class="wd-note" style="margin:0">Le nom est aussi appliqué sur la Livebox et au client AdGuard de l'appareil (créé s'il n'existe pas, avec la catégorie en étiquette).</span>
                    <label for="txtNotes">Notes</label>
                    <asp:TextBox ID="txtNotes" runat="server" TextMode="MultiLine" Rows="4" />
                </div>
                <div class="wd-buttons">
                    <asp:LinkButton runat="server" CssClass="wd-btn primary" OnClick="Save_Click"><svg aria-hidden="true"><use href="#i-save"/></svg>Enregistrer</asp:LinkButton>
                </div>
            </fieldset>
            <fieldset class="wd-group">
                <legend>Vue d'ensemble</legend>
                <dl class="wd-kv">
                    <dt>Adresse IP</dt><dd class="mono"><%= H(C.Ip) %></dd>
                    <dt>Nom d'hôte</dt><dd><%= H(C.HostName) %></dd>
                    <dt>Connexion</dt><dd><%= H(C.Connection) %><%= C.Livebox != null && C.Livebox.Interface.Length > 0 ? " <span class=\"muted\">(" + H(C.Livebox.Interface) + ")</span>" : "" %></dd>
                    <dt>Sources</dt><dd><%= H(C.Sources) %></dd>
                    <dt>Première détection</dt><dd><%= C.Info != null ? Date(C.Info.FirstSeen) : "" %></dd>
                    <dt>Dernière activité</dt><dd><%= C.Online ? "En ligne" : Date(C.LastSeen) %></dd>
                    <dt>Bail DHCP</dt><dd><%= C.Lease != null ? H(C.Lease.AddressState) + (C.Lease.Expiry.HasValue ? ", expire le " + Date(C.Lease.Expiry) : "") : "<span class=\"muted\">aucun</span>" %></dd>
                    <dt>Client AdGuard</dt><dd><%= C.AdGuard != null ? H(C.AdGuard.Name) : "<span class=\"muted\">réglages globaux</span>" %></dd>
                    <dt>Requêtes DNS</dt><dd><%= C.DnsQueries > 0 ? Num(C.DnsQueries) : "–" %></dd>
                    <dt>Nom Livebox</dt><dd><%= C.Livebox != null ? H(C.Livebox.Name) : "<span class=\"muted\">non vu</span>" %></dd>
                </dl>
                <% if (C.RandomMac) { %>
                <p class="wd-note">Cette adresse MAC est « privée » (générée aléatoirement par l'appareil). Pour une identification stable, désactive l'adresse privée pour ton réseau Wi-Fi sur l'appareil.</p>
                <% } %>
            </fieldset>
        </div>
            <fieldset class="wd-group" style="margin-top:8px">
            <legend>Interfaces de l'appareil</legend>
            <p class="wd-note" style="margin:0 0 12px">Rapproche ici les adresses MAC qui appartiennent au même appareil (carte Wi-Fi et Ethernet, ancienne adresse privée…). Elles n'apparaissent plus qu'une fois, sous cette fiche.</p>
            <% if (C.Members.Count > 0) { %>
            <table class="wd-table" style="margin-bottom:14px">
                <thead><tr><th style="width:24px"></th><th>Adresse MAC</th><th>Adresse IP</th><th>Connexion</th><th>Nom d'hôte</th><th></th></tr></thead>
                <tbody>
                <% foreach (NetworkClient m in C.Members) { %>
                <tr class="<%= m.Online ? "" : "dim" %>">
                    <td><%= Led(m.Online, m.Online ? "En ligne" : "Hors ligne") %></td>
                    <td class="mono"><%= H(m.Mac) %><%= m.Mac == C.Mac ? " " + Badge("principale", "grey") : "" %></td>
                    <td class="mono"><%= H(m.Ip) %></td>
                    <td><%= H(m.Connection) %></td>
                    <td><%= H(m.HostName) %></td>
                    <td class="actions"><% if (m.Mac != C.Mac) { %><button type="submit" class="wd-btn" name="unmerge" value="<%= A(m.Mac) %>" data-confirm="Détacher <%= A(m.Mac) %> de cette fiche ? Elle redeviendra un appareil séparé.">Détacher</button><% } %></td>
                </tr>
                <% } %>
                </tbody>
            </table>
            <% } %>
            <div class="wd-form">
                <label for="ddlMerge">Rattacher</label>
                <div style="display:flex;gap:8px;flex-wrap:wrap">
                    <asp:DropDownList ID="ddlMerge" runat="server" style="flex:1;min-width:240px" />
                    <asp:LinkButton ID="btnMerge" runat="server" CssClass="wd-btn" OnClick="Merge_Click" data-confirm="Rattacher cet appareil à la fiche actuelle ? Sa fiche d'inventaire sera fusionnée avec celle-ci."><svg aria-hidden="true"><use href="#i-add"/></svg>Rattacher</asp:LinkButton>
                </div>
            </div>
        </fieldset>
</div>

    <div class="wd-tabpage" id="tab-dhcp">
        <asp:Panel ID="pnlDhcpOff" runat="server" CssClass="wd-empty">Le serveur DHCP n'est pas joignable ou est désactivé.</asp:Panel>
        <asp:Panel ID="pnlDhcp" runat="server" CssClass="wd-grid wd-cols-2">
            <fieldset class="wd-group">
                <legend>Bail actuel</legend>
                <% if (C.Lease == null) { %>
                <div class="muted">Aucun bail pour cet appareil.</div>
                <% } else { %>
                <dl class="wd-kv">
                    <dt>Adresse IP</dt><dd class="mono"><%= H(C.Lease.IPAddress) %></dd>
                    <dt>Étendue</dt><dd class="mono"><%= H(C.Lease.ScopeId) %></dd>
                    <dt>État</dt><dd><%= H(C.Lease.AddressState) %></dd>
                    <dt>Nom d'hôte</dt><dd><%= H(C.Lease.HostName) %></dd>
                    <dt>Expiration</dt><dd><%= C.Lease.Expiry.HasValue ? Date(C.Lease.Expiry) : "jamais" %></dd>
                    <dt>Description</dt><dd><%= H(C.Lease.Description) %></dd>
                </dl>
                <div class="wd-buttons">
                    <asp:LinkButton runat="server" CssClass="wd-btn" OnClick="DeleteLease_Click" data-confirm="Supprimer le bail ? L'appareil redemandera une adresse à son prochain renouvellement."><svg aria-hidden="true"><use href="#i-delete"/></svg>Supprimer le bail</asp:LinkButton>
                </div>
                <% } %>
            </fieldset>
            <fieldset class="wd-group">
                <legend>Réservation (IP fixe)</legend>
                <div class="wd-form">
                    <label for="txtResIp">Adresse IP</label>
                    <div style="display:flex;gap:6px">
                        <asp:TextBox ID="txtResIp" runat="server" CssClass="mono" placeholder="192.168.1.50" />
                        <asp:LinkButton runat="server" CssClass="wd-btn" OnClick="SuggestIp_Click" ToolTip="Proposer une adresse libre dans l'étendue">Libre ?</asp:LinkButton>
                    </div>
                    <label for="txtResName">Nom</label>
                    <asp:TextBox ID="txtResName" runat="server" MaxLength="80" />
                    <label for="txtResDesc">Description</label>
                    <asp:TextBox ID="txtResDesc" runat="server" MaxLength="200" />
                </div>
                <div class="wd-buttons">
                    <asp:LinkButton runat="server" CssClass="wd-btn primary" OnClick="SaveReservation_Click"><svg aria-hidden="true"><use href="#i-save"/></svg><asp:Literal ID="litResBtn" runat="server" /></asp:LinkButton>
                    <asp:LinkButton ID="btnDelRes" runat="server" CssClass="wd-btn" OnClick="DeleteReservation_Click" data-confirm="Supprimer la réservation DHCP ?"><svg aria-hidden="true"><use href="#i-delete"/></svg>Supprimer</asp:LinkButton>
                </div>
                <p class="wd-note">AdGuard reconnaît l'appareil par son adresse MAC (table ARP du serveur) et, s'il en a une, par son IP fixe.</p>
            </fieldset>
        </asp:Panel>
    </div>

    <div class="wd-tabpage" id="tab-adguard">
        <asp:Panel ID="pnlAgOff" runat="server" CssClass="wd-empty">AdGuard Home n'est pas joignable ou est désactivé.</asp:Panel>
        <asp:Panel ID="pnlAg" runat="server">
            <div class="wd-grid wd-cols-2">
                <fieldset class="wd-group">
                    <legend>Client persistant AdGuard</legend>
                    <p class="wd-note" style="margin-top:0"><asp:Literal ID="litAgState" runat="server" /></p>
                    <div class="wd-form">
                        <label for="txtAgName">Nom</label>
                        <asp:TextBox ID="txtAgName" runat="server" MaxLength="80" />
                        <label for="txtAgIds">Identifiants</label>
                        <asp:TextBox ID="txtAgIds" runat="server" TextMode="MultiLine" Rows="3" CssClass="mono" placeholder="Une IP, un CIDR ou un ClientID par ligne" />
                        <label>Étiquettes</label>
                        <asp:CheckBoxList ID="cblTags" runat="server" RepeatLayout="UnorderedList" ClientIDMode="Predictable" CssClass="wd-checklist tags" />
                        <label></label>
                        <asp:CheckBox ID="chkAgGlobal" runat="server" CssClass="wd-check" Text="Utiliser les paramètres globaux" />
                        <label></label>
                        <div>
                            <asp:CheckBox ID="chkAgFiltering" runat="server" CssClass="wd-check" Text="Filtrage (listes de blocage)" /><br />
                            <asp:CheckBox ID="chkAgSafeBrowsing" runat="server" CssClass="wd-check" Text="Navigation sécurisée" /><br />
                            <asp:CheckBox ID="chkAgParental" runat="server" CssClass="wd-check" Text="Contrôle parental" /><br />
                            <asp:CheckBox ID="chkAgSafeSearch" runat="server" CssClass="wd-check" Text="Recherche sécurisée" />
                        </div>
                        <label for="txtAgUpstreams">DNS amont</label>
                        <asp:TextBox ID="txtAgUpstreams" runat="server" TextMode="MultiLine" Rows="2" CssClass="mono" placeholder="Vide = DNS amont globaux" />
                        <label></label>
                        <div>
                            <asp:CheckBox ID="chkAgIgnoreLog" runat="server" CssClass="wd-check" Text="Exclure du journal" />
                            <asp:CheckBox ID="chkAgIgnoreStats" runat="server" CssClass="wd-check" Text="Exclure des statistiques" />
                        </div>
                    </div>
                </fieldset>
                <div>
                    <fieldset class="wd-group">
                        <legend>Services bloqués</legend>
                        <asp:CheckBox ID="chkAgGlobalServices" runat="server" CssClass="wd-check" Text="Utiliser la liste globale des services bloqués" />
                        <asp:CheckBoxList ID="cblServices" runat="server" RepeatLayout="UnorderedList" ClientIDMode="Predictable" CssClass="wd-checklist" style="margin-top:6px" />
                    </fieldset>
                    <fieldset class="wd-group">
                        <legend>Accès DNS</legend>
                        <p style="margin-top:0"><asp:Literal ID="litDnsAccess" runat="server" /></p>
                        <asp:LinkButton ID="btnDnsBlock" runat="server" CssClass="wd-btn danger" OnClick="DnsBlock_Click" data-confirm="Refuser toute résolution DNS à cet appareil ? Il n'aura plus accès à Internet par nom."><svg aria-hidden="true"><use href="#i-ban"/></svg>Bloquer tout le DNS</asp:LinkButton>
                        <asp:LinkButton ID="btnDnsUnblock" runat="server" CssClass="wd-btn primary" OnClick="DnsUnblock_Click"><svg aria-hidden="true"><use href="#i-check"/></svg>Rétablir le DNS</asp:LinkButton>
                    </fieldset>
                </div>
            </div>
            <div class="wd-buttons">
                <asp:LinkButton runat="server" CssClass="wd-btn primary" OnClick="AgSave_Click"><svg aria-hidden="true"><use href="#i-save"/></svg>Enregistrer dans AdGuard</asp:LinkButton>
                <asp:LinkButton ID="btnAgDelete" runat="server" CssClass="wd-btn" OnClick="AgDelete_Click" data-confirm="Supprimer le client persistant AdGuard ? L'appareil reviendra aux réglages globaux."><svg aria-hidden="true"><use href="#i-delete"/></svg>Supprimer le client AdGuard</asp:LinkButton>
            </div>
        </asp:Panel>
    </div>

    <div class="wd-tabpage" id="tab-livebox">
        <asp:Panel ID="pnlLbOff" runat="server" CssClass="wd-empty">Livebox non joignable, désactivée, ou appareil jamais vu par la Livebox.</asp:Panel>
        <asp:Panel ID="pnlLb" runat="server" CssClass="wd-grid wd-cols-2">
            <fieldset class="wd-group">
                <legend>Vu par la Livebox</legend>
                <% if (C.Livebox != null) { %>
                <dl class="wd-kv">
                    <dt>Nom</dt><dd><%= H(C.Livebox.Name) %></dd>
                    <dt>État</dt><dd><%= Led(C.Livebox.Active, "") %> <%= C.Livebox.Active ? "Connecté" : "Déconnecté" %></dd>
                    <dt>Adresse IP</dt><dd class="mono"><%= H(C.Livebox.Ip) %></dd>
                    <dt>Type</dt><dd><%= H(C.Livebox.DeviceType) %></dd>
                    <dt>Interface</dt><dd><%= H(C.Connection) %> <span class="muted"><%= H(C.Livebox.Interface) %></span></dd>
                    <dt>Signal</dt><dd><%= C.Livebox.SignalStrength.Length > 0 ? H(C.Livebox.SignalStrength) + " dBm" : "–" %></dd>
                    <dt>Dernière connexion</dt><dd><%= Date(C.Livebox.LastConnection) %></dd>
                </dl>
                <% } %>
                <div class="wd-form" style="margin-top:10px">
                    <label for="txtLbName">Renommer</label>
                    <div style="display:flex;gap:6px">
                        <asp:TextBox ID="txtLbName" runat="server" MaxLength="60" />
                        <asp:LinkButton runat="server" CssClass="wd-btn" OnClick="LbRename_Click"><svg aria-hidden="true"><use href="#i-edit"/></svg>Appliquer</asp:LinkButton>
                    </div>
                </div>
            </fieldset>
            <fieldset class="wd-group">
                <legend>Accès Internet (contrôle d'accès Livebox)</legend>
                <p style="margin-top:0"><asp:Literal ID="litInet" runat="server" /></p>
                <asp:LinkButton runat="server" CssClass="wd-btn danger" OnClick="InetBlock_Click" data-confirm="Couper l'accès Internet de cet appareil via la Livebox ?"><svg aria-hidden="true"><use href="#i-ban"/></svg>Couper Internet</asp:LinkButton>
                <asp:LinkButton runat="server" CssClass="wd-btn primary" OnClick="InetAllow_Click"><svg aria-hidden="true"><use href="#i-check"/></svg>Autoriser Internet</asp:LinkButton>
                <p class="wd-note">Utilise le planificateur « contrôle d'accès » de la Livebox (API sysbus). Selon le modèle et la version du firmware, l'effet peut prendre une minute.</p>
            </fieldset>
        </asp:Panel>
    </div>

    <div class="wd-tabpage" id="tab-dns" style="padding:0">
        <div class="wd-toolbar">
            <div class="search"><input type="search" data-filter="tblLog" placeholder="Filtrer les domaines…" /></div>
            <label>Résultat</label>
            <select data-filter-table="tblLog" data-attr="res"><option value="">Tous</option><option value="blocked">Bloqués</option><option value="ok">Autorisés</option></select>
            <span class="spacer"></span>
            <span class="muted"><%= LogError != null ? H(LogError) : "150 dernières requêtes de " + H(C.Ip) %></span>
        </div>
        <div class="wd-table-wrap short">
            <table class="wd-table" id="tblLog">
                <thead><tr><th data-type="date">Heure</th><th data-type="text">Domaine</th><th data-type="text">Type</th><th data-type="text">Résultat</th><th data-type="text">Règle</th><th data-type="num" class="num">ms</th></tr></thead>
                <tbody>
                <% foreach (AgQuery q in Log) { %>
                <tr data-res="<%= q.Blocked ? "blocked" : "ok" %>" class="<%= q.Blocked ? "blocked" : "" %>">
                    <td data-sort="<%= SortDate(q.Time) %>"><%= q.Time.ToString("dd/MM HH:mm:ss") %></td>
                    <td class="mono"><%= H(q.Domain) %></td>
                    <td><%= H(q.Type) %></td>
                    <td><%= q.Blocked ? Badge(q.ReasonLabel, "err") : H(q.ReasonLabel) %></td>
                    <td class="mono muted"><%= H(q.Rule) %></td>
                    <td class="num"><%= q.ElapsedMs.ToString("0.0") %></td>
                </tr>
                <% } %>
                </tbody>
            </table>
        </div>
        <div class="wd-table-footer"><span data-count-for="tblLog"></span></div>
    </div>
</div>
</asp:Content>
