using System;
using System.Collections.Generic;
using System.Linq;

public partial class DhcpPage : BasePage
{
    protected List<DhcpScope> Scopes = new List<DhcpScope>();
    protected List<DhcpLease> Leases = new List<DhcpLease>();
    protected List<DhcpReservation> Reservations = new List<DhcpReservation>();
    protected string Scope = "";
    protected string Error;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!AppConfig.DhcpEnabled) { Error = "Le module DHCP est désactivé dans Web.config"; return; }

        if (IsPostBack)
        {
            string del = Request.Form["delres"];
            string mk = Request.Form["mkres"];
            if (!string.IsNullOrEmpty(del))
                Act(delegate { DhcpService.RemoveReservation(del); }, "Réservation supprimée");
            if (!string.IsNullOrEmpty(mk))
            {
                string[] p = mk.Split('|');
                string host = p.Length > 2 ? p[2].Split('.')[0] : "";
                Act(delegate { DhcpService.SaveReservation(p[1], p[0], host, "Créée par HomeNet Manager"); }, "Bail " + p[1] + " transformé en réservation");
            }
        }

        try
        {
            Scopes = DhcpService.GetScopes();
            Scope = Q("scope");
            if (Scope.Length == 0 && Scopes.Count > 0) Scope = Scopes[0].ScopeId;
            Leases = DhcpService.GetLeases().Where(l => l.ScopeId == Scope).OrderBy(l => NetTools.IpKey(l.IPAddress)).ToList();
            Reservations = DhcpService.GetReservations().Where(r => r.ScopeId == Scope).OrderBy(r => NetTools.IpKey(r.IPAddress)).ToList();
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }
}
