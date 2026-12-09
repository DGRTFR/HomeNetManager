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
    [XmlArray("Aliases")]
    [XmlArrayItem("Mac")]
    public List<string> Aliases { get; set; }

    public ClientInfo() { Aliases = new List<string>(); }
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

    public static ClientInfo OwnerOf(string mac)
    {
        string m = NetTools.NormalizeMac(mac);
        lock (Sync) return Load().Items.FirstOrDefault(i => i.Aliases != null && i.Aliases.Contains(m));
    }

    public static void Merge(string primaryMac, string otherMac)
    {
        string p = NetTools.NormalizeMac(primaryMac);
        string o = NetTools.NormalizeMac(otherMac);
        if (p.Length == 0 || o.Length == 0 || p == o) throw new ArgumentException("Choisis deux appareils différents");
        lock (Sync)
        {
            ClientInventory inv = Load();
            ClientInfo primary = inv.Items.FirstOrDefault(i => i.Mac == p);
            if (primary == null)
            {
                primary = new ClientInfo { Mac = p, FirstSeen = DateTime.Now };
                inv.Items.Add(primary);
            }
            if (primary.Aliases == null) primary.Aliases = new List<string>();
            ClientInfo other = inv.Items.FirstOrDefault(i => i.Mac == o);
            foreach (ClientInfo i in inv.Items.Where(x => x != primary && x.Aliases != null && x.Aliases.Contains(o)).ToList())
                i.Aliases.Remove(o);
            if (!primary.Aliases.Contains(o)) primary.Aliases.Add(o);
            if (other != null)
            {
                foreach (string a in other.Aliases ?? new List<string>())
                    if (a != p && !primary.Aliases.Contains(a)) primary.Aliases.Add(a);
                if (string.IsNullOrEmpty(primary.FriendlyName)) primary.FriendlyName = other.FriendlyName;
                if (string.IsNullOrEmpty(primary.Owner)) primary.Owner = other.Owner;
                if (string.IsNullOrEmpty(primary.Category)) primary.Category = other.Category;
                if (string.IsNullOrEmpty(primary.Location)) primary.Location = other.Location;
                if (!string.IsNullOrEmpty(other.Notes) && (primary.Notes ?? "").IndexOf(other.Notes, StringComparison.Ordinal) < 0)
                    primary.Notes = string.IsNullOrEmpty(primary.Notes) ? other.Notes : primary.Notes + Environment.NewLine + other.Notes;
                primary.Approved = primary.Approved || other.Approved;
                if (other.FirstSeen > DateTime.MinValue && (primary.FirstSeen == DateTime.MinValue || other.FirstSeen < primary.FirstSeen)) primary.FirstSeen = other.FirstSeen;
                if (other.LastSeen > primary.LastSeen) primary.LastSeen = other.LastSeen;
                inv.Items.Remove(other);
            }
            primary.Aliases.Remove(p);
            Save();
        }
    }

    public static void Unmerge(string primaryMac, string aliasMac)
    {
        string p = NetTools.NormalizeMac(primaryMac);
        string a = NetTools.NormalizeMac(aliasMac);
        lock (Sync)
        {
            ClientInventory inv = Load();
            ClientInfo primary = inv.Items.FirstOrDefault(i => i.Mac == p);
            if (primary == null || primary.Aliases == null || !primary.Aliases.Remove(a)) return;
            if (!inv.Items.Any(i => i.Mac == a))
                inv.Items.Add(new ClientInfo { Mac = a, FirstSeen = DateTime.Now, Approved = primary.Approved });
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
            HashSet<string> aliases = new HashSet<string>(inv.Items.Where(x => x.Aliases != null).SelectMany(x => x.Aliases));
            foreach (NetworkClient c in seen)
            {
                if (c.Mac.Length == 0 || !c.Online || aliases.Contains(c.Mac)) continue;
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
