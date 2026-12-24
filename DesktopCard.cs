using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class InnerWindow {
    readonly List<DesktopCard> cards = new List<DesktopCard>();
    [DllImport("shell32.dll")]
    static extern int SHQueryUserNotificationState(out int state);

    void ClearCards() {
        foreach (var item in cards.ToArray()) item.Close();
    }
    void ArrangeCards() {
        var area = Screen.FromControl(this).WorkingArea;
        int bottom = area.Bottom;
        foreach (var item in cards) {
            item.Location = new Point(area.Right - item.Width - item.Margin.Left, bottom - item.Height - item.Margin.Top);
            bottom = item.Top;
        }
    }
    bool DesktopMessage(string message) {
        if (message == "inner:off") { ClearCards(); return true; }
        if (message.StartsWith("inner:hide:",StringComparison.Ordinal)) {
            var match = cards.Find(c => c.Key == message.Substring(11));
            if (match != null) match.Close();
            return true;
        }
        bool refresh = message.StartsWith("inner:refresh\n",StringComparison.Ordinal);
        if (refresh) message = "inner:card" + message.Substring("inner:refresh".Length);
        else if (!message.StartsWith("inner:card\n",StringComparison.Ordinal)) return false;
        int state;
        if (SHQueryUserNotificationState(out state) != 0 || state != 5) return true;
        var item = DesktopCard.Parse(message, header.BackColor,header.ForeColor,Icon,ru,DeviceDpi);
        if (item == null) return true;
        if (refresh) {
            using (item) {
                var existing = cards.Find(c => c.Key == item.Key);
                if (existing != null) existing.RefreshCaller(item);
            }
            return true;
        }
        var owner = web;
        item.OpenChat = delegate {
            if (web == null || web != owner || web.CoreWebView2 == null || IsDisposed) return;
            RestoreWindow();
            web.CoreWebView2.PostWebMessageAsString("inner:open:" + item.Key);
        };
        item.FormClosed += delegate { cards.Remove(item); ArrangeCards(); };
        if (cards.Count >= 3) cards[cards.Count-1].Close();
        cards.Insert(0,item);
        ArrangeCards();
        item.Show();
        return true;
    }
}

