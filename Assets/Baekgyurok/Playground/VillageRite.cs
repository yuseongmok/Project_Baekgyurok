using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    [RequireComponent(typeof(Camera))]
    public sealed partial class VillageRite : MonoBehaviour
    {
        public Texture2D ambush;
        public Sprite[] rush;
        public SpriteRenderer fiend, sparks, shade;
        readonly Sprite[] action=new Sprite[108];
        readonly Sprite[] entry=new Sprite[24];
        readonly Sprite[] lockFrames=new Sprite[20];
        readonly Sprite[] heukgwi=new Sprite[50];
        // 피격 전용 전신 6컷. 대기와 같은 176×112 셀과 발 기준점.
        readonly Sprite[] recoilFrames=new Sprite[6];
        readonly Sprite[] roar=new Sprite[6];
        const float RoarStart=41.33f, Cry=RoarStart+.63f;
        static readonly float[] roarKeys={0,.18f,.49f,.63f,.73f,1.19f,1.49f,1.76f};
        static readonly int[] roarPose={0,1,2,3,4,3,5,0};
        public bool BossIntroComplete { get; private set; }
        public Texture2D cast, rim, lines;
        public SpriteRenderer book, bubble;
        public GuimunPortal portal;
        public SpriteRenderer elder,elderLight;
        public Sprite[] turn,turnLight;

        static readonly float[] lookBack={17.38f,17.58f,17.84f,18.29f,18.47f,18.65f,18.82f,19.01f,19.22f};
        void Remember(float t){
            if(!elder || !elderLight)return;
            float returning=t-start[8];
            int pose=0;
            while(pose<lookBack.Length && t>=lookBack[pose])pose++;
            if(returning>=-.5f)pose=returning<-.26f?8:returning<.05f?7:returning<.23f?6:
                returning<.38f?5:returning<.52f?4:returning<1.9f?3:returning<2.13f?2:returning<2.34f?1:0;
            elder.sprite=turn[pose];
            elderLight.sprite=turnLight[pose];
        }
        public AudioSource type;
        readonly Sprite[] poses=new Sprite[48], highlights=new Sprite[36];
        readonly PixelCinema shot=new PixelCinema(640,360);
        readonly Color32[] strip=new Color32[640*72];
        Color32[] glyphs;
        Camera lens;
        Texture2D speech;
        Sprite caption;
        SpriteRenderer gate;
        readonly DustTrack guardSlide=new DustTrack(), landing=new DustTrack();
        sealed class DustTrack {
            internal SpriteRenderer skid;
            internal Texture2D dust;
            internal readonly Color32[] grit=new Color32[80*24];
            internal int dustFrame=-1;
        }
        int tick=-1;
        SpriteRenderer groundLight, clashLight;
        Sprite pool, flare, exposure;
        SpriteRenderer night, breachGlow;

        // Fixed 32 PPU falloff, stepped to preserve the cobbles and the sprite edges.
        SpriteRenderer danger;
        static SpriteRenderer LightSurface(string label,int order,int w,int h,out Sprite sprite,bool shadeEdges=false,bool vignette=false){
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float u=2f*x/w-1,v=2f*y/h-1;
                float strength=Clamp01(1-Sqrt(u*u+v*v));
                if(vignette){
                    float edge=InverseLerp(.48f,1.25f,Sqrt(u*u+v*v));
                    pixels[y*w+x]=new Color32(255,255,255,(byte)Round(255*SmoothStep(0,1,edge)));
                }else if(shadeEdges){
                    float distance=Sqrt(u*u*5+v*v*4);
                    pixels[y*w+x]=new Color32(255,255,255,(byte)Round(255*SmoothStep(.27f,1,distance)));
                }else{
                    if(w>h)strength*=.76f+.24f*Sin(y*3.3f+x*.09f);
                    int steps=w==h?64:15;
                    pixels[y*w+x]=new Color32(255,255,255,(byte)Round(Round(steps*strength*strength)*255/steps));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            sprite=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            var surface=new GameObject(label).AddComponent<SpriteRenderer>();
            surface.sortingOrder=order;
            surface.sprite=sprite;
            surface.enabled=false;
            return surface;
        }

        // The gate and lane share the exposure pass. Actors, sparks and dialogue sit above it.
        void StageLight(float now,float burst,float flash){
            float strain=SmoothStep(0,1,InverseLerp(FirstCrack,Rupture,now));
            float guard=SmoothStep(0,1,InverseLerp(Rupture+.43f,Contact,now));
            float release=SmoothStep(0,1,InverseLerp(Breakaway,Breakaway+.86f,now));
            float depth=(.34f*strain+.09f*guard)*(1-release)+.21f*burst+.24f*flash+.12f*Isolation(now);
            depth+=.19f*Forewarning(now);
            float accent=Accent(now);
            depth=Min(.94f,depth+.24f*accent);
            night.enabled=depth>0;
            night.transform.position=At(358-Round(23*guard),216+Round(36*guard));
            night.color=new Color(.025f,.023f,.093f,depth);
            breachGlow.enabled=burst>0;
            breachGlow.color=new Color(1,.46f,.18f,.65f*burst);
            float bind=guard*(1-release);
            clashLight.enabled=flash+bind>0;
            clashLight.color=new Color(1,.81f,.53f,flash*(.54f-.35f*accent)+.085f*bind);
        }

        PixelStageLight reflected;
        Vector2 lightPoint;
        Color lightTint;
        float lightRadius, lightPower;

        SpriteRenderer blight;
        Material villageShade, villageDepth;
        SpriteRenderer restingBody, restingMat;

        static Vector4 VillageGrade(string layer)
        {
            switch(layer)
            {
                case "Lane": return new Vector4(0,0,0,-1);
                case "Cottage": return new Vector4(3,6,11,.89f);
                case "ThatchedRoof": return new Vector4(9,11,23,.60f);
                case "StoneWall": return new Vector4(6,9,16,.71f);
                case "Persimmon": return new Vector4(8,12,28,.65f);
                case "Moon": return new Vector4(8,14,27,.66f);
                case "Hamlet": return new Vector4(10,12,24,.73f);
                case "Ridges": return new Vector4(14,16,33,.56f);
                case "Sky": return new Vector4(5,6,14,.85f);
                default: return default;
            }
        }

        static readonly int BreezeId=Shader.PropertyToID("_Breeze");
        static readonly int LeafId=Shader.PropertyToID("_DriftLeaf");

        // Sample the same village clock on both peers, including seeks and slow motion.
        static float Wind(float t)=>.28f+.77f*Sin(t*1.64f)+.32f*Sin(t*2.77f+.8f)+.21f*Sin(t*4.1f);

        static readonly int HouseLightId=Shader.PropertyToID("_HouseLight");

        // The suspended lantern lags the gust. Paper screens diffuse the faster wick flicker.
        Vector4 HouseLight(float now)
        {
            float t=Floor(now*24)/24;
            float shift=Round(1.55f*(Wind(t-1.25f)-.28f)+.48f*Sin(t*2.2f));
            float wick=.94f+.067f*Sin(t*6.3f)+.036f*Sin(t*9.7f+.6f)-.024f*Wind(t-1);
            float paper=.049f*Sin(t*2.18f)+.025f*Sin(t*3.73f+.5f)+.012f*Sin(t*5.31f);
            float lit=1-SmoothStep(0,1,InverseLerp(.16f,.32f,t-Rupture));
            var light=new Vector4(shift,wick,paper,lit);
            if(villageDepth)villageDepth.SetVector(HouseLightId,light);
            if(villageShade)villageShade.SetVector(HouseLightId,light);
            return light;
        }

        void SampleWind(float now)
        {
            if(!villageDepth || !villageShade)return;
            float t=Floor(now*24)/24;
            villageDepth.SetVector(BreezeId,new Vector4(Wind(t),Wind(t-.39f),Wind(t-.94f),Wind(t-1.52f)));

            // Three irregularly spaced releases. A landed leaf skims along the road.
            float cycle=Repeat(t+1,23);
            int key=cycle<7?0:cycle<16?1:2;
            float age=cycle-(key==0?0:key==1?7:16);
            float duration=key==1?4.9f:3.85f;
            if(age>duration+1.45f){
                villageShade.SetVector(LeafId,Vector4.zero);
                return;
            }
            float u=Clamp01(age/duration);
            float roll=Max(0,age-duration);
            float sway=Sin(age*4.4f+key);
            float startX=key==0?186:key==1?224:130;
            float startY=key==0?86:key==1?13:111;
            float x=startX+u*(key==1?99:68)+Sin(u*PI)*sway*14+roll*16;
            float y=Lerp(startY,287,u*(.68f+.32f*u))+Sin(u*PI)*Sin(age*8.8f)*3;
            if(roll>0)y-=Max(0,1-roll*2)*Abs(Sin(roll*10))*4;
            float alpha=SmoothStep(0,1,age*6)*(1-SmoothStep(0,1,(roll-.8f)/.65f));
            villageShade.SetVector(LeafId,new Vector4(Round(x),Round(y),sway*(1-u*u),alpha));
        }

        void PrepareReceivers(MortalVillage scene){
            reflected=new PixelStageLight();
            foreach(var actor in scene.reapers){
                reflected.Add(actor.body,PixelStageLight.Surface.Actor);
                reflected.Add(actor.body,PixelStageLight.Surface.Shadow,At(320,289).y);
            }
            reflected.Add(elder,PixelStageLight.Surface.Actor);
            reflected.Add(fiend,PixelStageLight.Surface.Actor);
            reflected.Add(fiend,PixelStageLight.Surface.Shadow,At(320,294).y);
            var village=GameObject.Find("Joseon Village");
            if(!village)return;
            var resting=GameObject.Find("Kim Shin - resting");
            if(resting){
                restingBody=resting.transform.Find("KimShinRest")?.GetComponent<SpriteRenderer>();
                restingMat=resting.transform.Find("KimShinMat")?.GetComponent<SpriteRenderer>();
                // Keep both on the porch, behind the same mist and blackout as the house.
                if(restingMat)restingMat.sortingOrder=-8;
                if(restingBody)restingBody.sortingOrder=-7;
            }
            villageShade=new Material(Resources.Load<Shader>("VillageBlight"));
            blight=new GameObject("Village aftermath").AddComponent<SpriteRenderer>();
            blight.sprite=exposure;
            blight.sharedMaterial=villageShade;
            blight.sortingOrder=-6;
            blight.transform.position=Vector3.back*.08f;
            villageDepth=new Material(Resources.Load<Shader>("VillageDepth"));
            var props=new MaterialPropertyBlock();
            if(restingMat){
                restingMat.sharedMaterial=villageDepth;
                props.SetFloat("_Porch",2);
                restingMat.SetPropertyBlock(props);
                props.Clear();
            }
            foreach(var layer in village.GetComponentsInChildren<SpriteRenderer>()){
                var grade=VillageGrade(layer.name);
                if(grade.w!=0){
                    layer.sharedMaterial=villageDepth;
                    layer.GetPropertyBlock(props);
                    props.SetVector("_Grade",grade);
                    props.SetFloat("_EdictSky",layer.name=="Moon"?2:layer.name=="Sky"?1:0);
                    props.SetFloat("_Porch",layer.name=="Cottage"?1:0);
                    props.SetFloat("_Persimmon",layer.name=="Persimmon"?1:0);
                    props.SetFloat("_RiverEdge",layer.name=="StoneWall"?1:layer.name=="Hamlet"?2:0);
                    layer.SetPropertyBlock(props);
                }
                if(layer.name=="Cottage" || layer.name=="Hamlet" || layer.name=="Lane")
                    villageShade.SetTexture("_"+layer.name,layer.sprite.texture);
                switch(layer.name){
                    case "Lane": PrepareFooting(layer.sprite.texture); goto case "StoneWall";
                    case "StoneWall": reflected.Add(layer,PixelStageLight.Surface.Stone);break;
                    case "Cottage": reflected.Add(layer,PixelStageLight.Surface.Timber);break;
                    case "ThatchedRoof": reflected.Add(layer,PixelStageLight.Surface.Roof);break;
                }
            }
        }

        void LightRite(MortalVillage scene,float t,float now){
            float s=t-Impact;
            SampleSoul(scene,t,now);
            float flash=now<Contact?0:1-SmoothStep(0,1,(now-Contact)/.22f);
            if(now>=Breakaway)flash=1-SmoothStep(0,1,(now-Breakaway)/.19f);
            float burst=now<Rupture?0:1-SmoothStep(0,1,(now-Rupture)/.68f);
            float open=SmoothStep(0,1,(t-Gate)/1.65f);
            float ward=GuimunPortal.WardPulse(now-Rupture);
            float danger=SmoothStep(0,1,(now-Rupture)/.54f);
            float fall=SmoothStep(0,1,(s+.52f)/.56f);
            Color tint=Color.Lerp(Color.white,new Color(.49f,.36f,.52f),danger)*(1-.24f*fall-.38f*flash);
            tint=Color.Lerp(tint,new Color(1,.85f,.68f),burst);
            tint.a=SmoothStep(0,1,(t-Gate)/.62f);
            gate.color=tint;
            groundLight.enabled=open>0;
            groundLight.color=Color.Lerp(new Color(1,.39f,.14f,open*(.53f-.49f*danger+.52f*burst+.35f*ward)),new Color(1,.87f,.64f,.96f),flash);
            StageLight(now,Max(burst,ward*.53f),flash);
            float focus=SmoothStep(0,1,InverseLerp(Rupture+.48f,Contact-.06f,now));
            float settle=1-SmoothStep(0,1,InverseLerp(Breakaway,Breakaway+.55f,now));
            float grind=Sin(PI*InverseLerp(Contact+.51f,Contact+.98f,now));
            lightPoint=At(358-Round(19*focus),216+Round(33*focus));
            lightTint=Color.Lerp(new Color(1,.32f,.09f),new Color(1,.76f,.42f),focus);
            lightRadius=Lerp(7.6f,5.6f,focus);
            lightPower=(.28f*open*(1-focus)+burst+.51f*ward+.16f*focus+.18f*grind+flash)*settle;
        }
        static readonly float[] start={0,1.1f,4.45f,7.25f,10.9f,12.96f,15.15f,17.3f,20.65f,24.6f,33.7f,36.6f};
        static readonly float[] end={0,2.65f,6.95f,9.95f,12.2f,14.26f,16.65f,20.25f,24.15f,28.15f,36.3f,38.6f};

        static Sprite Frame(Texture2D atlas,int i)=>Sprite.Create(atlas,
            new Rect(i%12*128,atlas.height-(1+i/12)*84,128,84),new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);

        Material moonlitFiend;
        readonly System.Collections.Generic.Dictionary<Sprite,Vector2> gaze=new System.Collections.Generic.Dictionary<Sprite,Vector2>();
        static readonly int GazeId=Shader.PropertyToID("_Gaze");
        static readonly int MoonId=Shader.PropertyToID("_Moon");
        static readonly int ToneId=Shader.PropertyToID("_PoseTone");
        readonly System.Collections.Generic.Dictionary<Sprite,Vector4> poseTones=new();
        static readonly int DetailId=Shader.PropertyToID("_DetailGain");
        readonly System.Collections.Generic.Dictionary<Sprite,Vector3> poseDetail=new();

        // Measure within painted surfaces only. Transparent gaps and eyes are not texture.
        struct SurfaceDetail
        {
            int samples, variation;
            public float Mean => variation/(float)Max(1,samples);
            public void Sample(Color32 c,Color32 adjacent)
            {
                if(adjacent.a<128 || adjacent.r>=210)return;
                variation+=Min(36,Abs(c.g-adjacent.g));
                samples++;
            }
        }

        static float DetailGain(float reference,float current) =>
            Clamp((reference-current)/(current+1f),-.36f,.32f);

        void CacheGaze(Sprite[] poses)
        {
            Texture2D sheet=null;
            Color32[] pixels=null;
            foreach(var pose in poses)
            {
                if(sheet!=pose.texture){
                    sheet=pose.texture;
                    pixels=sheet.GetPixels32();
                }
                var r=pose.rect;
                int count=0,x=0,y=0;
                int area=0,cool=0,lit=0,green=0;
                SurfaceDetail dark=default,skin=default,tips=default;
                for(int v=0;v<(int)r.height;v++)
                for(int u=0;u<(int)r.width;u++)
                {
                    int index=((int)r.y+v)*sheet.width+(int)r.x+u;
                    var c=pixels[index];
                    if(c.a<128)continue;
                    if(c.r<210){
                        // E palette: separate painted moonlight and pale skin from the red cues.
                        area++;
                        green+=c.g;
                        if(c.b-c.r>=28)cool++;
                        else if(c.r>=136)lit++;
                        Color32 left=u>0?pixels[index-1]:default;
                        Color32 right=u+1<r.width?pixels[index+1]:default;
                        Color32 below=v>0?pixels[index-sheet.width]:default;
                        Color32 above=v+1<r.height?pixels[index+sheet.width]:default;
                        bool thin=(left.a+right.a+below.a+above.a)<=510;
                        ref SurfaceDetail surface=ref (c.g<48 ? ref dark : ref skin);
                        ref SurfaceDetail detail=ref (thin ? ref tips : ref surface);
                        detail.Sample(c,left);
                        detail.Sample(c,right);
                        detail.Sample(c,below);
                        detail.Sample(c,above);
                        continue;
                    }
                    if(c.b>100 || c.g>150)continue;
                    count++;x+=u;y+=v;
                }
                if(count>0)gaze[pose]=new Vector2(x/(float)count,y/(float)count)-pose.pivot;
                if(area>0){
                    // Limit the compensation so a turn into shadow still reads as a turn.
                    float exposure=Clamp((49f-green/(float)area)*.024f,-.09f,.07f);
                    float sheen=InverseLerp(.006f,.032f,cool/(float)area);
                    float highlight=InverseLerp(.003f,.022f,lit/(float)area);
                    poseTones[pose]=new Vector4(exposure,sheen,highlight,0);
                    poseDetail[pose]=new Vector3(dark.Mean,skin.Mean,tips.Mean);
                }
            }
        }

        void PrepareMoonlight()
        {
            var shader=Resources.Load<Shader>("HeukgwiMoonlight");
            if(!shader || !shader.isSupported)return;
            CacheGaze(heukgwi);
            CacheGaze(roar);
            CacheGaze(breathFrames);
            CacheGaze(recoilFrames);
            CacheGaze(attackFrames);
            CacheGaze(collapse);
            for(int i=0;i<attackFrames.Length;i++)
                if(attackEyes[i]!=Vector2Int.zero)gaze[attackFrames[i]]=attackEyes[i];
            moonlitFiend=new Material(shader);
            moonlitFiend.SetTexture("_ArcSheet",Resources.Load<Texture2D>("SpellDischarge"));
            fiend.sharedMaterial=moonlitFiend;
        }

        void LightFiend(float now,float strength)
        {
            if(!moonlitFiend || !fiend.enabled)return;
            moonlitFiend.SetFloat("_HitWhite",0);
            var pose=fiend.sprite;
            poseTones.TryGetValue(pose,out var tone);
            moonlitFiend.SetVector(ToneId,tone);
            if(poseDetail.TryGetValue(heukgwi[46],out var idle) && poseDetail.TryGetValue(pose,out var detail))
                moonlitFiend.SetVector(DetailId,new Vector4(DetailGain(idle.x,detail.x),
                    DetailGain(idle.y,detail.y),DetailGain(idle.z,detail.z),0));
            else moonlitFiend.SetVector(DetailId,Vector4.zero);
            bool visible=gaze.TryGetValue(pose,out var eye);
            var r=pose.rect;
            var origin=r.position+pose.pivot;
            moonlitFiend.SetVector("_Cell",new Vector4(r.xMin,r.yMin,r.xMax,r.yMax));
            float facing=fiend.flipX?-1:1;
            // Moon centre in the 640 x 360 village plate. Convert to sprite-local light.
            Vector2 pos=(Vector2)fiend.transform.position*32+new Vector2(eye.x*facing,eye.y);
            Vector2 light=(new Vector2(-83,121)-pos).normalized;
            moonlitFiend.SetVector(MoonId,new Vector4(light.x*facing,Max(.25f,light.y),strength,
                .91f+.09f*Sin(now*3.4f)));
            moonlitFiend.SetVector(GazeId,new Vector4(origin.x+eye.x,origin.y+eye.y,visible?1:0,origin.y));
        }

        void Awake(){
            lens=GetComponent<Camera>();
            BuildImpactFrames();
            BuildParry();
            BuildSoul();
            bossGauge=new VillageBossGauge();
            playerHud=new VillagePlayerHud();
            night=LightSurface("Village night exposure",-4,640,360,out exposure,true);
            danger=LightSurface("Village danger vignette",8,640,360,out _,vignette:true);
            groundLight=LightSurface("Guimun reflection",-3,220,36,out pool);
            groundLight.transform.position=At(358,284);
            clashLight=LightSurface("Blade flash",4,68,68,out flare);
            clashLight.transform.position=At(339,249);
            breachGlow=new GameObject("Rupture light").AddComponent<SpriteRenderer>();
            breachGlow.sprite=flare;
            breachGlow.sortingOrder=-3;
            breachGlow.transform.position=At(358,216);
            breachGlow.enabled=false;
            for(int i=0;i<action.Length;i++)action[i]=Frame(ambush,i);
            var entrySheet=Resources.Load<Texture2D>("VillageEntry");
            for(int i=0;i<entry.Length;i++)entry[i]=Frame(entrySheet,i);
            var lockSheet=Resources.Load<Texture2D>("VillageBind");
            for(int i=0;i<lockFrames.Length;i++)lockFrames[i]=Frame(lockSheet,i);
            var ghost=Resources.Load<Texture2D>("HeukgwiE/VillageHeukgwi");
            // 두 줄의 전신 원화를 원본 픽셀 크기 그대로 읽는다.
            var recoilSheet=Resources.Load<Texture2D>("HeukgwiE/VillageRecoil");
            for(int i=0;i<recoilFrames.Length;i++)
            {
                var cell=new Rect((i%3)*176,(1-i/3)*112,176,112);
                recoilFrames[i]=Sprite.Create(recoilSheet,cell,new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
                recoilFrames[i].name="HeukgwiRecoil"+i;
            }
            var breathSheet=Resources.Load<Texture2D>("HeukgwiE/VillageBreath");
            for(int i=0;i<breathFrames.Length;i++)
            {
                var cell=new Rect(i%3*176,(1-i/3)*112,176,112);
                breathFrames[i]=Sprite.Create(breathSheet,cell,new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
                breathFrames[i].name="HeukgwiBreath"+i;
            }
            LoadClaws();
            var howl=Resources.Load<Texture2D>("HeukgwiE/VillageRoar");
            for(int i=0;i<roar.Length;i++)
                roar[i]=Sprite.Create(howl,new Rect(i*176,0,176,144),new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            for(int i=0;i<heukgwi.Length;i++)
                heukgwi[i]=Sprite.Create(ghost,new Rect(i%8*176,ghost.height-(1+i/8)*112,176,112),
                    new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            shade.transform.localScale=new Vector3(1.45f,1,1);
            fiend.sprite=heukgwi[46];
            PrepareMoonlight();
            for(int i=3;i<=9;i+=2)CacheMask(entry[i]);
            foreach(int key in new[]{0,GuardKey(CounterHit,lockKeys)}){
                CacheMask(lockFrames[key]);
                CacheMask(heukgwi[14+key]);
            }
            fiend.sortingOrder=0; // Keep the guarding blade in front of the claws.
            sparks.sprite=action[36];
            sparks.enabled=fiend.enabled=shade.enabled=false;
            for(int i=0;i<poses.Length;i++)poses[i]=Frame(cast,i);
            for(int i=0;i<highlights.Length;i++)highlights[i]=Frame(rim,i);
            glyphs=lines.GetPixels32();
            speech=new Texture2D(640,72,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            bubble.sprite=caption=Sprite.Create(speech,new Rect(0,0,640,72),Vector2.up,32,0,SpriteMeshType.FullRect);
            book.sprite=poses[36];
            portal.PrepareRite(ghost);
            gate=portal.GetComponent<SpriteRenderer>();
            gate.enabled=book.enabled=bubble.enabled=false;
        }

        void OnDestroy(){
            if(moonlitFiend)Destroy(moonlitFiend);
            ReleaseFooting();
            ReleaseParry();
            ReleaseSoul();
            bossGauge?.Release();
            playerHud?.Release();
            if(blight)Destroy(blight.gameObject);
            if(villageShade)Destroy(villageShade);
            if(villageDepth)Destroy(villageDepth);
            if(impactInk)Destroy(impactInk.gameObject);
            foreach(var key in impactKeys)if(key)Destroy(key);
            if(impactSheet)Destroy(impactSheet);
            reflected?.Dispose();
            foreach(var track in new[]{guardSlide,landing}){
                if(track.skid){Destroy(track.skid.sprite);Destroy(track.skid.gameObject);}
                if(track.dust)Destroy(track.dust);
            }
            if(pool){Destroy(pool.texture);Destroy(pool);}
            if(flare){Destroy(flare.texture);Destroy(flare);}
            if(exposure){Destroy(exposure.texture);Destroy(exposure);}
            if(night)Destroy(night.gameObject);
            if(danger){
                Destroy(danger.sprite.texture);
                Destroy(danger.sprite);
                Destroy(danger.gameObject);
            }
            if(breachGlow)Destroy(breachGlow.gameObject);
            if(groundLight)Destroy(groundLight.gameObject);
            if(clashLight)Destroy(clashLight.gameObject);
            foreach(var s in action)if(s)Destroy(s);
            foreach(var s in entry)if(s)Destroy(s);
            foreach(var s in lockFrames)if(s)Destroy(s);
            foreach(var s in heukgwi)if(s)Destroy(s);
            foreach(var s in breathFrames)if(s)Destroy(s);
            ReleaseClaws();
            foreach(var s in recoilFrames)if(s)Destroy(s);
            foreach(var s in roar)if(s)Destroy(s);
            foreach(var s in poses)if(s)Destroy(s);
            foreach(var s in highlights)if(s)Destroy(s);
            if(caption)Destroy(caption);
            if(speech)Destroy(speech);
        }

        void Pose(MortalVillage.Reaper actor,int index){
            actor.body.sprite=poses[index];
            actor.light.sprite=highlights[index];
        }
        static Vector3 At(float x,float y)=>new Vector3((x-320)/32,(180-y)/32,0);

        // Contact frames share the same centre as the loose ledger.
        const float Release=2.88f, Catch=3.38f, Gate=27.8f;
        const float FirstCrack=30.79f, Rupture=32.3f, Contact=33.75f, Breakaway=35.1f;
        const float BlockStop=.06f, CounterStop=.08f;
        const float RepelDelay=.19f, RepelCue=Breakaway+RepelDelay;
        static float Accent(float now){
            float age=now>=Breakaway?now-Breakaway:now-Contact;
            float hold=now>=Breakaway?CounterStop:BlockStop;
            return age<0?0:1-SmoothStep(0,1,InverseLerp(hold*.5f,hold+.045f,age));
        }

        // GDD-006 §03: freeze just the pair, then catch up before the next authored key.
        static float LocalBeat(float elapsed,float hold,float sync){
            if(elapsed<0 || elapsed>=sync)return elapsed;
            return sync*InverseLerp(hold,sync,elapsed);
        }
        const float Separation=Impact+.47f;
        // Map only the actors' choreography. Dust, fragments and impact cues use real seconds.
        static float Choreography(float now){
            if(now<FirstCrack)return now;
            if(now<Rupture)return FirstCrack+.18f*InverseLerp(FirstCrack,Rupture,now);
            const float launch=.4f;
            if(now<Rupture+launch)return FirstCrack+Lerp(.18f,.70f,(now-Rupture)/launch);
            if(now<Contact){
                // Steal time from the approach for the last few frames of the parry.
                // Keep the first and last keys fixed so the flash and dust stay in sync.
                float q=InverseLerp(Rupture+launch,Contact,now);
                return Lerp(FirstCrack+.70f,Impact,q+.62f*q*q*(1-q));
            }
            if(now<Breakaway)return Impact+Lerp(0,.47f,InverseLerp(Contact,Breakaway,now));
            return Separation+now-Breakaway;
        }

        // Wall time and authored cue time. Equal intervals preserve the ledger toss,
        // ward impacts and the eye flash. The stops retain their actual duration.
        static readonly (double play,double cue)[] pacing={
            (0,0),(3.10,2.65),(4.90,4.45),(10.90,10),
            (19.55,17.30),(31.80,28.15),(33.58,29.50),(37.24,30.76),
            (37.62,31.14),(38.59,31.63),(38.82,31.86),
            (39.59,31.91),(39.70,32.02),(40.13,32.23),
            (40.85,32.95),(41.67,33.47),(41.82,33.75),(41.88,33.81),
            (42.06,34.10),(43.77,34.84),
            (43.92,35.10),(44.00,35.18),(44.62,35.29),(44.82,35.64),
            (45.16,36.16),(45.66,36.41),(49.60,38.83),
            (50.75,39.13),(53.28,41.13)
        };

        internal static double StoryTime(double elapsed){
            for(int i=1;i<pacing.Length;i++){
                var endCue=pacing[i];
                if(elapsed>endCue.play)continue;
                var begin=pacing[i-1];
                double u=(elapsed-begin.play)/(endCue.play-begin.play);
                return begin.cue+(endCue.cue-begin.cue)*u;
            }
            var last=pacing[pacing.Length-1];
            return last.cue+(elapsed-last.play);
        }

        static float Forewarning(float now)=>SmoothStep(0,1,InverseLerp(Rupture-.69f,Rupture-.44f,now))
            *(1-SmoothStep(0,1,InverseLerp(Rupture-.10f,Rupture,now)));

        const float CloseStart=32.72f, CloseIn=33.005f, Rescue=33.22f;
        static float Isolation(float now)=>SmoothStep(0,1,InverseLerp(CloseStart,CloseIn,now))
            *(1-SmoothStep(0,1,InverseLerp(Rescue,Drawn,now)));

        // Real seconds -> village seconds. Integrate linear speed ramps so the
        // actor sheets, mist and fragments all reach contact on the same frame.
        internal static double DuelClock(double seconds){
            if(seconds<CloseStart || seconds>=Contact)return seconds;
            const double holdIn=32.95, holdOut=33.47;
            double slow=(Rescue-CloseIn)/(holdOut-holdIn);
            if(seconds<holdIn){
                double q=(seconds-CloseStart)/(holdIn-CloseStart);
                return CloseStart+(CloseIn-CloseStart)*q*(2-q)-slow*(holdIn-CloseStart)*q*(1-q);
            }
            if(seconds<holdOut)return CloseIn+slow*(seconds-holdIn);
            const double ramp=.045;
            double run=(Contact-Rescue-.5*ramp*slow)/(Contact-holdOut-.5*ramp);
            double elapsed=seconds-holdOut;
            return Rescue+(elapsed<ramp?elapsed*(slow+.5*(run-slow)*elapsed/ramp)
                :run*elapsed-.5*ramp*(run-slow));
        }

        void FrameDuel(float now){
            // One world texel always spans an integral number of display pixels.
            int density=Max(1,RoundToInt(lens.pixelRect.height/360f));
            float push=SmoothStep(0,1,InverseLerp(CloseStart,CloseIn,now));
            float rescue=SmoothStep(0,1,InverseLerp(33.24f,33.45f,now));
            float pull=SmoothStep(0,1,InverseLerp(RepelCue,Breakaway+.46f,now));
            int pixels=2*density+RoundToInt(density*push*(2-rescue)*(1-pull));
            float zoom=pixels/(float)density;
            float follow=PixelCinema.Pan(now,Contact-.54f,Contact+.77f,0,1)
                *(1-PixelCinema.Pan(now,Breakaway,Breakaway+.61f,0,1));
            float kick=PixelCinema.Kick(now,Rupture+GuimunPortal.FirstStop,1,.14f)
                +PixelCinema.Kick(now,Rupture+GuimunPortal.SecondStop,2,.17f)
                +PixelCinema.Kick(now,Rupture,5,.34f)
                -PixelCinema.Kick(now,33.47f,2,.22f)
                +PixelCinema.Kick(now,Contact+BlockStop,3,.21f)
                +PixelCinema.Kick(now,RepelCue,5,.32f);
            float x=PixelCinema.Pan(now,Breakaway,Breakaway+.52f,312,334)+17*follow+kick;
            float y=218+30*follow+PixelCinema.Pan(now,Breakaway,Breakaway+.52f,0,11);
            float attention=SmoothStep(0,1,InverseLerp(FirstCrack,Rupture-.44f,now))
                *(1-SmoothStep(0,1,InverseLerp(Rupture,Rupture+.38f,now)));
            x+=15*attention;
            y-=5*attention;
            float close=push*(1-pull);
            x=Lerp(x,331-8*InverseLerp(CloseIn,Rescue,now)+5*rescue+kick,close);
            y=Lerp(y,246+2*rescue,close);
            float stare=PixelCinema.Pan(now,RoarStart-.18f,Cry,0,1)
                *(1-PixelCinema.Pan(now,Cry+.63f,Cry+1.47f,0,1));
            x+=stare*53;
            y-=stare*8;
            // Apply after framing so the close-up doesn't absorb the vertical impulse.
            y+=PixelCinema.Kick(now,Rupture+.025f,3,.29f)
                -PixelCinema.Kick(now,33.51f,1,.17f)
                +PixelCinema.Kick(now,Contact+BlockStop,2,.16f)
                -PixelCinema.Kick(now,RepelCue+.02f,3,.27f);
            float roarAge=now-Cry;
            if(roarAge>=0 && roarAge<1.18f){
                float rumble=1-SmoothStep(0,1,InverseLerp(.43f,1.18f,roarAge));
                x+=PixelCinema.Kick(now,Cry,3,.32f)+rumble*Sin(47*roarAge);
                y+=rumble*(1.6f*Cos(62*roarAge)+.65f*Sin(33*roarAge));
            }
            if(roarAge>=.46f){
                float wide=SmoothStep(0,1,InverseLerp(.46f,1.23f,roarAge));
                pixels=RoundToInt(density*(2-wide));
                zoom=pixels/(float)density;
                // Keep the ground line in frame until the pixel scale actually changes.
                float framing=Min(wide,2-zoom+.13f);
                x=Lerp(x,320,framing);
                y=Lerp(y,180,framing);
                if(pixels==density){
                    shot.Focus(320,180,1);
                    lens.orthographicSize=5.625f;
                    lens.transform.position=Vector3.back*10;
                    return;
                }
            }
            if(pixels==2*density){
                shot.Focus(x,y,2);
                lens.orthographicSize=5.625f/2;
                lens.transform.position=At(shot.Left+160,shot.Top+90)+Vector3.back*10;
                return;
            }
            lens.orthographicSize=5.625f/zoom;
            lens.transform.position=At(Round(x*pixels)/pixels,Round(y*pixels)/pixels)+Vector3.back*10;
        }

        VillageBossGauge bossGauge;
        VillagePlayerHud playerHud;
        [SerializeField] bool previewIhyeon;
        public void SetPlayerHealth(bool ihyeon,float health,float maximum){
            playerHud.SetHealth(ihyeon,health,maximum);
        }
        public void Sample(MortalVillage scene,float now){
            float t=Choreography(now);
            if(t>=30.7f)FrameDuel(now);
            else FrameRite(t);
            SampleActors(scene,now,t);
            float howl=now-Cry;
            BossIntroComplete=bossGauge.Sample(howl);
            if(!BossIntroComplete || !scene.battle || !scene.battle.Fighting)
                ShowFooting(scene.reapers[0].body,scene.reapers[1].body,now);
            var room=RoomSession.Current;
            if(!BossIntroComplete || !scene.battle || !scene.battle.Fighting) playerHud.Sample(scene,howl,room ? room.Host ? 0 : 1 : previewIhyeon ? 1 : 0);
            float pressure=SmoothStep(0,1,InverseLerp(-.24f,0,howl))*
                (1-SmoothStep(0,1,InverseLerp(.46f,1.14f,howl)));
            float threat=Isolation(now)+pressure*(.77f+.15f*Cos(27.32f*howl));
            danger.enabled=threat>0;
            if(danger.enabled){
                danger.transform.position=lens.transform.position+Vector3.forward*10;
                danger.transform.localScale=Vector3.one*(lens.orthographicSize/5.625f);
                danger.color=new Color(.027f+.22f*pressure,.009f,.046f,.48f*threat);
            }
        }

        void FrameRite(float t){
            int scale=t>=.95f&&t<27.5f?2:1;
            float glance=PixelCinema.Pan(t,9.98f,11.3f,0,32)
                +PixelCinema.Pan(t,17.75f,19.22f,0,20)-PixelCinema.Pan(t,start[8]-.5f,start[8]+1,0,52);
            shot.Focus(PixelCinema.Pan(t,9.98f,11.3f,265,333)+glance,236,scale);
            lens.orthographicSize=5.625f/scale;
            lens.transform.position=At(shot.Left+320/scale,shot.Top+180/scale)+Vector3.back*10;
        }

        void SampleActors(MortalVillage scene,float now,float t){
            if(t<3.65f)Pose(scene.reapers[0],Clamp(8+FloorToInt((t-Release)*13),0,11));
            float q=Clamp01((t-Release)/(Catch-Release));
            book.enabled=t>=Release&&t<Catch;
            if(book.enabled){
                book.sprite=poses[36+FloorToInt(q*12)];
                book.transform.position=At(Round(219+62*q),Round(252+q-52*q*(1-q))+56);
            }
            if(t>=Catch-.39f){
                int k=t<Catch?Clamp(5+FloorToInt((t-Catch)*13),0,4):
                    t<9.6f?Min(12,5+FloorToInt((t-Catch)*12)):
                    t<27.25f?Min(16,13+FloorToInt((t-9.6f)*9)):
                    t<29.9f?Min(22,17+FloorToInt((t-27.25f)*9)):t<30.05f?23:16;
                Pose(scene.reapers[1],12+k);
            }
            for(int i=4;i<=6;i++){
                float age=t-start[i];
                if(age>0&&age<.30f)Pose(scene.reapers[1],27);
            }
            Remember(t);
            LightRite(scene,t,now);
            Intercept(scene,t,now);
            SampleParry(scene,now);
            portal.SampleDebris(now-Rupture,At(360,289).y);
            if(reflected==null)PrepareReceivers(scene);
            float night=SmoothStep(0,1,InverseLerp(Rupture+.16f,Rupture+.56f,now));
            var shade=Color.Lerp(Color.white,new Color(.31f,.28f,.39f,1),night);
            var house=HouseLight(now);
            float bounce=(house.z*.44f+(house.y-.94f)*.14f)*house.w;
            shade+=new Color(bounce,bounce*.66f,bounce*.32f,0);
            if(restingBody)restingBody.color=shade;
            if(restingMat)restingMat.color=shade;
            SampleWind(now-(scene.battle?scene.battle.EdictWindPause:0));
            if(villageShade)villageShade.SetFloat("_Age",Floor((now-Rupture)*24)/24);
            if(villageShade)villageShade.SetFloat("_Sweep",now-RepelCue);
            reflected.Sample(lightPoint,lightTint,lightRadius,lightPower);
            gate.enabled=t>=Gate && now<Rupture+.23f;
            if(!gate.enabled)portal.ResetRiteOpening();
            if(gate.enabled){
                portal.SampleRite(now-Gate,now-Rupture);
            }
            int frame=FloorToInt(now*24);
            if(frame==tick)return;
            tick=frame;
            bubble.enabled=false;
            for(int i=1;i<start.Length;i++)if(t>=start[i]&&t<end[i]){
                Say(i,t-start[i],end[i]-t);
                break;
            }
        }

        const float Impact=32.1f;
        static void Mark(MortalVillage.Reaper actor,float x){
            actor.body.transform.parent.position=At(Round(x),289);
        }
        // Relative to blade contact. Crouch, wind up, jump, claw, bind, recoil, land.
        static readonly float[] pounceKeys={0,.045f,.09f,.135f,.18f,.26f,.36f,.48f,.62f,.76f,.89f,1.02f,1.20f,1.36f};
        static readonly float[] recoilKeys={.09f,.14f,.20f,.26f,.33f,.39f,.45f,.50f,.54f,.61f,.73f,.88f};
        readonly Sprite[] breathFrames=new Sprite[6];
        static readonly float[] breathKeys={0,.12f,.25f,.43f,.58f,.76f};

        // 들숨과 날숨의 끝에서 잠시 무게가 머문다. 전신 프레임의 발 기준점은 고정한다.
        Sprite BreathPose(float seconds)
        {
            return breathFrames[GuardKey(Repeat(seconds,.90f),breathKeys)];
        }
        // World-space puffs stay where the sandals scraped the road.
        void SkidDust(DustTrack track,float seconds){
            bool impact=track==landing;
            var skid=track.skid;
            var grit=track.grit;
            int frame=FloorToInt((seconds-.09f)*30);
            if(frame<0||frame>=22){
                if(skid)skid.enabled=false;
                return;
            }
            if(!skid){
                track.skid=skid=new GameObject(impact?"Claw landing":"Guard skid").AddComponent<SpriteRenderer>();
                track.dust=new Texture2D(80,24,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
                skid.sprite=Sprite.Create(track.dust,new Rect(0,0,80,24),Vector2.zero,32,0,SpriteMeshType.FullRect);
                skid.sortingOrder=3;
                skid.transform.position=impact?At(416,293):At(268,291);
            }
            skid.enabled=true;
            if(frame==track.dustFrame)return;
            track.dustFrame=frame;
            System.Array.Clear(grit,0,grit.Length);
            for(int i=0;i<16;i++){
                bool rear=i%2==0;
                int delay=i/2+(rear?0:1);
                float q=(frame-delay)/(float)(10+i%5);
                if(q<0||q>=1)continue;
                float drift=q*(2-q);
                int x=RoundToInt((rear?38:53)-Min(10,delay*2)+(rear?-1:1)*(6+i%7*2)*drift);
                if(impact)x=RoundToInt(40+(rear?-1:1)*(10+(12+i%6*2)*drift));
                int y=2+RoundToInt((rear?6+i%7:3+i%5)*q);
                int radius=RoundToInt(1+Sin(q*PI)*(rear?3:2));
                for(int dy=-radius;dy<=radius;dy++)for(int dx=-radius-2;dx<=radius+2;dx++){
                    if(y+dy<1||dx*dx+2*dy*dy>radius*(radius+2)+((i+dx)&1))continue;
                    int index=(y+dy)*80+x+dx;
                    byte alpha=(byte)(175*(1-q)*(rear?1:.76f));
                    if(grit[index].a>alpha)continue;
                    grit[index]=dy>0?new Color32(200,165,151,alpha):new Color32(132,104,114,alpha);
                }
                if(q<.76f){
                    int chip=y+RoundToInt(4*Sin(PI*q/.76f));
                    grit[chip*80+x+(rear?-3:3)]=new Color32(221,185,156,(byte)(210*(1-q)));
                }
            }
            track.dust.SetPixels32(grit);
            track.dust.Apply(false);
        }

        // Gangrim spots the change before the fissure opens. Hold the grip until the leap.
        static readonly float[] watchKeys={30.32f,30.54f,30.66f,30.81f,30.94f,31.05f,
            31.16f,31.28f,31.78f,32.33f,32.81f,33.07f};
        const float CounterHit=1.35f;
        static readonly float[] recoverKeys={.09f,.145f,.255f,.355f,.51f};
        static readonly int[] recoverFrames={92,93,105,106,107};

        static int GuardKey(float seconds,float[] cues){
            int key=cues.Length-1;
            while(key>0&&seconds<cues[key])key--;
            return key;
        }

        // Four native grid keys. The block pinches inward, the release cuts up and out.
        readonly Sprite[] impactKeys=new Sprite[4];
        SpriteRenderer impactInk;
        Texture2D impactSheet;
        void BuildImpactFrames(){
            const int w=128,h=84;
            var ink=new Color32[w*h*4];
            var black=new Color32(33,14,32,235);
            var copper=new Color32(206,66,39,255);
            var gold=new Color32(255,180,74,255);
            var white=new Color32(255,250,222,255);
            void Stroke(int key,int x,int y,int dx,int dy,int width,Color32 color){
                int length=Max(Abs(dx),Abs(dy));
                for(int i=0;i<=length;i++){
                    float q=i/(float)length;
                    int u=64+x+RoundToInt(q*dx),v=42+y+RoundToInt(q*dy);
                    int r=RoundToInt(width*(1-q)*(1-q));
                    for(int j=-r;j<=r;j++){
                        int a=u+(Abs(dx)<Abs(dy)?j:0),b=v+(Abs(dx)>=Abs(dy)?j:0);
                        if(a>=0&&a<w&&b>=0&&b<h)ink[b*w*4+key*w+a]=color;
                    }
                }
            }
            void Ray(int key,int x,int y,int dx,int dy,int r){
                Stroke(key,x,y,dx,dy,r+1,black);
                Stroke(key,x,y,dx,dy,r,gold);
                Stroke(key,x,y,dx*3/4,dy*3/4,Max(0,r-1),white);
            }
            Ray(0,0,0,17,23,4); Ray(0,0,0,-12,-14,2);
            Ray(0,0,0,-9,16,2); Ray(0,0,0,19,-7,2);
            Ray(1,3,5,13,21,1); Ray(1,2,-2,25,-11,2);
            Ray(1,-3,5,-9,17,1); Ray(1,0,0,-10,-17,1);
            Stroke(1,11,3,12,4,1,copper);
            Ray(2,0,0,42,29,6); Ray(2,0,0,-20,-17,4);
            Ray(2,0,0,6,26,2); Ray(2,0,0,31,-8,3);
            Ray(3,6,6,43,26,3); Ray(3,4,8,13,25,2);
            Ray(3,9,0,32,-8,2); Ray(3,-4,-4,-17,-15,1);
            Stroke(3,23,10,24,11,1,copper);
            Stroke(3,30,6,10,1,0,gold);
            for(int i=0;i<4;i++){
                int r=i%2==0?5:2;
                Stroke(i,0,0,9,2,r,white);
                Stroke(i,0,0,-8,-1,r,white);
            }
            impactSheet=new Texture2D(w*4,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            impactSheet.SetPixels32(ink);
            impactSheet.Apply(false,true);
            for(int i=0;i<4;i++)impactKeys[i]=Sprite.Create(impactSheet,new Rect(w*i,0,w,h),
                Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            impactInk=new GameObject("Blade impact keys").AddComponent<SpriteRenderer>();
            impactInk.sprite=impactKeys[0];
            impactInk.transform.position=At(335,252);
            impactInk.sortingOrder=sparks.sortingOrder;
            impactInk.enabled=false;
        }

        // BindSheet's paired poses. The edge slides toward the guard under load,
        // then back toward the tip as the leading shoulder drives upward.
        static readonly float[] lockKeys={0,.055f,.12f,.19f,.255f,.32f,.405f,.49f,.58f,.65f,
            .72f,.82f,.92f,1.035f,1.13f,1.205f,1.26f,1.31f,1.35f,1.40f};
        static readonly Vector2Int[] edge={
            new(23,17),new(22,18),new(21,19),new(20,20),new(19,21),new(17,23),
            new(19,21),new(21,19),new(20,20),new(18,22),new(17,24),new(19,22),
            new(21,20),new(20,22),new(22,20),new(24,18),new(26,16),new(29,13),
            new(32,12),new(37,12)
        };

        void Intercept(MortalVillage scene,float t,float now){
            var g=scene.reapers[0];
            var h=scene.reapers[1];
            float s=t-Impact;
            float recoil=LocalBeat(now-Breakaway,CounterStop,.34f);
            float hit=recoil>=0?CounterHit+recoil:LocalBeat(now-Contact,BlockStop,.46f);
            if(recoil>=0)s=Separation-Impact+recoil;
            SkidDust(guardSlide,recoil>=0?now-RepelCue+.09f:now-Contact-BlockStop+.04f);
            if(guardSlide.skid)guardSlide.skid.transform.position=At(recoil>=0?256:268,291);
            SkidDust(landing,recoil-.54f+.09f);
            if(hit>=0 && recoil<0){
                // Absorb the strike, strain against the claws, then wrench the blade up.
                s=hit<.46f?Lerp(0,.22f,hit/.46f):
                    hit<1.01f?Lerp(.22f,.31f,(hit-.46f)/.55f):Lerp(.31f,.47f,(hit-1.01f)/.34f);
            }
            g.light.enabled=now<watchKeys[0];
            if(!g.light.enabled && now<dashKeys[0])
                g.body.sprite=action[72+GuardKey(now,watchKeys)];
            h.light.enabled=t<Impact-.94f;
            fiend.enabled=now>=Rupture;
            float sparkAge=now-(recoil>=0?Breakaway:Contact);
            float stop=recoil>=0?CounterStop:BlockStop;
            impactInk.enabled=sparkAge>=0 && sparkAge<stop;
            if(impactInk.enabled)impactInk.sprite=impactKeys[(recoil>=0?2:0)+(sparkAge<stop*.52f?0:1)];
            bool grinding=(hit>.245f&&hit<.37f)||(hit>.61f&&hit<.78f)||(hit>1.205f&&recoil<0);
            sparks.enabled=(sparkAge>=stop&&sparkAge<.27f)||grinding;
            shade.enabled=s>-.35f;
            if(!fiend.enabled){
                Mark(g,199);
                Mark(h,299);
                return;
            }
            // The pair shares one integer anchor until the claw clears the blade.
            float leap=SmoothStep(0,1,InverseLerp(-.53f,0,s));
            float slide=Clamp01(s/.27f);
            // Give ground, check the wrist, then plant against the second shove.
            float pressure=PixelCinema.Pan(hit,.42f,.62f,0,-3)+PixelCinema.Pan(hit,.65f,.94f,0,4);
            float brace=10*slide*(2-slide)+pressure-PixelCinema.Pan(s,.34f,.47f,0,9);
            // Hold both roots through the blade lift, then brake the grounded fighter first.
            float launch=LocalBeat(RepelDelay,CounterStop,.34f);
            float skid=InverseLerp(launch,.41f,recoil);
            if(recoil>=0)brace=6+18*skid*(2-skid)-PixelCinema.Pan(recoil,.46f,.72f,0,4);
            int keyIndex=GuardKey(hit,lockKeys);
            bool locked=hit>=0 && recoil<.09f;
            int anchor=314-RoundToInt(brace);
            if(locked && recoil>=0 && recoil<.05f)anchor--;
            Vector2Int point=edge[keyIndex]+new Vector2Int(anchor,233);
            if(hit>=0){
                if(!locked)point=new Vector2Int(339,245);
                lightPoint=At(point.x,point.y);
            }
            clashLight.transform.position=lightPoint;
            impactInk.transform.position=lightPoint;
            int pose;
            float x,y;
            if(hit<0){
                float elapsed=now-Rupture;
                pose=GuardKey(elapsed,pounceKeys);
                float drive=SmoothStep(0,1,elapsed/.35f);
                // Close on Ihyeon's raised hand. Keep the whole pose airborne until
                // the rising sword turns the lunge into the planted blade lock.
                float reach=PixelCinema.Pan(now,32.72f,33.21f,0,1);
                float parry=PixelCinema.Pan(now,Drawn,Contact,0,1);
                x=407+5*drive-38*reach*(1-parry);
                y=Min(289,274-6*drive+21*leap+21*reach*(1-parry));
            }else if(locked){
                pose=14+keyIndex;
                x=anchor+98;
                y=289;
            }else{
                pose=recoil<1.06f?34+GuardKey(recoil,recoilKeys):-1;
                float release=InverseLerp(launch,.54f,recoil);
                x=406+48*release*(1.82f-.82f*release)-PixelCinema.Pan(recoil,.54f,1.06f,0,9);
                y=289-80*release*(1-release);
            }
            fiend.sprite=pose<0?BreathPose(recoil-1.06f):heukgwi[pose];
            float howlAge=now-RoarStart;
            if(howlAge>=0 && howlAge<1.94f)
                fiend.sprite=roar[roarPose[GuardKey(howlAge,roarKeys)]];
            fiend.transform.position=At(Round(x),Round(y));
            fiend.color=Color.white;
            LightFiend(now,1-.7f*Clamp01(lightPower));
            shade.transform.position=At(Round(x),292);
            shade.color=new Color(1,1,1,.86f*InverseLerp(265,289,y));
            if(sparks.enabled){
                sparks.sprite=action[36+(grinding?5+FloorToInt((hit-.51f)*18)%3:Min(7,FloorToInt(sparkAge*30)))];
                sparks.transform.position=At(point.x,point.y+56);
            }

            React(h,t,now);
            if(now<dashKeys[0]){
                Mark(g,199);
                return;
            }
            if(now<Drawn){
                int key=GuardKey(now,dashKeys);
                g.body.sprite=entry[key];
                g.body.transform.parent.position=At(Round(Track(now,key,dashKeys,dashX,Drawn,InterceptX)),
                    289+Round(PixelCinema.Pan(now,33.15f,33.25f,0,3)-PixelCinema.Pan(now,33.36f,Drawn,0,3)));
                return;
            }
            Mark(g,locked?anchor:PixelCinema.Pan(now,Drawn,Contact,InterceptX,314)-brace);
            if(locked){
                g.body.sprite=lockFrames[keyIndex];
                return;
            }
            if(hit>=0 && recoil<.70f){
                g.body.sprite=action[recoverFrames[GuardKey(recoil,recoverKeys)]];
                return;
            }
            int block=s<0?Min(3,FloorToInt(InverseLerp(Drawn,Contact,now)*4)):s<.95f?10:11;
            if(s>=4.43f&&s<5.95f)block=10;
            g.body.sprite=action[block];
        }

        // Use the dialogue clock, independent of the contact hold on the two combatants.
        static readonly float[] recoilEnds={
            -.87f,-.76f,-.67f,-.59f,-.49f,-.38f,-.27f,-.18f,-.09f,.14f,.23f,.35f,.65f,1.22f
        };
        static readonly float[] readyEnds={.11f,.24f,.33f,.44f,.53f,.61f,.69f,.78f,.9f};
        // Screen depth changes only during the crossing. Each key is a complete native pose.
        const float Drawn=33.56f;
        const float InterceptX=290;
        static readonly float[] dashKeys={33.10f,33.15f,33.19f,33.23f,33.26f,33.29f,
            33.32f,33.35f,33.39f,33.43f,33.47f,33.52f};
        static readonly float[] dashX={199,199,200,201,213,231,251,267,279,285,288,289};
        static readonly float[] evadeKeys={32.91f,32.98f,33.05f,33.145f,33.245f,33.28f,
            33.315f,33.35f,33.39f,33.44f,33.54f,33.65f};
        static readonly float[] evadeX={299,298,297,296,287,280,271,261,256,254,253,253};
        static float Track(float now,int key,float[] keys,float[] x,float end,float goal){
            int next=key+1;
            return Lerp(x[key],next<x.Length?x[next]:goal,
                InverseLerp(keys[key],next<keys.Length?keys[next]:end,now));
        }

        void React(MortalVillage.Reaper actor,float t,float now){
            float sinceHit=t-Impact;
            float command=t-start[11];
            if(now>=evadeKeys[0] && now<Contact){
                int key=GuardKey(now,evadeKeys);
                actor.body.sprite=entry[12+key];
                float hop=InverseLerp(evadeKeys[3],evadeKeys[9],now);
                actor.body.transform.parent.position=At(Round(Track(now,key,evadeKeys,evadeX,Contact,253)),
                    289-Round(56*hop*(1-hop)));
                return;
            }
            float retreat=now<Contact?299:253;
            float step=PixelCinema.Pan(command,.43f,.78f,0,4);
            Mark(actor,retreat+step);
            if(actor.light.enabled)return;
            int pose=0;
            while(pose<recoilEnds.Length&&sinceHit>=recoilEnds[pose])pose++;
            if(command>=0){
                int key=0;
                while(key<readyEnds.Length&&command>=readyEnds[key])key++;
                pose=14+key;
            }
            actor.body.sprite=action[pose<12?12+pose:60+pose-12];
        }

        void Say(int id,float age,float left){
            int row=glyphs.Length-(id*56+19)*768;
            int width=0,weight=0,count=0;
            for(int i=0;i<64&&glyphs[row+i].a!=0;i++){
                width+=glyphs[row+i].a;
                if(weight<=age*24)count=width;
                weight+=glyphs[row-768+i].a;
            }
            bool junior=id>=3&&id<=9;
            int x=shot.ScreenX(junior?299:id>=10?294:199);
            int y=Clamp(shot.ScreenY(233)-76,6,282);
            System.Array.Clear(strip,0,strip.Length);
            PixelStorySequence.PaintSpeech(strip,glyphs,id,x,55,age,left,width,count,
                junior?new Color32(89,239,221,255):new Color32(255,207,109,255),id==6||id==11,false);
            speech.SetPixels32(strip);
            speech.Apply(false);
            bubble.enabled=true;
            bubble.transform.localScale=Vector3.one/shot.Scale;
            bubble.transform.position=At(shot.Left,shot.Top+y/shot.Scale);
            if(count<width&&tick%3==0&&!type.isPlaying)type.Play();
        }
    }
}
