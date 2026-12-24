using System;
using System.Drawing;
using System.IO;
internal static class CardCheck {
    internal static int Run() {
        var key=Guid.NewGuid().ToString();
        string value="inner:card\n"+key+"\nmessage\nАлексей Волков\nФайл · Проект.pdf\n";
        var paper=Color.FromArgb(35,36,40);
        using (var icon=Icon.ExtractAssociatedIcon(System.Windows.Forms.Application.ExecutablePath)) {
            if(DesktopCard.Parse(value+"invalid",paper,Color.White,icon,true,96)!=null ||
               DesktopCard.Parse(value.Replace(key,"bad"),paper,Color.White,icon,true,96)!=null ||
               DesktopCard.Parse(value.Replace("Файл","bad\nname"),paper,Color.White,icon,true,96)!=null)return 1;
            string call="inner:card\n"+key+"\ncall\n\nIncoming\n";
            using(var first=DesktopCard.Parse(call,paper,Color.White,icon,true,96))
            using(var late=DesktopCard.Parse(call.Replace("\n\nIncoming","\nCaller\nIncoming"),paper,Color.White,icon,true,96))
            using(var other=DesktopCard.Parse(call.Replace(key,Guid.NewGuid().ToString()),paper,Color.White,icon,true,96))
            using(var text=DesktopCard.Parse(value,paper,Color.White,icon,true,96)) {
                if(first.RefreshCaller(other)||first.RefreshCaller(text)||!first.RefreshCaller(late)||
                   !first.AccessibleName.Contains("Caller"))return 3;
                first.Dispose();
                if(first.RefreshCaller(late))return 4;
            }
            foreach (string kind in new [] { "device.approval", "retention.request" }) {
                string request = "inner:card\n"+key+"\n"+kind+"\n\nRequest\n";
                using (var card = DesktopCard.Parse(request,paper,Color.White,icon,false,96)) {
                    if (card == null || card.Key != key) return 1;
                }
                if (DesktopCard.Parse(value.Replace("message",kind),paper,Color.White,icon,false,96)!=null) return 1;
            }
            string preview=Environment.GetEnvironmentVariable("IC_PREVIEW");
            if(preview!=null && File.Exists(Path.Combine(preview,"test-avatar.png")))
                value=value.Replace("Алексей Волков","Inner Bot")+Convert.ToBase64String(File.ReadAllBytes(Path.Combine(preview,"test-avatar.png")));
            foreach(int dpi in new[]{96,144,192})
            using(var card=DesktopCard.Parse(value,paper,Color.White,icon,true,dpi)) {
                if(card==null || card.Key!=key || card.Width!=354*dpi/96)return 2;
                using(var bitmap=new Bitmap(card.Width,card.Height)){
                    card.DrawToBitmap(bitmap,card.ClientRectangle);
                    string dest=Environment.GetEnvironmentVariable("IC_PREVIEW");
                    if(dest!=null && dpi==144)bitmap.Save(Path.Combine(dest,"windows-card.png"),System.Drawing.Imaging.ImageFormat.Png);
                }
            }
        }
        return 0;
    }
}
