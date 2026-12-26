using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
class YardWood {
 static void Main(){
  string root="Assets/Baekgyurok/";
  foreach(string name in new[]{"Gangrim","Ihyeon"}){
   foreach(string action in new[]{"Hwando","HwandoDrawCut"}){
    using(var b=new Bitmap(root+"Playground/Generated/C56/"+action+"/"+name+".png")){
     var bits=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
     var pixels=new int[bits.Stride*b.Height/4];
     Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);
     for(int i=0;i<pixels.Length;i++){
      int color=pixels[i]&0xffffff;
      switch(color){
       case 0xfff3e1:color=0xe4ab67;break;
       case 0xa486b0:color=0xa35c36;break;
       case 0x523954:color=0x713b31;break;
       case 0x16111f:color=0x301a24;break;
       default:continue;
      }
      pixels[i]=(pixels[i]&~0xffffff)|color;
     }
     Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);
     b.UnlockBits(bits);
     if(action=="Hwando"&&name=="Gangrim"){
      // Slot 39, exclusive to the held point after the disarm.
      int x0=7*144,y0=b.Height-5*128;
      for(int y=0;y<128;y++)for(int x=0;x<144;x++){
       var c=b.GetPixel(432+x,b.Height-11*128+y);
       if(x>=103 && y<=77)c=Color.Transparent;
       b.SetPixel(x0+x,y0+y,c);
      }
      for(int x=103;x<=131;x++){
       int mid=75+(x-103)/14;
       for(int v=-2;v<=2;v++){
        if(x==131&&Math.Abs(v)>1)continue;
        int rgb=Math.Abs(v)==2||x==131?0x301a24:v==-1?0xf4c988:v==0?0xd29351:0x925134;
        b.SetPixel(x0+x,y0+mid+v,Color.FromArgb(rgb|unchecked((int)0xff000000)));
       }
      }
     }
     b.Save(root+"Art/Conscription/Practice"+action+name+".png",ImageFormat.Png);
    }
   }
  }
  // Six full poses per actor. Coordinates in the approved 96x84 idle grid.
  using(var sheet=new Bitmap(576,168)){
   int[] colors={0x100c19,0x191326,0x21182e,0x2d203a,0x392941,0x503853,0x6f5070,0xbb96ac,0xe0c4cb,0xfff9ee,0xb56643,0xf6b67f,0xffd58e,0x550d22,0x961531,0xd37a60};
   for(int a=0;a<2;a++)using(var idle=new Bitmap(root+"Art/TeamIdle56/"+(a==0?"Gangrim":"Ihyeon")+"_Idle56_01.png")){
    for(int k=0;k<6;k++){
     int ox=k*96,oy=a*84;
     for(int y=28;y<84;y++)for(int x=0;x<96;x++){
      if(a==0 && y>=54 && y<=67 && x>=(y<59?54:55))continue;
      if(a==1 && y>=47 && y<=60 && x>=(y<51?56:53))continue;
      sheet.SetPixel(ox+x,oy+y,idle.GetPixel(x,y));
     }
     Action<int,int,string> art=(x,y,rows)=>{
      foreach(var r in rows.Split('/')){
       int u=x;
       foreach(char c in r){
        if(c!='-')sheet.SetPixel(ox+u,oy+y,Color.FromArgb(colors["0123456789abcdef".IndexOf(c)]|unchecked((int)0xff000000)));
        u++;
       }
       y++;
      }
     };
     string[] arms={
      "3210/43210/43310/23320/22320/12230/01220/-0110",
      "3320/44320/344310/2343210/12333210/-0122210/---01110",
      "43210/54432100/344433220/2344333210/1233322210/-01111100",
      "--0011000/4344433320/54454443210/34443332210/22332221110/0111111000",
      "------00000/---004443310/344554443210/454444332210/33443322110/2232211100/011100",
      "-------0000/----00444310/344554443210/454444332210/33443322110/2232211100/011100"
     };
     int y0=new[]{54,53,52,51,49,50}[k];
     int hx=new[]{55,58,60,62,63,63}[k];
     int hy=new[]{61,58,55,53,50,51}[k];
     if(a==1){
      art(52,51,"3320/4430/5320/4210/220/210/10/10/0");
      if(k==0){art(54,48,"--0aaa0/--0ccb0/--0bba0/--01110/--08870/--09980/--07870/332110/2210/110");continue;}
     }
     art(52,y0,arms[k]);
     if(a==1)art(hx-3,hy,"7780/8980/9870/870");
     art(hx,hy,"-0aa0/0cccb0/0bbba0/-0aa0");
    }
   }
   sheet.Save(root+"Art/Conscription/PracticePass.png",ImageFormat.Png);
  }
 }
}
