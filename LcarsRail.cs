using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
sealed class LcarsRail:IDisposable{
 readonly PrivateFontCollection fonts=new PrivateFontCollection();
 readonly FontFamily face;
 static readonly Color ink=Color.FromArgb(8,13,29),peach=Color.FromArgb(255,184,122),gold=Color.FromArgb(255,211,143),lilac=Color.FromArgb(191,165,239),blue=Color.FromArgb(133,171,228),rose=Color.FromArgb(247,142,122),teal=Color.FromArgb(121,208,202);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out Box r);
 [StructLayout(LayoutKind.Sequential)]struct Box{public int x,y,right,bottom;}
 public LcarsRail(){
 try{fonts.AddFontFile(Path.GetFullPath("bebasneue-BebasNeue-Regular.ttf"));face=fonts.Families[0];}catch{face=FontFamily.GenericSansSerif;}
 }
 public static Rectangle Bounds(IntPtr bar){
 Box b;if(!GetWindowRect(bar,out b))return Rectangle.Empty;
 var r=Rectangle.FromLTRB(b.x,b.y,b.right,b.bottom);
 if(r.Width<500||r.Height<30||r.Height>110||!Screen.FromHandle(bar).Bounds.Contains(r))return Rectangle.Empty;
 return r;
 }
 static void Block(Graphics g,Color col,float x,float y,float w,float h){
 if(w<=0)return;using(var b=new SolidBrush(col))g.FillRectangle(b,x,y,w,h);
 }
 static void Cap(Graphics g,Color col,float x,float y,float w,float h,bool left){
 if(w<h/2)return;using(var b=new SolidBrush(col)){
 g.FillEllipse(b,left?x:x+w-h,y,h,h);g.FillRectangle(b,left?x+h/2:x,y,w-h/2,h);
 }}
 void Label(Graphics g,string text,float x,float y,float width,float ht,float size,Color c){
 using(var f=new Font(face,size,FontStyle.Regular,GraphicsUnit.Pixel))
 using(var b=new SolidBrush(c))
 using(var sf=new StringFormat(){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
 g.DrawString(text,f,b,new RectangleF(x,y,width,ht),sf);}
 }
 void Wing(Graphics g,int a,int b,int height,bool left){
 float scale=height/48f,w=(b-a)/scale;if(w<30)return;
 var st=g.Save();g.TranslateTransform(left?a:b,0);g.ScaleTransform(left?scale:-scale,scale);
 Color peach=Watch.ColorAt(0),gold=Watch.ColorAt(9),blue=Watch.ColorAt(1),lilac=Watch.ColorAt(2),rose=Watch.ColorAt(6),teal=Watch.ColorAt(3);var main=RedAlert.Active?Color.FromArgb(249,100,91):(left?peach:lilac);
 if(w<170){Cap(g,main,3,16,w-23,16,true);Cap(g,blue,w-17,16,14,16,false);g.Restore(st);return;}
 float elbow=w>340?88:53;
 // One continuous curved elbow with the lower edge cut back into the panel.
 using(var p=new GraphicsPath())using(var fill=new SolidBrush(main)){
 p.AddLine(3,6,elbow+34,6);p.AddLine(elbow+34,6,elbow+34,15);
 p.AddBezier(elbow+34,15,elbow+8,15,elbow+12,42,elbow-6,42);
 p.AddLine(elbow-6,42,21,42);p.AddArc(3,6,36,36,90,180);p.CloseFigure();g.FillPath(fill,p);
 }
 float end=w-3;
 float mid=elbow+38;
 Block(g,left?gold:blue,mid,6,(end-mid)*.51f,9);
 Block(g,left?lilac:teal,mid+(end-mid)*.51f+4,6,(end-mid)*.49f-34,9);
 Cap(g,main,end-26,6,26,9,false);
 float t=elbow+28;
 float label=w>=340?116:0;
 float rail=t+label;
 if(end-rail>40){
 float gap=end-rail;
 Block(g,left?rose:blue,rail,23,gap*.18f,19);
 Block(g,left?blue:lilac,rail+gap*.18f+4,23,gap*.52f-4,19);
 if(gap>140){
 Block(g,left?teal:peach,rail+gap*.70f+4,23,gap*.30f-37,19);
 Cap(g,main,end-29,23,29,19,false);
 }else Cap(g,main,rail+gap*.70f+4,23,gap*.30f-4,19,false);
 }
 if(!left){g.TranslateTransform(w,0);g.ScaleTransform(-1,1);}
 if(w>=340){
 Label(g,left?"DS9":"LCARS",left?10:w-elbow,6,elbow-10,36,23,ink);
 Label(g,RedAlert.Active?(left?"RED ALERT":"GAMING"):(left?(Watch.Daylight?"DAY WATCH":"NIGHT WATCH"):"SYSTEMS"),left?t-3:w-t-label+3,16,label,31,21,left?gold:lilac);
 }
 g.Restore(st);
 }
 public void Paint(Graphics g,Size size,List<StartBadge.Tile> reserved,Rectangle start){
 int width=size.Width,h=size.Height;
 int first=start.Left,last=start.Right,weather=0,tray=width;
 bool apps=false,sys=false;
 foreach(var t in reserved){
 var q=t.r;
 if(t.id=="$widgets"){weather=Math.Max(weather,q.Right);continue;}
 if(t.id=="$tray"){tray=Math.Min(tray,q.Left);sys=true;continue;}
 if(t.id=="$app"){first=Math.Min(first,q.Left);last=Math.Max(last,q.Right);apps=true;}
 }
 if(!apps||!sys||first<0||last>width||tray<=last)return;
 g.SmoothingMode=SmoothingMode.None;
 // Only cover empty space. Windows still owns all app buttons and live indicators.
 int a=weather>0?weather:Math.Min(180,first), b=first;
 Block(g,ink,a,0,b-a,h);Block(g,ink,last,0,tray-last,h);
 g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
 Wing(g,a+4,b-4,h,true);Wing(g,last+4,tray-4,h,false);
 }
 public void Dispose(){fonts.Dispose();}
}


