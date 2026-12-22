using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
sealed class FleetMenu:ToolStripProfessionalRenderer{
 static readonly Color ink=Color.FromArgb(8,13,29),teal=Color.FromArgb(121,208,202),gold=Color.FromArgb(255,211,143);
 static Color[] bars={gold,Color.FromArgb(191,165,239),teal,Color.FromArgb(133,171,228),Color.FromArgb(247,142,122)};
 public static void Launch(string args){Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"BajorPhase17\BajorFiles.exe"),args){UseShellExecute=false});}
 public static void Setup(ContextMenuStrip m){
 ToolStripManager.Renderer=new FleetMenu();
 m.Items.Insert(0,new ToolStripMenuItem("BAJOR   /   FILES",null,(s,e)=>Launch("")));
 m.Items.Insert(1,new ToolStripMenuItem("BAJOR   /   SYSTEMS",null,(s,e)=>Launch("--systems")));
 m.Items.Insert(2,new ToolStripSeparator());}
 protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(ink);}
 protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){using(var p=new Pen(teal))e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);}
 protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
 var i=e.Item;int n=Math.Max(0,i.Owner.Items.IndexOf(i));var c=bars[n%bars.Length];
 using(var b=new SolidBrush(c)){if(i.Selected)e.Graphics.FillRectangle(b,1,1,i.Width-2,i.Height-2);else e.Graphics.FillRectangle(b,2,1,5,i.Height-2);}}
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=!e.Item.Enabled?Color.Gray:e.Item.Selected?ink:e.Item.Text.StartsWith("BAJOR")?gold:Color.WhiteSmoke;base.OnRenderItemText(e);}
 protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){e.ArrowColor=e.Item.Selected?ink:teal;base.OnRenderArrow(e);}
 protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){using(var b=new SolidBrush(e.Item.Selected?ink:teal))e.Graphics.FillEllipse(b,11,(e.Item.Height-8)/2,8,8);}
 protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){using(var p=new Pen(teal))e.Graphics.DrawLine(p,9,3,e.Item.Width-8,3);}
}

