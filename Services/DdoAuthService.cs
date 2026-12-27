using System.Net.Http;
using System.Text;
using System.Xml.Linq;

namespace DdoLauncher.Services;

public class DdoAuthService
{
    private readonly HttpClient _http = new();

    public async Task<AuthResult?> LoginAsync(string username, string password)
    {
        string soapEnvelope = $@"<?xml version=""1.0"" encoding=""utf-8""?>
<soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/""
               xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
               xmlns:xsd=""http://www.w3.org/2001/XMLSchema"">
  <soap:Body>
    <LoginAccount xmlns=""http://www.turbine.com/SE/GLS"">
      <username>{EscapeXml(username)}</username>
      <password>{EscapeXml(password)}</password>
      <additionalInfo>string</additionalInfo>
    </LoginAccount>
  </soap:Body>
</soap:Envelope>";

        var content = new StringContent(soapEnvelope, Encoding.UTF8, "text/xml");
        content.Headers.Clear();
        content.Headers.Add("Content-Type", "text/xml; charset=utf-8");
        content.Headers.Add("SOAPAction", "http://www.turbine.com/SE/GLS/LoginAccount");

        string authUrl = "https://gls-auth.ddo.com/GLS.AuthServer/Service.asmx";

        try
        {
            var response = await _http.PostAsync(authUrl, content);
            string responseXml = await response.Content.ReadAsStringAsync();
            return ParseAuthResponse(responseXml);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"GLS auth failed: {ex.Message}");
            return null;
        }
    }

    private static AuthResult? ParseAuthResponse(string xml)
    {
        try
        {
            var doc = XDocument.Parse(xml);
            XNamespace ns = "http://www.turbine.com/SE/GLS";

            var ticket = doc.Descendants(ns + "Ticket").FirstOrDefault()?.Value
                      ?? doc.Descendants("Ticket").FirstOrDefault()?.Value;

            var subscriptions = doc.Descendants(ns + "GameSubscription")
                             ?? doc.Descendants("GameSubscription");

            string? subName = null;
            foreach (var sub in subscriptions)
            {
                var name = sub.Descendants(ns + "Name").FirstOrDefault()?.Value
                        ?? sub.Descendants("Name").FirstOrDefault()?.Value;
                if (!string.IsNullOrEmpty(name))
                {
                    subName = name;
                    break;
                }
            }

            return string.IsNullOrEmpty(ticket) ? null : new AuthResult
            {
                Ticket = ticket,
                SubscriptionName = subName ?? ""
            };
        }
        catch
        {
            return null;
        }
    }

    public async Task<ServerInfoResult?> GetServerInfoAsync(string serverName)
    {
        try
        {
            string dcUrl = "http://gls.ddo.com/GLS.DataCenterServer/Service.asmx";
            string soap = $@"<?xml version=""1.0"" encoding=""utf-8""?>
<soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/""
               xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
               xmlns:xsd=""http://www.w3.org/2001/XMLSchema"">
  <soap:Body>
    <GetWorldStatus xmlns=""http://www.turbine.com/SE/GLS"">
      <worldName>{EscapeXml(serverName)}</worldName>
    </GetWorldStatus>
  </soap:Body>
</soap:Envelope>";

            var content = new StringContent(soap, Encoding.UTF8, "text/xml");
            content.Headers.Clear();
            content.Headers.Add("Content-Type", "text/xml; charset=utf-8");
            content.Headers.Add("SOAPAction", "http://www.turbine.com/SE/GLS/GetWorldStatus");

            var response = await _http.PostAsync(dcUrl, content);
            string xml = await response.Content.ReadAsStringAsync();
            var doc = XDocument.Parse(xml);
            XNamespace ns = "http://www.turbine.com/SE/GLS";

            var loginServer = doc.Descendants(ns + "LoginServer").FirstOrDefault()?.Value
                           ?? doc.Descendants("LoginServer").FirstOrDefault()?.Value;

            var chatServer = doc.Descendants(ns + "ChatServer").FirstOrDefault()?.Value
                          ?? doc.Descendants("ChatServer").FirstOrDefault()?.Value;

            var statusUrl = doc.Descendants(ns + "StatusServer").FirstOrDefault()?.Value
                         ?? doc.Descendants("StatusServer").FirstOrDefault()?.Value;

            if (string.IsNullOrEmpty(loginServer))
            {
                var statusDoc = await GetServerStatusXmlAsync(serverName);
                if (statusDoc != null)
                {
                    loginServer = statusDoc.Item1;
                    chatServer = statusDoc.Item2;
                }
            }

            if (string.IsNullOrEmpty(loginServer))
                return null;

            return new ServerInfoResult
            {
                LoginServer = loginServer,
                ChatServer = chatServer ?? ""
            };
        }
        catch
        {
            return null;
        }
    }

    private async Task<Tuple<string, string>?> GetServerStatusXmlAsync(string serverName)
    {
        try
        {
            string url = $"http://gls.ddo.com/GLS.DataCenterServer/StatusServer.aspx?world={Uri.EscapeDataString(serverName)}";
            var response = await _http.GetStringAsync(url);
            var doc = XDocument.Parse(response);
            var loginServer = doc.Descendants("loginServer").FirstOrDefault()?.Value;
            var chatServer = doc.Descendants("chatServer").FirstOrDefault()?.Value;
            if (loginServer != null)
                return Tuple.Create(loginServer, chatServer ?? "");
        }
        catch { }
        return null;
    }

    private static string EscapeXml(string s) =>
        System.Security.SecurityElement.Escape(s) ?? s;
}

public class AuthResult
{
    public string Ticket { get; set; } = "";
    public string SubscriptionName { get; set; } = "";
}

public class ServerInfoResult
{
    public string LoginServer { get; set; } = "";
    public string ChatServer { get; set; } = "";
}
