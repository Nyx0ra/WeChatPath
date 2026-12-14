using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Globalization;
using System.Text;

class LabelHit {
 public string Text;
 public Rectangle Bounds;
 public LabelHit(string text,Rectangle box){Text=text; Bounds=box;}
 public override string ToString(){return Text+" "+Bounds.ToString();}
}
class MenuReader {
 OcrEngine engine;
 public MenuReader() {
    engine=OcrEngine.TryCreateFromLanguage(new Language("zh-Hans")) ?? OcrEngine.TryCreateFromUserProfileLanguages();
    if(engine==null) throw new InvalidOperationException("未安装系统 OCR 语言包");
 }
 public async Task<List<LabelHit>> Read(Bitmap source,int attempt=0){
   int scale=attempt==0 ? (source.Width>=230?2:3) : attempt==1 ? (source.Width>=230?3:2) : (source.Width>=310?1:4);
   if(source.Height*scale>4000) scale=4000/source.Height;
   int width=source.Width*scale,height=source.Height*scale;
   byte[] raw=new byte[width*height*4];
   using(var img=new Bitmap(width,height,PixelFormat.Format32bppArgb)){
      using(var g=Graphics.FromImage(img)){
        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(source,0,0,width,height);
      }
      var data=img.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
      Marshal.Copy(data.Scan0,raw,0,raw.Length);
      img.UnlockBits(data);
   }
   if(source.GetPixel(source.Width*3/4,source.Height/2).GetBrightness()<0.5f) {
      for(int i=0;i<raw.Length;i+=4){
          int v=255-Math.Min(255,Math.Max(0,(raw[i+1]-42)*255/205));
          raw[i]=raw[i+1]=raw[i+2]=(byte)v;
      }
   }
   var hits=new List<LabelHit>();
   using(var writer=new Windows.Storage.Streams.DataWriter()){
   writer.WriteBytes(raw);
   using(var pixels=SoftwareBitmap.CreateCopyFromBuffer(writer.DetachBuffer(),BitmapPixelFormat.Bgra8,width,height,BitmapAlphaMode.Ignore)){
     var op=engine.RecognizeAsync(pixels);
     while(op.Status==Windows.Foundation.AsyncStatus.Started) await Task.Delay(8);
     var result=op.GetResults();
     foreach(var line in result.Lines){
        var str=new StringBuilder(); var rect=Rectangle.Empty;
        foreach(var word in line.Words){
           str.Append(word.Text);
           var b=word.BoundingRect;
           var r=new Rectangle((int)b.X/scale,(int)b.Y/scale,(int)b.Width/scale,(int)b.Height/scale);
           rect=rect.IsEmpty?r:Rectangle.Union(rect,r);
        }
        hits.Add(new LabelHit(str.ToString().Replace(" ",""),rect));
     }
   }
   } return hits;
 }
}



