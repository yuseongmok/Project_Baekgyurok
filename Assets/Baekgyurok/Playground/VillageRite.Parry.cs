using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class VillageRite
    {
        // One transparent world-pixel layer. Sample by cue time, including when seeking backwards.
        const int CutWidth=384, CutHeight=208, CutLeft=144, CutBottom=344;
        readonly Color32[] cutPixels=new Color32[CutWidth*CutHeight];
        readonly System.Collections.Generic.Dictionary<Sprite,Vector2Int[]> masks=new();
        SpriteRenderer cutLayer;
        Texture2D cutTexture;
        static readonly Color32[] Steel=PixelSwordTrail.steel;

        void BuildParry(){
            cutTexture=new Texture2D(CutWidth,CutHeight,TextureFormat.RGBA32,false){
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            cutLayer=new GameObject("Village countercut").AddComponent<SpriteRenderer>();
            cutLayer.sprite=Sprite.Create(cutTexture,new Rect(0,0,CutWidth,CutHeight),
                Vector2.zero,32,0,SpriteMeshType.FullRect);
            cutLayer.sortingOrder=Max(6,sparks.sortingOrder+1);
            cutLayer.transform.position=At(CutLeft,CutBottom);
            cutLayer.enabled=false;
        }

        void ReleaseParry(){
            if(cutLayer){
                Destroy(cutLayer.sprite);
                Destroy(cutLayer.gameObject);
            }
            if(cutTexture)Destroy(cutTexture);
        }

        void Fleck(int x,int y,Color32 color){
            int u=x-CutLeft,v=CutBottom-1-y;
            if((uint)u<CutWidth && (uint)v<CutHeight)cutPixels[v*CutWidth+u]=color;
        }

        // Use only complete authored silhouettes, without warping or rebuilding limbs.
        void CacheMask(Sprite pose){
            var cells=new System.Collections.Generic.List<Vector2Int>();
            var r=pose.rect;
            var texels=pose.texture.GetPixels((int)r.x,(int)r.y,(int)r.width,(int)r.height);
            for(int i=0;i<texels.Length;i++){
                if(texels[i].a<.5f)continue;
                cells.Add(new Vector2Int(i%(int)r.width-(int)pose.pivot.x,
                    (int)pose.pivot.y-1-i/(int)r.width));
            }
            masks.Add(pose,cells.ToArray());
        }

        void PrintMask(Sprite pose,Vector3 position,Color32 color){
            int x=320+RoundToInt(position.x*32),y=180-RoundToInt(position.y*32);
            foreach(var cell in masks[pose])Fleck(x+cell.x,y+cell.y,color);
        }

        void RushInk(float now){
            for(int i=3;i<=9;i+=2){
                float age=now-dashKeys[i];
                if(age<0||age>.36f)continue;
                byte a=(byte)(209*(1-age/.36f));
                PrintMask(entry[i],At(dashX[i]-3,292),new Color32(174,35,54,a));
                PrintMask(entry[i],At(dashX[i],292),new Color32(15,14,22,a));
            }
            float u=InverseLerp(33.26f,Contact,now);
            for(int i=0;i<15;i++){
                int end=RoundToInt(204+116*u)-i*17%47;
                int y=252+i*19%36;
                int len=RoundToInt((22+i*13%65)*Sin(PI*u));
                for(int j=0;j<len;j++)
                    Fleck(end-j,y+j/18,Steel[i%5==0?7:i%3==1?2:0]);
            }
        }

        void CounterArc(int x,int y,float age){
            // A curved, rising edge and a thinner red inner glint, travelling along the cut.
            float sweep=Clamp01(age/.24f);
            int head=RoundToInt(Lerp(17,173,1-Pow(1-sweep,3)));
            int tail=RoundToInt(Lerp(-106,166,sweep*sweep));
            for(int u=tail;u<head;u++){
                float q=(u-tail)/(float)(head-tail);
                float crest=Sin(PI*q);
                int depth=RoundToInt(crest*crest*10*(1-sweep));
                int v=y-RoundToInt(.58f*u+.00115f*u*u);
                var silver=Steel[4];
                silver.a=(byte)(255*(1-sweep));
                for(int j=-1;j<=depth+1;j++){
                    var c=j<0||j>depth?Steel[0]:j<=1?Steel[5]:j<depth*.48f?Steel[4]:
                        j==depth-1&&depth>=5?Steel[6]:Steel[1];
                    c.a=(byte)(255*(1-sweep*sweep)*Min(1,crest*6));
                    Fleck(x+u,v+j,c);
                }
                if(crest>.38f && (u<5||u>39))Fleck(x+u,v-3-depth/3,silver);
                if(crest>.58f && depth>3)Fleck(x+u,v+depth+3,Steel[7]);
            }
        }

        void Shards(int x,int y,float age,bool heavy){
            int count=heavy?38:17;
            for(int i=0;i<count;i++){
                float u=age/(.14f+.02f*(i*5%11));
                if(u<0||u>=1)continue;
                float angle=i*2.4f;
                float dx=Cos(angle)+(heavy?.48f:0),dy=Sin(angle)-.42f*dx;
                float travel=(heavy?1:.64f)*(12+i*17%56)*u*(2-u);
                int px=x+RoundToInt(dx*travel),py=y+RoundToInt(dy*travel+16*u*u);
                int size=RoundToInt((2+i%8)*(1-u));
                for(int j=0;j<=size;j++){
                    var c=Steel[i%6==0?7:j==0?5:j<size*.6f?3:2];
                    c.a=(byte)(255*(1-u*u));
                    Fleck(px-RoundToInt(j*dx),py-RoundToInt(j*dy),c);
                }
            }
        }

        void GroundWave(float age){
            if(age<=0)return;
            float pulse=Clamp01(age/.29f);
            int radius=RoundToInt(121*pulse*(2-pulse));
            var rim=Steel[3];
            rim.a=(byte)(175*(1-pulse));
            // Broken elliptical pressure front at the foot of the cut.
            if(pulse<1)for(int offset=-radius;offset<=radius;offset++){
                float q=offset/(float)Max(1,radius);
                if(Abs(q)<.52f || (offset+radius)%31<5)continue;
                int rise=RoundToInt(12*pulse*Sqrt(Max(0,1-q*q)));
                Fleck(337+offset,288-rise,rim);
                Fleck(337+offset,288+rise,rim);
            }
            for(int i=0;i<54;i++){
                float u=(age-.004f*(i%12))/(.22f+.018f*(i%10));
                if(u<=0||u>=1)continue;
                int direction=i%2==0?1:-1;
                int x=337+direction*RoundToInt((29+i*13%91)*u*(2-u));
                int y=289-i%4-RoundToInt((6+i*11%24)*4*u*(1-u));
                int w=1+RoundToInt((1-u)*(i%6));
                var c=i%4==1?new Color32(201,157,140,255):new Color32(103,78,94,255);
                c.a=(byte)(213*(1-u));
                for(int k=-w;k<=w;k++){
                    Fleck(x+k,y,c);
                    if(Abs(k)*2<w)Fleck(x+k,y-1,c);
                }
            }
        }

        // The roar borrows the idle cut layer behind the actors. Local origin is the open jaw.
        void RoarPressure(float age){
            const int cx=356,cy=238;
            for(int wave=0;wave<3;wave++){
                float t=(age-wave*.23f)/.68f;
                if(t<0 || t>=1)continue;
                float r=10+172*t*(1.77f-.77f*t);
                float fade=(1-t*t)*(1-wave*.14f);
                int samples=CeilToInt(9*r);
                for(int i=0;i<samples;i++){
                    float a=i*(2*PI/samples);
                    float crest=Sin(7*a+wave*3+2*t)+.55f*Sin(13*a-wave)+.25f*Sin(23*a+6*t);
                    if(crest< -1.22f+t)continue;
                    float dx=Cos(a),dy=Sin(a)*.68f;
                    float radius=r+crest*3;
                    int width=Max(2,RoundToInt((1-t)*(14+crest*7-wave*2)));
                    for(int k=Min(width,(int)radius);k>=-3;k--){
                        var ink=k<0?new Color32(251,33,68,90):
                            k==0 || (k==1 && crest>.2f)?new Color32(255,225,184,255):
                            k<=3?new Color32(255,56,71,246):
                            k<width*.66f?new Color32(151,8,49,212):new Color32(33,6,42,205);
                        int y=cy+RoundToInt(dy*(radius-k));
                        ink.a=(byte)(ink.a*fade*Clamp01((330-y)/16f));
                        Fleck(cx+RoundToInt(dx*(radius-k)),y,ink);
                    }
                }
                // Tapered streaks between the pressure fronts, biased towards the reapers.
                for(int i=0;i<68;i++){
                    float a=2.4f*i+wave*.71f;
                    float dx=Cos(a),dy=Sin(a)*.63f;
                    float head=r*(.73f+(i*17%47)*.012f);
                    int length=RoundToInt(Min(head*.65f,(9+i%29)*(1-t)));
                    for(int j=0;j<length;j++){
                        float d=head-j;
                        int x=cx+RoundToInt(dx*d),y=cy+RoundToInt(dy*d);
                        float opacity=fade*(1-j/(float)length)*Clamp01((180-d)/26)*Clamp01((328-y)/14);
                        if(opacity<=0)continue;
                        var c=i%5==0?new Color32(255,177,105,255):new Color32(250,37,71,216);
                        c.a=(byte)(c.a*opacity);
                        Fleck(x,y,c);
                        if(j<length/3)Fleck(x,y+1,c);
                    }
                }
            }
            // A low shock front follows the stones under both sets of feet.
            for(int i=0;i<96;i++){
                float t=(age-.006f*(i%70))/(.42f+.025f*(i%11));
                if(t<=0 || t>=1)continue;
                int dir=i%3==0?1:-1;
                int x=cx+39+dir*RoundToInt((65+i*37%151)*t*(2-t));
                int y=cy+92-i%4-RoundToInt((3+i%12)*4*t*(1-t));
                int w=2+RoundToInt((1-t)*(4+i%10));
                for(int u=-w;u<=w;u++){
                    int h=RoundToInt((1-u*u/(float)(w*w))*(1-t)*(2+i%5));
                    for(int v=0;v<h;v++){
                        var c=v==h-1?new Color32(234,110,110,172):new Color32(75,43,71,193);
                        c.a=(byte)(c.a*(1-t)*Clamp01((x-217)/24f)*Clamp01((570-x)/24f));
                        Fleck(x+u,y-v,c);
                    }
                }
            }
            // Loose grit and red embers pushed along the ground in staggered bursts.
            for(int i=0;i<72;i++){
                float t=(age-.009f*(i%57))/(.34f+.03f*(i%9));
                if(t<0 || t>=1)continue;
                int dir=i%3==0?1:-1;
                int x=cx+37+dir*RoundToInt(18+(46+i*31%113)*t*(2-t));
                int y=cy+91-i%5-RoundToInt((6+i*17%39)*4*t*(1-t));
                var color=i%4==0?new Color32(255,90,68,240):new Color32(158,115,136,185);
                color.a=(byte)(color.a*(1-t));
                for(int k=0;k<1+(1-t)*(i%7);k++)Fleck(x-dir*k,y,color);
            }
        }

        void SampleParry(MortalVillage scene,float now){
            bool heavy=now>=Breakaway;
            float age=now-(heavy?Breakaway:Contact);
            bool roaring=now>=Cry && now<Cry+1.14f;
            cutLayer.enabled=roaring || (now>=33.24f && age<(heavy?.58f:.33f));
            if(!cutLayer.enabled)return;
            cutLayer.transform.position=roaring?At(CutLeft+50,CutBottom-40):At(CutLeft,CutBottom);
            cutLayer.sortingOrder=age<0||roaring?-1:Max(6,sparks.sortingOrder+1);
            System.Array.Clear(cutPixels,0,cutPixels.Length);
            if(roaring){
                RoarPressure(now-Cry);
                InkViolet(cutPixels);
                Mist((now-Cry)/1.14f,356,292,245,103,.84f);
            }
            else if(age<0)RushInk(now);
            else{
                Vector3 point=impactInk.transform.position;
                int x=heavy?339:337,y=heavy?245:250;
                if(impactInk.enabled){
                    x=320+RoundToInt(point.x*32);
                    y=180-RoundToInt(point.y*32);
                    bool invert=heavy && age>=.033f;
                    var bg=invert?new Color32(194,198,205,231):new Color32(15,14,22,227);
                    if(!heavy && age>.03f)bg.a=95;
                    System.Array.Fill(cutPixels,bg);
                    var tone=invert?Steel[0]:Steel[4];
                    tone.a=bg.a;
                    var guard=scene.reapers[0].body;
                    PrintMask(fiend.sprite,fiend.transform.position,tone);
                    PrintMask(guard.sprite,guard.transform.position,tone);
                }
                if(heavy && age>=.035f && age<.275f)CounterArc(x,y,age-.035f);
                Shards(x,y,age,heavy);
                if(heavy)GroundWave(age-RepelDelay);
            }
            cutTexture.SetPixels32(cutPixels);
            cutTexture.Apply(false,false);
        }
    }
}
