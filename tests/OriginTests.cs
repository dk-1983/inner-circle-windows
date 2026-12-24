using System;
class OriginTests {
    static int index;
    static void Check(bool ok) {
        index++;
        if (!ok) throw new Exception("Origin policy failed at " + index);
    }
    static void Main() {
        string contact = "innercircle://chat.example:8443/contact/anna";
        Check(Origin.Contact(contact));
        foreach (string suffix in new[]{"#key=x", "?contact=bob", "/extra", "'", "\n"}) Check(!Origin.Contact(contact + suffix));
        string origin = Origin.Parse(" HTTPS://INNER.example:443/ ");
        Check(origin == "https://inner.example");
        Check(Origin.Parse("inner.example") == origin);
        Check(Origin.Allows(Origin.Parse("[::1]:8443"), "https://[::1]:8443/"));
        foreach (string value in new[]{"", "http://inner.example","inner.example:0","a:65536",
             "a:","a//","a/a/..","a?","a#pair=x","https://user@a","a%20b","a b","file:///tmp"})
            Check(Origin.Parse(value) == null);
        Check(Origin.Allows(origin, origin + "/#pair=example"));
        foreach (string value in new[]{"http://inner.example","https://user@inner.example",
            origin + ".other.example",origin + ":8080","file:///etc","javascript:void(0)"})
            Check(!Origin.Allows(origin, value));
        Check(Origin.Profile(origin) != Origin.Profile(origin + ":8443"));
        Check(Feedback.Alert("inner:test:en") != null);
        Check(Feedback.Alert("inner:call:ru") != null);
        Check(Feedback.Alert("inner:message:ru") != null);
        Check(Feedback.Alert("inner:message:ru:arbitrary") == null);
        Check(Feedback.Alert(null) == null);
        Console.WriteLine("Origin, alerts and profile checks passed");
    }
}
