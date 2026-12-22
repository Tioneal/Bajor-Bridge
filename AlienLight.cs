using System;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading;
class AlienLight{
 [StructLayout(LayoutKind.Sequential)]struct Dev{public IntPtr path;public ushort vid,pid;public IntPtr serial;public ushort ver;public IntPtr manufacturer,product;public ushort page,usage;public int iface;public IntPtr next;}
 [DllImport("hidapi.dll")]static extern IntPtr hid_enumerate(ushort vid,ushort pid);
 [DllImport("hidapi.dll")]static extern void hid_free_enumeration(IntPtr p);
 [DllImport("hidapi.dll")]static extern IntPtr hid_open_path(IntPtr p);
 [DllImport("hidapi.dll")]static extern int hid_write(IntPtr h,byte[] data,UIntPtr n);
 [DllImport("hidapi.dll")]static extern int hid_read_timeout(IntPtr h,[Out]byte[] data,UIntPtr n,int ms);
 [DllImport("hidapi.dll")]static extern void hid_close(IntPtr h);
 public static bool MonitorColor(int color){
 var list=hid_enumerate(0x187c,0x1005);
 try{if(list==IntPtr.Zero)return false;
 var d=(Dev)Marshal.PtrToStructure(list,typeof(Dev));
 if(d.next!=IntPtr.Zero)return false;
 var h=hid_open_path(d.path);if(h==IntPtr.Zero)return false;
 try{
 byte r=(byte)color,g=(byte)(color>>8),b=(byte)(color>>16),mask=255;
 byte[] buf=new byte[65];for(int i=0;i<65;i++)buf[i]=255;
 new byte[]{0,0x92,0x37,10,0,0x51,0x87,0xd0,4,mask,r,g,b,100,(byte)(r^g^b^mask^8)}.CopyTo(buf,0);
 return hid_write(h,buf,(UIntPtr)65)==65;
 }finally{hid_close(h);}
 }finally{hid_free_enumeration(list);}
 }
}
