using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
class Sky{
 static double[,] seed=new double[512,512];
 static double N(double x,double y){
 x+=4096;y+=4096;int a=(int)x&511,b=(int)y&511,c=(a+1)&511,d=(b+1)&511;
 x-=(int)x;y-=(int)y;x=x*x*(3-2*x);y=y*y*(3-2*y);
 return (seed[a,b]*(1-x)+seed[c,b]*x)*(1-y)+(seed[a,d]*(1-x)+seed[c,d]*x)*y;}
 static double F(double x,double y){double f=0,m=.5;for(int j=0;j<8;j++){f+=N(x,y)*m;m*=.53;double v=x;x=x*1.68-y*1.18;y=v*1.18+y*1.68;}return f;}
 static int C(double x){return Math.Min(255,Math.Max(0,(int)x));}
 static int R(double r,double g,double b){return (-1<<24)|(C(r)<<16)|(C(g)<<8)|C(b);}
 static void Main(){
 var rand=new Random(2828);for(int i=0;i<512;i++)for(int j=0;j<512;j++)seed[i,j]=rand.NextDouble();
 const int w=1672,h=941;var data=new int[w*h];
 Parallel.For(0,h,y=>{for(int x=0;x<w;x++){
 double u=x/310.0,v=y/310.0,f=F(u,v),n=F(u+2*f,v-f),a=Math.Exp(-Math.Pow((v+.48*u-2.65+1.75*(f-.5)),2)*3.3);
 double mist=Math.Pow(n,3)*a*5,light=Math.Pow(f,4)*a*5,k=.5+.5*Math.Sin(u*2+f*4);
 data[x+w*y]=R(5+mist*(26+100*k)+light*60,10+mist*(98-45*k)+light*44,26+mist*158+light*62);}});
 for(int i=0;i<6200;i++){int p=rand.Next(data.Length),z=(int)(Math.Pow(rand.NextDouble(),4)*212+30);data[p]=R(z,z+8,z+24);}
 Save(data,"Transit28.png");
 var dim=new int[data.Length];for(int k=0;k<dim.Length;k++){int v=data[k];dim[k]=R((v>>16&255)*.18,(v>>8&255)*.18,(v&255)*.22);}Save(dim,"Cinema28.png");
 Parallel.For(0,h,y=>{for(int x=0;x<w;x++){
 double a=(x-1210)/273.0,b=(y-421)/273.0,d=Math.Sqrt(a*a+b*b);
 if(d>1.25)continue;
 double sun=Math.Max(0,-a*.8-b*.6),glow=Math.Exp(-Math.Abs(d-1)*26)*(.14+sun);
 int p=x+y*w,q=data[p];double r=q>>16&255,g=q>>8&255,l=q&255;
 if(d<=1){double z=Math.Sqrt(1-d*d),lit=Math.Max(0,-a*.8-b*.6-z*.38);
 double v=(b+.23*a)*9,f=F(a*4+z*3,v),t=F(a*2+z,v*4+f*4);
 double band=.55+.45*Math.Cos(6*v+f*5);r=7+lit*(68+102*t+47*band);g=14+lit*(42+108*t+40*band);l=32+lit*(84+86*t+26*band);}
 data[p]=R(r+glow*109,g+glow*168,l+glow*215);}});
 Save(data,"Orbit28.png");}
 static void Save(int[] a,string file){using(var b=new Bitmap(1672,941)){var d=b.LockBits(new Rectangle(0,0,1672,941),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);Marshal.Copy(a,0,d.Scan0,a.Length);b.UnlockBits(d);b.Save(file,ImageFormat.Png);}}
}

