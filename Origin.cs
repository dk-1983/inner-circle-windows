using System;
using System.Security.Cryptography;
using System.Text;

internal static class Origin {
    internal static bool Contact(string link) {
        return !String.IsNullOrEmpty(link) && link.Length <= 350 &&
            System.Text.RegularExpressions.Regex.IsMatch(link, @"\Ainnercircle://[a-z0-9.-]+(:[0-9]{1,5})?/contact/[a-z0-9][a-z0-9_.-]{2,31}\z");
    }
    internal static string Parse(string input) {
        string raw = (input ?? "").Trim();
        if (raw.Length == 0 || raw.Length > 512 || raw.IndexOfAny("\\%?#@".ToCharArray()) >= 0)
            return null;
        foreach (char ch in raw) if (Char.IsWhiteSpace(ch) || Char.IsControl(ch)) return null;
        if (!raw.Contains("://")) raw = "https://" + raw;
        if (!raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return null;
        string host = raw.Substring(8);
        if (host.EndsWith("/")) host = host.Substring(0, host.Length - 1);
        Uri uri;
        if (host.Contains("/") || host.EndsWith(":") || !Uri.TryCreate(raw, UriKind.Absolute, out uri)
            || uri.Port < 1 || uri.HostNameType == UriHostNameType.Basic || uri.Host.Length == 0) return null;
        return uri.GetLeftPart(UriPartial.Authority);
    }

    internal static bool Allows(string origin, string target) {
        Uri uri;
        return Uri.TryCreate(target, UriKind.Absolute, out uri) && uri.Scheme == "https"
            && uri.UserInfo.Length == 0 && uri.GetLeftPart(UriPartial.Authority) == origin;
    }

    internal static string Profile(string origin) {
        using (var hash = SHA256.Create())
            return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(origin))).Replace("-", "");
    }
}
