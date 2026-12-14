using System;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Linq;

class Shortcuts:NativeWindow,IDisposable {
    public event Action Pressed;
    public bool Active;
    public Shortcuts(){CreateHandle(new CreateParams{Parent=new IntPtr(-3)});}
    public bool Enable(bool enable){
        if(enable==Active)return true;
        if(!enable){Win.UnregisterHotKey(Handle,511);Active=false;return true;}
        Active=Win.RegisterHotKey(Handle,511,0x4003,(int)Keys.C);return Active;
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312 && (int)m.WParam==511){ if(Pressed!=null)Pressed();return;}
        base.WndProc(ref m);
    }
    public void Dispose(){Enable(false);DestroyHandle();}
}
class TrayApp:ApplicationContext {
    readonly Shortcuts keys=new Shortcuts();
    readonly ActionChip chip=new ActionChip();
    readonly Hint hint=new Hint();
    readonly Timer timer=new Timer{Interval=110};
    readonly NotifyIcon tray=new NotifyIcon();
    readonly Icon icon=Brand.Create();
    readonly ToolStripMenuItem hot=new ToolStripMenuItem("快捷键   Ctrl+Alt+C"){CheckOnClick=true,Checked=true};
    readonly ToolStripMenuItem side=new ToolStripMenuItem("右键时显示复制按钮"){CheckOnClick=true,Checked=true};
    MenuReader reader;
    FileMenu menu;
    bool scanning,busy,closed,warned,waiting;
    IntPtr lastWindow;
    bool isWx;
    Rectangle previous;
    IntPtr previousHandle;
    int tries;
    public TrayApp(){
        var options=new ContextMenuStrip();
        options.Items.Add(new ToolStripMenuItem("微信文件地址"){Enabled=false});
        options.Items.Add(new ToolStripSeparator());
        options.Items.Add(hot);options.Items.Add(side);
        options.Items.Add("将已复制的文件转成地址",null,delegate{ConvertCopiedFile();});
        options.Items.Add("使用说明",null,delegate{Help();});
        options.Items.Add(new ToolStripSeparator());
        options.Items.Add("退出",null,delegate{ExitThread();});
        tray.Icon=icon;tray.Text="微信文件地址 · Ctrl+Alt+C";tray.ContextMenuStrip=options;
        tray.DoubleClick+=delegate{Help();};tray.Visible=true;
        keys.Pressed+=Shortcut;
        chip.MouseUp+=delegate(object s,MouseEventArgs e){if(e.Button==MouseButtons.Left && chip.ClientRectangle.Contains(e.Location)) StartCopy();};
        timer.Tick+=Tick;timer.Start();
    }
    void Copied(string path){
        if(Paths.Temporary(path))Tell("已复制临时地址，微信清理缓存后可能失效");
        else Tell("已复制地址  ·  "+Path.GetFileName(path),true);
    }
    void ConvertCopiedFile(){
        if(busy||closed||waiting)return;
        try{
            var stamp=Win.GetClipboardSequenceNumber();
            string path=Paths.Read();
            if(path==null||stamp!=Win.GetClipboardSequenceNumber()){
                Tell("请先复制一个已下载的本地文件");return;
            }
            Clipboard.SetText(path,TextDataFormat.UnicodeText);
            Copied(path);
        }catch{Tell("剪贴板忙，请稍后再试");}
    }
    void Help(){
        MessageBox.Show("在微信聊天里，将鼠标放在已下载的文件卡片上，按 Ctrl+Alt+C。\n也可以右键文件，点击菜单旁绿色的“复制文件地址”。\n\n看到已复制提示后，按 Ctrl+V 粘贴本机完整路径。\n仅在微信前台启用快捷键。识别时请稍候，避免切换窗口。\n如果没有绿色按钮，先用微信的“复制”，再右键托盘图标，\n选择“将已复制的文件转成地址”。","微信文件地址",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
    void Tell(string text,bool ok=false){if(!closed)hint.Say(text,ok);}
    void ClearMenu(){menu=null;chip.Hide();}
    void Reset(){ClearMenu();previousHandle=IntPtr.Zero;tries=0;}
    static bool Candidate(IntPtr h,Rectangle r){
        if(r.Width<98||r.Width>720||r.Height<150||r.Height>1750||r.Height<r.Width*0.8)return false;
        string cls=Win.Class(h);
        return cls.IndexOf("menu",StringComparison.OrdinalIgnoreCase)>=0 || cls.IndexOf("popup",StringComparison.OrdinalIgnoreCase)>=0 || cls.EndsWith("QWindowToolSaveBits") || cls=="#32768";
    }
    internal static Rectangle ContentBounds(IntPtr handle,Rectangle box){
        if(Win.Class(handle).EndsWith("QWindowToolSaveBits")){
            int pad=(int)(24*Win.GetDpiForWindow(handle)/96);
            if(box.Width>2*pad+62 && box.Height>2*pad+80)box.Inflate(-pad,-pad);
        }
        return box;
    }
    async void Tick(object sender,EventArgs e){
        if(closed)return;
        try{
            IntPtr front=Win.GetForegroundWindow();
            if(front!=lastWindow){lastWindow=front;isWx=Win.WeChat(front);}
            bool active=isWx && hot.Checked;
            if(!active)warned=false;
            if(!keys.Enable(active)&&!warned){warned=true;Tell("Ctrl+Alt+C 已被占用，请使用右键按钮");}
            timer.Interval=isWx?85:240;
            if(busy||scanning)return;
            if(!isWx || (!side.Checked&&!waiting)){Reset();return;}
            if(menu!=null && menu.Valid()){
                if(!waiting && side.Checked && !chip.Visible)chip.Place(menu);
                return;
            }
            if(menu!=null)Reset();
            IntPtr handle=IntPtr.Zero;Rectangle box=Rectangle.Empty;
            foreach(var h in Win.Visible(front,false)){
                var b=Win.Box(h);
                if(Candidate(h,b)){handle=h;box=b;break;}
            }
            if(handle==IntPtr.Zero){Reset();return;}
            if(previousHandle!=handle||previous!=box){previousHandle=handle;previous=box;tries=0;}
            if(tries>=3)return;
            tries++;scanning=true;
            try {
                await Task.Delay(tries==1?65:125);
                if(closed||busy||Win.Box(handle)!=box||!Win.IsWindowVisible(handle)||Win.Pid(handle)!=Win.Pid(Win.GetForegroundWindow()))return;
                if(Win.At(new Point(box.Left+box.Width/2,box.Top+box.Height/2))!=handle)return;
                if(reader==null)reader=new MenuReader();
                List<LabelHit> labels;
                var inner=ContentBounds(handle,box);
                using(var b=Win.Snapshot(inner))labels=await reader.Read(b,tries-1);
                if(closed||busy)return;
                var copy=FileMenu.FindCopy(labels,box.Width);
                if(copy==null)return;
                var pos=new Point(box.Left+box.Width/2,inner.Top+copy.Bounds.Top+copy.Bounds.Height/2);
                var found=new FileMenu{Handle=handle,Box=box,Copy=pos,Process=Win.Pid(handle)};
                if(!found.Valid())return;
                menu=found;
                if(side.Checked && !waiting)chip.Place(found);
            } finally {scanning=false;}
        }catch(Exception){if(!closed&&tries==1)Tell("未能识别微信菜单，请检查系统中文 OCR");}
    }
    async void Shortcut(){
        if(waiting||closed||busy||!hot.Checked||!Win.WeChat(Win.GetForegroundWindow()))return;
        waiting=true;
        try{
            var start=Cursor.Position; var front=Win.GetForegroundWindow();
            for(int i=0;i<100&&(Win.Down(17)||Win.Down(18)||Win.Down(67));i++)await Task.Delay(15);
            if(closed||Win.GetForegroundWindow()!=front||Win.Down(17)||Win.Down(18)||Win.Down(67))return;
            if(menu==null||!menu.Valid()){
                IntPtr target=Win.At(start);
                if(Win.Pid(target)!=Win.Pid(front) || Math.Abs(start.X-Cursor.Position.X)>5 || Math.Abs(start.Y-Cursor.Position.Y)>5 || Win.Down(1)||Win.Down(2)){
                    Tell("请将鼠标停在微信文件卡片上");return;
                }
                bool visible=Win.Visible(front,false).Any(h=>Candidate(h,Win.Box(h)));
                if(!visible && !Win.Click(true)){Tell("无法调出菜单，请右键文件");return;}
                for(int i=0;i<65&&!closed&&(menu==null||!menu.Valid());i++)await Task.Delay(28);
            }
            if(closed)return;
            if(menu==null||!menu.Valid()){Tell("没有识别到文件菜单，请确认文件已下载");return;}
            StartCopy();
        }catch{Tell("无法读取菜单，请重试");}
        finally{waiting=false;}
    }
    async void StartCopy(){
        if(busy||closed||menu==null)return;
        var current=menu;
        busy=true;
        try{
            ClearMenu();
            if(!current.Valid() || Win.Down(1)||Win.Down(2)){Tell("菜单已关闭，请重新右键文件");return;}
            var before=Win.GetClipboardSequenceNumber();
            var origin=Cursor.Position;
            Cursor.Position=current.Copy;
            try{
                await Task.Delay(35);
                if(closed||!current.Valid()||Cursor.Position!=current.Copy || Win.Down(1)||Win.Down(2)||Win.Down(17)||Win.Down(18))return;
                if(!Win.Click(false)){Tell("无法点击复制，请重试");return;}
                await Task.Delay(60);
            }finally{if(Cursor.Position==current.Copy)Cursor.Position=origin;}
            for(int i=0;i<45&&!closed;i++){
                var seq=Win.GetClipboardSequenceNumber();
                if(seq!=before){
                    if(Win.Pid(Win.GetClipboardOwner())!=current.Process){Tell("剪贴板已变化，已停止");return;}
                    try{
                        var file=Paths.Read();
                        if(file!=null&&Win.GetClipboardSequenceNumber()==seq){
                            Clipboard.SetText(file,TextDataFormat.UnicodeText);
                            Copied(file);return;
                        }
                    }catch(System.Runtime.InteropServices.ExternalException){}
                }
                await Task.Delay(35);
            }
            Tell("未取得本地文件路径，请先在微信中下载文件");
        }catch{Tell("复制失败，请重新右键文件");}
        finally{busy=false;previousHandle=IntPtr.Zero;tries=0;}
    }
    protected override void ExitThreadCore(){
        closed=true; timer.Dispose();keys.Dispose();chip.Dispose();hint.Dispose();
        tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();icon.Dispose();
        base.ExitThreadCore();
    }
}
static class Program {
    [STAThread] static void Main(){
        bool first;
        using(var mutex=new System.Threading.Mutex(true,@"Local\WeChatFileAddress_Tool_v1",out first)){
            Win.SetProcessDpiAwarenessContext(new IntPtr(-4));
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if(!first){MessageBox.Show("工具已在托盘中运行。鼠标停在微信文件上，按 Ctrl+Alt+C 即可。","微信文件地址");return;}
            Application.Run(new TrayApp());
        }
    }
}



