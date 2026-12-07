using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

[Serializable]
public class ClientInfo
{
    public string Mac { get; set; }
    public string FriendlyName { get; set; }
    public string Owner { get; set; }
    public string Category { get; set; }
    public string Location { get; set; }
    public string Notes { get; set; }
    public bool Approved { get; set; }
    public DateTime FirstSeen { get; set; }
    public DateTime LastSeen { get; set; }
    public string LastIp { get; set; }
}

[XmlRoot("Inventaire")]
public class ClientInventory
{
    [XmlElement("Appareil")]
    public List<ClientInfo> Items { get; set; }
    public ClientInventory() { Items = new List<ClientInfo>(); }
}

public static class ClientStore
{
    static readonly object Sync = new object();
    static ClientInventory cache;

    public static readonly string[] Categories =
    {
        "", "Ordinateur", "Portable", "Smartphone", "Tablette", "TV / Multimédia", "Console",
        "Serveur", "NAS", "Imprimante", "Réseau", "Domotique / IoT", "Caméra", "Autre"
    };

    static ClientInventory Load()
    {
        if (cache != null) return cache;
        string path = AppConfig.DataFile;
        if (!File.Exists(path)) { cache = new ClientInventory(); return cache; }
        XmlSerializer ser = new XmlSerializer(typeof(ClientInventory));
        using (FileStream fs = File.OpenRead(path)) cache = (ClientInventory)ser.Deserialize(fs);
        return cache;
    }

    static void Save()
    {
        string path = AppConfig.DataFile;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp = path + ".tmp";
        XmlSerializer ser = new XmlSerializer(typeof(ClientInventory));
        using (FileStream fs = File.Create(tmp)) ser.Serialize(fs, cache);
        if (File.Exists(path)) File.Replace(tmp, path, path + ".bak");
        else File.Move(tmp, path);
    }

    public static List<ClientInfo> All()
    {
        lock (Sync) return Load().Items.ToList();
    }

    public static ClientInfo Find(string mac)
    {
        string m = NetTools.NormalizeMac(mac);
        lock (Sync) return Load().Items.FirstOrDefault(i => i.Mac == m);
    }

    public static void Upsert(ClientInfo info)
    {
        info.Mac = NetTools.NormalizeMac(info.Mac);
        if (info.Mac.Length == 0) throw new ArgumentException("Adresse MAC invalide");
        lock (Sync)
        {
            ClientInventory inv = Load();
            ClientInfo existing = inv.Items.FirstOrDefault(i => i.Mac == info.Mac);
            if (existing == null)
            {
                if (info.FirstSeen == DateTime.MinValue) info.FirstSeen = DateTime.Now;
                inv.Items.Add(info);
            }
            else
            {
                existing.FriendlyName = info.FriendlyName;
                existing.Owner = info.Owner;
                existing.Category = info.Category;
                existing.Location = info.Location;
                existing.Notes = info.Notes;
                existing.Approved = info.Approved;
            }
            Save();
        }
    }

    public static void Delete(string mac)
    {
        string m = NetTools.NormalizeMac(mac);
        lock (Sync)
        {
            Load().Items.RemoveAll(i => i.Mac == m);
            Save();
        }
    }

    public static void Touch(IEnumerable<NetworkClient> seen)
    {
        lock (Sync)
        {
            ClientInventory inv = Load();
            bool changed = false;
            DateTime now = DateTime.Now;
            foreach (NetworkClient c in seen)
            {
                if (c.Mac.Length == 0 || !c.Online) continue;
                ClientInfo i = inv.Items.FirstOrDefault(x => x.Mac == c.Mac);
                if (i == null)
                {
                    inv.Items.Add(new ClientInfo { Mac = c.Mac, FirstSeen = now, LastSeen = now, LastIp = c.Ip, Approved = false });
                    changed = true;
                }
                else if ((now - i.LastSeen).TotalMinutes > 5 || i.LastIp != c.Ip)
                {
                    i.LastSeen = now;
                    i.LastIp = c.Ip;
                    changed = true;
                }
            }
            if (changed) Save();
        }
    }
}
