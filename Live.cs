using System;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using System.IO;

static class Live {
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices {void Skip();void GetDefaultAudioEndpoint(int flow,int role,out Device device);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device {void Activate(ref Guid iid,uint context,IntPtr data,[MarshalAs(UnmanagedType.IUnknown)]out object result);}
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Level {void A();void B();void C();void D();void E();void F();void GetMasterVolumeLevelScalar(out float v);void H();void I();void J();void K();void L();void GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute);}
 static Devices devices;
 static string Volume(){
 Device d=null;object a=null;
 try{
 if(devices==null)devices=(Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
 devices.GetDefaultAudioEndpoint(0,1,out d);
 Guid iid=typeof(Level).GUID;d.Activate(ref iid,23,IntPtr.Zero,out a);
 float v;bool mute;((Level)a).GetMasterVolumeLevelScalar(out v);((Level)a).GetMute(out mute);
 return mute?"MUTE":Math.Round(v*100)+"%";
 }catch{devices=null;return null;}
 finally{if(a!=null)Marshal.ReleaseComObject(a);if(d!=null)Marshal.ReleaseComObject(d);}
 }
 static volatile string lastWeather="";
 static long received;
 internal static string Weather{get{return DateTime.UtcNow.Ticks-System.Threading.Interlocked.Read(ref received)<TimeSpan.TicksPerMinute*10?lastWeather:"";}}
 static string Parse(string id,string label){
 if(id=="WidgetsButton"){
 var m=Regex.Match(label,@"^Widgets\s+([−-]?\d+°[FC])\s+(.+)$");
  if(m.Success&&m.Groups[2].Value.Length<=23){
 lastWeather=m.Groups[1].Value+"  "+m.Groups[2].Value;
 System.Threading.Interlocked.Exchange(ref received,DateTime.UtcNow.Ticks);
 return "weather|"+m.Groups[1].Value+"|"+m.Groups[2].Value;}
 }
 if(id!="SystemTrayIcon")return null;
 if(label.StartsWith("Clock ")){
 var parts=label.Substring(6).Replace("\u200e","").Trim().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
 if(parts.Length==2&&parts[0].Length<=13&&parts[1].Length<=12)return "clock|"+parts[0]+"|"+parts[1];
 }
 if(label.StartsWith("Volume ")){var v=Volume();if(v!=null)return "audio|"+v;}
 if(label.StartsWith("Network ")){
 string s=label.ToLowerInvariant();
 if(s.Contains("no internet")||s.Contains("not connected")||s.Contains("disconnected"))return "network|offline";
 if(s.Contains("internet access")){
 if(s.Contains("wi-fi")||s.Contains("wireless")||s.Contains("signal"))return null;
 return "network|online";
 }}
 return null;
 }
 public static void Read(IntPtr bar,List<StartBadge.Tile> list){
 var root=AutomationElement.FromHandle(bar);
 var req=new CacheRequest();req.Add(AutomationElement.AutomationIdProperty);req.Add(AutomationElement.NameProperty);req.Add(AutomationElement.BoundingRectangleProperty);req.AutomationElementMode=AutomationElementMode.None;
 var cond=new OrCondition(new PropertyCondition(AutomationElement.AutomationIdProperty,"WidgetsButton"),new PropertyCondition(AutomationElement.AutomationIdProperty,"SystemTrayIcon"));
 using(req.Activate()){
 foreach(AutomationElement a in root.FindAll(TreeScope.Descendants,cond)){
 var b=a.Cached.BoundingRectangle;if(b.IsEmpty||b.Height<30||b.Height>120||b.Width<22)continue;
 string name=Parse(a.Cached.AutomationId,a.Cached.Name??"");if(name==null)continue;
 if(name.StartsWith("weather")&&b.Width<120||name.StartsWith("clock")&&b.Width<58)continue;
 list.Add(new StartBadge.Tile{id=name,r=new Rectangle((int)b.X,(int)b.Y,(int)b.Width,(int)b.Height)});
 }}}
 static void Label(Graphics g,string s,Brush brush,float size,RectangleF rect,bool bold){
 using(var format=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
 for(float z=size;z>=8;z-=.5f)using(var f=new Font("Segoe UI",z,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel)){
 if(g.MeasureString(s,f,500,format).Width<=rect.Width||z<=8){g.DrawString(s,f,brush,rect,format);break;}
 }}}
 static void Round(Graphics g,Brush b,float w,float h){
 using(var p=new GraphicsPath()){float d=12;p.AddArc(0,0,d,d,180,90);p.AddArc(w-d,0,d,d,270,90);p.AddArc(w-d,h-d,d,d,0,90);p.AddArc(0,h-d,d,d,90,90);p.CloseFigure();g.FillPath(b,p);}
 }
 public static void Draw(Graphics g,Rectangle r,string id){
 var save=g.Save();string[] data=id.Split('|');float scale=r.Height/40f,w=r.Width/scale;
 g.TranslateTransform(r.X,r.Y);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.None;
 using(var bg=new SolidBrush(Color.FromArgb(16,24,50)))
 using(var gold=new SolidBrush(Color.FromArgb(255,213,142)))
 using(var blue=new SolidBrush(Color.FromArgb(166,205,255)))
 using(var mint=new SolidBrush(Color.FromArgb(126,218,203)))
 using(var red=new SolidBrush(Color.FromArgb(255,151,121)))
 using(var pen=new Pen(gold,1.6f)){
 Round(g,bg,w,40);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
 pen.StartCap=pen.EndCap=LineCap.Round;
 switch(data[0]){
 case "clock":
 Label(g,data[1],gold,13,new RectangleF(1,1,w-2,20),true);
 Label(g,data[2],blue,11.5f,new RectangleF(1,19,w-2,18),false);break;
 case "audio":{
 bool muted=data[1]=="MUTE";g.TranslateTransform(w/2,13);
 g.FillPolygon(muted?red:gold,new[]{new PointF(-9,-3),new PointF(-6,-3),new PointF(-1,-7),new PointF(-1,7),new PointF(-6,3),new PointF(-9,3)});
 if(muted){pen.Color=red.Color;g.DrawLine(pen,3,-3,8,3);g.DrawLine(pen,3,3,8,-3);}
 else {int n=int.Parse(data[1].TrimEnd('%'));if(n>0)g.DrawArc(pen,-3,-4,8,8,-55,110);if(n>35)g.DrawArc(pen,-6,-7,14,14,-48,96);if(n>70)g.DrawArc(pen,-8,-10,19,20,-37,74);}
 g.TranslateTransform(-w/2,-13);Label(g,muted?"OFF":data[1],muted?red:blue,10,new RectangleF(0,21,w,15),true);break;}
 case "network":{
 bool online=data[1]=="online";g.TranslateTransform(w/2,14);
 g.DrawEllipse(pen,-8,-8,16,16);g.DrawEllipse(pen,-3.6f,-8,7.2f,16);g.DrawLine(pen,-8,0,8,0);
 if(!online){pen.Color=red.Color;g.DrawLine(pen,-8,8,8,-8);}
 g.TranslateTransform(-w/2,-14);Label(g,online?"ON":"OFF",online?mint:red,10,new RectangleF(0,23,w,15),true);break;}
 case "weather":{
 string s=data[2].ToLowerInvariant();g.TranslateTransform(21,20);
 bool rain=Regex.IsMatch(s,"rain|drizzle|shower|snow|storm|sleet");
 bool cloud=rain||Regex.IsMatch(s,"cloud|overcast|fog|haze|mist");
 if(Regex.IsMatch(s,"sun|partly|fair")){g.FillEllipse(gold,-7,-7,14,14);for(int i=0;i<8;i++){g.DrawLine(pen,10,0,13,0);g.RotateTransform(45);}}
 else if(!cloud){g.FillEllipse(gold,-11,-11,22,22);g.FillEllipse(bg,-5,-14,19,19);g.FillEllipse(gold,6,-7,3,3);}
 if(cloud){g.FillEllipse(blue,-12,-3,12,11);g.FillEllipse(blue,-7,-9,16,17);g.FillEllipse(blue,2,-4,12,12);g.FillRectangle(blue,-7,0,16,8);}
 if(rain){pen.Color=mint.Color;for(int i=-6;i<=7;i+=6)g.DrawLine(pen,i,11,i-1,13);}
 g.TranslateTransform(-21,-20);g.FillRectangle(gold,40,8,1,24);
 Label(g,data[1],gold,15,new RectangleF(43,1,w-46,19),true);
 Label(g,data[2],blue,12,new RectangleF(43,19,w-46,18),false);break;}
 }}
 g.Restore(save);
 }
 public static void Preview(){
 using(var b=new Bitmap(326,48))using(var g=Graphics.FromImage(b)){
 g.Clear(Color.FromArgb(44,54,102));Draw(g,new Rectangle(4,4,152,40),"weather|54°F|Sunny");Draw(g,new Rectangle(186,4,24,40),"network|online");Draw(g,new Rectangle(214,4,24,40),"audio|51%");Draw(g,new Rectangle(246,4,74,40),"clock|12:29 PM|12/20/2026");b.Save("Status.png",System.Drawing.Imaging.ImageFormat.Png);}
 }
}

