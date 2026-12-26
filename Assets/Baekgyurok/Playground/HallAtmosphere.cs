using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        [SerializeField] bool underworldMist;
        const int BandWidth=768;
        // Coordinates are pixels on the 2304 x 360 hall. Cache one viewport plus 64 px on each side.
        sealed class Band
        {
            readonly Color32[] pixels;
            readonly int top,height;
            readonly SpriteRenderer renderer;
            public readonly Texture2D texture;
            public int left;

            public Band(HeadquartersHall hall,string name,int y,int h,int order,Transform parent=null){
                top=y;height=h;
                pixels=new Color32[BandWidth*h];
                texture=new Texture2D(BandWidth,h,TextureFormat.RGBA32,false){
                    name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
                };
                var sprite=hall.Slice(texture,0,0,BandWidth,h,Vector2.zero);
                renderer=hall.Place(name,sprite,0,y+h,order);
                if(parent)renderer.transform.SetParent(parent,false);
            }
            public int Centre(Camera cam)=>Width/2+RoundToInt((cam.transform.position.x-renderer.transform.parent.position.x)*32);
            public void Begin(Camera cam){
                left=Centre(cam)-BandWidth/2;
                renderer.transform.localPosition=new Vector3((left-Width/2)/32f,(180-top-height)/32f,.15f);
                System.Array.Clear(pixels,0,pixels.Length);
            }
            public void Dot(int x,int y,int rgb,int alpha=255){
                x-=left;y-=top;
                if((uint)x>=BandWidth||(uint)y>=height||alpha<=0)return;
                pixels[(height-y-1)*BandWidth+x]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)Min(255,alpha));
            }
            public void Upload(){texture.SetPixels32(pixels);texture.Apply(false,false);}
        }
        // Match the baked moon disc exactly, replacing its fixed cloud pattern.
        const int MoonX=852, MoonY=60, MoonSize=92;
        Texture2D moonClouds;
        Color32[] moonPixels;
        int lastCloudTick=-1;

        void BuildMoon(){
            moonPixels=new Color32[MoonSize*MoonSize];
            moonClouds=new Texture2D(MoonSize,MoonSize,TextureFormat.RGBA32,false){
                name="Drifting moon clouds",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            var disk=Slice(moonClouds,0,0,MoonSize,MoonSize,Vector2.one*.5f);
            var r=Place("Moon clouds",disk,MoonX,MoonY,-13);
            r.transform.SetParent(planes[0],false);
            r.transform.localPosition+=Vector3.back*.05f;
        }

        void DriftClouds(int frame){
            // Keep the original pixel shapes. Thin streaks move at 3 px/s, haze at 1.5 px/s.
            int tick=frame*3/16;
            if(tick==lastCloudTick)return;
            lastCloudTick=tick;
            DrawMoon(moonClouds,moonPixels,tick);
        }
        internal static void DrawMoon(Texture2D moonClouds,Color32[] moonPixels,int tick){
            for(int row=0;row<MoonSize;row++){
                int dy=row-MoonSize/2,y=MoonY+dy;
                for(int col=0;col<MoonSize;col++){
                    int dx=col-MoonSize/2;
                    int radiusSquared=dx*dx+dy*dy;
                    if(radiusSquared>=46*46)continue;
                    int x=MoonX+dx-832;
                    float streak=PerlinNoise((x-tick)*.041f,y*.22f);
                    Color32 c=streak>.68f?new Color32(112,19,38,255):
                        radiusSquared>44*44?new Color32(255,153,84,255):
                        y<54?new Color32(255,84,53,255):new Color32(232,42,38,255);
                    float haze=PerlinNoise((x-tick/2)*.024f,y*.09f);
                    if(y>28&&haze>.56f)c=Color32.Lerp(c,new Color32(41,14,37,255),(haze-.56f)*2);
                    moonPixels[(MoonSize-1-row)*MoonSize+col]=c;
                }
            }
            moonClouds.SetPixels32(moonPixels);
            moonClouds.Apply(false,false);
        }

        Band river,ground,spirits;
        static readonly int[] Clusters={57,116,212,332,538,690,810,847,875,969,990,1259,1334,1438,1623,1690,1788,1915,2005,2090,2218};
        static readonly Vector2Int[] Wisps={
            new(62,183),new(254,135),new(478,161),new(712,185),new(908,111),
            new(1027,157),new(1273,184),new(1387,203),new(1599,175),
            new(1712,155),new(1813,118),new(1901,202),new(2043,160),new(2214,190)
        };
        struct Flower { public int x,y,height,lean; }
        Flower[] blooms;
        readonly float[] plume=new float[512];
        readonly float[] current=new float[512];
        void BuildAtmosphere(){
            if(!underworldMist)return;
            BuildMoon();
            river=new Band(this,"River of embers",158,96,-12,planes[0]);
            ground=new Band(this,"Spider lilies and mist",240,94,-3);
            spirits=new Band(this,"Wandering souls and cinders",48,225,-5);
            var rng=new System.Random(330);
            blooms=new Flower[Clusters.Length*3];
            for(int i=0;i<blooms.Length;i++)
                blooms[i]=new Flower{x=Clusters[i/3]+rng.Next(-11,12),y=284-rng.Next(0,4),height=rng.Next(10,25),lean=rng.Next(-4,5)};
            // Periodic tables avoid a moving seam and repeated per-pixel noise calls.
            for(int i=0;i<512;i++){
                float a=i*(2*PI/512);
                plume[i]=.52f+.21f*Sin(3*a)+.16f*Sin(7*a+1.3f)+.10f*Sin(17*a);
                current[i]=.48f+.23f*Sin(11*a)+.17f*Cos(25*a)+.11f*Sin(57*a);
            }
        }
        bool AtmosphereMoved()=>ground!=null&&Abs(ground.Centre(view)-ground.left-BandWidth/2)>48;
        static float Zone(int x,int centre,int radius)=>SmoothStep(0,1,Clamp01(1-Abs(x-centre)/(float)radius));
        void DrawAtmosphere(int frame){
            if(ground==null)return;
            float t=frame/16f;
            DriftClouds(frame);
            ground.Begin(view);river.Begin(view);spirits.Begin(view);
            DrawRiver(t);
            DrawFog(t);
            foreach(var flower in blooms){
                if(Abs(flower.x-ground.left-BandWidth/2)>BandWidth/2+22)continue;
                DrawFlower(flower,t);
            }
            DrawSouls(t);
            river.Upload();ground.Upload();spirits.Upload();
        }
        void DrawRiver(float t){
            int flow=FloorToInt(t*11);
            for(int x=river.left;x<river.left+BandWidth;x++){
                float heat=.29f+.36f*Zone(x,940,135)-.17f*Zone(x,1399,141);
                int bed=RoundToInt(193+18*plume[x&511]+6*current[(x+72)&511]);
                int depth=RoundToInt(7+13*plume[(x-81)&511]);
                float pulse=.88f+.12f*Sin(t*1.7f+x*.06f);
                for(int h=-41;h<46;h++){
                    float fade=Max(0,1-Abs(h)/43f);
                    int rgb=0xe92a11;
                    float a=heat*fade*fade*.47f*pulse;
                    if(h>0&&h<depth){
                        float v=current[(x-flow+3*h)&511]*.36f+plume[(x-flow/2+h*23)&511]*.64f;
                        rgb=v>.81f?0xffac45:v>.61f?0xf34a18:0xb51a12;
                        a=heat*(.33f+.55f*v);
                    }
                    river.Dot(x,bed+h,rgb,RoundToInt(a*255));
                }
            }
        }
        void DrawFog(float t){
            int drift=FloorToInt(t*9);
            for(int x=ground.left;x<ground.left+BandWidth;x++){
                float infirmary=Zone(x,1808,210),forge=Zone(x,608,235);
                float mist=.48f+.34f*Zone(x,1152,230)+.36f*infirmary-.29f*forge;
                float bank=plume[(x-drift)&511];
                int centre=RoundToInt(281-10*bank);
                for(int y=centre-18;y<=Min(292,centre+18);y++){
                    int dy=y-centre;
                    float opacity=Max(0,1-dy*dy/324f)*mist;
                    float noise=plume[(x-drift+dy*5)&511]+current[(x/2-drift+dy*3)&511];
                    int a=RoundToInt(opacity*Max(0,noise-.45f)*42);
                    ground.Dot(x,y,infirmary>.4f?0x729da9:0x9368a4,a);
                }
                float strength=.21f+.47f*forge-.17f*infirmary;
                if(Sin((x-832)*.058f)>.1f)continue;
                int seam=306+RoundToInt(11*plume[x&511]+5*current[(x*3)&511]);
                int light=RoundToInt(150*strength*(.28f+current[(x-drift)&511]));
                for(int k=-3;k<=3;k++)ground.Dot(x,seam+k,k==0?0xff6523:0xca270c,k==0?light:light/(3+2*Abs(k)));
            }
        }
        void DrawFlower(Flower f,float t){
            float bend=Breeze(t-.17f,f.x)*3;
            int x=f.x+RoundToInt(f.lean+bend),y=f.y-f.height;
            for(int h=0;h<f.height;h++){
                float u=h/(float)f.height;
                ground.Dot(f.x+RoundToInt(u*(f.lean+bend*u)),f.y-h,0x752037);
            }
            for(int n=0;n<9;n++){
                float a=n*2.4f+f.x;
                float dx=Cos(a),dy=Sin(a)*.48f;
                for(int i=0;i<9;i++){
                    int u=x+RoundToInt(i*dx),v=y+RoundToInt(i*dy-4*Sin(i*.38f));
                    ground.Dot(u,v,i==8?0xe54a32:i<5?0xa01930:0x86142a);
                }
            }
        }
        void DrawSouls(float t){
            foreach(var p in Wisps){
                if(Abs(p.x-spirits.left-BandWidth/2)>BandWidth/2+35)continue;
                float phase=t*1.4f+p.x;
                int x=p.x+RoundToInt(7*Sin(phase*.46f)),y=p.y+RoundToInt(5*Cos(phase));
                float k=(.67f+.13f*Sin(phase*1.6f))*(1-.4f*Zone(x,608,185));
                for(int v=-16;v<=16;v++)for(int u=-16;u<=16;u++){
                    float a=Max(0,1-(u*u+v*v)/289f);
                    spirits.Dot(x+u,y+v,0x18afa7,RoundToInt(69*k*a*a*a));
                }
                for(int i=-4;i<=13;i++){
                    int w=i<0?4+i:Max(0,3-i/3);
                    int d=RoundToInt(Sin(i*.41f-phase*2)*i*.32f);
                    for(int u=-w;u<=w;u++)spirits.Dot(x+u+d,y-i,Abs(u)<w&&i<4?0xbffff0:0x39ccd2,RoundToInt(255*k*(1-Max(i,0)/16f)));
                }
            }
            for(int i=0;i<420;i++){
                int ox=i*613%Width;
                if(Abs(ox-spirits.left-BandWidth/2)>BandWidth/2+20)continue;
                float q=Repeat(t*(.067f+.009f*(i%6))+i*.618034f,1);
                int x=ox+RoundToInt(10*Sin(6*q+i)),y=268-RoundToInt(q*214);
                spirits.Dot(x,y,i%4==0&&Abs(x-608)>180?0x79edec:0xff913a,RoundToInt((86+72*Zone(x,608,220))*Sin(q*PI)));
            }
        }
        void DisposeAtmosphere(){
            if(ground==null)return;
            Destroy(moonClouds);
            Destroy(ground.texture);Destroy(river.texture);Destroy(spirits.texture);
        }
    }
}
