using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Linq;
static class Holo{
 public static string[] Names={"Follow Mission Control","Bajor","Deep space","Warp speed","Red Alert","Stellar cartography","Night Watch","Cinema"};
 public static string[] Descriptions={"Switch with operating modes","Daylight, fireflies and weather","Planetary orbit and nebulae","Radial star trails","Pulsing LCARS frame","Orbital chart and sensor sweep","Moonlight and shooting stars","Dark sky, no motion"};
 public static string[] Words={"automatic environments","return to bajor","establish standard orbit","take us to warp","activate red alert environment","activate stellar cartography","activate night sky","activate cinema environment"};
 public static volatile int Pick,Quality=1,Intensity=1;
 public static volatile bool Weather=true,Enabled=true;
 static string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Holodeck28.ini");
 static int[] modes={1,4,5,7,1,6,1};
 static long until;public static void Launch(){System.Threading.Interlocked.Exchange(ref until,DateTime.UtcNow.AddSeconds(3).Ticks);}public static bool Launching{get{return DateTime.UtcNow.Ticks<System.Threading.Interlocked.Read(ref until);}} public static int Scene{get{return Nav.Flying&&!Nav.Block?3:!Enabled?1:RedAlert.Active?4:Mission.Current==6?1:Pick==0?modes[Mission.Current]:Pick;}}
 public static int Palette{get{if(Away.Beam&&!Nav.Block)return 0xA6EFFF;if(Away.Surface&&Mission.Current==0&&!Nav.Block)return Nav.Rgb[Away.Site];if(Nav.Flying&&!Nav.Block)return 0x459FFF;if(Nav.Active&&Mission.Current==0)return Nav.Rgb[Nav.Location];if(!Enabled||Pick==0||Mission.Current!=0)return Mission.RGB;switch(Scene){case 2:return 0x5148BC;case 3:return 0x56BFFF;case 4:return 0xDC1022;case 5:return 0x2386FF;case 6:return 0x102338;case 7:return 0x170529;default:return Mission.RGB;}}}
 public static int Back(int orig){if(Away.Surface&&!Nav.Block&&Enabled&&Watch.Choice!=3)return 14+Away.Site;if(Nav.Flying&&!Nav.Block)return 4;if(!Enabled||Watch.Choice==3)return orig;switch(Scene){case 2:return Nav.Screen(Nav.Location);case 3:case 5:return 4;case 7:return 5;case 4:return 2;case 6:return 0;default:return orig;}}
 public static void Load(){try{if(!File.Exists(file))File.WriteAllLines(file,new[]{"0","1","1","1","1"});var v=File.ReadAllLines(file).Select(int.Parse).ToArray();if(v.Length!=5||v.Any(i=>i<0)||v[0]>7||v[1]>2||v[2]>2)return;Pick=v[0];Quality=v[1];Intensity=v[2];Weather=v[3]==1;Enabled=v[4]==1;}catch{}}
 public static void Change(int i){Nav.Reset(i);if(i<8||i==11)Away.Reset();if(i<8){Pick=i;Enabled=true;}else if(i==8)Weather=!Weather;else if(i==9)Quality=(Quality+1)%3;else if(i==10)Intensity=(Intensity+1)%3;else Enabled=!Enabled;
 Save();}public static void Save(){try{File.WriteAllLines(file,new[]{Pick,Quality,Intensity,Weather?1:0,Enabled?1:0}.Select(x=>x.ToString()).ToArray());}catch{System.Windows.Forms.MessageBox.Show("Could not save Holodeck preferences.");}Watch.Sync();}
 static string previous;static long stamp;
 public static void Report(string state){if(DateTime.UtcNow.Ticks<stamp)return;stamp=DateTime.UtcNow.AddSeconds(5).Ticks;string line=Names[Scene]+" / "+state+" / "+(Live.Weather==""?"No feed":"Weather available")+" / "+Conditions;
 if(previous!=line){previous=line;try{File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"HolodeckStatus.txt"),line);}catch{}}}
 public static int Kind(string text){string s=text.ToLowerInvariant();if(s.Contains("snow")||s.Contains("flurr")||s.Contains("sleet"))return 2;
 if(s.Contains("rain")||s.Contains("shower")||s.Contains("drizzle")||s.Contains("storm"))return 1;
 if(s.Contains("fog")||s.Contains("mist")||s.Contains("haze"))return 3;if(s.Contains("cloud")||s.Contains("overcast"))return 4;return 0;}
 public static int Conditions{get{return Weather&&Enabled&&(Scene==1||Scene==6)?Kind(Live.Weather):0;}}
 static double[,] r=new double[500,5];
 static Holo(){var rnd=new Random(541);for(int i=0;i<500;i++)for(int j=0;j<5;j++)r[i,j]=rnd.NextDouble();}
 static float X(double d){return (float)d;}
 public static void Paint(Graphics g,double t,int scene,int weather,bool slow){
 int n=(Intensity+1)*76;double tm=slow?t*.38:t;
 using(var p=new Pen(Color.White))using(var brush=new SolidBrush(Color.White)){
 if(scene==2||scene==3||scene==5){
 for(int i=0;i<n*2;i++){
 double z=(r[i,0]+tm*(.21+.33*r[i,2]))%1;
 double a=r[i,1]*6.283185,rad=16+z*z*1010;
 double x=scene==3?836+Math.Cos(a)*rad:(1672*r[i,1]+tm*(4+14*r[i,4]))%1672;
 double y=scene==3?470+Math.Sin(a)*rad:941*r[i,3]+Math.Sin(tm*.4+i)*3;
 if(scene==2&&(x-1210)*(x-1210)+(y-421)*(y-421)<75200)continue;
 int alpha=scene==3?(int)(210*Math.Sin(Math.PI*z)):(int)(90+78*Math.Sin(tm+i));
 p.Color=Color.FromArgb(alpha,i%5==0?Color.PeachPuff:Color.LightCyan);p.Width=X(.7+1.5*r[i,4]);
 if(scene==3)g.DrawLine(p,X(x),X(y),X(x+(x-836)*z*.23),X(y+(y-470)*z*.23));
 else g.DrawLine(p,X(x),X(y),X(x+1.4),X(y));}
 if(scene==5){var state=g.Save();g.TranslateTransform(1070,460);
 p.Width=1.3f;p.Color=Color.FromArgb(90,99,209,235);
 for(int i=1;i<=5;i++){int q=i*77;g.DrawEllipse(p,-q,-q,q*2,q*2);
 double a=tm*.21/i+i*4;brush.Color=Color.PeachPuff;g.FillEllipse(brush,X(q*Math.Cos(a))-4,X(q*Math.Sin(a))-4,8,8);}
 g.RotateTransform(X(tm*23%360));for(int i=0;i<24;i++){p.Color=Color.FromArgb(160-6*i,96,235,255);g.DrawLine(p,0,0,386,0);g.RotateTransform(-.3f);}g.Restore(state);}
 }else if(scene==4){
 brush.Color=Color.FromArgb((int)(145+72*Math.Sin(tm*2.6)),246,35,62);
 for(int j=0;j<2;j++){int y=j==0?7:927;g.FillRectangle(brush,22,y,448,7);g.FillRectangle(brush,1202,y,448,7);for(int i=0;i<8;i++)g.FillRectangle(brush,482+i*90,y,82,7);
 g.FillRectangle(brush,j==0?7:1658,45,7,840);}
 }else if(weather==1||weather==2){
 bool snow=weather==2;p.Color=Color.FromArgb(85,202,228,255);brush.Color=Color.FromArgb(145,242,248,255);
 for(int i=0;i<n;i++){float y=X((r[i,1]*980+tm*(snow?50:520)*(.6+r[i,2]))%980-18);
 float x=X((r[i,0]*1700+1770-y*.13+Math.Sin(tm+i)*(snow?21:2))%1700);
 if(snow){float w=X(1+3*r[i,3]);g.FillEllipse(brush,x,y,w,w);}else g.DrawLine(p,x,y,x-2,y+13);}
 }else if(weather>=3||scene==1||scene==6){
 for(int i=0;i<(weather==3?9:5);i++){
 float x=X((tm*(4+8*r[i,2])+r[i,3]*2300)%2300-350),y=X(weather==3?440+220*r[i,1]:28+r[i,1]*155);
 using(var path=new GraphicsPath()){path.AddEllipse(x-345,y-64,690,128);using(var b=new PathGradientBrush(path)){b.CenterColor=Color.FromArgb(weather==3?30:weather==4?43:12,200,215,235);b.SurroundColors=new[]{Color.Transparent};g.FillPath(b,path);}}}}
 }}
 public static int Check(){
 if(Kind("Snow showers")!=2||Kind("Rain")!=1||Kind("Fog")!=3||Kind("Cloudy")!=4||Kind("")!=0)return 219;
 for(int j=0;j<9;j++)using(var b=new Bitmap(1672,941))using(var g=Graphics.FromImage(b)){
 int scene=j<5?1:j-3;g.SmoothingMode=SmoothingMode.AntiAlias;Paint(g,1,scene,j<5?j:0,false);
 int diff=0;using(var before=(Bitmap)b.Clone()){g.Clear(Color.Transparent);Paint(g,2,scene,j<5?j:0,false);
 for(int y=0;y<941;y+=4)for(int x=0;x<1672;x+=4)if(before.GetPixel(x,y)!=b.GetPixel(x,y))diff++;}
 if(diff<20)return 220+j;}return 0;}
}




