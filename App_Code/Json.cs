using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;

public static class Json
{
    static JavaScriptSerializer Ser()
    {
        JavaScriptSerializer s = new JavaScriptSerializer();
        s.MaxJsonLength = int.MaxValue;
        s.RecursionLimit = 512;
        return s;
    }

    public static object Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        return Ser().DeserializeObject(json);
    }

    public static string Write(object o)
    {
        return Ser().Serialize(o);
    }

    public static Dictionary<string, object> Obj(object o)
    {
        return o as Dictionary<string, object>;
    }

    public static object[] Arr(object o)
    {
        object[] a = o as object[];
        if (a != null) return a;
        ArrayList l = o as ArrayList;
        if (l != null) return l.ToArray();
        return new object[0];
    }

    public static object Get(object o, string path)
    {
        object cur = o;
        foreach (string part in path.Split('.'))
        {
            Dictionary<string, object> d = cur as Dictionary<string, object>;
            if (d == null) return null;
            if (!d.TryGetValue(part, out cur)) return null;
        }
        return cur;
    }

    public static string Str(object o, string path)
    {
        object v = Get(o, path);
        if (v == null) return "";
        if (v is bool) return (bool)v ? "true" : "false";
        IFormattable f = v as IFormattable;
        if (f != null) return f.ToString(null, CultureInfo.InvariantCulture);
        return v.ToString();
    }

    public static bool Bool(object o, string path)
    {
        object v = Get(o, path);
        if (v is bool) return (bool)v;
        if (v == null) return false;
        string s = v.ToString();
        return s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    public static long Long(object o, string path)
    {
        object v = Get(o, path);
        if (v == null) return 0;
        try { return Convert.ToInt64(v, CultureInfo.InvariantCulture); }
        catch { return 0; }
    }

    public static double Dbl(object o, string path)
    {
        object v = Get(o, path);
        if (v == null) return 0;
        try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); }
        catch { return 0; }
    }

    public static List<string> StrList(object o, string path)
    {
        List<string> r = new List<string>();
        foreach (object x in Arr(Get(o, path))) if (x != null) r.Add(x.ToString());
        return r;
    }
}
