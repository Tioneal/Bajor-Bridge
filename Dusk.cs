using System;
using System.IO;using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

sealed class Dusk:NativeWindow {
 [DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr h,int msg,IntPtr wp,IntPtr lp,int flags,int limit,out IntPtr result);
 [DllImport("user32.dll")]static extern IntPtr FindWindow(string cls,string name);
 [DllImport("user32.dll")]static extern IntPtr FindWindowEx(IntPtr h,IntPtr after,string cls,string name);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,int cmd);
 [DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr h);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rectangle r);
 [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr behind,int x,int y,int w,int ht,uint flags);
 [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dest,IntPtr position,ref Size size,IntPtr src,ref Point point,int key,ref int blend,int flags);
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr h);
 [DllImport("gdi32.dll")]static extern IntPtr CreateDIBSection(IntPtr dc,int[] info,uint usage,out IntPtr bits,IntPtr section,int offset);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static volatile bool enabled=!File.Exists(Path.Combine(root,"Dusk.disabled")),gentle=File.Exists(Path.Combine(root,"Dusk.gentle")),ending;
 public static volatile bool Locked,Suspended;
 static volatile string status="Starting";
 static Thread thread;
 static EventWaitHandle running;
 static string Signal="Local\\BajorDusk_"+Process.GetCurrentProcess().Id;
 IntPtr host,icons,dc,dib,old,bits;
 Size size;Bitmap canvas;Graphics g;
 readonly Stopwatch time=new Stopwatch();readonly Random rng=new Random(1718);
 readonly double[,] seeds=new double[180,6];
 readonly Bitmap[] glow=new Bitmap[4];
 static double Sin(double a){return Math.Sin(a);}
 static double Sq(double a){return a*a;}
 public Dusk(){
 for(int i=0;i<180;i++)for(int j=0;j<6;j++)seeds[i,j]=rng.NextDouble();
 Color[] colors={Color.FromArgb(164,215,255),Color.FromArgb(255,183,60),Color.FromArgb(255,223,173),Color.FromArgb(160,255,226)};
 for(int k=0;k<4;k++){
 Bitmap b=glow[k]=new Bitmap(64,64,PixelFormat.Format32bppPArgb);
 for(int x=0;x<64;x++)for(int y=0;y<64;y++){
 double r=Sq((x-31.5)/32)+Sq((y-31.5)/32);
 b.SetPixel(x,y,Color.FromArgb((int)(175*Math.Exp(-r*6)+80*Math.Exp(-r*60)),colors[k]));}}
 }
 void Dot(int k,double x,double y,double radius,double power){
 if(power<.06)return;
 float p=(float)Math.Min(1,power);
 int r=(int)(radius*(.45+.55*p));
 using(var attr=new ImageAttributes()){
 var mat=new ColorMatrix();mat.Matrix33=p;attr.SetColorMatrix(mat);
 g.DrawImage(glow[k],new Rectangle((int)x-r,(int)y-r,2*r,2*r),0,0,64,64,GraphicsUnit.Pixel,attr);}
 float core=(float)(radius*.14*(.4+p*.65));
 using(var brush=new SolidBrush(Color.FromArgb((int)(245*p),k==1?Color.LemonChiffon:k==3?Color.Honeydew:Color.White)))g.FillEllipse(brush,(float)x-core,(float)y-core,core*2,core*2);
 }
 void Morning(double t){
 for(int i=0;i<84;i++){
 double a=t*(1.4+seeds[i,0]*1.5)+i*7.13;
 float y=(float)(706+seeds[i,1]*65),x=(float)(656+(seeds[i,2]-.5)*(335-(y-706)*2)+6*Sin(a*.42));
 float v=(float)Math.Pow(.5+.5*Sin(a),4);
 if(v<.08)continue;
 float w=(float)(2+seeds[i,3]*12)*v;
 using(var p=new Pen(Color.FromArgb((int)(244*v),252,255,238),1.6f)){
 g.DrawLine(p,x-w,y,x+w,y);if(v>.83&&i%4==0)g.DrawLine(p,x,y-3*v,x,y+3*v);}
 }
 if(!gentle){
 double elapsed=t%56;
 for(int i=0;i<5;i++){
 float x=(float)(elapsed*28-100-i*32),y=(float)(258-2.5*elapsed+12*Sin(elapsed*.46+i*.4)+((i%2==0)?1:-1)*i*7);
 if(x<0||x>692)continue;
 float span=7+i%3,dy=(float)(-2.2+3.1*Sin(elapsed*3.5+i*1.24+Sin(elapsed*2)));
 using(var p=new Pen(Color.FromArgb((int)(174*Math.Min(1,(692-x)/80)),22,57,85),1.35f)){
 g.DrawBezier(p,x-span,y+dy,x-span*.65f,y+dy-2,x-2,y-1,x,y+1);
 g.DrawBezier(p,x,y+1,x+2,y-1,x+span*.6f,y+dy-2,x+span,y+dy);}
 }}
 for(int i=90;i<118;i++){
 double u=(t*(.026+.018*seeds[i,1])+seeds[i,0])%1;
 double x=(1750*u-42)+8*Sin(i+t),y=810-97*Sq(u)+seeds[i,4]*100+13*Sin(i+t*.75);
 double fade=Math.Min(1,Math.Min(u,1-u)*10)*(.54+.4*Sin(t*1.7+i));
 Dot(i%2==0?2:3,x,y,13+seeds[i,2]*6,fade);}
 }
 void Transit(){
 double u=Ambience.Transit;if(gentle||u<0)return;
 float x=(float)(44+1560*u),y=(float)(227-185*u-57*Sin(Math.PI*u));
 double a=Math.Min(1,Math.Min(u,1-u)*7);
 var tail=new PointF(x-49,y+6);var nose=new PointF(x,y);
 using(var b=new LinearGradientBrush(nose,tail,Color.FromArgb((int)(155*a),115,221,255),Color.Transparent))
 using(var p=new Pen(b,1.6f))g.DrawLine(p,nose,tail);
 Dot(0,x-5,y,13,a*.8);
 using(var p=new Pen(Color.FromArgb((int)(240*a),255,239,204),1.5f))g.DrawLine(p,x-4,y,x+3,y-1);
 if(u*15%1<.17)Dot(2,x-2,y+2,9,a);
 } int prior=-1;double changed;static volatile string state28="Starting";public static string HoloState{get{return state28;}}
 void Draw(double t){
 g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;int env=Holo.Launching&&!gentle?3:Holo.Scene;
 if(env!=prior){prior=env;changed=t;}
 if(Away.Surface&&!Nav.Block){FieldMotion.Draw(g,t,Away.Site,true);g.Flush();return;}if(Away.Action!=0&&!Nav.Block)FieldMotion.Draw(g,t,Away.Site,false);Holo.Paint(g,t,env,Holo.Conditions,gentle);if(env==2)Nav.Overlay(g,t);
 if(env>=2&&env<=5){g.Flush();return;}
 if(Watch.Daylight){Morning(t);Transit();g.Flush();return;}
 for(int i=0;i<110;i++){
 double x=32+1600*seeds[i,0],y=8+seeds[i,1]*(x<690?333:x<1400?134:76);
 double p=.13+.83*Sq(.5+.5*Sin(t*(.55+seeds[i,2])+seeds[i,3]*6.28));
 Dot(i%5==0?2:0,x,y,4+seeds[i,4]*9,p);
 if(p>.69&&i%8==0){using(var pen=new Pen(Color.FromArgb((int)(410*(p-.69)),210,236,255),.65f)){
 g.DrawLine(pen,(float)x-4,(float)y,(float)x+4,(float)y);g.DrawLine(pen,(float)x,(float)y-6,(float)x,(float)y+6);}}
 }
 Transit();double period=24,pass=(t+period-2)%period;
 if(!gentle&&pass<2.25){
 double n=Math.Floor((t+period-2)/period),u=pass/2.25;
 float x=(float)(605+85*Sin(n*5)-350*u),y=(float)(22+40*Sq(Sin(n*3))+161*u);
 double a=Sin(Math.PI*u);var front=new PointF(x,y);var tail=new PointF(x+129,y-59);
 using(var b=new LinearGradientBrush(front,tail,Color.FromArgb((int)(235*a),225,248,255),Color.Transparent))
 using(var p=new Pen(b,1.65f))g.DrawLine(p,front,tail);
 Dot(0,x,y,18,a);}
 for(int i=110;i<150;i++){
 float y=(float)(711+seeds[i,0]*66),x=(float)(712+(seeds[i,1]-.5)*(172-(y-711)*.98)+7*Sin(t*.36+7*i));
 float f=(float)Sq(.5+.5*Sin(t*(.8+seeds[i,3])+i*7.9));
 float w=(float)(2+seeds[i,4]*17)*f;
 using(var pen=new Pen(Color.FromArgb((int)(153*f),255,222,147),1.05f))g.DrawLine(pen,x-w,y,x+w,y);}
 for(int i=150;i<180;i++){
 double phase=seeds[i,1]*6.28,x=55+1570*seeds[i,0]+27*Sin(t*.36+phase)+12*Sin(t*.54+i);
 double y=858-165*Sq(x/1672)+(seeds[i,2]-.5)*125+13*Sin(t*.53+i)+6*Sin(t*.92+phase);
 double p=Sq(.5+.5*Sin(t*(.74+.7*seeds[i,3])+i*2.36));
 Dot(i%7==0?3:1,x,y,17+21*seeds[i,5],p);}
 Dot(1,1482,594,27,.42+.12*Sin(t*4)+.1*Sin(t*2.37));
 Dot(1,1405,602,28,.32+.11*Sin(t*2.4));
 Dot(1,1582,578,46,.36+.1*Sin(t*1.38));
 g.Flush();
 }
 void Free(){
 if(Handle!=IntPtr.Zero)DestroyHandle();
 if(g!=null){g.Dispose();g=null;}if(canvas!=null){canvas.Dispose();canvas=null;}
 if(dc!=IntPtr.Zero){SelectObject(dc,old);DeleteDC(dc);dc=IntPtr.Zero;}
 if(dib!=IntPtr.Zero){DeleteObject(dib);dib=IntPtr.Zero;}
 }
 bool Attach(){
 var p=FindWindow("Progman",null);if(p==IntPtr.Zero)return false;
 var v=FindWindowEx(p,IntPtr.Zero,"SHELLDLL_DefView",null);if(v==IntPtr.Zero)return false;
 var bounds=Screen.PrimaryScreen.Bounds;
 if(p==host&&icons==v&&Handle!=IntPtr.Zero&&IsWindow(Handle)&&size==bounds.Size)return true;
  Free();host=p;icons=v;
 if(FindWindowEx(p,IntPtr.Zero,"WorkerW",null)==IntPtr.Zero){
 IntPtr unused;foreach(int j in new[]{0,1})SendMessageTimeout(p,0x52c,(IntPtr)13,(IntPtr)j,2,1000,out unused);}size=bounds.Size;
 CreateHandle(new CreateParams{Caption="Bajor • Dusk",X=0,Y=0,Width=size.Width,Height=size.Height,Style=unchecked((int)0x80000000),ExStyle=0x080800a0});
 dc=CreateCompatibleDC(IntPtr.Zero);
 int[] bi={40,size.Width,-size.Height,0x200001,0,0,0,0,0,0};
 dib=CreateDIBSection(dc,bi,0,out bits,IntPtr.Zero,0);if(bits==IntPtr.Zero)throw new IOException("DIB");
 old=SelectObject(dc,dib);canvas=new Bitmap(size.Width,size.Height,size.Width*4,PixelFormat.Format32bppPArgb,bits);
 g=Graphics.FromImage(canvas);g.ScaleTransform(size.Width/1672f,size.Height/941f);
 Place();
 return true;
 }
 protected override void WndProc(ref Message m){if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}base.WndProc(ref m);}
 long frames;
 void Place(){
 var above=GetWindow(host,3);
 if(above==Handle)return;
 if(!SetWindowPos(Handle,above,0,0,size.Width,size.Height,0x250))throw new IOException("Desktop order");
 }
 bool Covered(){
 var fg=GetForegroundWindow();if(fg==host||fg==IntPtr.Zero||fg==icons||fg==Handle||GetParent(fg)==host||fg==FindWindowEx(host,IntPtr.Zero,"WorkerW",null))return false;
 Rectangle r;if(!GetWindowRect(fg,out r))return false;
 return (IsZoomed(fg)&&r.Left<100&&r.Width>=size.Width-10)||(r.Left<=0&&r.Top<=0&&r.Width>=size.Width&&r.Height>=size.Height);}
 bool Current(){
 string f=Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop","Wallpaper","") as string;
 return Watch.Motion(f);}
 void ShowFrame(){
 Draw(time.Elapsed.TotalSeconds);Point zero=Point.Empty;int blend=0x01000000|((int)(255*Math.Min(1,(time.Elapsed.TotalSeconds-changed+.05)/.8))<<16);
 if(!UpdateLayeredWindow(Handle,IntPtr.Zero,IntPtr.Zero,ref size,dc,ref zero,0,ref blend,2))throw new IOException("Layer "+Marshal.GetLastWin32Error());
 }
 bool current;long due;bool shown;int lastScene=-1;
 int Tick(){
 if(lastScene!=Watch.Scene){lastScene=Watch.Scene;due=0;shown=false;}if(DateTime.UtcNow.Ticks>due){current=Current();due=DateTime.UtcNow.AddSeconds(6).Ticks;}
 if(!enabled||!current||Locked||Suspended||!Holo.Enabled||RedAlert.GamingNow||(!Away.Surface&&Holo.Scene==7)||(Mission.Still&&Mission.Current!=1)){state28=RedAlert.GamingNow?"Gaming pause":"Paused";
 time.Stop();if(Handle!=IntPtr.Zero)Free();shown=false;
 status=!enabled?"Off":!current?"Other wallpaper":RedAlert.Active?"Paused for Red Alert":"Paused";return 750;}
 if(!Attach()){status="Waiting for Explorer";return 2000;}
 Place();if(!shown||!Covered()){
 time.Start();ShowFrame();state28=Away.Surface?Away.Sites[Away.Site]:Nav.Active&&!Nav.Flying?Nav.Names[Nav.Location]:Holo.Names[prior];shown=true;
 frames++;if(frames%10==1)status=(gentle?"Gentle motion":Watch.Title)+"  "+frames;running.Set();return gentle?100:Holo.Quality==0?100:Holo.Quality==1?50:33;}
 state28="Covered";time.Stop();status="Paused while covered";return 700;
 }
 static void Loop(){
 using(var signal=new EventWaitHandle(false,EventResetMode.ManualReset,Signal))
 using(var clock=new System.Windows.Forms.Timer()){
 running=signal;var d=new Dusk();
 clock.Interval=50;clock.Tick+=(s,e)=>{
 if(ending){clock.Stop();Application.ExitThread();return;}
 try{clock.Interval=d.Tick();Holo.Report(state28);}catch(Exception ex){status=ex.Message;d.Free();clock.Interval=4000;}};
 clock.Start();Application.Run();d.Free();foreach(var b in d.glow)b.Dispose();}
 }
 public static void Setup(ContextMenuStrip menu){
 var sub=new ToolStripMenuItem("Animated desktop");menu.Items.Insert(1,sub);var note=sub.DropDownItems.Add(status);
 sub.DropDownOpening+=(s,e)=>note.Text=status;
 var on=new ToolStripMenuItem("Animate day and night"){Checked=enabled,CheckOnClick=true};
 var slow=new ToolStripMenuItem("Gentle motion • no birds or meteors"){Checked=gentle,CheckOnClick=true};
 on.Click+=(s,e)=>{enabled=on.Checked;Save("Dusk.disabled",!enabled);};
 slow.Click+=(s,e)=>{gentle=slow.Checked;Save("Dusk.gentle",gentle);};sub.DropDownItems.Add(on);sub.DropDownItems.Add(slow);
 thread=new Thread(Loop){IsBackground=true};thread.SetApartmentState(ApartmentState.STA);thread.Start();}
 static void Save(string f,bool active){try{string path=Path.Combine(root,f);if(active)File.WriteAllText(path,"1");else File.Delete(path);}catch{}}
 public static void Close(){ending=true;}
 public static bool CheckMotion(){
 var d=new Dusk();
 using(var b=new Bitmap(1672,941,PixelFormat.Format32bppPArgb))
 using(var draw=Graphics.FromImage(b)){
 d.g=draw;d.Draw(1.65);int count=0;
 for(int y=0;y<940;y+=2)for(int x=0;x<1672;x+=2)if(b.GetPixel(x,y).A>45)count++;
 Console.WriteLine(Watch.Title+" motion samples "+count);
 foreach(var item in d.glow)item.Dispose();return count>45;}
 }
 public static int Check(){
 var d=new Dusk();using(var signal=new EventWaitHandle(false,EventResetMode.ManualReset,Signal)){
 running=signal;try{
 if(!d.Current()||!d.Attach())return 90;
 var sw=Stopwatch.StartNew();for(int j=0;j<24;j++){d.time.Start();d.ShowFrame();Thread.Sleep(35);}
  Size dim=d.size;byte[] pixels=new byte[dim.Width*dim.Height*4];Marshal.Copy(d.bits,pixels,0,pixels.Length);int n=0;for(int i=3;i<pixels.Length;i+=4)if(pixels[i]>50)n++;
 Console.WriteLine("Visible pixels "+n+" at "+d.time.Elapsed.TotalSeconds);
 if(n<200)return 95;
 Console.WriteLine("24 frames ms "+sw.ElapsedMilliseconds+" child "+(GetParent(d.Handle)==IntPtr.Zero)+" above wallpaper "+(GetWindow(d.host,3)==d.Handle));
 if(GetParent(d.Handle)!=IntPtr.Zero||GetWindow(d.host,3)!=d.Handle)return 91;
 RedAlert.GamingNow=true;d.Tick();if(d.Handle!=IntPtr.Zero)return 92;
 RedAlert.GamingNow=false;d.Tick();return signal.WaitOne(0)?0:93;
 }catch(Exception ex){Console.WriteLine(ex.ToString());return 94;}finally{d.Free();}}}
}

















