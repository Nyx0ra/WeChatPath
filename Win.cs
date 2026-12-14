using System;
using System.Drawing;
using System.Collections.Generic;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.IO;

internal static class Win {
    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int L,T,R,B; }
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RECT rect);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flag);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder buf,int n);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,int mods,int key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] public static extern IntPtr GetClipboardOwner();
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool EnumThreadWindows(uint thread,EnumCallback callback,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumCallback callback,IntPtr data);
    delegate bool EnumCallback(IntPtr h,IntPtr data);
    [StructLayout(LayoutKind.Sequential)]
    struct Input {public uint type,padding; public int dx,dy;public uint data,flags,time; public IntPtr extra;}
    [DllImport("user32.dll")] static extern uint SendInput(uint n,Input[] inputs,int size);
    internal static bool Click(bool right){
        var pair=new Input[]{new Input{flags=right?8u:2u},new Input{flags=right?16u:4u}};
        return SendInput(2,pair,Marshal.SizeOf(typeof(Input)))==2;
    }
    public static bool Down(int key){return GetAsyncKeyState(key)<0;}
    public static IntPtr At(Point p){ return GetAncestor(WindowFromPoint(p),2); }
    public static Rectangle Box(IntPtr h){
        RECT r;
        if(!GetWindowRect(h,out r)) return Rectangle.Empty;
        return Rectangle.FromLTRB(r.L,r.T,r.R,r.B);
    }
    public static uint Pid(IntPtr h){uint pid; GetWindowThreadProcessId(h,out pid);return pid;}
    public static string Class(IntPtr h){var c=new StringBuilder(256);GetClassName(h,c,256);return c.ToString();}
    public static bool WeChat(IntPtr h){
        if(h==IntPtr.Zero)return false;
        try{
            using(var proc=Process.GetProcessById((int)Pid(h))){
                string name=proc.ProcessName;
                return name.Equals("Weixin",StringComparison.OrdinalIgnoreCase)||name.Equals("WeChat",StringComparison.OrdinalIgnoreCase);
            }
        }catch{return false;}
    }
    public static List<IntPtr> Visible(IntPtr front,bool all){
        uint pid; uint thread=GetWindowThreadProcessId(front,out pid);
        var hits=new List<IntPtr>();
        EnumCallback fn=delegate(IntPtr h,IntPtr d){
            if(IsWindowVisible(h)&&!IsIconic(h)&&Pid(h)==pid) hits.Add(h);
            return true;
        };
        if(all)EnumWindows(fn,IntPtr.Zero);else EnumThreadWindows(thread,fn,IntPtr.Zero);
        return hits;
    }
    public static Bitmap Snapshot(Rectangle area){
        var b=new Bitmap(area.Width,area.Height);
        try{using(var g=Graphics.FromImage(b))g.CopyFromScreen(area.Location,Point.Empty,b.Size);}
        catch{b.Dispose();throw;}
        return b;
    }
}

