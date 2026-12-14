using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Linq;

class FileMenu {
    public IntPtr Handle;
    public Rectangle Box;
    public Point Copy;
    public uint Process;
    public static LabelHit FindCopy(List<LabelHit> labels,int width){
        var files=labels.Where(l=>l.Text.Contains("另存为")||l.Text.Contains("文件夹")||l.Text.Contains("件夹中显示")||l.Text.Contains("打开所在位置")||l.Text.Contains("打开文件位置")||l.Text.Contains("Saveas")||l.Text.Contains("Showinfolder")).ToList();
        var copies=labels.Where(l=>l.Text=="复制"||l.Text=="Copy"||l.Text=="复制Ctrl+C").ToList();
        if(files.Count==0 || copies.Count!=1 || labels.Count<3) return null;
        var copy=copies[0];
        if(copy.Bounds.Height<6 || copy.Bounds.Width>width*0.83) return null;
        return copy;
    }
    public bool Valid(){
        return Win.IsWindowVisible(Handle) && Win.Pid(Handle)==Process && Win.Pid(Win.GetForegroundWindow())==Process &&
               Win.Box(Handle)==Box && Win.At(Copy)==Handle;
    }
}
static class Paths {
    // Weixin 4 makes a disposable copy for CF_HDROP. Use only the matching account,
    // month and filename. Never choose a similar name or scan other conversations.
    public static bool Temporary(string s){
        return s.IndexOf(@"\temp\RWTemp\",StringComparison.OrdinalIgnoreCase)>=0;
    }
    public static string Resolve(string path){
        if(!Temporary(path))return path;
        try{
            var copy=new FileInfo(path);
            var month=copy.Directory;
            while(month!=null && month.Parent!=null &&
                  !String.Equals(month.Parent.Name,"RWTemp",StringComparison.OrdinalIgnoreCase)) month=month.Parent;
            if(month==null || month.Parent==null || month.Parent.Parent==null ||
                !String.Equals(month.Parent.Parent.Name,"temp",StringComparison.OrdinalIgnoreCase) ||
                !System.Text.RegularExpressions.Regex.IsMatch(month.Name,@"^\d{4}-(0[1-9]|1[012])$"))return path;
            var account=month.Parent.Parent.Parent;
            if(account==null || account.Parent==null ||
               !String.Equals(account.Parent.Name,"xwechat_files",StringComparison.OrdinalIgnoreCase))return path;
            var original=new FileInfo(Path.Combine(account.FullName,"msg","file",month.Name,copy.Name));
            if(original.Exists && original.Length==copy.Length &&
               original.LastWriteTimeUtc==copy.LastWriteTimeUtc &&
               (original.Attributes&FileAttributes.ReparsePoint)==0) return original.FullName;
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return path;
    }
    public static string Filter(string[] paths){
        if(paths==null||paths.Length!=1||String.IsNullOrWhiteSpace(paths[0]))return null;
        string s=paths[0];
        if(s.Length<4 || !Char.IsLetter(s[0]) || s[1]!=':' || s[2]!='\\' || s.IndexOfAny(new char[]{'\r','\n','\0'})>=0) return null;
        try{
            if(!File.Exists(s))return null;
            return Resolve(Path.GetFullPath(s));
        }catch{return null;}
    }
    public static string Read(){
        if(!Clipboard.ContainsFileDropList())return null;
        var files=Clipboard.GetFileDropList();
        if(files.Count!=1)return null;
        return Filter(new[]{files[0]});
    }
}
