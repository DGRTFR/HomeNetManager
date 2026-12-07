using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;

public class HttpException2 : Exception
{
    public int Status { get; private set; }
    public HttpException2(int status, string message) : base(message) { Status = status; }
}

public static class Http
{
    public static string Send(string method, string url, string body, string contentType,
        IDictionary<string, string> headers, CookieContainer cookies)
    {
        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
        req.Method = method;
        req.Timeout = AppConfig.HttpTimeoutMs;
        req.ReadWriteTimeout = AppConfig.HttpTimeoutMs;
        req.Accept = "application/json, text/plain, */*";
        req.UserAgent = "HomeNetManager/1.0";
        req.KeepAlive = false;
        if (cookies != null) req.CookieContainer = cookies;
        if (headers != null)
        {
            foreach (KeyValuePair<string, string> h in headers)
            {
                if (h.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase)) req.Headers[HttpRequestHeader.Authorization] = h.Value;
                else req.Headers[h.Key] = h.Value;
            }
        }
        if (body != null)
        {
            byte[] data = Encoding.UTF8.GetBytes(body);
            req.ContentType = contentType ?? "application/json";
            req.ContentLength = data.Length;
            using (Stream s = req.GetRequestStream()) s.Write(data, 0, data.Length);
        }
        try
        {
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                return r.ReadToEnd();
            }
        }
        catch (WebException ex)
        {
            HttpWebResponse resp = ex.Response as HttpWebResponse;
            if (resp == null) throw new HttpException2(0, ex.Message);
            string text = "";
            try
            {
                using (StreamReader r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) text = r.ReadToEnd();
            }
            catch { }
            int code = (int)resp.StatusCode;
            resp.Close();
            throw new HttpException2(code, "HTTP " + code + " " + url + (text.Length > 0 ? " : " + Truncate(text.Trim(), 300) : ""));
        }
    }

    public static string BasicAuth(string user, string password)
    {
        return "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(user + ":" + password));
    }

    static string Truncate(string s, int max)
    {
        return s.Length <= max ? s : s.Substring(0, max) + "…";
    }
}
