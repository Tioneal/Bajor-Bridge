using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Net.NetworkInformation;
sealed class Schematic:Form{
 static Schematic current; static System.Threading.EventWaitHandle signal;
 static System.Threading.RegisteredWaitHandle listener;
 const string signalName=@"Local\BajorEngineering18";
 public static void Listen(Control owner){
 signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,signalName);
 listener=System.Threading.ThreadPool.RegisterWaitForSingleObject(signal,(s,b)=>{try{owner.BeginInvoke(new Action(Open));}catch(InvalidOperationException){}},null,-1,false);}
 public static void Request(){try{using(var ev=System.Threading.EventWaitHandle.OpenExisting(signalName))ev.Set();}catch(System.Threading.WaitHandleCannotBeOpenedException){}}
 public static void Shutdown(){if(listener!=null)listener.Unregister(null);if(signal!=null)signal.Dispose();if(current!=null&&!current.IsDisposed)current.Close();}
 int offset;
 protected override void OnMouseWheel(MouseEventArgs e){if(logs){offset=Math.Max(0,Math.Min(log.Count-4,offset-Math.Sign(e.Delta)));Invalidate();}}
 public static void Open(){if(current==null||current.IsDisposed)current=new Schematic();current.Show();if(current.WindowState==FormWindowState.Minimized)current.WindowState=FormWindowState.Normal;current.Activate();}
 readonly Color ink=H(0x080d1d),muted=H(0x92a8c5),white=H(0xf0f4ff),line=H(0x253958),alarm=H(0xff766e),mint=H(0x79dcca),panel=H(0x101c34);
 static Color H(int x){return Color.FromArgb(255,Color.FromArgb(x));}
 Color[] pal={H(0xffbe83),H(0xc6a2f7),H(0x87bfff),H(0x80dacf),H(0xffcf78),H(0xff998a)};
 string[] names={"WARP CORE","WEAPONS","CARGO BAYS","COMPUTER CORE","SUBSPACE","ENVIRONMENT"};
 string[] units={"CPU LOAD  /  %","GPU LOAD  /  %","FULLEST DRIVE  /  %","RAM USED  /  %","DOWNLINK  /  Mb/s","GPU FAN  /  %"};
 string[] desc={"Ryzen 7 7800X3D","RTX 4070 SUPER","Local storage","Physical memory","Network interface","Cooling telemetry"};
 Point[] pins={new Point(516,279),new Point(484,132),new Point(414,310),new Point(704,279),new Point(798,279),new Point(485,426)};
 PrivateFontCollection fonts=new PrivateFontCollection();Font title,big,small,num,tiny;
 Telemetry.Data d=new Telemetry.Data();
 string[] readings=new string[6],notes=new string[6],problems=new string[6],detail=new string[6];
 List<double[]> samples=new List<double[]>();List<string> log=new List<string>();
 Timer timer=new Timer();Stopwatch clock=Stopwatch.StartNew();long next,last;int sel,hover=-1;bool pending,paused,logs;volatile bool ended;
 Telemetry meter;object gate=new object();
 Schematic(){
 Text="Bajor  •  Main engineering";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 BackColor=ink;DoubleBuffered=true;StartPosition=FormStartPosition.CenterScreen;KeyPreview=true;
 MinimumSize=new Size(800,530);ClientSize=new Size(1160,700);ResizeRedraw=true;
 fonts.AddFontFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"bebasneue-BebasNeue-Regular.ttf"));
 title=new Font(fonts.Families[0],34,GraphicsUnit.Pixel);big=new Font(fonts.Families[0],26,GraphicsUnit.Pixel);
 small=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel);num=new Font("Consolas",19,FontStyle.Bold,GraphicsUnit.Pixel);tiny=new Font("Consolas",13,GraphicsUnit.Pixel);
 timer.Interval=100;timer.Tick+=(s,e)=>Tick();Shown+=(s,e)=>{timer.Start();Tick();};
 FormClosed+=(s,e)=>{ended=true;timer.Dispose();System.Threading.ThreadPool.QueueUserWorkItem(_=>{lock(gate)if(meter!=null)meter.Dispose();});foreach(var f in new[]{title,big,small,num,tiny})f.Dispose();fonts.Dispose();};
 }
 void Tick(){
 if(WindowState==FormWindowState.Minimized||RedAlert.Full&&!ContainsFocus){timer.Interval=1000;return;}
 timer.Interval=paused||!ContainsFocus||RedAlert.GamingNow?1000:100;
 if(!pending&&clock.ElapsedMilliseconds>=next){
 pending=true;next=clock.ElapsedMilliseconds+(RedAlert.GamingNow?5000:1000);
 System.Threading.ThreadPool.QueueUserWorkItem(_=>{
 Telemetry.Data snap=null;string link="";
 try{lock(gate){if(ended)return;if(meter==null)meter=new Telemetry();snap=meter.Read();}link=StationMonitor.Network;}catch{}
 try{BeginInvoke(new Action(()=>{pending=false;if(!ended&&snap!=null)UpdateData(snap,link);}));}catch{}});
 }
 Invalidate();}
 static string F(double v,string suffix,string format="0"){return v<0?"N/A":v.ToString(format)+suffix;}
 void UpdateData(Telemetry.Data a,string link){
 d=a;last=clock.ElapsedMilliseconds;var p=new string[6];double max=-1;
 readings[0]=F(d.cpu,"%");notes[0]="CPU   "+F(d.chip," °C");detail[0]="Alert threshold  85 °C     •     "+(d.libre?"Libre Hardware Monitor":d.chip>0?"HWiNFO":"No temperature sensor");
 if(d.chip>=85)p[0]="CPU temperature high";else if(d.chip<=0)p[0]="CPU temperature unavailable";
 readings[1]=F(d.gpu,"%");notes[1]="GPU   "+F(d.temp," °C")+"    "+F(d.power," W");
 detail[1]="VRAM   "+(d.total>0?F(d.used,"","0.0")+" / "+F(d.total," GiB","0.0"):"N/A")+"     •     Alert threshold  87 °C";
 if(d.temp>=87)p[1]="GPU temperature high";else if(d.temp<=0)p[1]="GPU temperature unavailable";
 detail[2]="Free space     ";double total=0;int count=0;
 for(int i=0;i<3;i++){max=Math.Max(max,d.disks[i]*100);detail[2]+="CDE"[i]+"  "+(d.disks[i]<0?"N/A":F(d.free[i]," GiB"))+"     ";
 if(d.disks[i]<0){p[2]="Drive unavailable";continue;}total+=d.free[i];count++;
 if(d.free[i]<50&&d.disks[i]>.95)p[2]="Low space on "+"CDE"[i];}
 readings[2]=count==0?"N/A":F(total," GiB");notes[2]="FREE   /   "+count+" DRIVES";
 double ram=d.mem>0?100*d.ram/d.mem:-1;
 readings[3]=F(ram,"%");notes[3]=d.mem>0?F(d.mem-d.ram," GiB FREE","0.0"):"RAM unavailable";
 detail[3]=F(d.ram," GiB used","0.0")+"     •     "+F(d.mem," GiB usable","0.0");
 if(d.mem<=0)p[3]="RAM unavailable";else if(d.mem-d.ram<1.5)p[3]="Low available memory";
 readings[4]=F(d.down<0?-1:d.down/125000," Mb/s","0.0");notes[4]="UP   "+F(d.up<0?-1:d.up/125000," Mb/s","0.0");
 detail[4]=link+"    •    Receive and transmit rates";
 if(link=="Internet offline")p[4]="Internet offline";else if(link!="Internet online")p[4]="Link status unavailable";
 readings[5]=F(d.fan,"%");notes[5]="GPU FAN";detail[5]="CPU fan   "+F(d.rpm," rpm")+"     •     GPU   "+F(d.temp," °C");
 if(d.fan<0)p[5]="Fan reading unavailable";
 for(int j=0;j<6;j++)if(problems[j]!=p[j]){log.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"   "+names[j]+"   /   "+(p[j]??"Recovered"));if(log.Count>100)log.RemoveAt(100);}
 problems=p;samples.Add(new[]{d.cpu,d.gpu,max,ram,d.down<0?-1:d.down/125000,d.fan});if(samples.Count>60)samples.RemoveAt(0);
 }
 Rectangle Card(int i){return new Rectangle(i<3?24:916,99+i%3*128,220,114);}
 float ScaleBy{get{return Math.Min(ClientSize.Width/1160f,ClientSize.Height/700f);}}
 int Hit(Point pt){
 float k=ScaleBy;if(k<=0)return -1;int x=(int)((pt.X-ClientSize.Width*.5)/k+580),y=(int)((pt.Y-ClientSize.Height*.5)/k+350);
 for(int i=0;i<6;i++)if(Card(i).Contains(x,y)||Math.Abs(x-pins[i].X)<18&&Math.Abs(y-pins[i].Y)<18)return i;
 if(y>=21&&y<=65&&x>=846&&x<=1136)return x<975?6:7;
 return -1;}
 protected override void OnMouseMove(MouseEventArgs e){hover=Hit(e.Location);Cursor=hover<0?Cursors.Default:Cursors.Hand;Invalidate();}
 protected override void OnMouseClick(MouseEventArgs e){if(e.Button==MouseButtons.Left)SelectPanel(Hit(e.Location));}
 void SelectPanel(int i){if(i>=0&&i<6){sel=i;logs=false;}else if(i==6)paused=!paused;else if(i==7){logs=!logs;offset=0;}Invalidate();}
 protected override bool ProcessCmdKey(ref Message m,Keys k){if(k==Keys.Escape){Close();return true;}if(k>=Keys.D1&&k<=Keys.D6){SelectPanel((int)k-49);return true;}if(k==Keys.Space||k==Keys.L){SelectPanel(k==Keys.Space?6:7);return true;}return base.ProcessCmdKey(ref m,k);}
 void Box(Graphics g,Color c,int x,int y,int w,int h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
 void Dot(Graphics g,Color c,float x,float y,float r){using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,r*2,r*2);}
 void T(Graphics g,string s,Font f,Color c,int x,int y){using(var b=new SolidBrush(c))g.DrawString(s??"—",f,b,x,y);}
 void Hull(Graphics g,Point[] pts,Color fill,Color edge){using(var b=new SolidBrush(fill))g.FillPolygon(b,pts);using(var p=new Pen(edge,2))g.DrawPolygon(p,pts);}
 void Ship(Graphics g,double t){
 var edge=H(0x719ac1);var hull=H(0x162e4d);
 using(var grid=new Pen(H(0x13213a)))for(int i=0;i<26;i++){g.DrawLine(grid,270+i*24,100,270+i*24,458);if(i<15)g.DrawLine(grid,266,110+i*24,895,110+i*24);}
 foreach(int s in new[]{-1,1}){
 int y=279+s*147;
 Hull(g,new[]{new Point(492,279),new Point(412,y),new Point(462,y),new Point(574,279)},hull,edge);
 using(var p=new Pen(blue(),3))g.DrawLine(p,531,279,437,y);
 Hull(g,new[]{new Point(300,y),new Point(338,y-17),new Point(545,y-17),new Point(589,y-10),new Point(602,y),new Point(589,y+10),new Point(545,y+17),new Point(338,y+17)},hull,edge);
 for(int i=0;i<34;i++)Box(g,i%6==0?edge:blue(),340+i*6,y-7,4,14);
 Box(g,alarm,560,y-8,24,16);Dot(g,white,341+(float)(t%1)*201,y,3);
 }
 Hull(g,new[]{new Point(344,279),new Point(400,238),new Point(567,232),new Point(678,254),new Point(678,304),new Point(567,326),new Point(400,320)},hull,edge);
 for(int i=0;i<12;i++){Box(g,edge,409+i*13,248,8,5);Box(g,edge,409+i*13,305,8,5);}
 Box(g,line,376,265,280,28);Box(g,mint,382,277,254,4);
 for(int i=0;i<4;i++)Dot(g,white,385+(float)((t*.6+i*.25)%1)*243,279,4);
 Dot(g,hull,704,279,130);
 using(var p=new Pen(edge,1.6f)){
 foreach(int r in new[]{28,40,68,91,112,125,130})g.DrawEllipse(p,704-r,279-r,r*2,r*2);
 for(int i=0;i<48;i++){double a=i*Math.PI/24;int r=i%4==0?40:91;g.DrawLine(p,704+r*(float)Math.Cos(a),279+r*(float)Math.Sin(a),704+125*(float)Math.Cos(a),279+125*(float)Math.Sin(a));}}
 using(var p=new Pen(mint,4))for(int i=0;i<3;i++)g.DrawArc(p,603,178,202,202,(float)(t*24+i*120),29);
 Dot(g,ink,704,279,33);Dot(g,ink,516,279,24);
 for(int i=0;i<6;i++){
 var a=pins[i];var b=Card(i);int x=i<3?244:916,y=b.Y+57,j=i<3?277:883;
 var c=problems[i]!=null?alarm:pal[i];using(var p=new Pen(i==sel||i==hover?c:Color.FromArgb(135,c),i==sel?2:1))g.DrawLines(p,new[]{new Point(x,y),new Point(j,y),new Point(j,a.Y+(i%3-1)*22),new Point(a.X,a.Y+(i%3-1)*22),a});
 Dot(g,ink,a.X,a.Y,14);Dot(g,c,a.X,a.Y,10);Dot(g,ink,a.X,a.Y,5);
 if(i==sel||problems[i]!=null){float r=15+(float)(t%1)*8;using(var p=new Pen(c,2))g.DrawEllipse(p,a.X-r,a.Y-r,2*r,2*r);}}
 }
 Color blue(){return pal[2];}


 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.Clear(ink);float k=ScaleBy;if(k<=0)return;
 g.TranslateTransform((ClientSize.Width-1160*k)/2,(ClientSize.Height-700*k)/2);g.ScaleTransform(k,k);
 g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
 int alerts=Array.FindAll(problems,x=>x!=null).Length;
 bool stale=samples.Count>0&&clock.ElapsedMilliseconds-last>12000;
 Color state=alerts>0||stale?alarm:mint;
 Dot(g,pal[0],46,43,22);Box(g,pal[0],46,21,103,44);T(g,"BAJOR  /  18",big,ink,42,27);
 T(g,"MAIN ENGINEERING",title,white,163,21);Box(g,pal[1],390,22,170,13);Box(g,pal[2],390,40,110,23);Box(g,pal[4],505,40,55,23);
 Dot(g,state,586,44,6);T(g,stale?"STALE DATA":samples.Count==0?"SCANNING":alerts>0?alerts+" ADVISORIES":RedAlert.Active?"RED ALERT":"MONITORING",num,state,598,32);
 Box(g,hover==6?white:pal[3],846,21,125,44);T(g,paused?"ANIMATE":"HOLD FX",small,ink,875,33);
 Box(g,hover==7?white:pal[0],977,21,159,44);T(g,logs?"TELEMETRY":"EVENT LOG",small,ink,1014,33);
 Box(g,line,24,80,1112,2);Ship(g,paused?0:clock.Elapsed.TotalSeconds*.72);
 for(int i=0;i<6;i++){
 var b=Card(i);int x=b.X,y=b.Y;var c=problems[i]!=null?alarm:pal[i];
 Box(g,i==sel||hover==i?H(0x203453):panel,x,y,b.Width,b.Height);Box(g,c,x,y,7,114);
 if(i==sel)using(var pen=new Pen(c,2))g.DrawRectangle(pen,b);
 T(g,"0"+(i+1)+"    "+names[i],small,c,x+17,y+9);T(g,readings[i],i==4?num:title,white,x+17,y+32);
 T(g,problems[i]??notes[i],tiny,problems[i]==null?muted:alarm,x+17,y+78);
 if(samples.Count>0){double n=samples[samples.Count-1][i];if(i==4){double peak=1;foreach(var a in samples)peak=Math.Max(peak,a[4]);n=100*n/peak;}for(int j=0;j<24;j++)Box(g,n>j*100/24.0?c:line,x+18+j*8,y+101,6,4);}
 }
 Box(g,panel,24,486,1112,159);Box(g,logs?pal[0]:pal[sel],24,486,1112,6);
 if(logs){T(g,"DIAGNOSTICS   /   CURRENT SESSION",big,pal[0],42,504);
 if(log.Count>4)T(g,"SCROLL FOR HISTORY",tiny,muted,940,510);if(log.Count==0)T(g,"No changes recorded.",small,white,43,549);for(int i=0;i<Math.Min(4,log.Count-offset);i++)T(g,log[i+offset],tiny,white,43,542+i*23);}
 else{
 T(g,desc[sel],big,pal[sel],42,508);T(g,detail[sel],small,white,42,550);
 T(g,stale?"Readings delayed. Waiting for sensors.":problems[sel]??"No active warnings",small,stale||problems[sel]!=null?alarm:mint,42,592);
 T(g,units[sel],tiny,pal[sel],616,505);T(g,"LAST 60 SAMPLES",tiny,muted,981,505);
 double limit=100;if(sel==4){limit=1;foreach(var a in samples)limit=Math.Max(limit,a[4]);}
 PointF? prev=null;using(var p=new Pen(line))for(int j=0;j<=4;j++)g.DrawLine(p,620,535+21*j,1100,535+21*j);
 using(var p=new Pen(pal[sel],2))for(int i=0;i<samples.Count;i++){double v=samples[i][sel];if(v<0){prev=null;continue;}var a=new PointF(1100-(samples.Count-1-i)*8,619-(float)(v/limit)*84);if(prev.HasValue)g.DrawLine(p,prev.Value,a);prev=a;}
 if(prev.HasValue)Dot(g,white,prev.Value.X,prev.Value.Y,3);
 }
 T(g,"1–6   SELECT STATION      SPACE   MOTION      L   EVENT LOG      ESC   CLOSE",tiny,muted,23,664);
 T(g,"UPTIME   "+d.uptime,tiny,mint,917,664);
 }
 public static int Check(){
 using(var f=new Schematic())using(var m=new Telemetry()){
 var a=new Telemetry.Data{chip=88,temp=89,mem=31,ram=30,fan=30};a.disks=new[]{.97,.4,.4};a.free=new[]{12d,300d,400d};f.UpdateData(a,"Internet offline");
 if(Array.FindAll(f.problems,x=>x!=null).Length!=5)return 51;
 a.chip=60;a.temp=50;a.ram=10;a.disks[0]=.6;f.UpdateData(a,"Internet online");if(f.log.Count!=10||Array.Exists(f.problems,x=>x!=null))return 52;
 f.samples.Clear();f.log.Clear();m.Read();System.Threading.Thread.Sleep(1100);
 for(int i=0;i<4;i++){f.UpdateData(m.Read(),StationMonitor.Network);System.Threading.Thread.Sleep(550);}
 for(int i=0;i<6;i++){f.SelectPanel(i);if(f.Hit(f.pins[i])!=i||f.sel!=i)return 53;}
 f.SelectPanel(0);using(var b=new Bitmap(1160,700)){using(var g=Graphics.FromImage(b))f.OnPaint(new PaintEventArgs(g,f.ClientRectangle));b.Save("Schematic.png");}
 File.WriteAllLines("EngineeringCheck.txt",new[]{string.Join(" | ",f.readings),string.Join(" | ",f.notes),string.Join(" | ",f.detail),string.Join(" | ",f.problems),"Five alerts and recoveries passed. Six nodes passed."});return 0;}}
}


