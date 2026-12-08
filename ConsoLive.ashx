<%@ WebHandler Language="C#" Class="ConsoLive" %>
using System;
using System.Collections.Generic;
using System.Web;

public class ConsoLive : IHttpHandler
{
    public bool IsReusable { get { return true; } }

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json";
        context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        Dictionary<string, object> r = new Dictionary<string, object>();
        try
        {
            UsageService.EnsureStarted();
            UsageCounters c = UsageService.ReadCounters();
            r["t"] = (long)(c.Time.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
            r["rx"] = c.Rx;
            r["tx"] = c.Tx;
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 502;
            r["error"] = ex.Message;
        }
        context.Response.Write(Json.Write(r));
    }
}
