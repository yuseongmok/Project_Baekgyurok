using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        const string BowFolder=Out+"Mokgung/";
        [MenuItem("Baekgyurok/Rebuild Mokgung frames")]
        public static void BuildBow()=>BakeEquipment(BowFolder,RunDrawing.BakeBow);

        partial class RunDrawing
        {
            bool bow;
            static Color32[] BowBody(string name,Color32[] src){
                var p=new RunDrawing(name,SwordBase(name,src,false),0,46);
                p.source.CopyTo(p.image,0);
                p.CutSleeve(52,51,55,57,61,56);
                p.CutSleeve(42,52,38,57,46,59);
                return p.image;
            }
            void CarryBow(float spin,bool smoke){
                var pivot=new Vector2(48,55);
                var wrist=belt+Rotate(new Vector2(13,-2),leanAngle);
                RenderBow(pivot+Rotate(wrist-pivot,spin),default,spin+.38f+leanAngle,-1,smoke);
            }
            void GearPixel(Vector2 p,int ink){
                int x=RoundToInt(p.x)+24,y=83-RoundToInt(p.y)+bottomPadding;
                if(x>0 && x<143 && y>0 && y<127)cell[x+y*144]=colors[ink];
            }
            void ArrowPixels(Vector2 tip,Vector2 axis){
                var side=new Vector2(-axis.y,axis.x);
                for(int i=0;i<=48;i++){
                    float d=i*.5f;
                    var p=tip-axis*d;
                    GearPixel(p+side,d<5?20:14);
                    GearPixel(p,d<5?32:29);
                    if(d>1 && d<5)GearPixel(p-side,26);
                    if(d>18 && d<23){
                        GearPixel(p-side,12);
                        GearPixel(p+side,2);
                    }
                }
            }
            void RenderBow(Vector2 grip,Vector2 draw,float angle,int k,bool smoke){
                for(int n=0;n<image.Length;n++)
                    if(image[n].a!=0)cell[n%96+24+(bottomPadding+n/96)*144]=image[n];
                var axis=Rotate(Vector2.right,angle);
                var side=new Vector2(-axis.y,axis.x);
                bool pulling=k>=0 && k<4;
                var nock=pulling?draw:grip-axis*(k==4?3:6);
                float flex=Clamp01(((grip-nock).magnitude-7)/15);
                void Dot(Vector2 p,int ink)=>GearPixel(p,smoke?6:ink);
                for(int sign=-1;sign<=1;sign+=2){
                    Vector2 Limb(float t){
                        float bend=9*SmoothStep(0,1,t)+flex*4*t-3*SmoothStep(0,1,(t-.74f)/.26f);
                        return grip-axis*bend+side*(sign*t*(18-2*flex));
                    }
                    for(int i=0;i<=60;i++)Dot(Vector2.Lerp(nock,Limb(1),i/60f),26);
                    for(int pass=0;pass<2;pass++)
                    for(int j=0;j<=54;j++){
                        var p=Limb(j/54f);
                        bool band=j>=47 || j>=10 && j<=15 || j>=34 && j<=37;
                        if(pass==0){
                            Dot(p-axis,4);
                            Dot(p+axis*2,4);
                            Dot(p+side,4);
                        }else{
                            Dot(p,band?25:j<10?9:j<34?7:16);
                            Dot(p+axis,band?30:j<10?19:j<34?25:21);
                        }
                    }
                }
                if(k< -1 || smoke)return;
                if(pulling){
                    var tip=draw+axis*24;
                    ArrowPixels(tip,axis);
                    if(effects && k>=2){
                        Dot(tip-axis,12);
                        Dot(tip-axis*2-side,3);
                        Dot(tip-axis*2+side,3);
                        if(k==3){
                            Dot(tip+axis,12);
                            Dot(tip-axis-side*2,12);
                            Dot(tip-axis+side*2,12);
                        }
                    }
                }
                if(effects && k==4){
                    var flash=grip+axis*5-side;
                    for(int j=-3;j<=6;j++){
                        Dot(flash+axis*j,j>4?12:32);
                        if(Abs(j)<=2)Dot(flash+side*j,Abs(j)==2?12:32);
                    }
                }
                Fingers(RoundToInt(grip.x),RoundToInt(grip.y),0);
            }

            public static void BakeBow(Texture2D atlas,string name,Color32[] pixels){
                var body=SwordBase(name,pixels,false);
                foreach(int m in new[]{0,3}){
                    // Raise, draw to cheek, release on key 4, settle.
                    int[,] keys={
                        {48,47,48,58,-2,61,56,21,54,53,56,68,55,37,2},
                        {48,48,48,59,-2,63,54,10,53,52,56,69,56,36,4},
                        {47,48,47,59,-3,65,52, 0,49,52,57,69,57,35,6},
                        {46,47,47,58,-3,66,51, 0,44,51,57,68,57,35,7},
                        {47,47,47,58,-3,67,51, 0,38,50,57,68,57,35,11},
                        {47,47,47,58,-3,66,51, 0,37,51,57,68,57,35,9},
                        {48,48,48,59,-2,64,54,12,40,55,56,69,56,36,5},
                        {48,47,48,58,-2,61,56,21,46,59,56,68,55,37,3}
                    };
                    for(int k=0;k<8;k++){
                        if(m==3){
                            for(int c=10;c<=13;c++)keys[k,c]=aerial[k,c];
                            keys[k,7]+=17;
                            keys[k,6]+=4;
                            keys[k,9]-=k<2?0:2;
                        }
                        FitStrike(keys,k);
                        foreach(bool fx in new[]{true,false}){
                            var p=new RunDrawing(name,body,k,46+keys[k,3]-57){bow=true,effects=fx};
                            atlas.SetPixels32(k*144,(m+(fx?0:10))*128,144,128,p.PoseCut(keys,m,k,k));
                        }
                    }
                }
                // Slots 8..23. Re-nock and release three times during a backward leap.
                int[,] volley={
                    {47,49,48,60,-2,61,57,22,54,54,56,68,55,37,4},
                    {44,47,48,58,-3,62,54,16,52,51,57,68,56,36,8},
                    {42,46,47,58,-4,63,54,15,47,50,58,69,59,34,12},
                    {41,46,47,58,-4,64,55,18,42,48,59,69,60,33,16},
                    {40,46,46,58,-3,65,55,18,36,47,59,68,60,33,19},
                    {44,46,48,58,-2,62,54,20,51,51,58,68,60,32,17},
                    {42,45,48,58,-4,65,56,20,43,48,58,68,61,32,15},
                    {40,46,47,58,-3,65,56,20,36,47,58,68,61,32,18},
                    {44,46,48,58,-2,62,53,14,52,51,58,68,61,32,14},
                    {43,46,48,58,-4,66,53,11,43,49,59,68,61,32,12},
                    {41,46,47,58,-3,67,53,11,36,48,59,68,60,33,16},
                    {42,47,47,59,-3,66,53,12,37,50,58,69,60,33,14},
                    {44,48,47,60,-2,64,54,14,38,51,58,69,59,34,11},
                    {46,51,48,62,-1,62,58,20,42,55,59,70,60,33,9},
                    {47,49,48,60,-2,61,57,22,45,57,57,69,57,35,6},
                    {48,47,48,58,-2,61,56,21,46,59,56,68,55,37,3}
                };
                int[] action={0,1,2,3,4,2,3,4,2,3,4,5,6,6,7,7};
                for(int j=0;j<16;j++){
                    int key=action[j];
                    bool airborne=j<13;
                    if(airborne)for(int col=10;col<=13;col++)volley[j,col]=aerial[Min(7,j*8/13),col];
                    FitStrike(volley,j);
                    var pose=new RunDrawing(name,body,key,46+volley[j,3]-57){bow=true};
                    atlas.SetPixels32(j%8*144,(1+j/8)*128,144,128,pose.PoseCut(volley,airborne?3:0,key,j));
                }
                var prop=new RunDrawing(name,pixels,0,46);
                prop.RenderBow(new Vector2(48,74),default,-PI/2,-2,false);
                atlas.SetPixels32(0,512,144,128,prop.cell);
                for(int slot=33;slot<=39;slot++){
                    var sprite=new RunDrawing(name,pixels,0,46);
                    sprite.BowEffect(slot);
                    atlas.SetPixels32((slot-32)*144,512,144,128,sprite.cell);
                }
                BakeMovement(atlas,name,pixels,bow:true);
            }

            // Anchor the projectile at its tip and the four shards at contact.
            void BowEffect(int slot){
                var origin=new Vector2(48,83);
                if(slot<36){
                    ArrowPixels(origin,Vector2.right);
                    if(slot==33)return;
                    GearPixel(origin-Vector2.right,12);
                    for(int d=23;d<=41;d++){
                        int y=RoundToInt(Sin((d-23)*.42f+(slot-34))*(d-23)/10f);
                        var p=origin+new Vector2(-d,y);
                        if(d!=38)GearPixel(p,4);
                        if(d<35)GearPixel(p+Vector2.up,d<27?12:d<31?3:1);
                    }
                    return;
                }
                int frame=slot-36;
                foreach(var ray in new[]{new Vector2(-7,-7),new Vector2(4,-6),
                                         new Vector2(-8,3),new Vector2(6,5)}){
                    var p=origin+ray*(.28f+.24f*frame)+Vector2.up*frame;
                    GearPixel(p,frame==0?32:frame<3?12:2);
                    if(frame<3)GearPixel(p-ray.normalized,frame==0?12:1);
                    if(frame<2)GearPixel(p+Vector2.down,4);
                }
            }
        }
    }
}
