using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

public partial class ClientsPage : BasePage
{
    protected NetworkSnapshot Snap;
    protected List<KeyValuePair<string, List<NetworkClient>>> Rows = new List<KeyValuePair<string, List<NetworkClient>>>();

    protected void Page_Load(object sender, EventArgs e)
    {
        Snap = ClientAggregator.GetSnapshot();
        Func<IEnumerable<NetworkClient>, List<NetworkClient>> order = list => list
            .Where(c => c.Online || (c.LastSeen.HasValue && c.LastSeen.Value > DateTime.Now.AddDays(-14)) || c.Reservation != null)
            .OrderByDescending(c => c.Online).ThenBy(c => NetTools.IpKey(c.Ip)).ToList();
        Rows.Add(new KeyValuePair<string, List<NetworkClient>>("Filaire", order(Snap.Clients.Where(c => c.Livebox != null && !c.Livebox.Wifi))));
        Rows.Add(new KeyValuePair<string, List<NetworkClient>>("Wi-Fi", order(Snap.Clients.Where(c => c.Livebox != null && c.Livebox.Wifi))));
        Rows.Add(new KeyValuePair<string, List<NetworkClient>>("Autres", order(Snap.Clients.Where(c => c.Livebox == null))));
    }

    protected static string Slug(string s)
    {
        StringBuilder sb = new StringBuilder();
        foreach (char ch in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-');
        }
        return sb.ToString();
    }

    static string Csv(string s)
    {
        s = s ?? "";
        if (s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0) return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }

    protected void SyncNames_Click(object sender, EventArgs e)
    {
        string message = null;
        if (Act(delegate { message = NameSync.PushAll(); }, null))
        {
            Flash(message);
            RedirectTo("Clients.aspx");
        }
    }

    protected void Export_Click(object sender, EventArgs e)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Nom;Catégorie;Propriétaire;Emplacement;IP;MAC;Nom d'hôte;Connexion;En ligne;Validé;Réservation DHCP;Client AdGuard;DNS bloqué;Requêtes DNS;Dernière activité;Notes");
        foreach (NetworkClient c in Snap.Clients)
        {
            sb.AppendLine(string.Join(";", new[]
            {
                Csv(c.DisplayName), Csv(c.Category), Csv(c.Owner), Csv(c.Location), Csv(c.Ip), Csv(c.Mac), Csv(c.HostName),
                Csv(c.Connection), c.Online ? "Oui" : "Non", c.Approved ? "Oui" : "Non",
                Csv(c.Reservation != null ? c.Reservation.IPAddress : ""), Csv(c.AdGuard != null ? c.AdGuard.Name : ""),
                c.DnsBlocked ? "Oui" : "Non", c.DnsQueries.ToString(CultureInfo.InvariantCulture), Csv(Date(c.LastSeen)),
                Csv(c.Info != null ? c.Info.Notes : "")
            }));
        }
        Response.Clear();
        Response.ContentType = "text/csv";
        Response.ContentEncoding = Encoding.UTF8;
        Response.AddHeader("Content-Disposition", "attachment; filename=clients-reseau-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv");
        Response.BinaryWrite(Encoding.UTF8.GetPreamble());
        Response.Write(sb.ToString());
        Response.Flush();
        Response.SuppressContent = true;
        Context.ApplicationInstance.CompleteRequest();
    }
}
