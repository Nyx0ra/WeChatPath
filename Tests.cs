using System;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
class Tests{
    static int count;
    static void Check(bool ok,string name){
        if(!ok)throw new Exception("FAIL "+name);
        count++;Console.WriteLine("PASS "+name);
    }
    static LabelHit Item(string text){return new LabelHit(text,new Rectangle(20,20,45,16));}
    [STAThread] static int Main(){
        try {
            Check(Paths.Filter(new[]{Application.ExecutablePath})==Application.ExecutablePath,"one file");
            Check(Paths.Filter(new[]{Application.StartupPath})==null,"reject folder");
            Check(Paths.Filter(new[]{"relative.txt"})==null,"reject relative path");
            Check(Paths.Filter(new[]{@"\\host\share\file.txt"})==null,"reject network path");
            Check(Paths.Filter(new[]{Application.ExecutablePath,Application.ExecutablePath})==null,"reject multiple files");
            Check(Paths.Filter(new[]{Application.ExecutablePath+".missing"})==null,"reject absent file");
            string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
            string account=Path.Combine(root,"xwechat_files","account");
            string src=Path.Combine(account,"msg","file","2026-12","有 空格.zip");
            string tmp=Path.Combine(account,"temp","RWTemp","2026-12","guid","有 空格.zip");
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(src));
                Directory.CreateDirectory(Path.GetDirectoryName(tmp));
                File.WriteAllText(tmp,"hello");
                Check(Paths.Filter(new[]{tmp})==tmp,"no matching original, preserve temporary copy");
                File.Copy(tmp,src);
                Check(Paths.Filter(new[]{tmp})==src,"resolve matching Weixin original");
                File.SetLastWriteTimeUtc(src,File.GetLastWriteTimeUtc(tmp).AddMinutes(-5));
                Check(Paths.Filter(new[]{tmp})==tmp,"reject timestamp mismatch");
                File.AppendAllText(src,"longer");
                File.SetLastWriteTimeUtc(src,File.GetLastWriteTimeUtc(tmp));
                Check(Paths.Filter(new[]{tmp})==tmp,"reject size mismatch");
            }finally{if(Directory.Exists(root))Directory.Delete(root,true);}
            var text=new List<LabelHit>{Item("复制"),Item("转发"),Item("删除")};
            Check(FileMenu.FindCopy(text,185)==null,"reject normal message");
            text.Add(Item("在文件夹中显示"));
            Check(FileMenu.FindCopy(text,185)==text[0],"match file menu");
            text.Add(Item("复制"));
            Check(FileMenu.FindCopy(text,185)==null,"reject ambiguous menu");
            var reader=new MenuReader();
            foreach(var dark in new[]{false,true})
            foreach(int scale in new[]{100,125,150,200}) {
                using(var b=new Bitmap(190*scale/100,390*scale/100)){
                    using(var g=Graphics.FromImage(b))
                    using(var font=new Font("Microsoft YaHei UI",14*scale/100f,FontStyle.Regular,GraphicsUnit.Pixel)){
                        g.Clear(dark?Color.FromArgb(41,41,41):Color.White);
                        int y=12;
                        foreach(string t in new[]{"打开","转发","复制","收藏","另存为...","在文件夹中显示","多选","引用","删除"}){
                            g.DrawString(t,font,dark?Brushes.White:Brushes.Black,34*scale/100,y*scale/100);y+=41;
                        }
                    }
                    var list=reader.Read(b).GetAwaiter().GetResult();
                    var copy=FileMenu.FindCopy(list,b.Width);
                    for(int j=1;j<=2 && copy==null;j++){list=reader.Read(b,j).GetAwaiter().GetResult();copy=FileMenu.FindCopy(list,b.Width);}
                    if(copy==null)foreach(var l in list)Console.WriteLine(l);
                    Check(copy!=null&&Math.Abs(copy.Bounds.Y+copy.Bounds.Height/2-104*scale/100)<13*scale/100,"OCR dark="+dark+" DPI="+scale);
                }
            }
            Console.WriteLine(count+" passed");return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}


