using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;

sealed class GameDeck:Form {
 internal sealed class Entry {
 public string id,title,platform,genre,file,target;
 public Entry(string id,string name,string platform,string genre,string file,string target){
 this.id=id;title=name;this.platform=platform;this.genre=genre;this.file=file;this.target=target;}
 public ProcessStartInfo StartInfo(){
 if(platform=="Xbox")return new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),@"shell:AppsFolder\"+target){UseShellExecute=true};
 if(platform=="EA")return new ProcessStartInfo(target){WorkingDirectory=Path.GetDirectoryName(target),UseShellExecute=true};
 return new ProcessStartInfo("steam://rungameid/"+id){UseShellExecute=true};}
 public bool Installed(){return File.Exists(file)&&(platform!="EA"||File.Exists(target));}
 }
 const string S=@"E:\SteamLibrary\steamapps\common\",X=@"E:\xbox\",B=@"E:\EA\Battlefield 6\";
 static readonly Entry[] games={
 new Entry("1808500","ARC Raiders","Xbox","Extraction shooter",X+@"ARC Raiders\Content\PioneerGame\Binaries\WinGDK\PioneerGame.exe","Embark.arc-raiders_kd876xf6dde24!AppARCRaidersShipping"),
 new Entry("2807960","Battlefield 6","EA","First-person shooter",B+"bf6.exe",B+"EAAntiCheat.GameServiceLauncher.exe"),
 new Entry("409720","BioShock 2 Remastered","Steam","First-person shooter",S+@"BioShock 2 Remastered\Build\Final\Bioshock2HD.exe",""),
 new Entry("2806050","Halo: Campaign Evolved","Xbox","First-person shooter",X+@"Halo- Campaign Evolved\Content\Meteorite\Binaries\WinGDK\HaloCampaignEvolved.exe","Microsoft.198377053870B_8wekyb3d8bbwe!AppHaloCampaignEvolvedShipping"),
 new Entry("394360","Hearts of Iron IV","Steam","Grand strategy",S+@"Hearts of Iron IV\hoi4.exe",""),
 new Entry("236390","War Thunder","Steam","Vehicle combat",S+@"War Thunder\win64\aces.exe","")};
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DesktopPersonalization","Holodeck");
 static readonly string signalName=@"Local\BajorHolodeck_41DF9D";
 static System.Threading.EventWaitHandle signal;
 static System.Threading.RegisteredWaitHandle waiter;
 public static void Listen(Control owner){
 signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,signalName);
 waiter=System.Threading.ThreadPool.RegisterWaitForSingleObject(signal,(state,timeout)=>{
 try{if(!owner.IsDisposed)owner.BeginInvoke(new Action(Open));}catch(InvalidOperationException){}
 },null,-1,false);}
 public static void Request(){try{using(var evt=System.Threading.EventWaitHandle.OpenExisting(signalName))evt.Set();}catch(System.Threading.WaitHandleCannotBeOpenedException){}}
 static GameDeck window;internal static RedAlert Alert;
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool ReleaseCapture();
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 internal static Entry[] Picks(out int favorites,out int installed){
 var ids=new HashSet<string>();string last="";
 try{string path=Path.Combine(data,"favorites.txt");if(File.Exists(path))ids.UnionWith(File.ReadAllLines(path));
 path=Path.Combine(data,"selection.txt");if(File.Exists(path))last=File.ReadAllText(path);}catch{}
 var all=games.Where(x=>x.Installed()).ToArray();installed=all.Length;favorites=all.Count(a=>ids.Contains(a.id));
 return all.OrderByDescending(a=>ids.Contains(a.id)).ThenByDescending(a=>a.id==last).Take(4).ToArray();}
 internal static void ShowEntry(Entry a){Open();if(window!=null&&!window.IsDisposed){window.Filter(0);if(window.visible.Contains(a))window.Choose(a);}}
 public static void Open(){
 try{if(window==null||window.IsDisposed)window=new GameDeck(data);
 if(window.WindowState==FormWindowState.Minimized)window.WindowState=FormWindowState.Normal;
 if(!window.Visible)window.Show();window.BringToFront();window.Activate();SetForegroundWindow(window.Handle);}
 catch(Exception ex){MessageBox.Show(ex.Message,"Bajor • Game library");}}
 public static void Shutdown(){if(waiter!=null)waiter.Unregister(null);if(signal!=null)signal.Dispose();if(window!=null&&!window.IsDisposed)window.Close();}
 readonly string folder;
 readonly HashSet<string> stars=new HashSet<string>();
 readonly List<Entry> visible=new List<Entry>();
 readonly Dictionary<string,Bitmap> posters=new Dictionary<string,Bitmap>();
 Bitmap hero;Entry selected;
 readonly PrivateFontCollection fonts=new PrivateFontCollection();
 readonly Font display,headline,compact,body,tiny;
 readonly Timer tick=new Timer();
 static readonly Color ink=Hex("090E20"),gold=Hex("FFBF83"),violet=Hex("C4A7F7"),blue=Hex("9DBFF8"),teal=Hex("88DCCB"),muted=Hex("AEC0DE"),white=Hex("FFF3DC"),red=Hex("FF827D");
 static Color Hex(string s){return ColorTranslator.FromHtml("#"+s);}
 static Color Platform(string s){return s=="Xbox"?teal:s=="EA"?gold:blue;}
 static readonly string[] tabs={"All games","Favorites","Steam","Xbox","EA"};
 static Rectangle Tab(int i){return new Rectangle(154+i*130,359,122,38);}
 static Rectangle Card(int i){return new Rectangle(154+i*174,419,160,240);}
 static Rectangle Star(int i){var r=Card(i);return new Rectangle(r.Right-41,r.Top+7,34,34);}
 static readonly Rectangle play=new Rectangle(187,271,153,49),fav=new Rectangle(351,271,49,49),exit=new Rectangle(1146,19,38,32),min=new Rectangle(1099,19,38,32);
 int filter,hot=-1;string lastStatus;
 bool preview;
 public GameDeck(string dir,bool testing=false){
 folder=dir;preview=testing;Directory.CreateDirectory(folder);
 var saved=Path.Combine(dir,"favorites.txt");if(File.Exists(saved))foreach(var id in File.ReadAllLines(saved))stars.Add(id);
 fonts.AddFontFile(Path.Combine(root,"bebasneue-BebasNeue-Regular.ttf"));
 display=new Font(fonts.Families[0],65,GraphicsUnit.Pixel);headline=new Font(fonts.Families[0],33,GraphicsUnit.Pixel);
 compact=new Font(fonts.Families[0],21,GraphicsUnit.Pixel);body=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel);tiny=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel);
 Icon=new Icon(Path.Combine(root,"Bridge.ico"));Text="Bajor • Game library";StartPosition=FormStartPosition.CenterScreen;
 FormBorderStyle=FormBorderStyle.None;BackColor=ink;ClientSize=new Size(1210,758);DoubleBuffered=true;KeyPreview=true;
 foreach(var a in games)if(a.Installed())posters[a.id]=LoadArt(a.id+".jpg",320,480);
 Filter(0);string path=Path.Combine(dir,"selection.txt");
 if(File.Exists(path)){string id=File.ReadAllText(path);var found=visible.Find(x=>x.id==id);if(found!=null)Choose(found);}
 tick.Interval=1400;tick.Tick+=(s,e)=>{if(lastStatus!=Status())Invalidate();};if(!testing)tick.Start();
 }
 Bitmap LoadArt(string name,int width,int height){
 string path=Path.Combine(root,"Covers",name);if(!File.Exists(path))return null;
 using(var src=new Bitmap(path)){var b=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
 using(var g=Graphics.FromImage(b)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(src,new Rectangle(0,0,width,height));}return b;}}
 void Choose(Entry a){
 if(selected==a)return;selected=a;if(hero!=null)hero.Dispose();hero=a==null?null:LoadArt(a.id+"-hero.jpg",1600,517);
 Invalidate();}
 void Filter(int f){
 filter=f;visible.Clear();visible.AddRange(games.Where(a=>posters.ContainsKey(a.id)&&(f==0||(f==1?stars.Contains(a.id):a.platform==tabs[f]))));
 if(!visible.Contains(selected))Choose(visible.FirstOrDefault());hot=-1;Invalidate();}
 void Favorite(Entry a){
 if(a==null)return;bool added=stars.Add(a.id);if(!added)stars.Remove(a.id);
 try{var file=Path.Combine(folder,"favorites.txt");File.WriteAllLines(file+".new",stars);if(File.Exists(file))File.Replace(file+".new",file,null);else File.Move(file+".new",file);}
 catch(Exception ex){if(added)stars.Remove(a.id);else stars.Add(a.id);MessageBox.Show(ex.Message,"Favorites");return;}
 if(filter==1)Filter(1);Invalidate();}
 void Launch(){
 if(selected==null||preview)return;
 try{if(!selected.Installed())throw new IOException("Game files have moved. Check the installation in "+selected.platform+".");
 Process.Start(selected.StartInfo());Holo.Launch();Close();}
 catch(Exception ex){MessageBox.Show(ex.Message,"Could not open "+selected.title);}}
 protected override void OnFormClosed(FormClosedEventArgs e){
 if(!preview&&selected!=null)try{File.WriteAllText(Path.Combine(folder,"selection.txt"),selected.id);}catch{}
 base.OnFormClosed(e);}
 protected override void Dispose(bool disposing){if(disposing){tick.Dispose();if(hero!=null)hero.Dispose();foreach(var b in posters.Values)if(b!=null)b.Dispose();foreach(var f in new[]{display,headline,compact,body,tiny})f.Dispose();fonts.Dispose();}base.Dispose(disposing);}
 static void Box(Graphics g,Color c,int x,int y,int w,int h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
 static void Pill(Graphics g,Color c,Rectangle r){
 using(var b=new SolidBrush(c)){g.FillEllipse(b,r.Left,r.Top,r.Height,r.Height);g.FillEllipse(b,r.Right-r.Height,r.Top,r.Height,r.Height);if(r.Width>r.Height)g.FillRectangle(b,r.Left+r.Height/2,r.Top,r.Width-r.Height,r.Height);}}
 static void Txt(Graphics g,string text,Font font,Color c,Rectangle r,bool center=false){
 using(var b=new SolidBrush(c))using(var f=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(text,font,b,r,f);}
 static void DrawStar(Graphics g,Rectangle r,bool on,bool hover){
 Pill(g,hover?white:on?gold:Color.FromArgb(216,9,14,32),r);
 var pts=new PointF[10];for(int j=0;j<10;j++){double a=j*Math.PI/5-Math.PI/2,rad=r.Height*(j%2==0?.305:.141);pts[j]=new PointF((float)(r.X+r.Width*.5+rad*Math.Cos(a)),(float)(r.Y+r.Height*.51+rad*Math.Sin(a)));}
 using(var b=new SolidBrush(on||hover?ink:white))g.FillPolygon(b,pts);}
 string Status(){return Alert==null?"AUTO":Alert.LibraryStatus();}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.Clear(ink);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
 Color alert=RedAlert.Active?red:teal;
 Pill(g,gold,new Rectangle(22,19,121,35));Box(g,gold,87,19,56,35);
 Txt(g,"LCARS   12",compact,ink,new Rectangle(27,19,111,35),true);
 Txt(g,"HOLODECK   /   GAME LIBRARY",headline,white,new Rectangle(153,12,361,48));
 Box(g,violet,487,24,120,24);Box(g,blue,614,24,56,24);Box(g,gold,677,24,175,24);
 lastStatus=Status();Pill(g,alert,new Rectangle(861,19,226,34));Txt(g,"RED ALERT   /   "+lastStatus,body,ink,new Rectangle(861,19,226,34),true);
 Pill(g,hot==3?white:blue,min);Pill(g,hot==4?white:red,exit);Txt(g,"−",body,ink,min,true);Txt(g,"×",body,ink,exit,true);
 Box(g,gold,22,63,120,212);Box(g,violet,22,282,120,61);
 Txt(g,"BAJOR",headline,ink,new Rectangle(28,77,108,41),true);Txt(g,"SECTOR  01",tiny,ink,new Rectangle(28,111,108,28),true);
 Txt(g,selected==null?"—":(Array.IndexOf(games,selected)+1).ToString("00"),display,ink,new Rectangle(25,185,112,83),true);
 Txt(g,selected==null?"STANDBY":selected.platform.ToUpperInvariant(),compact,ink,new Rectangle(27,282,109,61),true);
 var banner=new Rectangle(154,63,1030,280);
 Box(g,Hex("15213B"),154,63,1030,280);
 if(hero!=null)g.DrawImage(hero,banner,new Rectangle(0,41,1600,435),GraphicsUnit.Pixel);
 using(var shade=new LinearGradientBrush(banner,Color.FromArgb(255,6,12,29),Color.FromArgb(2,6,12,29),0f)){
 shade.Blend=new Blend{Positions=new float[]{0,.28f,.65f,1},Factors=new float[]{0,.12f,.92f,1}};g.FillRectangle(shade,banner);}
 if(selected!=null){
 Txt(g,"INSTALLED    /    "+selected.genre.ToUpperInvariant(),tiny,teal,new Rectangle(186,90,420,25));
 using(var f=new Font(fonts.Families[0],selected.title.Length>18?49:65,GraphicsUnit.Pixel))Txt(g,selected.title,f,white,new Rectangle(183,121,592,94));
 Txt(g,"Launch with "+selected.platform,body,muted,new Rectangle(185,211,350,27));
 Pill(g,hot==1?white:gold,play);g.FillPolygon(Brushes.MidnightBlue,new[]{new Point(215,286),new Point(215,304),new Point(230,295)});
 Txt(g,"PLAY",headline,ink,new Rectangle(234,272,79,48),true);DrawStar(g,fav,stars.Contains(selected.id),hot==2);
 }else{
 Txt(g,filter==1?"NO FAVORITES YET":"NO GAMES FOUND",headline,white,new Rectangle(190,128,600,50));
 Txt(g,"Select All games, then click the star on a cover.",body,muted,new Rectangle(190,178,700,40));}
 Pill(g,teal,new Rectangle(22,359,120,38));Box(g,teal,80,359,62,38);
 Txt(g,"COLLECTION",compact,ink,new Rectangle(24,359,115,38),true);
 for(int j=0;j<5;j++){var r=Tab(j);Pill(g,j==filter?white:hot==10+j?blue:Hex("202D4C"),r);Txt(g,tabs[j]+(j==1?"  "+stars.Count:""),body,j==filter||hot==10+j?ink:white,r,true);}
 Txt(g,visible.Count+"  /  "+posters.Count+"    INSTALLED",compact,blue,new Rectangle(1010,357,173,40),true);
 Box(g,blue,22,411,120,79);Box(g,violet,22,497,120,126);Box(g,gold,22,630,120,66);
 Txt(g,"STEAM",compact,ink,new Rectangle(22,412,120,78),true);Txt(g,"XBOX",compact,ink,new Rectangle(22,497,120,126),true);Txt(g,"EA",compact,ink,new Rectangle(22,630,120,66),true);
 for(int j=0;j<visible.Count;j++){
 var a=visible[j];var r=Card(j);bool sel=selected==a;var c=sel?gold:hot==20+j?white:Platform(a.platform);
 if(sel||hot==20+j){using(var p=new Pen(c,3))g.DrawRectangle(p,Rectangle.Inflate(r,4,4));}
 if(posters[a.id]!=null)g.DrawImage(posters[a.id],r);else Txt(g,a.title,body,white,r,true);
 DrawStar(g,Star(j),stars.Contains(a.id),hot==30+j);
 Box(g,c,r.X,670,160,26);Txt(g,a.platform.ToUpperInvariant(),tiny,ink,new Rectangle(r.X,670,160,26),true);
 }
 Pill(g,violet,new Rectangle(22,713,120,25));Box(g,violet,78,713,64,25);Box(g,violet,154,718,173,15);
 Txt(g,"←  →   Select       Enter   Play       F   Favorite       Double-click a cover to play       Esc   Close",tiny,muted,new Rectangle(334,708,620,34),true);
 Box(g,blue,966,718,60,15);Pill(g,gold,new Rectangle(1034,718,150,15));}
 int Hit(Point p){
 if(exit.Contains(p))return 4;if(min.Contains(p))return 3;
 if(selected!=null){if(play.Contains(p))return 1;if(fav.Contains(p))return 2;}
 for(int i=0;i<5;i++)if(Tab(i).Contains(p))return 10+i;
 if(p.X>=22&&p.X<142&&p.Y>=411&&p.Y<696)return p.Y<497?12:p.Y<630?13:14;
 for(int i=0;i<visible.Count;i++){if(Star(i).Contains(p))return 30+i;if(Card(i).Contains(p))return 20+i;}
 return -1;}
 protected override void OnMouseMove(MouseEventArgs e){int i=Hit(e.Location);if(hot!=i){hot=i;Cursor=hot<0?Cursors.Default:Cursors.Hand;Invalidate();}}
 protected override void OnMouseLeave(EventArgs e){hot=-1;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){int h=Hit(e.Location);if(e.Button!=MouseButtons.Left)return;
 if(h<0&&e.Y<60){ReleaseCapture();SendMessage(Handle,161,(IntPtr)2,IntPtr.Zero);return;}
 if(e.Clicks>1){if(h>=20&&h<30)Launch();return;}
 if(h==4)Close();else if(h==3)WindowState=FormWindowState.Minimized;else if(h==1)Launch();else if(h==2)Favorite(selected);
 else if(h>=30)Favorite(visible[h-30]);else if(h>=20)Choose(visible[h-20]);else if(h>=10)Filter(h-10);}
 protected override bool ProcessCmdKey(ref Message msg,Keys k){
 if(k==Keys.Escape)Close();else if(k==Keys.Enter)Launch();else if(k==Keys.F)Favorite(selected);
 else if(k==Keys.Tab)Filter((filter+1)%5);
 else if((k==Keys.Left||k==Keys.Right)&&visible.Count>0)Choose(visible[(visible.IndexOf(selected)+visible.Count+(k==Keys.Right?1:-1))%visible.Count]);
 else return base.ProcessCmdKey(ref msg,k);return true;}
 public static int Check(){
 string tmp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
 try{using(var f=new GameDeck(tmp,true)){
 if(f.visible.Count!=games.Length)return 101;
 foreach(var a in games){f.Choose(a);if(f.hero==null||f.posters[a.id]==null||!RedAlert.Matches(a.file,a.title))return 102;Console.WriteLine(a.title+"  "+a.StartInfo().FileName+" "+a.StartInfo().Arguments);}
 f.Filter(2);if(f.visible.Count!=3)return 103;f.Filter(3);if(f.visible.Count!=2)return 104;f.Filter(4);if(f.visible.Count!=1)return 105;
 f.Filter(0);f.Choose(games[0]);
 using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,f.ClientRectangle);b.Save("LibraryPreview.png",ImageFormat.Png);}f.Favorite(games[0]);f.Favorite(games[4]);
 }
 using(var f=new GameDeck(tmp,true)){f.Filter(1);if(f.visible.Count!=2)return 106;f.Favorite(f.selected);f.Favorite(f.selected);if(f.visible.Count!=0)return 107;}
 return 0;}catch(Exception ex){Console.WriteLine(ex.ToString());return 108;}
 finally{File.Delete(Path.Combine(tmp,"favorites.txt"));Directory.Delete(tmp);}}
}




