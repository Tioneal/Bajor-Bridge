using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
[StructLayout(LayoutKind.Sequential)]public struct BoundsBox {public int l,t,r,b;}
[StructLayout(LayoutKind.Sequential)]public struct ViewOptions {public uint view,flags;}
[ComImport,Guid("DFD3B6B5-C10C-4BE9-85F6-A66969F402F6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Browser {
 void Init(IntPtr parent,ref BoundsBox box,ref ViewOptions view);
 void Destroy();void Resize(IntPtr hdwp,BoundsBox box);
 void Bag([MarshalAs(UnmanagedType.LPWStr)]string key);
 void Empty([MarshalAs(UnmanagedType.LPWStr)]string text);
 void Settings(ref ViewOptions view);
 void Advise(Navigation sink,out uint cookie);void Unadvise(uint cookie);
 void Options(uint value);void GetOptions(out uint value);
 void Browse(IntPtr pidl,uint flags);
}
[ComVisible(true),Guid("361BBDC7-E6EE-4E13-BE58-58E2240C810F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Navigation {
 void Pending(IntPtr path);void Created(IntPtr view);void Complete(IntPtr path);void Failed(IntPtr path);
}
[ComVisible(true),ClassInterface(ClassInterfaceType.None)]
public class FileDeck:Form,Navigation {
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHParseDisplayName(string name,IntPtr ctx,out IntPtr pidl,uint mask,IntPtr attrs);
 [DllImport("shell32.dll")]static extern int SHGetNameFromIDList(IntPtr id,uint flags,out IntPtr name);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr w,int attr,ref int color,int size);
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr w,IntPtr dc,uint flags);
 static Color ink=Color.FromArgb(8,13,29),peach=Color.FromArgb(255,184,122),gold=Color.FromArgb(255,211,143),lilac=Color.FromArgb(191,165,239),blue=Color.FromArgb(133,171,228),rose=Color.FromArgb(247,142,122),teal=Color.FromArgb(121,208,202);
 static Color[] colors={peach,gold,teal,blue,lilac,rose};
 const string PC="shell:MyComputerFolder";
 Browser browser;uint cookie;Panel host=new Panel();TextBox address=new TextBox();
 PrivateFontCollection fonts=new PrivateFontCollection();Font heading,nav;
 List<Button> buttons=new List<Button>();string selected="",location="",initial;bool system,testing;int changes;
 Button Add(string text,Color c,Action go){
 var b=new Button{Text=text,AccessibleName=text,Font=nav,FlatStyle=FlatStyle.Flat,ForeColor=ink,BackColor=c,Cursor=Cursors.Hand,TextAlign=ContentAlignment.MiddleRight,Padding=new Padding(0,0,12,0)};
 b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.White;
 b.Click+=(s,e)=>go();Controls.Add(b);buttons.Add(b);return b;}
 void Go(string path,uint mode=0){
 IntPtr p=IntPtr.Zero;
 try{if(mode==0)Marshal.ThrowExceptionForHR(SHParseDisplayName(path,IntPtr.Zero,out p,0,IntPtr.Zero));browser.Browse(p,mode);}
 catch{if(mode==0&&!testing)MessageBox.Show("Windows could not open that location.",Text);}
 finally{if(p!=IntPtr.Zero)Marshal.FreeCoTaskMem(p);}}
 public void Pending(IntPtr p){}
 public new void Created(IntPtr v){}
 public void Failed(IntPtr p){address.Text=location;}
 public void Complete(IntPtr p){
 IntPtr name;
 if(SHGetNameFromIDList(p,0x80028000,out name)==0){location=Marshal.PtrToStringUni(name);Marshal.FreeCoTaskMem(name);}
 if(SHGetNameFromIDList(p,0,out name)==0){selected=Marshal.PtrToStringUni(name);Marshal.FreeCoTaskMem(name);}
 address.Text=location.StartsWith("::")?selected:location;changes++;Invalidate();}
 void Shell(string path){try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}catch{MessageBox.Show("Windows could not open this item.",Text);}}
 public FileDeck(string path,bool settings,bool test){
 testing=test;initial=path;system=settings;Text="Bajor  •  Files and systems";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 BackColor=ink;DoubleBuffered=true;StartPosition=FormStartPosition.CenterScreen;
 MinimumSize=new Size(840,560);ClientSize=new Size(Math.Min(1160,Screen.PrimaryScreen.WorkingArea.Width-60),Math.Min(720,Screen.PrimaryScreen.WorkingArea.Height-90));
 fonts.AddFontFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"bebasneue-BebasNeue-Regular.ttf"));
 heading=new Font(fonts.Families[0],32,GraphicsUnit.Pixel);nav=new Font("Segoe UI",10,FontStyle.Bold);
 Controls.Add(host);Controls.Add(address);address.BorderStyle=BorderStyle.None;address.BackColor=Color.FromArgb(26,37,59);address.ForeColor=Color.White;address.Font=new Font("Segoe UI",11);
 address.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;string target=Environment.ExpandEnvironmentVariables(address.Text.Trim().Trim('"'));if(Directory.Exists(target))Go(target);else address.Text=location;}};
 Add("BACK",blue,()=>Go(null,0x4000));Add("NEXT",lilac,()=>Go(null,0x8000));Add("UP",teal,()=>Go(null,0x2000));
 Add("EXPLORER",gold,()=>Shell(String.IsNullOrEmpty(location)||location.StartsWith("::")?PC:location));
 Add("SYSTEMS",rose,()=>{system=!system;LayoutDeck();});
 string[] labels={"THIS PC","DESKTOP","DOCUMENTS","DOWNLOADS","PICTURES","MUSIC","VIDEOS","WINDOWS   C","USS APOLLO   D","USS ENTERPRISE   E","RECYCLE BIN"};
 string[] paths={PC,"shell:Desktop","shell:Personal","shell:Downloads","shell:My Pictures","shell:My Music","shell:My Video",@"C:\",@"D:\",@"E:\","shell:RecycleBinFolder"};
 for(int i=0;i<labels.Length;i++){int k=i;Add(labels[i],colors[i%6],()=>{if(k>=7&&k<=9&&!Directory.Exists(paths[k]))return;Go(paths[k]);});}
 string[] systems={"SETTINGS","DISPLAY","SOUND","BLUETOOTH","NETWORK","STORAGE","GAME MODE","PERSONALIZATION","WINDOWS UPDATE","TASK MANAGER","CONTROL PANEL"};
 string[] urls={"","display","sound","bluetooth","network","storagesense","gaming-gamemode","personalization","windowsupdate","taskmgr.exe","control.exe"};
 for(int i=0;i<systems.Length;i++){int k=i;Add(systems[i],colors[(i+3)%6],()=>Shell(k<9?"ms-settings:"+urls[k]:Path.Combine(Environment.SystemDirectory,urls[k])));}
 if(testing)foreach(string pathToTest in paths){IntPtr ptr;Marshal.ThrowExceptionForHR(SHParseDisplayName(pathToTest,IntPtr.Zero,out ptr,0,IntPtr.Zero));Marshal.FreeCoTaskMem(ptr);}Resize+=(s,e)=>LayoutDeck();LayoutDeck();
 }
 BoundsBox Box(){return new BoundsBox{r=host.Width,b=host.Height};}
 void LayoutDeck(){
 if(WindowState==FormWindowState.Minimized)return;int w=ClientSize.Width,h=ClientSize.Height;
 host.SetBounds(211,116,w-231,h-155);address.SetBounds(220,78,w-248,24);
 buttons[0].SetBounds(18,69,65,37);buttons[1].SetBounds(87,69,64,37);buttons[2].SetBounds(155,69,48,37);
 buttons[3].SetBounds(w-272,16,122,36);buttons[4].SetBounds(w-146,16,126,36);buttons[4].Text=system?"FILES":"SYSTEMS";
 for(int i=0;i<22;i++){int j=i%11;var b=buttons[5+i];b.Visible=(i>=11)==system;b.SetBounds(18,116+j*host.Height/11,185,(j+1)*host.Height/11-j*host.Height/11-4);}
 if(browser!=null)browser.Resize(IntPtr.Zero,Box());Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
 base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
 int w=ClientSize.Width,h=ClientSize.Height;
 using(var b=new SolidBrush(peach)){g.FillEllipse(b,18,15,48,48);g.FillRectangle(b,42,15,161,48);g.FillRectangle(b,211,16,Math.Max(0,w-720),11);}
 using(var b=new SolidBrush(teal)){g.FillRectangle(b,211,32,Math.Max(0,w-720),20);g.FillRectangle(b,211,h-30,w-375,11);}
 using(var b=new SolidBrush(lilac)){g.FillRectangle(b,18,h-34,185,15);g.FillRectangle(b,w-158,h-30,138,11);}
 using(var b=new SolidBrush(address.BackColor))g.FillRectangle(b,211,69,w-231,37);
 using(var b=new SolidBrush(ink))g.DrawString("BAJOR   /   17",heading,b,48,19);
 using(var b=new SolidBrush(gold))g.DrawString(system?"SYSTEM CONTROL":"FILE OPERATIONS",heading,b,w-492,16);
 }
 protected override void OnShown(EventArgs e){
 base.OnShown(e);int dark=1,bg=ColorTranslator.ToWin32(ink),fg=ColorTranslator.ToWin32(teal);
 DwmSetWindowAttribute(Handle,20,ref dark,4);DwmSetWindowAttribute(Handle,35,ref bg,4);DwmSetWindowAttribute(Handle,34,ref fg,4);
 var box=Box();var opts=new ViewOptions{view=4,flags=1};
 browser=(Browser)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("71F96385-DDD6-48D3-A0C1-AE06E8B055FB")));
 browser.Init(host.Handle,ref box,ref opts);browser.Bag("BajorFiles");browser.Advise(this,out cookie);Go(initial);
 if(testing){var timer=new Timer{Interval=1600};int stage=0;timer.Tick+=(s,a)=>{
 if(stage++==0){using(var bmp=new Bitmap(Width,Height))using(var g=Graphics.FromImage(bmp)){DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DeckTest.png"));}Go(@"C:\");buttons[4].PerformClick();}
 else if(stage==2){buttons[4].PerformClick();Go(null,0x4000);}else{timer.Stop();File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DeckTest.txt"),changes+" "+location);Environment.ExitCode=changes>=3?0:1;Close();}};timer.Start();}
 }
 protected override bool ProcessCmdKey(ref Message m,Keys k){
 if(k==(Keys.Control|Keys.L)){address.Focus();address.SelectAll();return true;}
 if(k==(Keys.Alt|Keys.Left)){Go(null,0x4000);return true;}if(k==(Keys.Alt|Keys.Right)){Go(null,0x8000);return true;}if(k==(Keys.Alt|Keys.Up)){Go(null,0x2000);return true;}
 return base.ProcessCmdKey(ref m,k);}
 protected override void OnFormClosed(FormClosedEventArgs e){if(browser!=null){browser.Unadvise(cookie);browser.Destroy();Marshal.FinalReleaseComObject(browser);}base.OnFormClosed(e);}
 [DllImport("uxtheme.dll",EntryPoint="#135")]static extern int AllowDark(int mode); [STAThread] public static void Main(string[] args){
 Application.EnableVisualStyles();try{AllowDark(1);}catch(EntryPointNotFoundException){}bool test=args.Length>0&&args[0]=="--test";Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
 try{Application.Run(new FileDeck(args.Length>0&&Directory.Exists(args[0])?args[0]:PC,args.Length>0&&args[0]=="--systems",test));}
 catch(Exception ex){if(test)File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DeckTest.txt"),ex.ToString());else MessageBox.Show(ex.Message,"Bajor Files");Environment.ExitCode=2;}}
}



