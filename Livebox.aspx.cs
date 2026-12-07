using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI.WebControls;

public partial class LiveboxPage : BasePage
{
    protected LbInfo Info;
    protected List<LbDevice> Devices = new List<LbDevice>();
    protected NetworkSnapshot Snap;
    protected string Error;

    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (!AppConfig.LiveboxEnabled) { Error = "La Livebox est désactivée dans Web.config"; return; }
        try
        {
            Info = LiveboxService.GetInfo();
            Devices = LiveboxService.GetDevices().OrderByDescending(d => d.Active).ThenBy(d => NetTools.IpKey(d.Ip)).ToList();
            Snap = ClientAggregator.GetSnapshot();
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }

    protected void Wifi_Click(object sender, EventArgs e)
    {
        bool on = ((LinkButton)sender).CommandArgument == "on";
        Act(delegate { LiveboxService.SetWifi(on); }, on ? "Wi-Fi activé" : "Wi-Fi désactivé");
    }

    protected void Guest_Click(object sender, EventArgs e)
    {
        bool on = ((LinkButton)sender).CommandArgument == "on";
        Act(delegate { LiveboxService.SetGuestWifi(on); }, on ? "Wi-Fi invité activé" : "Wi-Fi invité désactivé");
    }

    protected void Reboot_Click(object sender, EventArgs e)
    {
        Act(delegate { LiveboxService.Reboot(); }, "Redémarrage de la Livebox demandé. Patiente 2 à 3 minutes.");
    }
}
