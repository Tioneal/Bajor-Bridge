using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;

sealed class Telemetry:IDisposable{
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref Mem m);
 [DllImport("kernel32.dll")]static extern ulong GetTickCount64();
 [StructLayout(LayoutKind.Sequential)]struct Mem{public uint len,load;public ulong total,available,page,pagefree,virt,virtfree,ext;}
 [StructLayout(LayoutKind.Sequential)]struct Vram{public uint version;public ulong total,reserved,free,used;}
 [StructLayout(LayoutKind.Sequential)]struct Load{public uint gpu,mem;}
 const string Nv=@"C:\Windows\System32\nvml.dll";
 [DllImport(Nv)]static extern int nvmlInit_v2();
 [DllImport(Nv)]static extern int nvmlShutdown();
 [DllImport(Nv)]static extern int nvmlDeviceGetHandleByIndex_v2(uint i,out IntPtr h);
 [DllImport(Nv)]static extern int nvmlDeviceGetTemperature(IntPtr h,int type,out uint c);
 [DllImport(Nv)]static extern int nvmlDeviceGetFanSpeed(IntPtr h,out uint pct);
 [DllImport(Nv)]static extern int nvmlDeviceGetPowerUsage(IntPtr h,out uint mw);
 [DllImport(Nv)]static extern int nvmlDeviceGetMemoryInfo_v2(IntPtr h,ref Vram mem);
 [DllImport(Nv)]static extern int nvmlDeviceGetUtilizationRates(IntPtr h,out Load load);
 bool nv;IntPtr dev;
 ulong idle,busy;long rx,tx;double at;string nic="";
 readonly Stopwatch clock=Stopwatch.StartNew();
 public class Data{
 public double cpu=-1,gpu=-1,ram,mem,used,total,temp=-1,fan=-1,power=-1,chip=-1,rpm=-1,down=-1,up=-1;
 public bool libre;public string uptime;public double[] disks={-1,-1,-1},free={0,0,0};}
 int optionalCounter;double lastChip=-1,lastRpm=-1;public Telemetry(){
 try{nv=nvmlInit_v2()==0;if(nv)nvmlDeviceGetHandleByIndex_v2(0,out dev);}catch{}
 }
 public static bool Fresh(long age,double c){return age>=0&&age<TimeSpan.TicksPerSecond*15&&c>0&&c<130;}
 static void Optional(Data d){
 try{
 using(var f=MemoryMappedFile.OpenExisting(@"Local\BajorLibreCpu1",MemoryMappedFileRights.Read))
 using(var v=f.CreateViewAccessor(0,16,MemoryMappedFileAccess.Read)){
 long age=DateTime.UtcNow.Ticks-v.ReadInt64(0);double c=v.ReadDouble(8);
 if(Fresh(age,c)){d.chip=c;d.libre=true;}
 }
 }catch{}
 try{
 using(var f=MemoryMappedFile.OpenExisting(@"Global\HWiNFO_SENS_SM2",MemoryMappedFileRights.Read))
 using(var v=f.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read)){
 if(v.ReadUInt32(0)!=0x53695748)return;
 long start=v.ReadUInt32(32),step=v.ReadUInt32(36),count=v.ReadUInt32(40);
 if(step<316||count>8192||start+step*count>v.Capacity)return;
 byte[] name=new byte[128];
 for(int i=0;i<count;i++){
 long p=start+i*step;int type=v.ReadInt32(p);if(type!=1&&type!=3)continue;
 v.ReadArray(p+12,name,0,128);string s=System.Text.Encoding.ASCII.GetString(name).Split('\0')[0];
 double value=v.ReadDouble(p+284);
 if(!d.libre&&type==1&&s=="CPU (Tctl/Tdie)"&&value>0&&value<130)d.chip=value;
 if(type==3&&s.StartsWith("CPU Fan",StringComparison.OrdinalIgnoreCase)&&value>=0&&value<20000)d.rpm=value;
 }
 }}catch{}
 }
 public Data Health(){
 var d=new Data{mem=-1};Optional(d);
 var m=new Mem{len=64};if(GlobalMemoryStatusEx(ref m))d.mem=m.available/1073741824.0;
 uint c;if(dev!=IntPtr.Zero&&nvmlDeviceGetTemperature(dev,0,out c)==0)d.temp=c;
 return d;}
 public Data Read(){
 var d=new Data();ulong i,k,u;
 if(GetSystemTimes(out i,out k,out u)){ulong all=k+u;if(busy>0&&all>busy)d.cpu=Math.Max(0,100-100.0*(i-idle)/(all-busy));busy=all;idle=i;}
 var m=new Mem{len=64};if(GlobalMemoryStatusEx(ref m)){d.mem=m.total/1073741824.0;d.ram=(m.total-m.available)/1073741824.0;}
 var time=TimeSpan.FromMilliseconds(GetTickCount64());d.uptime=(time.Days>0?time.Days+"d  ":"")+time.ToString(@"hh\:mm\:ss");
 try{if(dev!=IntPtr.Zero){
 uint val;Vram vm=new Vram{version=(uint)Marshal.SizeOf(typeof(Vram))|(2u<<24)};Load l;
 if(nvmlDeviceGetTemperature(dev,0,out val)==0)d.temp=val;
 if(nvmlDeviceGetFanSpeed(dev,out val)==0)d.fan=val;
 if(nvmlDeviceGetPowerUsage(dev,out val)==0)d.power=val/1000.0;
 if(nvmlDeviceGetMemoryInfo_v2(dev,ref vm)==0){d.used=vm.used/1073741824.0;d.total=vm.total/1073741824.0;}
 if(nvmlDeviceGetUtilizationRates(dev,out l)==0)d.gpu=l.gpu;
 }}catch{}
 for(int n=0;n<3;n++)try{var drive=new DriveInfo("CDE"[n].ToString());if(drive.DriveType!=DriveType.Fixed||!drive.IsReady)continue;
 long free=drive.AvailableFreeSpace;d.disks[n]=1-free/(double)drive.TotalSize;d.free[n]=free/1073741824.0;}catch{}
 try{
 foreach(var a in NetworkInterface.GetAllNetworkInterfaces()){
 if(a.OperationalStatus!=OperationalStatus.Up||(a.NetworkInterfaceType!=NetworkInterfaceType.Ethernet&&a.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211)||a.GetIPProperties().GatewayAddresses.Count==0)continue;
 var b=a.GetIPStatistics();double now=clock.Elapsed.TotalSeconds;
 if(nic==a.Id&&now>at){d.down=Math.Max(0,(b.BytesReceived-rx)/(now-at));d.up=Math.Max(0,(b.BytesSent-tx)/(now-at));}
 nic=a.Id;rx=b.BytesReceived;tx=b.BytesSent;at=now;break;
 }
 }catch{}
 if(optionalCounter--<=0){Optional(d);lastChip=d.chip;lastRpm=d.rpm;optionalCounter=(d.chip<0&&d.rpm<0)?14:0;}else{d.chip=lastChip;d.rpm=lastRpm;}return d;
 }
 public void Dispose(){if(nv)nvmlShutdown();}
}
sealed class Engineering:Form{
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int ht,uint f);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Box b);
 [StructLayout(LayoutKind.Sequential)]struct Box{public int l,t,r,b;}
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
 static string disabled=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Engineering.disabled");
 readonly PrivateFontCollection fonts=new PrivateFontCollection();
 readonly Font head,mid,small,num;
 readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=2000};
 Telemetry meter;Telemetry.Data data=new Telemetry.Data();bool pending,ending;
 const int W=294,H=604;
 static Color amber{get{return Watch.ColorAt(0);}}static Color gold{get{return Watch.ColorAt(9);}}static Color purple{get{return Watch.ColorAt(2);}}static Color blue{get{return Watch.ColorAt(1);}}static Color mint{get{return Watch.ColorAt(3);}}static readonly Color ink=C("0D152E"),white=C("EEF2FF"),dim=C("B3C2DF"),track=C("293858");
 static Color C(string s){return ColorTranslator.FromHtml("#"+s);}
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x80000|0x20|0x80|0x08000000;return c;}}
 public Engineering(){
 AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;DoubleBuffered=true;BackColor=ink;Opacity=.94;
 fonts.AddFontFile(Path.GetFullPath("bebasneue-BebasNeue-Regular.ttf"));fonts.AddFontFile(Path.GetFullPath("mplusrounded1c-MPLUSRounded1c-Medium.ttf"));
 head=new Font(fonts.Families[0],28,GraphicsUnit.Pixel);mid=new Font(fonts.Families[0],19,GraphicsUnit.Pixel);
 small=new Font(fonts.Families[1],12,GraphicsUnit.Pixel);num=new Font("Consolas",14,FontStyle.Bold,GraphicsUnit.Pixel);
 Text="Bajor Engineering";ClientSize=new Size(W,H);using(var path=Rounded(0,0,W,H,22))Region=new Region(path);
 timer.Tick+=(s,e)=>Tick();
 }
 static GraphicsPath Rounded(float x,float y,float w,float h,float r){var p=new GraphicsPath();float a=2*r;p.AddArc(x,y,a,a,180,90);p.AddArc(x+w-a,y,a,a,270,90);p.AddArc(x+w-a,y+h-a,a,a,0,90);p.AddArc(x,y+h-a,a,a,90,90);p.CloseFigure();return p;}
 static void Fill(Graphics g,Color c,int x,int y,int w,int h,int r=0){if(w<1)return;using(var b=new SolidBrush(c)){if(r==0)g.FillRectangle(b,x,y,w,h);else using(var p=Rounded(x,y,w,h,Math.Min(w/2f,r)))g.FillPath(b,p);}}
 static void Txt(Graphics g,Font f,Color c,string t,int x,int y,int w,int h,bool right=false){
 using(var b=new SolidBrush(c))using(var fmt=new StringFormat{Alignment=right?StringAlignment.Far:StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(t,f,b,new Rectangle(x,y,w,h),fmt);}
 void Section(Graphics g,int y,string name,string id,Color c){
 Fill(g,c,12,y,270,23,11);Fill(g,ink,49,y,4,23);Fill(g,ink,228,y,4,23);
 Txt(g,mid,ink,id,22,y,26,24);Txt(g,mid,ink,name,62,y,165,24);}
 static string Val(double n,string unit){return n<0?"--":n.ToString("0")+unit;}
 void Bar(Graphics g,int y,string name,string val,double ratio,Color c){
 Txt(g,small,white,name,21,y,104,20);Txt(g,num,c,val,106,y,166,20,true);
 for(int i=0;i<28;i++){int x=22+9*i;Fill(g,track,x,y+24,7,6);int px=(int)Math.Ceiling((ratio*28-i)*7);if(px>0)Fill(g,c,x,y+24,Math.Min(7,px),6);}
 }
 static string Rate(double x){return x<0?"--":x>=1048576?(x/1048576).ToString("0.0")+" MiB/s":(x/1024).ToString("0.0")+" KiB/s";}
 void Draw(Graphics g){
 var d=data;g.Clear(ink);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
 Fill(g,amber,12,12,45,42,17);Fill(g,amber,34,12,36,8);Fill(g,amber,34,16,23,38);Fill(g,purple,74,12,138,8,4);Fill(g,blue,216,12,66,8,4);
 Txt(g,mid,ink,"DS9",21,26,36,24);Txt(g,head,gold,"ENGINEERING",65,22,161,37);Txt(g,small,dim,"OPS  01",205,29,70,22,true);
 Section(g,69,"CORE  /  7800X3D","01",amber);
 Bar(g,99,"CPU load",(d.chip>=0?Val(d.chip,"°C")+"   ":"")+Val(d.cpu,"%"),d.cpu/100,amber);
 Bar(g,139,"Memory",d.mem>0?d.ram.ToString("0.0")+" / "+d.mem.ToString("0.0")+" GiB":"--",d.mem>0?d.ram/d.mem:0,amber);
 Section(g,184,"GPU  /  4070 SUPER","02",purple);
 Bar(g,214,"GPU load",Val(d.temp,"°C")+"   "+Val(d.gpu,"%"),d.gpu/100,purple);
 Bar(g,254,"Video memory",d.total>0?d.used.ToString("0.0")+" / "+d.total.ToString("0.0")+" GiB":"--",d.total>0?d.used/d.total:0,purple);
 Txt(g,small,dim,"GPU fan",20,291,62,20);Txt(g,num,white,Val(d.fan,"%"),80,291,48,20);
 Txt(g,small,dim,"Power",148,291,52,20);Txt(g,num,white,Val(d.power," W"),198,291,74,20,true);
 Section(g,323,"STORAGE  /  USED","03",blue);
 for(int j=0;j<3;j++){int y=355+j*27;Txt(g,num,white,"CDE"[j]+":",20,y,26,19);Fill(g,track,48,y+6,93,7,3);Fill(g,blue,48,y+6,(int)Math.Ceiling(93*d.disks[j]),7,3);Txt(g,num,blue,d.disks[j]<0?"--":d.free[j].ToString("0")+" GiB free",140,y,133,19,true);}
 Section(g,444,"SUBSPACE  /  NETWORK","04",mint);
 Txt(g,small,dim,"Download",20,473,122,20);Txt(g,small,dim,"Upload",158,473,121,20);
 Txt(g,num,mint,Rate(d.down),20,494,132,22);Txt(g,num,mint,Rate(d.up),158,494,126,22);
 Fill(g,track,21,527,251,1);
 Txt(g,mid,gold,"UPTIME",20,534,88,23);Txt(g,num,white,d.uptime??"--",91,534,182,23,true);
 if(d.rpm>=0){Txt(g,small,dim,"CPU fan",20,557,100,20);Txt(g,num,white,Val(d.rpm," RPM"),146,557,125,20,true);}
 else{Txt(g,small,dim,"BAJOR  /  DEEP SPACE NINE",20,556,260,20);}
 Fill(g,purple,14,584,51,7,3);Fill(g,blue,69,584,81,7);Fill(g,amber,154,584,125,7,3);
 }
 protected override void OnPaint(PaintEventArgs e){Draw(e.Graphics);}
 public void Preview(){
 using(var m=new Telemetry()){m.Read();Thread.Sleep(1200);data=m.Read();}
 using(var b=new Bitmap(W,H))using(var g=Graphics.FromImage(b)){Draw(g);b.Save("Engineering.png",ImageFormat.Png);}
 }
 void Position(){
 var a=Screen.PrimaryScreen.WorkingArea;
 var r=new Rectangle(a.Left+104,a.Top+Math.Max(0,(a.Height-H)/2),W,H);
 if(Bounds!=r)Bounds=r;
 if(!Visible)Show();
 SetWindowPos(Handle,new IntPtr(1),0,0,0,0,0x13);
 }
 void Tick(){
 if(ending||pending||RedAlert.Active)return;
 if(!Visible||WindowState==FormWindowState.Minimized){WindowState=FormWindowState.Normal;Position();}
 Box b;IntPtr h=GetForegroundWindow();uint p,s;GetWindowThreadProcessId(h,out p);GetWindowThreadProcessId(GetShellWindow(),out s);
 if(data.cpu>=0&&p!=s&&GetWindowRect(h,out b)&&new Rectangle(b.l,b.t,b.r-b.l,b.b-b.t).Contains(Screen.PrimaryScreen.Bounds))return;
 pending=true;
 ThreadPool.QueueUserWorkItem(delegate{
 try{if(meter==null)meter=new Telemetry();var snap=meter.Read();
 if(!ending)BeginInvoke(new Action(()=>{pending=false;if(RedAlert.Active){meter.Dispose();meter=null;return;}data=snap;Invalidate();}));}
 catch{pending=false;}
 });
 }
  public void Gaming(bool active){
 if(active){timer.Stop();Hide();if(!pending&&meter!=null){meter.Dispose();meter=null;}}
 else if(!File.Exists(disabled)){Position();timer.Start();Tick();}
 }
 public void Setup(ContextMenuStrip menu){
 var item=new ToolStripMenuItem("Show engineering panel"){Checked=!File.Exists(disabled),CheckOnClick=true};
 item.CheckedChanged+=(s,e)=>{try{if(item.Checked)File.Delete(disabled);else File.WriteAllText(disabled,"off");}catch{}if(item.Checked&&!RedAlert.Active){Position();timer.Start();Tick();}else{timer.Stop();Hide();}};
 menu.Items.Add(item);if(item.Checked&&!RedAlert.Active){Position();timer.Start();Tick();}
 }
 protected override void Dispose(bool disposing){
 if(disposing&&!ending){ending=true;timer.Dispose();if(!pending&&meter!=null)meter.Dispose();head.Dispose();mid.Dispose();small.Dispose();num.Dispose();fonts.Dispose();}
 base.Dispose(disposing);}
}






