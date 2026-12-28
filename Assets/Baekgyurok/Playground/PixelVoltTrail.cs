using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    sealed class PixelVoltTrail : PixelTrailLayer
    {
        internal static readonly Color32[] gold={
            new(82,43,68,255),new(192,94,22,255),new(255,165,22,255),
            new(255,222,50,255),new(255,246,157,255),new(255,249,238,255)
        };
        readonly SpriteRenderer[] blades;
        readonly SpriteRenderer[] trails=new SpriteRenderer[8];
        readonly Sprite[] frames=new Sprite[18];
        readonly Texture2D sheet=new Texture2D(384,96,TextureFormat.RGBA32,false)
            {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        float elapsed;
        int tick,last=-1;
        public PixelVoltTrail(Transform root,string name,SpriteRenderer[] blades)
            :base(root,name+" volt",name+" electrons",96){
            this.blades=blades;
            for(int i=0;i<trails.Length;i++){
                var r=trails[i]=new GameObject(name+" arc").AddComponent<SpriteRenderer>();
                r.transform.SetParent(root,false);
                r.sortingOrder=4;r.enabled=false;
            }
            var data=new Color32[384*96];
            for(int i=0;i<18;i++){
                int ox=i%6*64,oy=i/6*32;
                if(i>=12){
                    int tip=ox+56+(oy+16)*384;
                    for(int j=-3;j<=3;j++){
                        data[tip+j]=gold[3];
                        data[tip+j*384]=gold[Abs(j)<2?5:2];
                    }
                }
                int length=i>=12?0:i<6?33:52;
                for(int d=0;d<length;d++){
                    int center=ox+56-d+(oy+16)*384;
                    int w=(length-d)*3/length;
                    for(int y=-w;y<=w;y++)data[center+y*384]=gold[Abs(y)==w?1:d<21?4:2];
                    int wave=RoundToInt((6-Abs(Repeat(d+i*4,15)-7.5f))*(i<6?.65f:1.15f));
                    for(int s=-1;s<=1;s+=2){
                        if(d>length-9 && s<0 || d<6)continue;
                        int z=center+s*(wave+4)*384;
                        data[z]=gold[d<27?3:2];
                        if(i>=6 && d<35)data[z+384*s]=gold[5];
                    }
                }
                frames[i]=Sprite.Create(sheet,new Rect(ox,oy,64,32),new Vector2(.875f,.5f),32,0,SpriteMeshType.FullRect);
            }
            sheet.SetPixels32(data);sheet.Apply(false,false);
        }
        public void Clear(){
            foreach(var r in trails)r.enabled=false;
            layer.enabled=false;last=-1;elapsed=0;
            if(sparks.isPlaying || sparks.particleCount>0)sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        public new void Dispose(){
            foreach(var r in trails)Object.Destroy(r.gameObject);
            foreach(var sp in frames)Object.Destroy(sp);
            Object.Destroy(sheet);base.Dispose();
        }
        void Scatter(Vector3 pos,int dir,int n){
            if(!sparks.isPlaying)sparks.Play();
            for(int j=0;j<n;j++){
                int seed=(j*17+tick*7)%31;
                sparks.Emit(new ParticleSystem.EmitParams{
                    position=pos,velocity=new Vector3(-dir*(seed%8)*.37f,(seed%15-7)*.42f),
                    startSize=(1+seed%2)/32f,startColor=gold[2+seed%4],startLifetime=.08f+.004f*seed
                },1);
            }
        }
        public void Render(SpriteRenderer actor,HwandoTraining.Combat c,bool bolt,bool enabled,float dt){
            if(!enabled){Clear();return;}
            elapsed+=dt;
            bool step=elapsed>=Step;
            if(step){elapsed%=Step;tick=(tick+1)%3600;}
            for(int i=0;i<trails.Length;i++){
                var b=blades[i];var r=trails[i];
                r.enabled=b.enabled;
                if(!r.enabled)continue;
                int dir=b.flipX?-1:1;
                float age=c.fan.age-(i-3)*HwandoTraining.Spacing;
                bool flying=i>=3 && age>.095f;
                bool ready=i>=3 && age<.055f;
                r.flipX=b.flipX;
                r.sprite=frames[(tick+i)%6+(ready?12:flying?6:0)];
                r.transform.SetPositionAndRotation(b.transform.position,b.transform.rotation);
                if(step && !ready)Scatter(b.transform.position-b.transform.right*(dir*.45f),dir,flying?3:1);
            }
            int frame=c.knife && c.move>=0?c.frame:-1;
            int k=frame%8;
            bool changed=frame!=last;
            last=frame;
            layer.enabled=k>=0 && k<7;
            if(!layer.enabled){
                if(sparks.isPlaying && sparks.particleCount==0)sparks.Stop();
                return;
            }
            layer.transform.position=actor.transform.position;
            layer.flipX=actor.flipX;
            layer.sortingOrder=actor.sortingOrder-1;
            if(!step && !changed)return;
            System.Array.Clear(pixels,0,pixels.Length);
            void Dot(int x,int y,int ink)=>pixels[Origin+x+(Base+y)*W]=gold[ink];
            bool release=bolt?k>=3:k==1 || k==3 || k==5;
            int x=release?23:10,y=bolt && k==2?40:k==3 && !bolt?27:32;
            int radius=release?(bolt?13:12):6;
            for(int side=-1;side<=1;side+=2){
                for(int d=0;d<radius*2;d++){
                    int u=d-radius;
                    int jag=RoundToInt(Abs(Repeat(d+tick*3,9)-4.5f));
                    int v=side*(radius-Abs(u)+jag)/2;
                    Dot(x+u,y+v,side>0?3:2);
                    if(Abs(u)<radius/2)Dot(x+u,y+v+side,4);
                }
            }
            if(release){
                for(int d=-radius;d<=radius;d++){
                    Dot(x+d,y,Abs(d)<7?5:3);
                    Dot(x+d/3,y+d,Abs(d)<5?5:2);
                }
                if(changed)Scatter(actor.transform.position+new Vector3(x*(actor.flipX?-1:1)/32f,y/32f),actor.flipX?-1:1,9);
            }
            Glow(x,y,radius+6,gold[2],release?150:94);
            texture.SetPixels32(pixels);texture.Apply(false,false);
        }
        public static Color32[] Burst(Color32[] p,int grade,int k){
            void Put(int x,int y,int ink){
                if(Abs(x)<48 && Abs(y)<48)p[48+x+(48+y)*96]=gold[ink];
            }
            int reach=15+grade*9;
            for(int j=0;j<6+grade*2;j++){
                float angle=j*2*PI/(6+grade*2)+.21f;
                float x=Cos(angle),y=Sin(angle);
                int end=reach*(5+Min(k,3))/8-j%3*2;
                for(int d=k*reach/9;d<=end;d++){
                    int offset=RoundToInt(Abs(Repeat(d+j*2+k,10)-5)-2);
                    int u=RoundToInt(x*d-y*offset),v=RoundToInt(y*d+x*offset);
                    Put(u,v,k<4?3:2);
                    if(k<5)Put(u,v+1,k<2?5:4);
                    if(k<3 && d<end/2)Put(u+1,v-1,2);
                }
            }
            if(k<2)for(int d=-reach;d<=reach;d++){
                Put(d,d/4,5);Put(-d/4,d,4);
                if(Abs(d)<7)for(int y=Abs(d)-7;y<=7-Abs(d);y++)Put(d,y,5);
            }
            return p;
        }
    }
}
