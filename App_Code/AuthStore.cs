using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Web.Hosting;
using System.Xml.Serialization;

[XmlRoot("Compte")]
public class AuthAccount
{
    public string Utilisateur { get; set; }
    public string Sel { get; set; }
    public string Hash { get; set; }
    public int Iterations { get; set; }
    public DateTime Modifie { get; set; }
}

public static class AuthStore
{
    static readonly object Sync = new object();
    static readonly Dictionary<string, Attempts> Failures = new Dictionary<string, Attempts>();
    const int MaxFailures = 5;
    const int LockMinutes = 10;
    const int DefaultIterations = 120000;

    class Attempts
    {
        public int Count;
        public DateTime LockedUntil;
    }

    static string FilePath
    {
        get { return HostingEnvironment.MapPath("~/App_Data/compte.xml"); }
    }

    static AuthAccount Load()
    {
        string path = FilePath;
        if (!File.Exists(path)) return null;
        XmlSerializer ser = new XmlSerializer(typeof(AuthAccount));
        using (FileStream fs = File.OpenRead(path)) return (AuthAccount)ser.Deserialize(fs);
    }

    static void Save(AuthAccount a)
    {
        string path = FilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp = path + ".tmp";
        XmlSerializer ser = new XmlSerializer(typeof(AuthAccount));
        using (FileStream fs = File.Create(tmp)) ser.Serialize(fs, a);
        if (File.Exists(path)) File.Delete(path);
        File.Move(tmp, path);
    }

    public static bool IsConfigured
    {
        get { lock (Sync) return Load() != null; }
    }

    public static string UserName
    {
        get
        {
            lock (Sync)
            {
                AuthAccount a = Load();
                return a == null ? "" : a.Utilisateur;
            }
        }
    }

    static byte[] Derive(string password, byte[] salt, int iterations)
    {
        using (Rfc2898DeriveBytes kdf = new Rfc2898DeriveBytes(password, salt, iterations))
            return kdf.GetBytes(32);
    }

    static bool SlowEquals(byte[] a, byte[] b)
    {
        int diff = a.Length ^ b.Length;
        for (int i = 0; i < a.Length && i < b.Length; i++) diff |= a[i] ^ b[i];
        return diff == 0;
    }

    public static void Validate(string user, string password, string confirm)
    {
        if (string.IsNullOrWhiteSpace(user)) throw new ArgumentException("Le nom d'utilisateur est obligatoire");
        if (password == null || password.Length < 8) throw new ArgumentException("Le mot de passe doit contenir au moins 8 caractères");
        if (password != confirm) throw new ArgumentException("Les deux mots de passe ne correspondent pas");
    }

    static void Write(string user, string password)
    {
        byte[] salt = new byte[16];
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
        Save(new AuthAccount
        {
            Utilisateur = user.Trim(),
            Sel = Convert.ToBase64String(salt),
            Hash = Convert.ToBase64String(Derive(password, salt, DefaultIterations)),
            Iterations = DefaultIterations,
            Modifie = DateTime.Now
        });
    }

    public static void Create(string user, string password, string confirm)
    {
        Validate(user, password, confirm);
        lock (Sync)
        {
            if (Load() != null) throw new InvalidOperationException("Un compte existe déjà");
            Write(user, password);
        }
    }

    public static void ChangePassword(string current, string password, string confirm)
    {
        lock (Sync)
        {
            AuthAccount a = Load();
            if (a == null || !Check(a, a.Utilisateur, current)) throw new UnauthorizedAccessException("Mot de passe actuel incorrect");
            Validate(a.Utilisateur, password, confirm);
            Write(a.Utilisateur, password);
        }
    }

    static bool Check(AuthAccount a, string user, string password)
    {
        if (a == null || password == null) return false;
        byte[] salt = Convert.FromBase64String(a.Sel);
        byte[] expected = Convert.FromBase64String(a.Hash);
        byte[] actual = Derive(password, salt, a.Iterations > 0 ? a.Iterations : DefaultIterations);
        bool userOk = string.Equals((user ?? "").Trim(), a.Utilisateur, StringComparison.OrdinalIgnoreCase);
        return SlowEquals(expected, actual) & userOk;
    }

    public static string LockMessage(string clientIp)
    {
        lock (Failures)
        {
            Attempts at;
            if (Failures.TryGetValue(clientIp ?? "", out at) && at.LockedUntil > DateTime.UtcNow)
                return "Trop d'essais. Réessaie dans " + Math.Ceiling((at.LockedUntil - DateTime.UtcNow).TotalMinutes) + " min.";
        }
        return null;
    }

    public static bool Verify(string clientIp, string user, string password)
    {
        string key = clientIp ?? "";
        if (LockMessage(key) != null) return false;
        bool ok;
        lock (Sync) ok = Check(Load(), user, password);
        lock (Failures)
        {
            if (ok) { Failures.Remove(key); return true; }
            Attempts at;
            if (!Failures.TryGetValue(key, out at)) { at = new Attempts(); Failures[key] = at; }
            at.Count++;
            if (at.Count >= MaxFailures)
            {
                at.Count = 0;
                at.LockedUntil = DateTime.UtcNow.AddMinutes(LockMinutes);
            }
        }
        return false;
    }
}
