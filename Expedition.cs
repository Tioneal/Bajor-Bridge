using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
static class FieldMotion{
 public static void Draw(Graphics g,double t,int k,bool terrain){
 using(var p=new Pen(Color.White,2))using(var b=new SolidBrush(Color.White)){
 if(terrain){
 for(int i=0;i<140;i++){
 double a=i*7.31;float x=(float)((i*167.73+31*t+12*Math.Sin(t+a))%1700);
 float y=(float)(726+108*Math.Sin(a)+23*Math.Sin(t*.7+i));
 if(k==4){y=(float)((i*53.32+t*(38+i%35))%944);x=(float)((x+60*Math.Sin(i+t*.3)+1800)%1700);}
 if(k==8)y-=333;
 int alpha=(int)(110+94*Math.Sin(t*1.6+i));b.Color=Color.FromArgb(alpha,k==4?Color.White:k==8||k==3?Color.Orange:Color.LightGoldenrodYellow);
 if(k==1||k==5||k==7||k==2){p.Color=b.Color;y=706+(i*23)%162;g.DrawLine(p,x,y,x+5+i%18,y);}
 else g.FillEllipse(b,x,y,2+i%4,2+i%4);}
 if(k==0||k==6||k==8||k==2){
 float x=(float)(260+(t*47)%1140),y=(float)(297+42*Math.Sin(t*.36));
 b.Color=Color.FromArgb(216,26,28,54);g.FillPolygon(b,new[]{new PointF(x,y),new PointF(x-62,y-12),new PointF(x-44,y+4),new PointF(x-60,y+8)});
 p.Color=Color.FromArgb(140,112,222,255);g.DrawLine(p,x-54,y,x-109,y);}
 else for(int i=0;i<6;i++){float x=(float)((t*27+i*26)%1850)-100,y=287+(float)Math.Sin(t*.32+i*.25)*39+i*5;
 p.Color=Color.FromArgb(157,26,24,51);float d=(float)Math.Sin(t*3+i)*7;g.DrawLines(p,new[]{new PointF(x-10,y+d),new PointF(x,y+2),new PointF(x+10,y+d)});}
 if(k==4||k==8||k==9){for(int i=0;i<24;i++){p.Color=Color.FromArgb(34-i,k==8?Color.Orange:Color.Aquamarine);float y=172+i*3;
 g.DrawBezier(p,0,y,555,y+(float)Math.Sin(t*.5)*270,840,y-173,1672,y+99);}}
 }
 int action=Away.Action;double f=Away.Progress;
 if(action==1||action==4){int x=(int)(1660*f);for(int i=0;i<28;i++){p.Color=Color.FromArgb(161-i*5,109,254,231);g.DrawLine(p,x-i*2,0,x-i*2,941);}}
 if(action==2||action==3){
 double gain=Math.Sin(Math.PI*f);
 for(int i=0;i<195;i++){int x=404+(i*107)%870;float y=(float)((i*113+2400*f)%1150)-165;
 p.Color=Color.FromArgb((int)(gain*(52+i%130)),i%2==0?Color.LightCyan:Color.Gold);g.DrawLine(p,x,y,x,y+23+i%144);
 g.FillEllipse(Brushes.White,x-1,y,4,4);}}
 }}
}
sealed partial class Center{
 Bitmap siteArt;int cached=-1;
 public static bool AwayVisible{get{return instance!=null&&!instance.IsDisposed&&instance.Visible&&instance.WindowState!=FormWindowState.Minimized&&instance.page==14;}}
 public static void Exploration(){Open();if(instance!=null)instance.Go(14);}
 public static void RefreshAway(){if(AwayVisible)instance.Invalidate();}
 void AwayItems(){
 int[] ops={2,3,4,8,5,9,7,6,10,11,15};
 string[] names={"Scan planet","Prepare team","Energize","Survey","Beam back","Field log","Long range","Hail","Assist","Dismiss",Away.Auto?"Events on":"Events off"};
 for(int j=0;j<ops.Length;j++){int i=j;TileAdd(names[i],"",()=>Away.Call(ops[i]),new[]{blue,violet,gold,mint,orange,blue,violet,mint,gold,pink,orange}[i]);}
 TileAdd("Chart","",()=>Go(13),blue);}
 void AwayLayout(){for(int i=0;i<12;i++)items[i].area=new Rectangle(226+152*(i%6),540+58*(i/6),146,50);}
 void AwayPaint(Graphics g){
 int k=Away.Site;bool scan=Away.Scanned;double t=Environment.TickCount/1000.0+2400000;
 Txt(g,"Away missions",display,white,225,94,380,51);
 Txt(g,Nav.Names[k]+"   /   "+Away.Sites[k],heading,mint,608,98,525,49,true);
 Txt(g,Nav.Block?"Missions paused by current operating state":Nav.Flying?"En route. Missions resume on arrival.":Away.Status,body,gold,228,152,900,33);
 if(cached!=k){try{using(var art30=Image.FromFile(Path.Combine(testing&&File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Site30-0.png"))?AppDomain.CurrentDomain.BaseDirectory:Path.Combine(local,"DesktopPersonalization"),"Site30-"+k+".png"))){if(siteArt!=null)siteArt.Dispose();siteArt=new Bitmap(art30,1032,580);cached=k;}}catch{cached=-1;}}
 var bounds=new Rectangle(226,194,516,290);if(cached==k)g.DrawImage(siteArt,bounds);
 var state=g.Save();g.SetClip(bounds);g.TranslateTransform(226,194);g.ScaleTransform(516/1672f,290/941f);
 if(!Nav.Block)FieldMotion.Draw(g,t,k,true);g.Restore(state);
 R(g,ink,238,206,176,29,11);Txt(g,Away.Surface?"SURFACE LINK":Away.Prepared?"TEAM READY":"LANDING PREVIEW",mono,white,251,205,160,30);
 if(Away.Action!=0)R(g,mint,226,478,(int)(516*Away.Progress),6);
 Txt(g,Away.Rank+"    /    "+Away.Total+" of 10 surveys complete",body,dim,228,487,512,42);
 R(g,panel,752,194,382,332,16);
 Txt(g,"SENSOR REPORT",nav,blue,772,205,340,30);
 Txt(g,scan?Away.Air[k]:"Atmosphere awaiting scan",body,white,772,237,351,28);
 Txt(g,scan?Away.Life[k]:"Life signs unknown",small,mint,772,266,351,23);
 Txt(g,Away.Complete?Away.Find[k]:Away.Goals[k],body,gold,772,296,350,31);
 R(g,blue,772,339,338,2);
 Txt(g,"COMMUNICATIONS",nav,violet,772,351,340,30);
 Txt(g,Away.Contact<0?"No active signal":Away.Events[Away.Contact],body,white,772,385,351,27);
 string message=Away.Contact<0?"Use Long range to look for a signal.":Away.Reply==""?"Hail to translate, assist or dismiss.":Away.Reply;
 using(var br=new SolidBrush(dim))g.DrawString(message,small,br,new RectangleF(772,418,340,98));
 for(int i=0;i<12;i++){var r=items[i].area;R(g,hover==i+9?white:items[i].c,r.X,r.Y,r.Width,r.Height,13);Txt(g,items[i].name,nav,ink,r.X+12,r.Y,126,50);}}
}


