using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class Brand {
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    public static Icon Create(){
        using(var b=new Bitmap(64,64)){
            using(var g=Graphics.FromImage(b)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var bg=new SolidBrush(Color.FromArgb(0,146,112))) g.FillEllipse(bg,1,1,62,62);
                using(var pen=new Pen(Color.White,5)){
                    pen.LineJoin=LineJoin.Round; pen.StartCap=pen.EndCap=LineCap.Round;
                    g.DrawLines(pen,new Point[]{new Point(21,40),new Point(16,40),new Point(16,16),new Point(37,16),new Point(37,20)});
                    g.DrawRectangle(pen,26,26,21,23);
                }
            }
            IntPtr h=b.GetHicon();
            try{return (Icon)Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}
        }
    }
}
class Floating:Form {
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{
        get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
        base.WndProc(ref m);
    }
    public Floating(){
        FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;
        AutoScaleMode=AutoScaleMode.None; StartPosition=FormStartPosition.Manual;
    }
    protected void Display(Rectangle rect){
        Bounds=rect;
        using(var path=new GraphicsPath()){
            int d=Math.Max(8,rect.Height/3);
            path.AddArc(0,0,d,d,180,90);path.AddArc(rect.Width-d,0,d,d,270,90);
            path.AddArc(rect.Width-d,rect.Height-d,d,d,0,90);path.AddArc(0,rect.Height-d,d,d,90,90);
            path.CloseFigure();
            var old=Region;Region=new Region(path);if(old!=null)old.Dispose();
        }
        Show(); Bounds=rect; Invalidate();
    }
    protected static Rectangle Clamp(Rectangle r,Rectangle work){
        r.X=Math.Max(work.Left,Math.Min(r.X,work.Right-r.Width));
        r.Y=Math.Max(work.Top,Math.Min(r.Y,work.Bottom-r.Height));return r;
    }
}
class ActionChip:Floating {
    bool hover;
    public ActionChip(){Cursor=Cursors.Hand;Text="复制文件地址";AccessibleName=Text;}
    public void Place(FileMenu m){
        var work=Screen.FromRectangle(m.Box).WorkingArea;
        float k=Win.GetDpiForWindow(m.Handle)/96f;
        int w=(int)(167*k),h=(int)(40*k);
        var inside=TrayApp.ContentBounds(m.Handle,m.Box);
        var r=new Rectangle(inside.Right+4,m.Copy.Y-h/2,w,h);
        if(r.Right>work.Right)r.X=inside.Left-w-4;
        Display(Clamp(r,work));
    }
    protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(hover?Color.FromArgb(0,120,88):Color.FromArgb(0,143,105));
        int pad=Height/4;
        using(var f=new Font("Microsoft YaHei UI",Height*.34f,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var key=new Font("Segoe UI",Height*.29f,FontStyle.Regular,GraphicsUnit.Pixel)){
            var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine;
            var r=ClientRectangle;r.Inflate(-pad,0);
            TextRenderer.DrawText(e.Graphics,Text,f,r,Color.White,flags|TextFormatFlags.Left);
            TextRenderer.DrawText(e.Graphics,"Ctrl Alt C",key,r,Color.FromArgb(218,255,239),flags|TextFormatFlags.Right);
        }
    }
}
class Hint:Floating {
    Timer hide=new Timer{Interval=2100};
    string message="";
    bool success;
    public Hint(){hide.Tick+=delegate{hide.Stop();Hide();};}
    protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x20;return p;}}
    public void Say(string text,bool ok){
        message=text;success=ok;
        var work=Screen.FromPoint(Cursor.Position).WorkingArea;
        float k=Math.Max(1,Win.GetDpiForWindow(Win.GetForegroundWindow())/96f);
        int w=Math.Min(work.Width,(int)(360*k)),h=(int)(43*k);
        var rect=new Rectangle(work.Left+(work.Width-w)/2,work.Bottom-h-(int)(60*k),w,h);
        Display(rect);hide.Stop();hide.Start();
    }
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(success?Color.FromArgb(0,116,89):Color.FromArgb(47,53,63));
        using(var f=new Font("Microsoft YaHei UI",Height*.32f,FontStyle.Regular,GraphicsUnit.Pixel)){
            var r=ClientRectangle;r.Inflate(-12,0);
            TextRenderer.DrawText(e.Graphics,message,f,r,Color.White,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
        }
    }
    protected override void Dispose(bool disposing){if(disposing)hide.Dispose();base.Dispose(disposing);}
}

