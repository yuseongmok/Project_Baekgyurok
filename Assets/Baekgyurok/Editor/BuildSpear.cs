using UnityEditor;
using Baekgyurok.Playground;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        const string SpearFolder=Out+"Jukjang/";
        [MenuItem("Baekgyurok/Rebuild bamboo spear frames")]
        public static void BuildSpear()=>BakeEquipment(SpearFolder,RunDrawing.BakeSpear);

        partial class RunDrawing
        {
            bool spear;
            // Rear hand on the butt, lead hand on the guide. Build sleeves before
            // rotating the torso, so neither the old fist nor a spare wrist survives.
            static Color32[] SpearBody(string name,Color32[] src,int leadY)
            {
                var p=new RunDrawing(name,SwordBase(name,src,false),0,46);
                p.source.CopyTo(p.image,0);
                bool dash=leadY==49;
                p.CutSleeve(52,51,54,57,dash?56:58,leadY);
                p.CutSleeve(42,52,37,57,dash?44:42,dash?63:61);
                return p.image;
            }

            void CarrySpear(int leadY,float spin,bool smoke)
            {
                Vector2 Hand(int x,int y){
                    var pivot=new Vector2(48,55);
                    var wrist=belt+Rotate(new Vector2(x-48,y-58),leanAngle);
                    return pivot+Rotate(wrist-pivot,spin);
                }
                bool dash=leadY==49;
                RenderSpear(Hand(dash?56:58,leadY),Hand(dash?44:42,dash?63:61),-1,phase,smoke);
            }

            // Axial coordinates in a common 144 x 128 cell. The hand slides back
            // along the bamboo on extension while the weapon keeps its length.
            void RenderSpear(Vector2 lead,Vector2 rear,int move,int k,bool smoke)
            {
                bool prop=move==-2;
                int shift=move>=0?HwandoTraining.SpearPadding:0;
                for(int n=0;n<image.Length;n++)
                    if(image[n].a!=0)cell[n%96+24-shift+(bottomPadding+n/96)*144]=image[n];
                var axis=(lead-rear).normalized;
                var normal=new Vector2(-axis.y,axis.x);
                float reach=move<0?35:slide[k];
                if(k==4 && move>=0)reach=extension[move];
                var tip=lead+axis*reach;
                void Put(Vector2 p,int ink){
                    int x=RoundToInt(p.x)+24-shift,y=83-RoundToInt(p.y)+bottomPadding;
                    if(x<=0 || x>=143 || y<=0 || y>=127)return;
                    cell[y*144+x]=colors[smoke?(ink==4?4:6):ink];
                }
                for(int x=Max(-23,FloorToInt(lead.x)-48);x<=Min(118+shift,CeilToInt(lead.x)+60);x++)
                for(int y=FloorToInt(lead.y)-48;y<=CeilToInt(lead.y)+48;y++){
                    var pixel=new Vector2(x,y);
                    float d=Vector2.Dot(tip-pixel,axis),v=Vector2.Dot(pixel-lead,normal);
                    if(d<0 || d>74)continue;
                    bool ring=d>=12 && d<15 || d>70 || d>=17 && d<19;
                    float width=d<12?Min(.65f+d*.42f,4.15f-(d-8)*.62f):ring?2.22f:1.6f;
                    if(Abs(v)>width)continue;
                    int ink=Abs(v)>width-.93f && d>1 || d>73?4:
                        d<12?v<.28f?32:20:ring?v<0?30:25:d<17?16:
                        d<24 || d>65?9:18;
                    if(Abs(d-9)+1.25f*Abs(v)<1.9f)ink=29;
                    Put(pixel,ink);
                }
                // Crimson binding and split tassel. It streams back on the strike.
                for(int j=0;j<12;j++){
                    float sag=prop?0:move>=0 && (k==3 || k==4)?1:3;
                    var p=tip-axis*(14+j)+normal*(2+sag*j/11f+Sin(j*.45f+k*.8f));
                    Put(p,21);
                    if(j<9)Put(p+normal,10);
                    if(j<7)Put(p+normal*2,19);
                    if(j==1 || j==2)Put(p,30);
                }
                if(prop || smoke)return;
                Fingers(RoundToInt(lead.x)-shift,RoundToInt(lead.y),0);
                Fingers(RoundToInt(rear.x)-shift,RoundToInt(rear.y),0);
            }

            // Neck, waist, yaw, lead grip and pitch, rear grip, knee and heels, cloth.
            static readonly int[] slide={34,32,32,39,53,45,35,34};
            static readonly int[] extension={53,55,57,54};
            static readonly int[,] thrust={
                {48,47,48,58,-2,58,55,18,42,61,56,68,55,37,2},
                {44,49,45,60,-3,54,56,12,37,60,57,68,58,34,4},
                {43,51,44,62,-4,51,57, 3,33,58,59,70,62,32,6},
                {55,51,50,61,-3,62,56, 0,46,56,64,70,67,30,12},
                {62,53,53,62,-4,70,56, 0,55,56,68,71,71,28,18},
                {60,52,52,61,-4,67,56, 0,51,56,66,70,70,29,15},
                {54,50,50,60,-3,61,55, 8,44,58,61,69,64,32,9},
                {48,47,48,58,-2,58,55,18,42,61,56,68,55,37,3}
            };
            static int[,] ThrustKeys(int move){
                var a=(int[,])thrust.Clone();
                void Key(int k,int neck,int hip,int waist,int leadX,int leadY,int pitch,int wind){
                    a[k,0]=neck;a[k,1]=waist-11;a[k,2]=hip;a[k,3]=waist;
                    a[k,5]=leadX;a[k,6]=leadY;a[k,7]=pitch;a[k,14]=wind;
                }
                if(move==1){
                    Key(1,44,45,62,53,61,4,5);
                    Key(2,42,44,64,50,63,2,8);
                    Key(3,53,50,62,63,57,7,12);
                    Key(4,62,54,61,72,53,10,18);
                    Key(5,60,52,60,68,54,9,14);
                    Key(6,53,49,59,61,53,12,9);
                }else if(move==2){
                    Key(1,41,44,61,52,53,-6,5);
                    Key(2,38,42,64,48,55,-4,9);
                    Key(3,56,50,62,64,58,1,16);
                    Key(4,70,57,65,75,63,1,23);
                    Key(5,68,56,65,73,63,1,21);
                    Key(6,59,52,62,64,56,6,11);
                    for(int i=3;i<=5;i++){a[i,10]+=5;a[i,12]=77;a[i,13]=26;}
                }else if(move==3){
                    for(int i=0;i<8;i++)for(int c=10;c<14;c++)a[i,c]=aerial[i,c];
                    Key(0,52,48,58,58,56,3,6);
                    Key(1,47,46,58,54,54,-4,9);
                    Key(2,43,45,58,51,53,-5,11);
                    Key(3,56,50,58,63,54,-2,14);
                    Key(4,65,53,60,72,58,-2,19);
                    Key(5,63,52,60,69,58,-2,17);
                    Key(6,56,49,59,61,55,3,12);
                    Key(7,52,48,59,58,56,8,8);
                }
                for(int k=0;k<8;k++){
                    int gap=k==4?15:17;
                    a[k,8]=a[k,5]-gap;
                    a[k,9]=a[k,6]+RoundToInt(gap*Tan(a[k,7]*Deg2Rad));
                    FitStrike(a,k);
                }
                return a;
            }
            public static void BakeSpear(Texture2D atlas,string name,Color32[] pixels){
                if(name=="Ihyeon")
                {
                    // Preserve the authored full-body sheet through equipment rebuilds.
                    var original=Read(SpearFolder+"Ihyeon.png");
                    atlas.SetPixels32(original.GetPixels32());
                    Object.DestroyImmediate(original);
                    return;
                }
                var body=SwordBase(name,pixels,false);
                for(int m=0;m<4;m++){
                    var keys=ThrustKeys(m);
                    for(int k=0;k<8;k++){
                        var pose=new RunDrawing(name,body,k,46+keys[k,3]-57){spear=true};
                        var frame=pose.PoseCut(keys,m,k,k);
                        atlas.SetPixels32(k*144,m*128,144,128,frame);
                    }
                }
                var drop=new RunDrawing(name,pixels,0,46);
                drop.RenderSpear(new Vector2(50,77),new Vector2(33,79),-2,0,false);
                atlas.SetPixels32(0,512,144,128,drop.cell);
                BakeMovement(atlas,name,pixels,false,true);
            }
        }
    }
}