internal sealed class DesktopCard : Form {
    internal readonly string Key;
    internal Action OpenChat;
    readonly Timer expiry = new Timer { Interval=8000 };
    readonly string body, stamp, kind;
    string title;
    readonly Icon mark;
    Bitmap avatar;
    internal bool RefreshCaller(DesktopCard source) {
        if (IsDisposed || kind!="call" || source.kind!=kind || Key!=source.Key) return false;
        title=source.title;
        if (source.avatar!=null) {
            if (avatar!=null) avatar.Dispose();
            avatar=source.avatar;
            source.avatar=null;
        }
        AccessibleName="Inner Circle · "+title+" · "+body;
        Invalidate();
        return true;
    }
    readonly int dpi;
    readonly Button dismiss;
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; }
    }

    internal static DesktopCard Parse(string value,Color paper,Color ink,Icon icon,bool ru,int dpi) {
        if (value == null || value.Length>55000) return null;
        string[] fields=value.Split('\n');
        Guid id;
        if (fields.Length!=6 || fields[0]!="inner:card" || !Guid.TryParseExact(fields[1],"D",out id)
            || fields[3].Length>120 || fields[4].Length>280
            || fields[4].Length==0 || fields[5].Length>54000) return null;
        bool service = fields[2]=="device.approval" || fields[2]=="retention.request";
        if (service ? fields[3].Length!=0 || fields[5].Length!=0
                    : fields[2]!="message" && fields[2]!="call") return null;
        foreach (char ch in fields[3]+fields[4])
            if (Char.IsControl(ch) || Char.GetUnicodeCategory(ch)==UnicodeCategory.Format && ch!='\u200d') return null;
        Bitmap photo=null;
        if (fields[5].Length>0 && fields[3].Length>0) {
            try {
                byte[] bytes=Convert.FromBase64String(fields[5]);
                if (bytes.Length<32 || BitConverter.ToUInt64(bytes,0)!=0x0a1a0a0d474e5089UL ||
                    BitConverter.ToUInt32(bytes,16)!=0x60000000 || BitConverter.ToUInt32(bytes,20)!=0x60000000) return null;
                using (var stream=new MemoryStream(bytes))
                using (var image=Image.FromStream(stream,false,true)) photo=new Bitmap(image);
            } catch (Exception) { return null; }
        }
        return new DesktopCard(fields,photo,paper,ink,icon,ru,dpi);
    }
    int Px(int n) { return (int)Math.Round(n*dpi/96.0); }
    DesktopCard(string[] fields,Bitmap image,Color paper,Color ink,Icon icon,bool ru,int resolution) {
        dpi=resolution;
        avatar=image; mark=icon; Key=fields[1]; kind=fields[2];
        title=fields[3].Length==0?"Inner Circle":fields[3]; body=fields[4];
        stamp=DateTime.Now.ToString("HH:mm");
        FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual;
        AutoScaleMode=AutoScaleMode.None; ShowInTaskbar=false; TopMost=true; DoubleBuffered=true;
        BackColor=paper; ForeColor=ink; Cursor=Cursors.Hand; Margin=new Padding(Px(12));
        ClientSize=new Size(Px(354),Px(112));
        AccessibleName="Inner Circle · "+title+" · "+body;
        dismiss=new Button { Text="×", FlatStyle=FlatStyle.Flat, ForeColor=ink, BackColor=paper,
            AccessibleName=Feedback.CloseAlert(ru), Bounds=new Rectangle(Px(317),Px(5),Px(32),Px(32)),
            Font=new Font("Segoe UI",Px(19),FontStyle.Regular,GraphicsUnit.Pixel) };
        dismiss.FlatAppearance.BorderSize=0;
        dismiss.Click+=delegate {Close();};
        Controls.Add(dismiss);
        expiry.Tick+=delegate {Close();};
        Shown+=delegate {expiry.Start();};
        Click+=delegate {Close(); if(OpenChat!=null)OpenChat();};
        using(var path=new GraphicsPath()){
            int r=Px(26);
            path.AddArc(0,0,r,r,180,90);path.AddArc(Width-r,0,r,r,270,90);
            path.AddArc(Width-r,Height-r,r,r,0,90);path.AddArc(0,Height-r,r,r,90,90);
            path.CloseFigure();Region=new Region(path);
        }
    }
    void Line(Graphics g,string value,int x,int y,int w,int h,int size,FontStyle style,Color color,bool wrap) {
        using(var font=new Font("Segoe UI",Px(size),style,GraphicsUnit.Pixel))
            TextRenderer.DrawText(g,value,font,new Rectangle(Px(x),Px(y),Px(w),Px(h)),color,
                TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis|
                (wrap?TextFormatFlags.WordBreak:TextFormatFlags.SingleLine));
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        Color quiet=Color.FromArgb((ForeColor.R*3+BackColor.R)/4,(ForeColor.G*3+BackColor.G)/4,(ForeColor.B*3+BackColor.B)/4);
        var rect=new Rectangle(Px(15),Px(30),Px(52),Px(52));
        if(avatar!=null) {
            using(var path=new GraphicsPath()){
                path.AddEllipse(rect);g.SetClip(path);g.DrawImage(avatar,rect);g.ResetClip();
            }
        } else if(title=="Inner Circle") g.DrawIcon(mark,rect);
        else {
            using(var fill=new SolidBrush(Color.FromArgb(73,83,151)))g.FillEllipse(fill,rect);
            using(var font=new Font("Segoe UI",Px(22),FontStyle.Bold,GraphicsUnit.Pixel))
                TextRenderer.DrawText(g,StringInfo.GetNextTextElement(title).ToUpperInvariant(),font,rect,Color.White,
                    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        }
        g.DrawIcon(mark,new Rectangle(Px(82),Px(13),Px(16),Px(16)));
        Line(g,"Inner Circle",104,12,135,20,12,FontStyle.Regular,quiet,false);
        Line(g,stamp,267,12,47,20,12,FontStyle.Regular,quiet,false);
        Line(g,title,82,34,251,24,16,FontStyle.Bold,ForeColor,false);
        Line(g,body,82,60,253,41,14,FontStyle.Regular,quiet,true);
    }
    protected override void Dispose(bool disposing) {
        if(disposing){expiry.Dispose();if(avatar!=null)avatar.Dispose();}
        base.Dispose(disposing);
    }
}
