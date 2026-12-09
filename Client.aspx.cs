using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI.WebControls;

public partial class ClientPage : BasePage
{
    protected NetworkClient C;
    protected List<AgQuery> Log = new List<AgQuery>();
    protected string LogError;
    bool isNew;

    string CurrentMac
    {
        get { return (ViewState["mac"] as string) ?? NetTools.NormalizeMac(Q("mac")); }
        set { ViewState["mac"] = value; }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack && !string.IsNullOrEmpty(Request.Form["unmerge"]))
        {
            string alias = Request.Form["unmerge"];
            if (Act(delegate { ClientStore.Unmerge(CurrentMac, alias); }, null))
            {
                Done("Interface " + NetTools.NormalizeMac(alias) + " détachée", "general");
                return;
            }
        }
        isNew = Q("new") == "1" && CurrentMac.Length == 0;
        if (!IsPostBack)
        {
            if (!isNew && CurrentMac.Length == 0) { Response.Redirect("Clients.aspx", false); Context.ApplicationInstance.CompleteRequest(); return; }
            hfTab.Value = string.IsNullOrEmpty(Q("tab")) ? "general" : Q("tab");
            Reload();
            BindAll();
        }
        else
        {
            Reload();
        }
    }

    void Reload()
    {
        NetworkSnapshot snap = ClientAggregator.GetSnapshot();
        C = CurrentMac.Length > 0 ? snap.Find(CurrentMac) : null;
        if (C == null)
        {
            C = new NetworkClient { Mac = CurrentMac };
            C.Info = CurrentMac.Length > 0 ? ClientStore.Find(CurrentMac) : null;
            if (C.Info != null && !string.IsNullOrEmpty(C.Info.LastIp)) C.Ip = C.Info.LastIp;
        }
        Page.Title = isNew ? "Nouvel appareil" : C.DisplayName;

        txtMac.ReadOnly = !isNew;
        bool hasMac = C.Mac.Length > 0;
        btnApprove.Visible = hasMac && !C.Approved;
        btnForget.Visible = hasMac && C.Info != null;
        btnWake.Enabled = hasMac;
        btnPing.Enabled = C.Ip.Length > 0;

        bool dhcpOk = AppConfig.DhcpEnabled && hasMac && !SnapError("DHCP");
        pnlDhcp.Visible = dhcpOk;
        pnlDhcpOff.Visible = !dhcpOk;
        btnDelRes.Visible = C.Reservation != null;
        litResBtn.Text = C.Reservation != null ? "Mettre à jour" : "Créer la réservation";

        bool agOk = AppConfig.AdGuardEnabled && hasMac && !SnapError("AdGuard");
        pnlAg.Visible = agOk;
        pnlAgOff.Visible = !agOk;
        btnAgDelete.Visible = C.AdGuard != null;
        btnDnsBlock.Visible = !C.DnsBlocked;
        btnDnsUnblock.Visible = C.DnsBlocked;
        litDnsAccess.Text = C.DnsBlocked
            ? Badge("Bloqué", "err") + " Les requêtes DNS de cet appareil sont refusées par AdGuard."
            : Badge("Autorisé", "ok") + " L'appareil peut utiliser le DNS normalement.";
        litAgState.Text = C.AdGuard != null
            ? "Cet appareil a des réglages personnalisés dans AdGuard (client « " + H(C.AdGuard.Name) + " »)."
            : "Aucun client persistant : l'appareil utilise les réglages globaux. Enregistrer créera le client.";

        bool lbOk = AppConfig.LiveboxEnabled && hasMac && !SnapError("Livebox") && C.Livebox != null;
        pnlLb.Visible = lbOk;
        pnlLbOff.Visible = !lbOk;
        if (lbOk)
        {
            bool? blocked = LiveboxService.GetInternetBlocked(C.Mac);
            litInet.Text = !blocked.HasValue ? Badge("Inconnu", "grey") + " État non lisible sur ce modèle de Livebox."
                : blocked.Value ? Badge("Coupé", "err") + " L'accès Internet de cet appareil est coupé par la Livebox."
                : Badge("Autorisé", "ok") + " Aucune restriction Livebox.";
        }

        Log = new List<AgQuery>();
        if (agOk && C.Ip.Length > 0)
        {
            try { Log = AdGuardService.GetClientLog(C.Ip); }
            catch (Exception ex) { LogError = ex.Message; }
        }
        else if (C.Ip.Length == 0) LogError = "Aucune adresse IP connue pour cet appareil";
    }

    bool SnapError(string source)
    {
        return ClientAggregator.GetSnapshot().Errors.ContainsKey(source);
    }

    void BindAll()
    {
        txtMac.Text = C.Mac;
        ddlCategory.Items.Clear();
        foreach (string cat in ClientStore.Categories) ddlCategory.Items.Add(new ListItem(cat.Length == 0 ? "(non classé)" : cat, cat));
        ClientInfo i = C.Info;
        txtName.Text = i != null && !string.IsNullOrEmpty(i.FriendlyName) ? i.FriendlyName : (isNew ? "" : C.DisplayName == "(sans nom)" ? "" : C.DisplayName);
        txtOwner.Text = i != null ? i.Owner : "";
        txtLocation.Text = i != null ? i.Location : "";
        txtNotes.Text = i != null ? i.Notes : "";
        chkApproved.Checked = i != null && i.Approved;
        string cat0 = i != null ? i.Category ?? "" : "";
        if (ddlCategory.Items.FindByValue(cat0) == null) ddlCategory.Items.Add(new ListItem(cat0, cat0));
        ddlCategory.SelectedValue = cat0;

        ddlMerge.Items.Clear();
        ddlMerge.Items.Add(new ListItem("Choisir un appareil…", ""));
        foreach (NetworkClient o in ClientAggregator.GetSnapshot().Clients
            .Where(x => x.Mac.Length > 0 && x.Mac != C.Mac && !C.Members.Any(m => m.Mac == x.Mac))
            .OrderByDescending(x => x.Online).ThenBy(x => x.DisplayName, StringComparer.CurrentCultureIgnoreCase))
        {
            ddlMerge.Items.Add(new ListItem(o.DisplayName + " (" + (o.Ip.Length > 0 ? o.Ip + ", " : "") + o.Mac + (o.Online ? "" : ", hors ligne") + ")", o.Mac));
        }

        string niceName = Friendly();
        if (C.Reservation != null)
        {
            txtResIp.Text = C.Reservation.IPAddress;
            txtResName.Text = C.Reservation.Name;
            txtResDesc.Text = C.Reservation.Description;
        }
        else
        {
            txtResIp.Text = C.Ip;
            txtResName.Text = niceName;
            txtResDesc.Text = i != null ? i.Owner ?? "" : "";
        }

        BindAdGuard(niceName);
        txtLbName.Text = niceName.Length > 0 ? niceName : (C.Livebox != null ? C.Livebox.Name : "");
    }

    string Friendly()
    {
        if (C.Info != null && !string.IsNullOrEmpty(C.Info.FriendlyName)) return C.Info.FriendlyName;
        return C.DisplayName == "(sans nom)" ? "" : C.DisplayName;
    }

    void BindAdGuard(string niceName)
    {
        if (!pnlAg.Visible) return;
        try
        {
            AgClients all = AdGuardService.GetClients();
            AgClient a = C.AdGuard;
            cblTags.Items.Clear();
            foreach (string t in all.SupportedTags) cblTags.Items.Add(new ListItem(t, t));
            cblServices.Items.Clear();
            foreach (AgService s in AdGuardService.GetServices()) cblServices.Items.Add(new ListItem(s.Name, s.Id));

            if (a != null)
            {
                txtAgName.Text = a.Name;
                txtAgIds.Text = string.Join(Environment.NewLine, a.Ids.ToArray());
                foreach (ListItem li in cblTags.Items) li.Selected = a.Tags.Contains(li.Value);
                chkAgGlobal.Checked = a.UseGlobalSettings;
                chkAgFiltering.Checked = a.FilteringEnabled;
                chkAgSafeBrowsing.Checked = a.SafeBrowsingEnabled;
                chkAgParental.Checked = a.ParentalEnabled;
                chkAgSafeSearch.Checked = a.SafeSearchEnabled;
                chkAgGlobalServices.Checked = a.UseGlobalBlockedServices;
                foreach (ListItem li in cblServices.Items) li.Selected = a.BlockedServices.Contains(li.Value);
                txtAgUpstreams.Text = string.Join(Environment.NewLine, a.Upstreams.ToArray());
                chkAgIgnoreLog.Checked = a.IgnoreQueryLog;
                chkAgIgnoreStats.Checked = a.IgnoreStatistics;
            }
            else
            {
                txtAgName.Text = niceName.Length > 0 ? niceName : C.Mac;
                List<string> ids = AdGuardSync.DefaultIds(C);
                if (ids.Count == 0 && C.Ip.Length > 0) ids.Add(C.Ip);
                txtAgIds.Text = string.Join(Environment.NewLine, ids.ToArray());
                chkAgGlobal.Checked = true;
                chkAgFiltering.Checked = true;
                chkAgSafeBrowsing.Checked = true;
                chkAgParental.Checked = false;
                chkAgSafeSearch.Checked = false;
                chkAgGlobalServices.Checked = true;
            }
        }
        catch (Exception ex)
        {
            Notify("AdGuard : " + ex.Message, true);
        }
    }

    void Done(string message, string tab)
    {
        AppCache.Invalidate("hn:snapshot");
        Flash(message);
        Response.Redirect("Client.aspx?mac=" + U(CurrentMac) + "&tab=" + tab, false);
        Context.ApplicationInstance.CompleteRequest();
    }

    ClientInfo CollectInfo()
    {
        return new ClientInfo
        {
            Mac = CurrentMac,
            FriendlyName = txtName.Text.Trim(),
            Owner = txtOwner.Text.Trim(),
            Category = ddlCategory.SelectedValue,
            Location = txtLocation.Text.Trim(),
            Notes = txtNotes.Text.Trim(),
            Approved = chkApproved.Checked
        };
    }

    protected void Save_Click(object sender, EventArgs e)
    {
        if (isNew)
        {
            string mac = NetTools.NormalizeMac(txtMac.Text);
            if (mac.Length == 0) { Notify("Adresse MAC invalide (format attendu AA:BB:CC:DD:EE:FF)", true); return; }
            CurrentMac = mac;
        }
        ClientInfo info = CollectInfo();
        if (!Act(delegate { ClientStore.Upsert(info); }, null)) return;
        string message = "Fiche enregistrée";
        if (pnlAg.Visible || isNew)
        {
            if (C.Mac.Length == 0) C.Mac = CurrentMac;
            try
            {
                string sync = AdGuardSync.Apply(C, info);
                if (sync != null) message += ". " + char.ToUpper(sync[0]) + sync.Substring(1);
            }
            catch (Exception ex)
            {
                message += ". AdGuard non mis à jour : " + ex.Message;
            }
        }
        Done(message, "general");
    }

    protected void Merge_Click(object sender, EventArgs e)
    {
        string other = ddlMerge.SelectedValue;
        if (string.IsNullOrEmpty(other)) { Notify("Choisis l'appareil à rattacher", true); return; }
        if (Act(delegate { ClientStore.Merge(CurrentMac, other); }, null))
            Done("Appareil " + other + " rattaché à cette fiche", "general");
    }

    protected void Approve_Click(object sender, EventArgs e)
    {
        ClientInfo info = C.Info ?? new ClientInfo { Mac = CurrentMac };
        info.Approved = true;
        if (Act(delegate { ClientStore.Upsert(info); }, null)) Done("Appareil validé", hfTab.Value);
    }

    protected void Forget_Click(object sender, EventArgs e)
    {
        if (Act(delegate { ClientStore.Delete(CurrentMac); }, null))
        {
            AppCache.Invalidate("hn:snapshot");
            Flash("Fiche supprimée de l'inventaire");
            Response.Redirect("Clients.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }

    protected void Ping_Click(object sender, EventArgs e)
    {
        string result = NetTools.PingSummary(C.Ip, 4);
        Notify(result, result.StartsWith("Pas de"));
    }

    protected void Wake_Click(object sender, EventArgs e)
    {
        Act(delegate { NetTools.WakeOnLan(C.Mac); }, "Paquet Wake-on-LAN envoyé à " + C.Mac + " (diffusion " + AppConfig.WolBroadcast + ")");
    }

    protected void SuggestIp_Click(object sender, EventArgs e)
    {
        Act(delegate
        {
            string scope = DhcpService.FindScopeFor(C.Ip.Length > 0 ? C.Ip : txtResIp.Text);
            if (scope == null) scope = DhcpService.GetScopes().Select(s => s.ScopeId).FirstOrDefault();
            if (scope == null) throw new InvalidOperationException("Aucune étendue DHCP");
            string ip = DhcpService.SuggestFreeIp(scope);
            if (ip.Length == 0) throw new InvalidOperationException("Aucune adresse libre dans l'étendue " + scope);
            txtResIp.Text = ip;
        }, "Adresse libre proposée par le serveur DHCP");
    }

    protected void SaveReservation_Click(object sender, EventArgs e)
    {
        string ip = txtResIp.Text.Trim();
        if (Act(delegate { DhcpService.SaveReservation(ip, C.Mac, txtResName.Text.Trim(), txtResDesc.Text.Trim()); }, null))
            Done("Réservation DHCP enregistrée : " + ip + (C.Ip.Length > 0 && C.Ip != ip ? " (l'appareil la prendra à son prochain renouvellement de bail)" : ""), "dhcp");
    }

    protected void DeleteReservation_Click(object sender, EventArgs e)
    {
        if (Act(delegate { DhcpService.RemoveReservation(C.Mac); }, null)) Done("Réservation supprimée", "dhcp");
    }

    protected void DeleteLease_Click(object sender, EventArgs e)
    {
        if (C.Lease == null) return;
        if (Act(delegate { DhcpService.RemoveLease(C.Lease.IPAddress); }, null)) Done("Bail supprimé", "dhcp");
    }

    List<string> Checked(CheckBoxList list)
    {
        List<string> r = new List<string>();
        for (int i = 0; i < list.Items.Count; i++)
            if (Request.Form[list.UniqueID + "$" + i] != null) r.Add(list.Items[i].Value);
        return r;
    }

    static List<string> Lines(string text)
    {
        return (text ?? "").Split(new[] { '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim()).Where(s => s.Length > 0).Distinct().ToList();
    }

    protected void AgSave_Click(object sender, EventArgs e)
    {
        AgClient a = C.AdGuard ?? new AgClient();
        string original = C.AdGuard != null ? C.AdGuard.Name : null;
        a.Name = txtAgName.Text.Trim();
        a.Ids = Lines(txtAgIds.Text);
        a.Tags = Checked(cblTags);
        a.UseGlobalSettings = chkAgGlobal.Checked;
        a.FilteringEnabled = chkAgFiltering.Checked;
        a.SafeBrowsingEnabled = chkAgSafeBrowsing.Checked;
        a.ParentalEnabled = chkAgParental.Checked;
        a.SafeSearchEnabled = chkAgSafeSearch.Checked;
        a.UseGlobalBlockedServices = chkAgGlobalServices.Checked;
        a.BlockedServices = Checked(cblServices);
        a.Upstreams = Lines(txtAgUpstreams.Text);
        a.IgnoreQueryLog = chkAgIgnoreLog.Checked;
        a.IgnoreStatistics = chkAgIgnoreStats.Checked;
        if (a.Name.Length == 0) { Notify("Le nom du client AdGuard est obligatoire", true); return; }
        if (a.Ids.Count == 0) { Notify("Indique au moins un identifiant (adresse IP de l'appareil)", true); return; }
        if (Act(delegate { AdGuardService.SaveClient(original, a); }, null)) Done("Client AdGuard « " + a.Name + " » enregistré", "adguard");
    }

    protected void AgDelete_Click(object sender, EventArgs e)
    {
        if (C.AdGuard == null) return;
        if (Act(delegate { AdGuardService.DeleteClient(C.AdGuard.Name); }, null)) Done("Client AdGuard supprimé", "adguard");
    }

    IEnumerable<string> DnsIds()
    {
        List<string> ids = new List<string>();
        if (C.Ip.Length > 0) ids.Add(C.Ip);
        if (C.AdGuard != null) ids.AddRange(C.AdGuard.Ids.Where(NetTools.IsIPv4));
        return ids.Distinct();
    }

    protected void DnsBlock_Click(object sender, EventArgs e)
    {
        if (!DnsIds().Any()) { Notify("Aucune adresse IP connue pour bloquer cet appareil", true); return; }
        if (Act(delegate { AdGuardService.SetDnsBlocked(DnsIds(), true); }, null)) Done("DNS bloqué pour cet appareil", "adguard");
    }

    protected void DnsUnblock_Click(object sender, EventArgs e)
    {
        if (Act(delegate { AdGuardService.SetDnsBlocked(DnsIds(), false); }, null)) Done("DNS rétabli pour cet appareil", "adguard");
    }

    protected void LbRename_Click(object sender, EventArgs e)
    {
        if (C.Livebox == null) return;
        string name = txtLbName.Text.Trim();
        if (name.Length == 0) { Notify("Nom vide", true); return; }
        if (Act(delegate { LiveboxService.Rename(C.Livebox.Key, name); }, null)) Done("Appareil renommé sur la Livebox", "livebox");
    }

    protected void InetBlock_Click(object sender, EventArgs e)
    {
        if (Act(delegate { LiveboxService.SetInternetAccess(C.Mac, false); }, null)) Done("Accès Internet coupé via la Livebox", "livebox");
    }

    protected void InetAllow_Click(object sender, EventArgs e)
    {
        if (Act(delegate { LiveboxService.SetInternetAccess(C.Mac, true); }, null)) Done("Accès Internet autorisé via la Livebox", "livebox");
    }
}
