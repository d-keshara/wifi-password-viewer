// Turns a saved Windows profile into what the window shows, and into WiFi QR code text.
using System.Text.RegularExpressions;
using System.Xml;

public class Network
{
    public const string WorkLogin = "Work or university login";

    public string Name = "";
    public string Password = "";
    public string Security = "Open";
    public bool Locked;             // Windows would not give the password without administrator access

    public static Network FromXml(string xml)
    {
        var doc = new XmlDocument();
        doc.XmlResolver = null;
        doc.LoadXml(xml);
        string auth = Read(doc, "authentication");
        var n = new Network();
        n.Name = Read(doc, "SSIDConfig", "SSID", "name");
        n.Locked = Read(doc, "sharedKey", "protected") == "true";
        n.Password = n.Locked ? "" : Read(doc, "sharedKey", "keyMaterial");
        n.Security = Read(doc, "useOneX") == "true" ? WorkLogin
                   : auth.StartsWith("WPA3") ? "WPA3"
                   : auth.StartsWith("WPA2") ? "WPA2"
                   : auth.StartsWith("WPA") ? "WPA"
                   : Read(doc, "encryption") == "WEP" ? "WEP"
                   : "Open";
        return n;
    }

    // Text of the first element found by these names, ignoring the XML namespaces
    static string Read(XmlDocument doc, params string[] path)
    {
        string query = "/";
        foreach (string name in path) query += "/*[local-name()='" + name + "']";
        var node = doc.SelectSingleNode(query);
        return node == null ? "" : node.InnerText;
    }

    // The text a phone camera understands as "join this WiFi", or null if there is none
    public string QrText()
    {
        if (Security == WorkLogin) return null;
        if (Security == "Open") return "WIFI:T:nopass;S:" + Escape(Name) + ";;";
        if (Password == "") return null;
        return "WIFI:T:" + (Security == "WEP" ? "WEP" : "WPA") + ";S:" + Escape(Name) + ";P:" + Escape(Password) + ";;";
    }

    static string Escape(string s) { return Regex.Replace(s, "([\\\\;,:\"])", "\\$1"); }
}
