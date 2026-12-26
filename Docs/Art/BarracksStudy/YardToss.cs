// Standalone native-pixel authoring tool. Run from the project root.
// All coordinates are relative to the actor's planted centre and hat top.
// Frames are composed offline; neither actor is deformed during playback.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using static System.Math;

class YardToss {
 const string Root="Assets/Baekgyurok/Art/";
 const string Ink="0123456789abcdefghijklmnoqrstuvwxyABCDEFG";
 static readonly int[] rgb={
  0x997299,0xbb96ac,0xfff9ee,0xd37a60,0xf2e2de,0xb56643,0x5a302d,0xe0c4cb,
  0x550d22,0x875044,0x2d203a,0xf6b67f,0xffe0b1,0xffd58e,0x100c19,0x6f5070,
  0x21182e,0x3a081d,0x503853,0x191326,0x392941,0x76102a,0x961531,0x420d16,0xb32238,
  0x843b32,0xd98a4a,0xf8bc5b,0x08555e,0x073640,0x08767b,0x50ddbd,0x09a499,
  0x301a24,0x713b31,0xa35c36,0xe4ab67,0xf4c988,0xa97757,0x52313a,0xffd2af};
 static readonly Bitmap sheet=new Bitmap(1536,336);
 static int ox,oy;
 static int R(double v)=>(int)Round(v,MidpointRounding.AwayFromZero);
 static void Dot(int x,int y,char c){
  if(c=='-')return;
  if(x< -64||x>=64||y< -28||y>=56)throw new Exception("Cell overflow");
  sheet.SetPixel(ox+x,oy+y,c=='.'?Color.Transparent:Color.FromArgb(rgb[Ink.IndexOf(c)]|unchecked((int)0xff000000)));
 }
 static void Art(int x,int y,string s){
  foreach(string row in s.Split('/')){
   int u=x;
   foreach(char c in row)Dot(u++,y,c);
   y++;
  }
 }
 // Stroke along each explicitly keyed upper arm, cuff and forearm.
 static void Stroke(int x,int y,int ex,int ey,string ramp){
  int dx=ex-x,dy=ey-y;
  double length=Max(1,Sqrt(dx*dx+dy*dy));
  double nx=-dy/length,ny=dx/length;
  if(ny<0){nx=-nx;ny=-ny;}
  for(int v=Min(y,ey)-5;v<=Max(y,ey)+5;v++)
   for(int u=Min(x,ex)-5;u<=Max(x,ex)+5;u++){
    double along=((u-x)*dx+(v-y)*dy)/length;
    int stripe=R((u-x)*nx+(v-y)*ny)+ramp.Length/2;
    if(along>=-.6 && along<=length+.6 && stripe>=0 && stripe<ramp.Length)Dot(u,v,ramp[stripe]);
   }
 }
 static void Sword(int x,int y,double degrees){
  double rad=degrees*PI/180,dx=Cos(rad),dy=Sin(rad);
  for(int v=-28;v<56;v++)for(int u=-63;u<=63;u++){
   int s=R((u-x)*dx+(v-y)*dy),n=R((v-y)*dx-(u-x)*dy);
   if(s< -7||s>38)continue;
   // Same shallow back curve as the equipped practice blade. Reverse
   // the local side as the grip turns over to the left-facing receiver.
   if(s>6)n+=R((s-6)*(s-6)/256.0*Max(-1,Min(1,dx*2)));
   if(s>=4&&s<=5){
    if(Abs(n)<=4)Dot(u,v,Abs(n)==4?'y':s==4?'E':'D');
   }else if(s<4){
    if(Abs(n)<=1)Dot(u,v,n==0?(s%3==0?'C':'A'):'y');
   }else if(Abs(n)<=2 && !(s==38&&Abs(n)==2)){
    Dot(u,v,s==38?'y':"yDCBy"[n+2]);
   }
  }
 }
 static void Cell(int k,int row){ox=128*k+64;oy=84*row+28;}
 // Keep the approved hat, head, cloak, belt, and planted feet on their own
 // grid. Unpainted arm areas are reserved for this pose, never layered hands.
 static void Base(Bitmap b,bool junior,int key){
  for(int y=0;y<56;y++)for(int x=-42;x<28;x++){
   if(junior){
    if(y>=21&&y<=33&&x>=(y<24?8:6))continue;
    if(y>=23&&y<=34&&x>=-12&&x<=(y<26?-3:y<30?-2:-1))continue;
   }else if(y>=23&&y<=39&&x>=(y<26?6:y<35?5:6))continue;
   var c=b.GetPixel(48+x,28+y);
   if(c.A>0)sheet.SetPixel(ox+x,oy+y,c);
  }
 }
 static void Boot(bool junior,int k){
  // Weighted knee, inner robe folds and boot contact under the hem.
  if(k==0)return;
  if(junior){
   if(k==1){
    Art(1,36,"eaajge/ejgakge/ejgakke/jeaakgae/jeaakgge/jeaakgaae/jeag9rf9e/efgfa5q1e/e1724711e");
    Art(3,46,"71770e/ejage/ejage/-egee/-ejge");
   }else{
    Art(1,36,"egaaje/eggkaae/jegaakae/jeagakke/jeaakgiae/jeaagi9fe/jeag9rf9e/efgfa5q1e/e17247117e/-1471110e");
    Art(3,46,"77110e/eeggae/-ejkge/--egge/-ejge");
   }
  }else{
   Art(1,37,k==1?"gjeage/gaejage/gaegage/jaeggke/agejjage/ajeggage/gggajge/eejage":"gjeage/gaejake/gaegakke/jaeggaae/agegjjage/ajeggeage/gggajgge/eejagge");
   Art(4,47,k==1?"ejae/ejge/-ege/-ege":"eggaee/-ejage/-ejge/-ege");
  }
 }
 static void Hand(int x,int y,bool open){
  Art(x-2,y-2,open?"---55/-3bbd3/5bdddb/ebba5/-ee":"-e55e/ebddb/ebbd3/-e35e");
 }
 // Elbow, palm, blade pitch, weight. Wind-up, underhand release, open palm.
 static readonly int[,] toss={
  {8,32,12,33,20,0},{8,31,12,31,13,0},{7,32,11,33,18,1},
  {6,33,10,35,24,1},{8,33,13,34,16,2},{10,32,16,31,3,2},
  {11,30,19,27,-17,2},{11,28,20,24,-29,2},{11,27,21,22,0,2},
  {10,28,18,24,0,1},{9,30,15,28,0,1},{8,32,11,33,0,0}
 };
 static void Chief(Bitmap b,int k){
  Cell(k,0);
  int ex=toss[k,0],ey=toss[k,1],x=toss[k,2],y=toss[k,3],w=toss[k,5];
  Base(b,false,k);Boot(false,w);
  Art(4,23,"kae/ikae/ggge/ggge/jgge/ejge/ejge/ejge/ejge/ejge/eage/eage/eage/eage/ejge/ejge");
  Stroke(5,26,ex,ey,"eikagjje");
  Art(3,23,w==2?"iikae/ikakae/akaage/-ggge":w==1?"ikae/ikaae/aggge/-jge":"ikae/akage/aggge/-gge");
  Stroke(ex-1,ey,x-2,y,"ekkaagje");
  Stroke(x-3,y,x-2,y,"e9956e");
  if(k<8)Sword(x,y,toss[k,4]);
  Hand(x,y,k>=8&&k<11);
  if(k==3||k==4)Art(-2,17,"625--65");
  if(w==1)Art(-8,23,"--ika/ikaki/-aag");
  if(w==2)Art(-7,23,"-ikak/iaaka/aggaj/-ggj");
 }
 // Far elbow and hand, near elbow and hand, angle, knee and grip state.
 static readonly int[,] catchKeys={
  {9,29,10,23,-8,31,-3,33,0,0,0},
  {10,29,12,23,-8,31,-2,32,0,0,0},
  {10,28,14,22,-7,31,1,29,0,1,0},
  {11,28,16,23,-5,31,5,27,0,1,0},
  {12,29,18,24,-3,32,10,27,0,1,0},
  {12,29,19,25,0,32,14,28,-32,1,1},
  {11,31,17,28,0,33,12,30,-25,2,1},
  {10,33,15,32,-1,34,10,33,-9,2,1},
  {9,33,14,34,-2,35,9,34,3,2,1},
  {9,32,14,32,-2,34,9,32,7,1,1},
  {9,31,14,30,-2,32,9,29,9,1,1},
  {9,31,13,29,-3,32,8,28,10,0,1},
  {8,31,12,29,-4,32,7,28,14,0,1},
  {8,31,11,30,-6,32,4,30,18,0,2},
  {8,31,10,31,-7,32,0,32,21,0,2},
  {8,31,9,31,-8,32,-3,33,24,0,2}
 };
 static void Junior(Bitmap b,int k){
  Cell(k%12,1+k/12);
  int ex=catchKeys[k,0],ey=catchKeys[k,1],x=catchKeys[k,2],y=catchKeys[k,3];
  int near=catchKeys[k,4],elbow=catchKeys[k,5],u=catchKeys[k,6],v=catchKeys[k,7];
  int w=catchKeys[k,9],grip=catchKeys[k,10];
  Base(b,true,k);Boot(true,w);
  Art(-6,23,"-i9ag/9ikag/iikaag/aaagge/aggje/-ggjje/-jjgee/-egeee/-ejgge/-eggje/-eegje");
  Art(4,23,"ikae/akage/kagge/gggge/ejge/ejge/egge/eage/eage/eage");
  // Dark belt on the flank stays distinct from the two exposed palms.
  Art(1,32,"ejaaee/0agage/tueage/veekge");
  if(k>=2&&k<=6){
   Art(-1,17,"22e--22/2de--2e");
   Art(0,20,"b6bb");
  }
  Stroke(5,26,ex,ey,"eikagjje");
  Stroke(ex,ey-1,x-1,y,"e8mlhje");
  Stroke(x-2,y+1,x-1,y+1,"e1740e");
  if(grip!=0)Sword(x,y,catchKeys[k,8]);
  Hand(x,y,grip==0);
  Stroke(-6,26,near,elbow,"e8lmml8e");
  Art(-9,23,w==2?"--ii9ak/-iikakae/ikakagge/ll8ggge/omml8e":"--i9ak/-iikaka/ikakage/ll8gge/omml8");
  Stroke(near-1,elbow,u-2,v,"e0fagjje");
  Stroke(near-1,elbow-1,near+2,elbow-1,"e174710e");
  if(k>=4&&k<=12){
   Art(x-2,y-2,"-e55e/eddbb/ebbd3/-e35e");
   if(k==5||k==6)Art(u+2,v-2,"ey/ee");
  }
  if(k>=2&&k<=14)Hand(u,v,grip==0||k==13);
  else Art(u-2,v-1,"ej9b5/ejb35/-ee");
 }
 // Continuous centre-of-mass arc sampled on the native pixel grid.
 // The grip leads at reception; the blade remains above both faces.
 static void Flight(int n){
  Cell(n,3);
  double t=(n+1)/13.0, angle=-29-119*t,rad=angle*PI/180;
  double cx=-20.13+41.26*t,cy=16.58+t-47*t*(1-t);
  Sword(R(cx-14*Cos(rad)),R(cy-14*Sin(rad)),angle);
 }
 static void Main(){
  using(var g=new Bitmap(Root+"TeamIdle56/Gangrim_Idle56_01.png"))
  using(var h=new Bitmap(Root+"TeamIdle56/Ihyeon_Idle56_01.png")){
   for(int k=0;k<12;k++){Chief(g,k);Flight(k);}
   for(int k=0;k<16;k++)Junior(h,k);
  }
  sheet.Save(Root+"Conscription/PracticeToss.png",ImageFormat.Png);
  sheet.Dispose();
 }
}

