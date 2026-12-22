using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Collections.Generic;
using System.Globalization;
using T=System.Threading;

sealed class Captain:Form {
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string logs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DesktopPersonalization","CaptainsLog");
 const string signalName=@"Local\BajorCaptain_41DF9D";
 static Captain instance;
 static T.EventWaitHandle signal;
 static T.RegisteredWaitHandle waiter;
 static int reading;
 static volatile bool stop;
 static volatile string feedback="";
 internal static bool Reading{get{return T.Volatile.Read(ref reading)!=0;}}
 static bool Blocked{get{return Voice.BlockBrief||RedAlert.Active;}}
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool ReleaseCapture();
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern IntPtr FindWindow(string cls,string name);
 internal static void Setup(Control owner,ContextMenuStrip menu){
 signal=new T.EventWaitHandle(false,T.EventResetMode.AutoReset,signalName);
 waiter=T.ThreadPool.RegisterWaitForSingleObject(signal,(s,b)=>{try{owner.BeginInvoke(new Action(Open));}catch(InvalidOperationException){}},null,-1,false);
 menu.Items.Insert(0,new ToolStripMenuItem("Captain’s dashboard",null,(s,e)=>Open()));
 }
 internal static void Request(){try{using(var ev=T.EventWaitHandle.OpenExisting(signalName))ev.Set();}catch(T.WaitHandleCannotBeOpenedException){}}
 internal static void Shutdown(){stop=true;if(waiter!=null)waiter.Unregister(null);if(signal!=null)signal.Dispose();if(instance!=null&&!instance.IsDisposed)instance.Close();}
 internal static void Open(){
 try{if(instance==null||instance.IsDisposed)instance=new Captain(logs,false);
 if(instance.WindowState==FormWindowState.Minimized)instance.WindowState=FormWindowState.Normal;
 if(!instance.Visible)instance.Show();instance.BringToFront();instance.Activate();SetForegroundWindow(instance.Handle);}
 catch(Exception ex){MessageBox.Show(ex.Message,"Captain’s dashboard");}}
 static string Greeting(DateTime d){return "Good "+(d.Hour<12?"morning":d.Hour<18?"afternoon":"evening")+", Captain";}
 static string Brief(DateTime now,Telemetry.Data d,string weather,string net){
 string s=Greeting(now)+". It is "+now.ToString("dddd, MMMM d, h:mm tt",CultureInfo.GetCultureInfo("en-US"))+". "+Watch.Title+" is in effect. ";
 if(!String.IsNullOrWhiteSpace(weather))s+="Local weather. "+weather.Replace("°F"," degrees Fahrenheit, ").Replace("°C"," degrees Celsius, ").Replace("−","minus ")+". ";
 if(!String.IsNullOrWhiteSpace(net))s+=net+". ";
 if(d.chip>0)s+="Processor temperature, "+Math.Round(d.chip)+" degrees Celsius. ";
 if(d.temp>0)s+="Graphics temperature, "+Math.Round(d.temp)+" degrees Celsius. ";
 if(d.mem>0)s+=Math.Round(d.mem-d.ram)+" gigabytes of memory available. ";
 for(int i=0;i<3;i++)if(d.disks[i]>=0&&(i==0||d.disks[i]>.95))s+=(d.disks[i]>.95?"Low storage. ":"")+"Drive "+"CDE"[i]+" has "+Math.Round(d.free[i])+" gigabytes free. ";
 return s+"End of briefing.";}
 internal static void RequestBrief(){
 if(Blocked||T.Interlocked.CompareExchange(ref reading,1,0)!=0)return;
 stop=false;feedback="";
 T.ThreadPool.QueueUserWorkItem(delegate{
 try{lock(AlertSounds.gate){
 if(stop||Blocked)return;
 using(var meter=new Telemetry())using(var synth=new SpeechSynthesizer()){
 var text=Brief(DateTime.Now,meter.Read(),Live.Weather,StationMonitor.Network);
 synth.SelectVoice("Microsoft Zira Desktop");
 if(stop||Blocked)return;
 var prompt=synth.SpeakAsync(text);
 while(!prompt.IsCompleted){if(stop||Blocked){synth.SpeakAsyncCancelAll();return;}T.Thread.Sleep(100);}
 feedback="Last briefing   "+DateTime.Now.ToString("h:mm tt");}
 }}catch{feedback="Check your audio output";}
 finally{Voice.BriefEnded();T.Interlocked.Exchange(ref reading,0);}
 });}
 readonly Timer timer=new Timer{Interval=1000};
 readonly Timer saver=new Timer{Interval=400};
 readonly TextBox notes=new TextBox();
 readonly string dir;
 readonly bool testing;
 DateTime day=DateTime.Today;bool dirty,loading;string saveStatus="Local only";
 readonly PrivateFontCollection family=new PrivateFontCollection();
 readonly Font title,huge,mid,small,body,detail,editor;
 Bitmap scene;int sceneId=-1;
 readonly Telemetry meter=new Telemetry();
 Telemetry.Data stats=new Telemetry.Data();
 readonly List<Bitmap> covers=new List<Bitmap>();
 GameDeck.Entry[] picks=new GameDeck.Entry[0];int count,favorites;
 int hover=-1,counter;bool acquiring,done;readonly object meterLock=new object();
 static readonly Color ink=C("090E20"),panel=C("121D37"),field=C("192748"),muted=C("B0C4E1"),paper=C("FFF1D7"),red=C("FF897D");
 static Color C(string h){return ColorTranslator.FromHtml("#"+h);}
 static Rectangle R(int x,int y,int w,int h){return new Rectangle(x,y,w,h);}
 static Rectangle HitBox(int i){
 switch(i){
 case 0:return R(1116,17,42,32);case 1:return R(1066,17,42,32);
 case 2:return R(48,207,230,47);case 3:return R(904,315,36,30);
 case 4:return R(1096,315,36,30);case 5:return R(947,315,142,30);
 case 6:return R(941,650,191,43);
 default:return R(454+(i-7)*106,525,96,144);}}
 void LoadScene(){if(sceneId==Watch.Scene)return;try{
 using(var src=new Bitmap(Watch.Art)){var b=new Bitmap(1136,214);using(var g=Graphics.FromImage(b)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(src,R(0,0,1136,214),R(0,78,src.Width,315),GraphicsUnit.Pixel);}
 if(scene!=null)scene.Dispose();scene=b;sceneId=Watch.Scene;}}catch{}}
 void LoadGames(){
 var next=GameDeck.Picks(out favorites,out count);if(picks.SequenceEqual(next))return;
 foreach(var cover in covers)cover.Dispose();covers.Clear();picks=next;
 foreach(var game in picks){try{using(var b=new Bitmap(Path.Combine(root,"Covers",game.id+".jpg")))covers.Add(new Bitmap(b,192,288));}
 catch{covers.Add(new Bitmap(96,144));}}}
 string LogFile{get{return Path.Combine(dir,day.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)+".txt");}}
 bool SaveLog(){
 saver.Stop();if(!dirty)return true;
 try{string f=LogFile;File.WriteAllText(f+".tmp",notes.Text);if(File.Exists(f))File.Replace(f+".tmp",f,null);else File.Move(f+".tmp",f);
 dirty=false;saveStatus="Saved locally";Invalidate();return true;}
 catch{saveStatus="Save failed • keep this window open";Invalidate();return false;}}
 void Day(DateTime d){
 if(d.Date>DateTime.Today||!SaveLog())return;
 loading=true;try{day=d.Date;string file=LogFile;
 notes.Text=File.Exists(file)?File.ReadAllText(file):"";notes.ReadOnly=false;saveStatus=File.Exists(file)?"Saved locally":"Local only";}
 catch{notes.Text="";notes.ReadOnly=true;saveStatus="Entry unavailable";}finally{loading=false;}Invalidate();}
 void Sample(){
 if(done||acquiring)return;acquiring=true;
 T.ThreadPool.QueueUserWorkItem(delegate{
 try{Telemetry.Data v;lock(meterLock){if(done)return;v=meter.Read();}
 if(!done)BeginInvoke(new Action(()=>{acquiring=false;stats=v;Invalidate();}));}
 catch{acquiring=false;}});}
 Captain(string path,bool test){
 testing=test;dir=path;Directory.CreateDirectory(dir);Text="Bajor • Captain’s dashboard";Icon=new Icon(Path.Combine(root,"Bridge.ico"));
 BackColor=ink;ClientSize=new Size(1180,752);DoubleBuffered=true;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.CenterScreen;KeyPreview=true;
 family.AddFontFile(Path.Combine(root,"bebasneue-BebasNeue-Regular.ttf"));
 title=new Font(family.Families[0],34,GraphicsUnit.Pixel);huge=new Font(family.Families[0],55,GraphicsUnit.Pixel);
 mid=new Font(family.Families[0],25,GraphicsUnit.Pixel);small=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel);
 body=new Font("Segoe UI",16,FontStyle.Bold,GraphicsUnit.Pixel);detail=new Font("Segoe UI",14,GraphicsUnit.Pixel);editor=new Font("Segoe UI",16,GraphicsUnit.Pixel);
 notes.Bounds=R(466,367,650,73);notes.Multiline=true;notes.ScrollBars=ScrollBars.Vertical;notes.BorderStyle=BorderStyle.None;notes.Font=editor;
 notes.BackColor=field;notes.ForeColor=paper;notes.MaxLength=24000;notes.TabStop=true;notes.AccessibleName="Captain’s log entry";notes.AcceptsReturn=true;
 notes.TextChanged+=(s,e)=>{if(!loading){dirty=true;saveStatus="Saving…";saver.Stop();saver.Start();Invalidate();}};
 saver.Tick+=(s,e)=>SaveLog();Controls.Add(notes);Day(DateTime.Today);
 LoadScene();LoadGames();
 Activated+=(s,e)=>{LoadGames();Invalidate();};
 FormClosing+=(s,e)=>{if(!SaveLog()&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
 Deactivate+=(s,e)=>SaveLog();
 Shown+=(s,e)=>{if(!testing){Sample();timer.Start();}};
 DateTime today=DateTime.Today;
 timer.Tick+=(s,e)=>{if(WindowState==FormWindowState.Minimized)return;
 if(today!=DateTime.Today){if(day==today&&SaveLog())Day(DateTime.Today);today=DateTime.Today;}
 LoadScene();if(++counter%2==0)Sample();Invalidate();};
 }
 static void Box(Graphics g,Rectangle r,Color c){using(var b=new SolidBrush(c))g.FillRectangle(b,r);}
 static void Pill(Graphics g,Rectangle r,Color c){
 using(var b=new SolidBrush(c)){int h=r.Height;g.FillEllipse(b,r.X,r.Y,h,h);g.FillEllipse(b,r.Right-h,r.Y,h,h);g.FillRectangle(b,r.X+h/2,r.Y,r.Width-h,h);}}
 static void Txt(Graphics g,string s,Font f,Color c,Rectangle r,int align=0){
 using(var b=new SolidBrush(c))using(var fmt=new StringFormat{Alignment=(StringAlignment)align,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})g.DrawString(s,f,b,r,fmt);}
 void Button(Graphics g,int id,string label,Color c,Font f){var r=HitBox(id);Pill(g,r,hover==id?paper:c);Txt(g,label,f,ink,r,1);}
 static void Bar(Graphics g,int x,int y,int w,double p,Color c){Box(g,R(x,y,w,7),field);if(p>=0)Box(g,R(x,y,(int)(Math.Min(p,1)*w),7),c);}
 static string Num(double n,string units){return n<0?"—":Math.Round(n)+units;}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.Clear(ink);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
 var gold=Watch.ColorAt(0);var blue=Watch.ColorAt(1);var purple=Watch.ColorAt(2);var teal=Watch.ColorAt(3);var now=DateTime.Now;
 Pill(g,R(22,17,123,32),gold);Box(g,R(86,17,59,32),gold);Txt(g,"LCARS   14",mid,ink,R(22,17,123,32),1);
 Txt(g,"CAPTAIN’S DASHBOARD",title,paper,R(158,10,315,48));
 Box(g,R(452,21,165,24),blue);Box(g,R(624,21,68,24),purple);Box(g,R(699,21,137,24),gold);
 Pill(g,R(846,17,209,32),RedAlert.Active?red:teal);Txt(g,Watch.Title.ToUpperInvariant()+"    /    BAJOR",small,ink,R(846,17,209,32),1);
 Button(g,0,"×",red,body);Button(g,1,"−",blue,body);
 var banner=R(22,64,1136,214);if(scene!=null)g.DrawImageUnscaled(scene,22,64);
 using(var b=new LinearGradientBrush(banner,Color.FromArgb(240,7,14,34),Color.FromArgb(22,7,14,34),0f)){
 b.Blend=new Blend{Positions=new float[]{0,.31f,.57f,.77f,1},Factors=new float[]{0,.12f,.97f,.92f,.26f}};g.FillRectangle(b,banner);}
 Txt(g,now.ToString("dddd, MMMM d, yyyy").ToUpperInvariant(),body,teal,R(49,82,520,32));
 Txt(g,Greeting(now),huge,paper,R(45,115,630,83));
 Button(g,2,Reading?"Stop briefing":RedAlert.Active?"Briefing paused":"Daily briefing   ▶",Reading?red:gold,body);
 Txt(g,Reading?"Speaking…":feedback==""?"On request only":feedback,detail,paper,R(292,211,245,39));
 Txt(g,now.ToString("h:mm tt"),title,paper,R(913,89,214,49),2);
 string weather=Live.Weather;Txt(g,weather==""?"Weather unavailable":weather,body,paper,R(862,139,265,36),2);
 Txt(g,StationMonitor.Network,detail,teal,R(864,173,263,31),2);
 Box(g,R(22,295,392,411),panel);Box(g,R(22,295,9,411),teal);
 Txt(g,"ENGINEERING",title,teal,R(50,306,215,48));Txt(g,stats.uptime==null?"Sampling…":"Uptime   "+stats.uptime,small,muted,R(238,314,146,32),2);
 string[] names={"Processor","Graphics","Memory"};Color[] colors={blue,purple,gold};
 for(int i=0;i<3;i++){int y=369+i*55;double v=i==0?stats.cpu:i==1?stats.gpu:stats.mem>0?100*stats.ram/stats.mem:-1;
 double temp=i==0?stats.chip:stats.temp;
 Txt(g,names[i],body,paper,R(51,y,110,28));Txt(g,i==2?(stats.mem>0?stats.ram.ToString("F1")+" / "+Math.Round(stats.mem)+" GiB":"—"):Num(temp,"°C"),body,i!=2&&temp>=(i==0?85:87)?red:colors[i],R(154,y,155,28),2);
 Txt(g,Num(v,"%"),body,muted,R(319,y,64,28),2);Bar(g,53,y+32,328,v/100,colors[i]);}
 Txt(g,"STORAGE",mid,gold,R(51,538,145,34));Txt(g,"FREE SPACE",small,muted,R(241,537,142,36),2);
 for(int i=0;i<3;i++){int y=579+i*36;Txt(g,"CDE"[i]+":\\",body,paper,R(52,y,39,28));Bar(g,91,y+11,168,stats.disks[i],stats.disks[i]>.95?red:blue);Txt(g,stats.disks[i]<0?"—":Num(stats.free[i]," GiB"),detail,paper,R(262,y,119,28),2);}
 Box(g,R(431,295,727,182),panel);Box(g,R(431,295,9,182),gold);
 Txt(g,"CAPTAIN’S LOG",title,gold,R(454,306,225,46));Txt(g,saveStatus,small,muted,R(644,314,251,32));
 Button(g,3,"‹",purple,body);Button(g,4,"›",day.Date==DateTime.Today?muted:purple,body);
 Button(g,5,day.Date==DateTime.Today?"TODAY":day.ToString("MMM d, yyyy"),blue,small);
 Box(g,R(454,356,678,96),field);
 Box(g,R(431,493,727,213),panel);Box(g,R(431,493,9,213),purple);
 for(int j=0;j<covers.Count;j++){var r=HitBox(7+j);g.DrawImage(covers[j],r);
 if(j<favorites){Pill(g,R(r.Left+4,r.Top+4,23,23),gold);Txt(g,"★",small,ink,R(r.Left+4,r.Top+4,23,23),1);}
 if(hover==7+j)using(var p=new Pen(gold,3))g.DrawRectangle(p,Rectangle.Inflate(r,2,2));}
 Txt(g,"HOLODECK",title,purple,R(889,517,248,47));Txt(g,count+" installed    /    "+favorites+" favorites",body,paper,R(889,567,250,34));
 Txt(g,favorites>0?"Favorites shown first":"Select a cover for details",detail,muted,R(889,603,250,30));
 Button(g,6,"Game library   ›",purple,body);
 Pill(g,R(22,720,161,16),blue);Box(g,R(191,720,189,16),purple);
 Txt(g,"F5   Briefing        Ctrl + S   Save log        Esc   Close",small,muted,R(384,711,411,34),1);
 Box(g,R(799,720,175,16),teal);Pill(g,R(982,720,176,16),gold);}
 int Hit(Point p){for(int i=0;i<7+covers.Count;i++)if(HitBox(i).Contains(p))return i;return -1;}
 protected override void OnMouseMove(MouseEventArgs e){int i=Hit(e.Location);if(i!=hover){hover=i;Cursor=i>=0?Cursors.Hand:Cursors.Default;Invalidate();}}
 void Toggle(){if(Reading)stop=true;else RequestBrief();Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){
 if(e.Button!=MouseButtons.Left||testing)return;
 int i=Hit(e.Location);if(i<0){if(e.Y<60){ReleaseCapture();SendMessage(Handle,161,(IntPtr)2,IntPtr.Zero);}return;}
 if(i==0)Close();else if(i==1)WindowState=FormWindowState.Minimized;else if(i==2)Toggle();
 else if(i==3)Day(day.AddDays(-1));else if(i==4)Day(day.AddDays(1));else if(i==5)Day(DateTime.Today);
 else if(i==6)GameDeck.Open();else GameDeck.ShowEntry(picks[i-7]);}
 protected override bool ProcessCmdKey(ref Message msg,Keys k){
 if(k==Keys.Escape)Close();else if(k==Keys.F5)Toggle();else if(k==(Keys.Control|Keys.S))SaveLog();else return base.ProcessCmdKey(ref msg,k);return true;}
 protected override void Dispose(bool disposing){
 if(disposing&&!done){done=true;timer.Dispose();saver.Dispose();if(scene!=null)scene.Dispose();foreach(var b in covers)b.Dispose();
 foreach(var f in new[]{title,huge,mid,small,body,detail,editor})f.Dispose();family.Dispose();
 T.ThreadPool.QueueUserWorkItem(_=>{lock(meterLock)meter.Dispose();});}base.Dispose(disposing);}
 public static int Check(){
 string tmp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
 try{try{Live.Read(FindWindow("Shell_TrayWnd",null),new List<StartBadge.Tile>());}catch{}
 using(var f=new Captain(tmp,true)){
 f.stats=f.meter.Read();T.Thread.Sleep(450);f.stats=f.meter.Read();
 f.notes.Text="Private sample";f.Day(DateTime.Today.AddDays(-1));if(f.notes.Text!="")return 121;
 f.Day(DateTime.Today);if(f.notes.Text!="Private sample")return 122;if(Brief(DateTime.Now,f.stats,Live.Weather,StationMonitor.Network).Contains(f.notes.Text))return 127;f.notes.Text="";f.SaveLog();f.saveStatus="Local only";
 var text=Brief(DateTime.Now,f.stats,Live.Weather,StationMonitor.Network);Console.WriteLine(text);
 if(text.Contains("Private sample")||Reading||f.covers.Count!=4||f.scene==null)return 123;
 RedAlert.Active=true;RequestBrief();if(Reading)return 124;RedAlert.Active=false;
 using(var v=new SpeechSynthesizer())using(var audio=new MemoryStream()){v.SelectVoice("Microsoft Zira Desktop");v.SetOutputToWaveStream(audio);v.Speak(text);v.SetOutputToNull();if(audio.Length<20000)return 125;}
 using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,f.ClientRectangle);b.Save("Dashboard.png",ImageFormat.Png);}
 return 0;}}catch(Exception ex){Console.WriteLine(ex.ToString());return 126;}
 finally{foreach(var d in new[]{DateTime.Today,DateTime.Today.AddDays(-1)})File.Delete(Path.Combine(tmp,d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)+".txt"));Directory.Delete(tmp);}}
}


