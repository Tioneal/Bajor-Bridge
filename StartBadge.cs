using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Runtime.InteropServices;
sealed class StartBadge:Form {
 protected override void WndProc(ref Message m){if(m.Msg==0x11||m.Msg==0x16)Goodnight.Handle(m);base.WndProc(ref m);}
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd,uint cmd);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
 [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flag);
 public class Tile{public Rectangle r;public string id;}
 public static string Identify(string id){
 if(id=="SearchButton")return "Search";
 if(id=="BadgeText")return "badge";
 if(id=="BadgeAnchorLargeTicker")return "";
 if(!id.StartsWith("Appid: "))return "";
 var a=id.Substring(7).ToLowerInvariant();
 if(a=="microsoft.windows.explorer")return "Explorer";
 if(a=="msedge")return "Edge";
 if(a.StartsWith("microsoft.windowsstore_"))return "Store";
 if(a.Contains("_pin_adnlfjpnmiaohpidplnoimahfh"))return "YouTube";
 if(a.StartsWith("openai.codex_"))return "ChatGPT";
 if(a.StartsWith("microsoft.gamingapp_"))return "Xbox";
 if(a.StartsWith("openai.skydive."))return "Skydive";
 if(a=="electronicarts.eadesktop")return "EA";
 if(a=="valve.steam.client")return "Steam";
 if(a=="com.squirrel.discord.discord")return "Discord";
 if(a=="velopack.fluxer_desktop")return "Fluxer";
 if(a.Contains("bajorstart.exe")||a.EndsWith(@"\bridge.exe"))return "Start";
 return "";
 }
 public static List<Tile> Read(IntPtr bar,bool apps,bool rail){
 var list=new List<Tile>();
 {var req=new CacheRequest();
 req.Add(AutomationElement.AutomationIdProperty);req.Add(AutomationElement.BoundingRectangleProperty);
 req.AutomationElementMode=AutomationElementMode.None;
 var root=AutomationElement.FromHandle(bar);
 Condition cond=new OrCondition(new PropertyCondition(AutomationElement.ClassNameProperty,"Taskbar.TaskListButtonAutomationPeer"),new PropertyCondition(AutomationElement.AutomationIdProperty,"SearchButton"),new PropertyCondition(AutomationElement.AutomationIdProperty,"BadgeText"));
  if(rail)cond=new OrCondition(cond,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new PropertyCondition(AutomationElement.AutomationIdProperty,"WidgetsButton"),new PropertyCondition(AutomationElement.AutomationIdProperty,"SystemTrayIcon"),new PropertyCondition(AutomationElement.AutomationIdProperty,"TaskViewButton"));
 using(req.Activate()){
 foreach(AutomationElement a in root.FindAll(TreeScope.Descendants,cond)){
 string name=Identify(a.Cached.AutomationId??"");var b=a.Cached.BoundingRectangle;
  if(rail&&!b.IsEmpty&&b.Width>4&&b.Height>12&&b.Width<700){
 string key=a.Cached.AutomationId??"";
 string kind=key=="WidgetsButton"?"$widgets":key=="SystemTrayIcon"?"$tray":key.StartsWith("Appid: ")||key=="SearchButton"||key=="TaskViewButton"||key=="StartButton"||key=="OverflowButton"?"$app":null;
 if(kind!=null)list.Add(new Tile{id=kind,r=new Rectangle((int)b.X,(int)b.Y,(int)b.Width,(int)b.Height)});
 }
 if(!apps||name==""||b.IsEmpty||b.Width<3||b.Height<3||b.Width>150||b.Height>160)continue;
 list.Add(new Tile{id=name,r=new Rectangle((int)b.X,(int)b.Y,(int)b.Width,(int)b.Height)});
 }}}
 return list;
 }
 readonly Bitmap emblem;
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var c=base.CreateParams;c.ExStyle|=0x80000|0x20|0x80|0x08000000;return c;}}
 public StartBadge(){
 FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
 BackColor=Color.Magenta;TransparencyKey=Color.Magenta;DoubleBuffered=true;
 byte[] data=System.IO.File.ReadAllBytes("Bridge.ico");int off=BitConverter.ToInt32(data,18);using(var stream=new System.IO.MemoryStream(data,off,data.Length-off))using(var img=Image.FromStream(stream))emblem=new Bitmap(img);
 }
 static readonly Color gold=Color.FromArgb(255,213,142),navy=Color.FromArgb(16,24,50);
 static PointF[] P(params float[] a){var p=new PointF[a.Length/2];for(int i=0;i<p.Length;i++)p[i]=new PointF(a[2*i],a[2*i+1]);return p;}
 static void Symbol(Graphics g,string id){
 using(var b=new SolidBrush(gold))using(var dark=new SolidBrush(navy))using(var pen=new Pen(gold,5))using(var fine=new Pen(gold,3.4f)){
 pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
 g.DrawArc(fine,5,5,90,90,-23,308);
 g.FillPolygon(b,P(82,3,85,12,94,15,85,18,82,27,79,18,70,15,79,12));
 switch(id){
 case "Search":g.DrawEllipse(pen,27,26,35,35);g.DrawLine(pen,57,56,74,73);break;
 case "Explorer":g.FillPolygon(b,P(21,31,43,31,49,38,79,38,79,70,21,70));g.FillRectangle(dark,25,42,50,4);break;
 case "Store":g.DrawArc(pen,40,24,20,26,180,180);g.FillPolygon(b,P(27,37,73,37,77,73,23,73));for(int i=0;i<4;i++)g.FillRectangle(dark,38+i%2*14,43+i/2*14,10,10);break;
 case "YouTube":g.FillRectangle(b,35,31,30,39);g.FillEllipse(b,18,31,35,39);g.FillEllipse(b,47,31,35,39);g.FillPolygon(dark,P(44,39,44,62,63,50));break;
 case "Edge":g.FillClosedCurve(b,P(22,52,30,32,51,23,71,30,79,46,72,56,48,56,59,65,77,62,62,76,40,77,25,65,29,48,46,38,59,45,56,36,39,36));g.FillEllipse(dark,37,43,24,10);break;
 case "ChatGPT":g.TranslateTransform(50,50);for(int i=0;i<6;i++){g.DrawArc(fine,-15,-29,31,33,168,241);g.DrawLine(fine,-15,-14,-15,3);g.RotateTransform(60);}break;
 case "Xbox":g.FillEllipse(b,22,22,56,56);g.FillClosedCurve(dark,P(30,27,50,35,70,27,56,43,74,70,50,50,26,70,44,43),FillMode.Winding,.22f);break;
 case "Skydive":g.DrawArc(pen,23,25,54,43,180,180);g.DrawLines(fine,P(23,46,50,70,77,46,23,46));g.DrawArc(fine,39,25,22,43,180,180);g.DrawLine(fine,50,46,50,70);g.FillEllipse(b,45,66,10,10);break;
 case "EA":g.FillPolygon(b,P(28,32,58,32,53,40,23,40));g.FillPolygon(b,P(22,45,48,45,43,53,35,53,30,61,42,61,62,31,82,68,72,68,68,60,58,60,62,53,65,53,61,46,47,69,16,69,27,53,18,53));break;
 case "Steam":g.DrawEllipse(pen,50,24,26,26);g.FillEllipse(b,56,30,14,14);g.DrawEllipse(pen,27,54,20,20);g.FillPolygon(b,P(34,54,49,33,66,50,47,67));g.DrawLine(pen,16,53,38,64);break;
 case "Discord":g.FillClosedCurve(b,P(20,62,30,33,42,29,50,33,58,29,70,33,80,62,64,70,58,64,42,64,36,70));g.FillEllipse(dark,33,45,11,14);g.FillEllipse(dark,56,45,11,14);break;
 case "Fluxer":g.FillPolygon(b,P(37,22,72,22,65,34,46,34,42,45,64,45,57,56,38,56,30,77,18,77));g.FillPolygon(b,P(67,49,59,63,46,70,59,73,65,82,69,71,80,65,70,61));break;
 }
 }}
 void Draw(Graphics g,Rectangle r,string id){
 var state=g.Save();g.TranslateTransform(r.X,r.Y);int s=r.Width;
 g.SmoothingMode=SmoothingMode.None;
 using(var p=new GraphicsPath())using(var ink=new SolidBrush(navy)){
 int rad=s/3;p.AddArc(0,0,rad,rad,180,90);p.AddArc(s-rad,0,rad,rad,270,90);p.AddArc(s-rad,s-rad,rad,rad,0,90);p.AddArc(0,s-rad,rad,rad,90,90);p.CloseFigure();g.FillPath(ink,p);}
 g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
 if(id=="Start")g.DrawImage(emblem,new Rectangle(0,0,s,s));else{g.ScaleTransform(s/100f,s/100f);Symbol(g,id);}
 g.Restore(state);
 }
 readonly LcarsRail rail=new LcarsRail(); List<Tile> reserved=new List<Tile>();Rectangle origin;List<Tile> tiles=new List<Tile>();string signature="";
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.Clear(Color.Magenta);if(reserved.Count>0)rail.Paint(g,ClientSize,reserved,origin);
 foreach(var t in tiles)if(t.id.Contains("|"))Live.Draw(g,t.r,t.id);else if(t.id!="badge")Draw(g,t.r,t.id);
 g.SmoothingMode=SmoothingMode.None;
 foreach(var t in tiles)if(t.id=="badge")g.FillRectangle(Brushes.Magenta,t.r);
 }
 public void Place(IntPtr bar,Rectangle start,List<Tile> apps,bool showStart,bool panel){
 if(bar==IntPtr.Zero||!IsWindowVisible(bar)){Hide();return;}
 var all=new List<Tile>();if(showStart)all.Add(new Tile{id="Start",r=start});if(apps!=null)all.AddRange(apps);
  var next=new List<Tile>();Rectangle dest=panel?LcarsRail.Bounds(bar):Rectangle.Empty;string sig=Watch.Title+(RedAlert.Active?"red":"");
 var layout=new List<Tile>();
 if(!dest.IsEmpty && !dest.Contains(start))dest=Rectangle.Empty;
 if(!dest.IsEmpty){
 origin=start;origin.Offset(-dest.X,-dest.Y);sig+="LCARS"+origin.ToString()+dest.ToString();
 foreach(var t in all)if(t.id.StartsWith("$")){var rect=t.r;rect.Offset(-dest.X,-dest.Y);layout.Add(new Tile{id=t.id,r=rect});sig+=t.id+rect.ToString();}
 }
 foreach(var tile in all){
 var b=tile.r;var c=new Point(b.Left+b.Width/2,b.Top+b.Height/2);
 if(tile.id=="badge"||tile.id.StartsWith("$"))continue;
 if(tile.id.Contains("|")){
 if(GetAncestor(WindowFromPoint(c),2)!=bar)continue;
 int h=(int)Math.Round(b.Height*0.84);
 var box=new Rectangle(b.Left,c.Y-h/2,b.Width,h);
 dest=dest.IsEmpty?box:Rectangle.Union(dest,box);next.Add(new Tile{id=tile.id,r=box});continue;
 }
 if(b.Width<24||b.Width>b.Height*1.5||GetAncestor(WindowFromPoint(c),2)!=bar)continue;
 int size=(int)Math.Round(Math.Min(b.Width,b.Height)*(tile.id=="Start"?.84:.76));
 var r=new Rectangle(c.X-size/2,c.Y-size/2,size,size);
 dest=dest.IsEmpty?r:Rectangle.Union(dest,r);next.Add(new Tile{id=tile.id,r=r});
 }
 if(dest.IsEmpty){Hide();return;}
 foreach(var tile in all)if(tile.id=="badge"&&next.Exists(q=>!q.id.Contains("|")&&q.r.IntersectsWith(tile.r))){var r=tile.r;r.Inflate(2,2);next.Add(new Tile{id="badge",r=r});}
 foreach(var t in next){t.r.Offset(-dest.X,-dest.Y);sig+=t.id+t.r.ToString();}
 if(sig!=signature){tiles=next;reserved=layout;signature=sig;Invalidate();}
 if(!Visible){Bounds=dest;Show();}
 var prev=GetWindow(bar,3);
 if(prev==Handle&&Bounds==dest)return;
 SetWindowPos(Handle,prev,dest.X,dest.Y,dest.Width,dest.Height,0x10|0x200|(prev==Handle?0x4u:0u));Invalidate();
 }
 public void Preview(){
 string[] ids="Start Search Explorer Edge Store YouTube ChatGPT Xbox Skydive EA Steam Discord Fluxer".Split(' ');
 using(var bmp=new Bitmap(13*62+12,74))using(var g=Graphics.FromImage(bmp)){g.Clear(Color.FromArgb(44,54,102));for(int i=0;i<ids.Length;i++)Draw(g,new Rectangle(12+62*i,12,50,50),ids[i]);bmp.Save("Fleet.png",ImageFormat.Png);}
 }
 protected override void Dispose(bool disposing){if(disposing){emblem.Dispose();rail.Dispose();}base.Dispose(disposing);}
}






