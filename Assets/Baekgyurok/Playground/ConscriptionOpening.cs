using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    [RequireComponent(typeof(Camera),typeof(AudioSource))]
    public sealed class ConscriptionOpening : MonoBehaviour
    {
        public Texture2D court, cast, lines, windSheet;
        [SerializeField] AudioClip courtAmbience=null, stoneDoor=null, lava=null, deadHands=null,
                                  dragging=null, punishment=null, rebirth=null;
        [SerializeField] AudioClip teleport=null, ascentBreak=null, conscriptionStamp=null;
        [SerializeField] AudioClip typing=null, footsteps=null, heartbeat=null;
        AudioClip detailMix;
        AudioSource[] voices;
        double startDsp;
        public bool Finished { get; private set; }
        public event Action Completed;
        const int W=640,H=360, Ground=284, Door=287;
        public const float Duration=75;
        const float VerdictEnd=50.42f, FreezeShot=50.5f, Recoil=51.67f, Answer=51.8f;
        const float Departure=54f;
        readonly Color32[] frame=new Color32[W*H];
        Color32[] backdrop, actors, lettering, windPixels;
        Texture2D screen;
        Sprite display;
        GameObject stage;
        Camera view;
        float elapsed;
        int last=-1;
        static readonly int[] queue={9,11,10,5,9,10,11,5};
        static readonly Color32 Gold=new Color32(255,207,109,255), Red=new Color32(250,60,35,255),
            Jade=new Color32(89,239,221,255), Ink=new Color32(24,13,29,255), Paper=new Color32(255,243,214,255);

        void Start()
        {
            view=GetComponent<Camera>();
            backdrop=court.GetPixels32();
            windPixels=windSheet.GetPixels32();
            InitAir();
            actors=cast.GetPixels32();
            lettering=lines.GetPixels32();
            screen=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            stage=new GameObject("징집소 · 재판",typeof(SpriteRenderer));
            stage.transform.SetParent(transform,false);
            stage.transform.localPosition=Vector3.forward*10;
            display=Sprite.Create(screen,new Rect(0,0,W,H),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            stage.GetComponent<SpriteRenderer>().sprite=display;
            PrepareDialogue();
            RenderAt(0);
            ScheduleCourt();
        }

        // Mix only the supplied recordings, keeping the number of scheduled
        // sources independent of dialogue length and queue size.
        void MixRecording(AudioClip clip,bool steps,float[] mix)
        {
            if(!clip || !clip.LoadAudioData())return;
            var data=new float[clip.samples*clip.channels];
            if(clip.GetData(data,0))MixDetails(mix,data,clip.frequency,clip.channels,steps);
        }

        void ScheduleCourt()
        {
            var mix=new float[2*detailRate*(int)Duration];
            MixRecording(typing,false,mix);
            MixRecording(footsteps,true,mix);
            detailMix=AudioClip.Create("Court stereo details",mix.Length/2,2,detailRate,false);
            var clips=new[]{courtAmbience,stoneDoor,lava,deadHands,dragging,punishment,rebirth,
                            teleport,ascentBreak,conscriptionStamp,heartbeat,detailMix};
            foreach(var clip in clips)if(clip)clip.LoadAudioData();
            // Short clips only. Keep the long stereo beds in Unity's mixer.
            for(int a=1;a<=9;a++){
                var clip=clips[a];
                if(a==2 || !clip)continue;
                var pcm=new float[clip.samples*clip.channels];
                if(!clip.GetData(pcm,0))continue;
                RoomReturns(mix,pcm,clip.frequency,clip.channels,a);
            }
            detailMix.SetData(mix,0);
            var sound=GetComponent<AudioSource>();
            voices=new AudioSource[tracks.Length];
            for(int i=0;i<tracks.Length;i++){
                var clip=clips[tracks[i].asset];
                if(!clip)continue;
                var voice=voices[i]=i==0?sound:gameObject.AddComponent<AudioSource>();
                voice.playOnAwake=false;
                voice.outputAudioMixerGroup=sound.outputAudioMixerGroup;
                voice.clip=clip;
                voice.spatialBlend=0;
                SetVoice(voice,i,tracks[i].start);
            }
            startDsp=AudioSettings.dspTime+.2;
            for(int i=0;i<voices.Length;i++)if(voices[i]){
                voices[i].PlayScheduled(startDsp+tracks[i].start);
                voices[i].SetScheduledEndTime(startDsp+tracks[i].end);
            }
        }

        void SetVoice(AudioSource voice,int index,float t)
        {
            voice.volume=TrackGain(index,t);
            voice.panStereo=TrackPan(index,t);
        }

        void Update()
        {
            int fit=Min(view.pixelWidth/W,view.pixelHeight/H);
            view.orthographicSize=fit>0?view.pixelHeight/(64f*fit):Max(5.625f,10f/view.aspect);
            if(Finished)return;
            elapsed=AudioSettings.outputSampleRate>0
                ? Clamp((float)(AudioSettings.dspTime-startDsp),0,Duration)
                : Min(Duration,elapsed+Time.unscaledDeltaTime);
            for(int i=0;i<voices.Length;i++)
                if(voices[i] && elapsed>=tracks[i].start && elapsed<=tracks[i].end)
                    SetVoice(voices[i],i,elapsed);
            int n=FloorToInt(elapsed*24);
            if(n!=last){RenderAt(n/24f);last=n;}
            if(elapsed>=Duration){Finished=true;Completed?.Invoke();}
        }

        void OnDestroy()
        {
            if(voices!=null)for(int i=0;i<voices.Length;i++)if(voices[i]){
                voices[i].Stop();
                if(i!=0)Destroy(voices[i]);
            }
            if(detailMix)Destroy(detailMix);
            if(display)Destroy(display);
            if(screen)Destroy(screen);
            if(stage)Destroy(stage);
        }

        static float Ease(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
        // Choreography stays in authored beats. Dialogue, ambient motion and DSP use seconds.
        static readonly (float beat,float seconds)[] pacing={
            (0,0),(4.46f,6.26f),(4.98f,6.78f),(5.96f,8.56f),(8.25f,12.5f),
            (11,16),(13,19.55f),(13.62f,20.17f),(14.27f,21.97f),(20.92f,28.62f),
            (23.33f,32.93f),(24,33.6f),(27,37),(30.25f,41.55f),(30.9f,42.2f),
            (34.8f,47.3f),(36.43f,48.93f),(37.56f,50.56f),(38.5f,51.5f),
            (41.79f,55.79f),(44.17f,59.02f),(46.8f,62.6f),(48,63.8f),
            (50.5f,67.5f),(51.67f,69.02f),(52.3f,69.65f),(54,72.25f),
            (55,73.25f),(55.4f,74.3f),(56,Duration)
        };
        static float At(float beat)=>Timing(beat,false);
        static float Beat(float seconds)=>Timing(seconds,true);
        static float Timing(float value,bool inverse)
        {
            for(int i=1;i<pacing.Length;i++){
                var a=pacing[i-1];
                var b=pacing[i];
                if(inverse && value<=b.seconds)
                    return Lerp(a.beat,b.beat,InverseLerp(a.seconds,b.seconds,value));
                if(!inverse && value<=b.beat)
                    return Lerp(a.seconds,b.seconds,InverseLerp(a.beat,b.beat,value));
            }
            return inverse?pacing[pacing.Length-1].beat:Duration;
        }
        static readonly (int asset,float start,float end,float gain,float attack,float release)[] tracks={
            (0,0,Duration,.21f,1.2f,1.1f),
            (2,0,38.5f,.29f,.85f,2),
            (2,36.5f,Duration,.29f,2,1),
            (6,At(4.58f),At(8.22f),.54f,.08f,.55f),
            (5,At(13.12f),At(15.64f),.33f,.06f,.38f),
            (1,At(14.88f),At(15.92f),.94f,0,.16f),
            (3,At(15.48f),At(16.76f),.85f,0,.18f),
            (3,At(16.72f),At(17.83f),.58f,0,.2f),
            (4,At(18.14f),At(19.51f),.51f,.04f,.18f),
            (1,At(20.01f),At(20.94f),.74f,0,.16f),
            (6,At(30.82f),At(35.1f),.49f,.1f,.16f),
            // Offset the recorded attacks to coincide with the halt, seal and vanish.
            (8,At(34.82f),At(34.82f)+2.92f,.81f,.04f,.23f),
            (9,At(37.93f),At(38.72f),.96f,0,.12f),
            (7,At(Departure+.76f),Duration,.49f,.03f,.24f),
            (10,At(15.9f),At(24.1f),.39f,1.55f,2.55f),
            (11,0,Duration,1,0,.05f)
        };
        // Precompute the horizontal camera transform. A short symmetric window
        // blends cuts without delaying transients or following impact shake.
        const int AudioFrames=(int)Duration*24;
        readonly float[] centreX=new float[AudioFrames+1],zoom=new float[AudioFrames+1];
        static int SoulX(float t)=>R(160+46*Ease(t,8.4f,10.4f)+81*Ease(t,24,26.5f))
            -R(8*(Ease(t,16.36f,16.64f)-Ease(t,23.37f,23.73f)));
        void PrepareListener()
        {
            for(int i=0;i<=AudioFrames;i++){
                float t=Beat(i/24f);
                CourtShots(t,0);
                zoom[i]=cinema.Scale;
                centreX[i]=cinema.Left+W/(2f*cinema.Scale);
            }
            cinema.Focus(W/2,H/2,1);
        }
        static float Hear(float[] curve,float t)
        {
            float p=t*24;
            int i=FloorToInt(p);
            float sum=0;
            for(int j=-4;j<=4;j++)
                sum+=(5-Abs(j))*Lerp(curve[Clamp(i+j,0,AudioFrames)],curve[Clamp(i+j+1,0,AudioFrames)],p-i);
            return sum/25;
        }
        float Bearing(float x,float t)=>Clamp((x-Hear(centreX,t))*Hear(zoom,t)/(W*.5f),-.82f,.82f);
        float TrackPan(int index,float t)
        {
            switch(tracks[index].asset){
                case 0: case 10: case 11:return 0;
                case 2:return .14f*Bearing(388,t);
                case 5:return .12f*Bearing(493,t);
                case 3:return .46f*Bearing(Door+(tracks[index].start<At(16)?-18:18),t);
                default:return .46f*Bearing(Door,t);
            }
        }
        float TrackGain(int index,float t)
        {
            var a=tracks[index];
            float gain=a.gain*(a.attack>0?Ease(t,a.start,a.start+a.attack):1)
                       *(1-Ease(t,a.end-a.release,a.end));
            float seconds=t;
            t=Beat(seconds);
            if(a.asset==0 || a.asset==2){
                // Pull the room almost silent before the reaction, then restore it
                // under the reply. The recording itself keeps rolling.
                gain*=1-.95f*Ease(t,49.94f,FreezeShot)*(1-Ease(t,Recoil,52.36f));
                gain*=1-.42f*Pulse(t,12.8f,21.55f,.44f);
                gain*=1-.33f*(Pulse(t,4.4f,8.45f,.36f)+Pulse(t,30.6f,35.5f,.36f));
                float close=(Hear(zoom,seconds)-1)*.5f;
                gain*=1-(a.asset==2?.42f:.15f)*close;
                gain*=1-.28f*(Pulse(t,34.92f,36.44f,.24f)+Pulse(t,37.66f,39.12f,.24f)
                            +Pulse(t,46.8f,49.9f,.4f)+Pulse(t,54.42f,55.91f,.24f));
            }else if(a.asset==10){
                gain*=.66f+.42f*Pulse(t,19.85f,23.15f,.81f);
            }else if(a.asset!=11){
                gain*=.86f+.07f*(Hear(zoom,seconds)-1);
            }
            return gain;
        }
        static float Pulse(float t,float a,float b,float fade)=>Ease(t,a,a+fade)*(1-Ease(t,b-fade,b));
        static int R(float x)=>RoundToInt(x);
        static int Index(int x,int y)=>(H-1-y)*W+x;
        void Dot(int x,int y,Color32 c,float a=1)
        {
            if((uint)x>=W||(uint)y>=H||a<=0)return;
            int k=Index(x,y);
            frame[k]=a>=1?c:Color32.Lerp(frame[k],c,a);
        }
        void Box(int x,int y,int w,int h,Color32 c,float a=1)
        {
            for(int j=y;j<y+h;j++) for(int i=x;i<x+w;i++)Dot(i,j,c,a);
        }
        void Glow(int x,int y,int w,int h,Color32 c,float a)
        {
            if(a<=0)return;
            for(int j=-h;j<=h;j++)for(int i=-w;i<=w;i++){
                float f=1-i*i/(float)(w*w)-j*j/(float)(h*h);
                if(f>0)Dot(x+i,y+j,c,f*f*a);
            }
        }
        // Local coordinates are measured down from the top of a 64 px cell.
        Color32 Texel(int id,int u,int v)
        {
            if(id==6 || id==7)return officials.Sample(id,u,v);
            if(id>=18)return acting[id-18][v*64+u];
            // The frightened cell shifts the knot left, then snaps back at
            // row 43. Keep the clasped hands and share the intact idle sash.
            if(id==1){
                // Continue the shaded right sleeve into the waist. The raised
                // idle arm leaves a gap here and a detached shadow at 39..41.
                if(v>=37 && v<=39 && u>=36){
                    if(u>38)return default;
                    if(u==38)return GateInk(0x100c19);
                    if(v==39)return GateInk(u==36?0x08555e:0x073640);
                    if(u==37)return GateInk(0x6f5070);
                    return GateInk(v==37?0xbb96ac:0x997299);
                }
                if(v>=39 || (v==38 && u>=30 && u<=32))id=0;
            }
            return actors[(191-64*(id/6)-v)*384+id%6*64+u];
        }

        // One foot stays in world space while the other passes it. The robe
        // hides the upper leg, so draw the two shins behind the hem.
        void Leg(int id,int x,int feet,bool front,int offset,int lift,int bend,float alpha)
        {
            int origin=front?37:24;
            for(int row=55;row<=63-lift;row++){
                int src=Min(63,row+R(lift*Clamp01((row-55)/4f)));
                int dx=offset-R(Clamp(offset,-4,4)*Clamp01((60-row)/5f))+R(bend*Clamp01((60-row)/3f));
                for(int u=origin-2;u<origin+6;u++){
                    Color32 c=Texel(id,u,src);
                    if(c.a!=0)Dot(x+u-32+dx,feet-64+row,SoulLight(c,id,u,src,x+u-32+dx),alpha);
                }
            }
        }

        void Actor(int id,int x,int feet,float t,float opacity=1,int clip=H,
                   float travel=0,int steps=0,float flash=0,float phase=0,int distance=0,bool ascending=false,
                   int headOffset=0,float transfer=0)
        {
            if(opacity<=0)return;
            bool walk=steps>0 && travel>0 && travel<1;
            float cycle=travel*steps;
            int beat=FloorToInt(cycle);
            float p=cycle-beat;
            float swing=walk?Sin(PI*p):0;
            int bob=walk?R(swing):0;
            int sway=walk?R(Sin(PI*(cycle-.18f))*swing):0;
            // Cast cell 1 has clasped hands touching the collar. Never resample
            // its rows for breathing or recoil: the sash is only one pixel wide.
            int breath=walk || id<=1 || id>=14 || id==6 || id==7?0:R(.7f*Sin(t*2.65f+phase));
            if(walk){
                int start=R(distance*beat/(float)steps);
                int span=R(distance*travel)-start;
                int length=R(distance*(beat+1)/(float)steps)-start;
                int lift=R((id==10?2:3)*swing);
                if(distance<0){
                    // The front foot braces while the trailing foot steps back.
                    Leg(id,x,feet,true,-R(span*(1-Ease(p,.15f,.73f))),R(swing),0,opacity);
                    Leg(id,x,feet,false,R(length*Ease(p,0,.72f))-span,lift,-R(swing),opacity);
                }else{
                    // Both strides end in the same planted silhouette.
                    Leg(id,x,feet,true,-span,0,0,opacity);
                    Leg(id,x,feet,false,R((13+length)*p*p*(3-2*p))-span,lift,R(2*swing),opacity);
                }
            }
            int shake=id==4?R(Sin(t*22)):0;
            int cane=R(3*swing);
            float dissolve=ascending?64-65*Ease(t,6.85f,7.69f):64;
            for(int v=0;v<64;v++){
                int y=feet-64+v;
                if(y>=clip)continue;
                int src=v+R((bob+breath)*Clamp01((37-v)/12f));
                if(src<0 || src>=64)continue;
                int lean=R((bob+shake)*Clamp01((43-v)/17f));
                if((id==1 || id>=18) && v<=28)lean+=headOffset;
                int fold=R(sway*Clamp01((v-44)/8f));
                for(int u=0;u<64;u++){
                    if(walk && v>56 && (id!=10 || u<45))continue;
                    if(walk && v==56 && (u<29 || u>34) && u<45)continue;
                    int dx=lean-fold;
                    if(id==10 && v>=37 && u>=45){
                        // The cane tip trails the hand, then catches up.
                        dx=-R(cane*Clamp01((v-37)/22f));
                    }
                    if(id==3 && v>=31 && v<=44 && (u<29 || u>=40))
                        dx+=R(sway*(u<29?1:-1)*Clamp01((v-31)/7f));
                    Color32 c=Texel(id,u,src);
                    if(c.a!=0)c=SoulLight(c,id,u,src,x+u-32+dx);
                    if(transfer>0 && c.a!=0){
                        float edge=70-78*transfer-v+(u*13+v*7)%7-3;
                        if(edge<=0)continue;
                        if(edge<8)c=Color32.Lerp(Jade,Paper,1-edge/8);
                    }
                    if(ascending && v>=dissolve+((u*17+v*7)%5))continue;
                    if(c.a!=0)Dot(x+u-32+dx,y,flash>0?Color32.Lerp(c,Paper,flash):c,opacity);
                }
            }
        }
        readonly CourtOfficials officials=new CourtOfficials();

        void Shadow(int x,float a=1){Glow(x,Ground,21,3,Ink,.9f*a);}
        static readonly Color32 Ember=new Color32(168,45,42,255), Wine=new Color32(75,22,40,255);

        void Ring(int x,int y,int radius,Color32 hue,float alpha,bool front)
        {
            if(alpha<=0)return;
            for(int i=-radius;i<=radius;i++){
                int dy=R(.18f*Sqrt(radius*radius-i*i));
                Dot(x+i,y+(front?dy:-dy),hue,alpha);
            }
        }

        int Rebirth(float t)
        {
            float light=Pulse(t,4.62f,8.38f,.58f);
            float lift=Ease(t,5.22f,6.13f);
            float flight=InverseLerp(5.94f,8.15f,t);
            float release=Pulse(t,7.22f,7.9f,.16f);
            int rise=R(10*lift+193*flight*flight+2*Sin(t*5)*lift*(1-flight));
            int feet=Ground-rise;
            int x=Door+R(3*lift*Sin((t-5.7f)*3));
            Shadow(Door,1-lift);
            RebirthLight(t,light,release,x,feet);
            Actor(5,x,feet,t,flash:Ease(t,5.5f,7.43f),ascending:true);
            Ring(Door,Ground,5+R(28*Ease(t,4.65f,5.3f)),Gold,light,true);
            if(t>6.7f){
                // Each mote starts at the row where the silhouette breaks apart.
                for(int i=0;i<66;i++){
                    float p=InverseLerp(6.85f+i*.011f,7.55f+i*.011f,t);
                    if(p<=0 || p>=1)continue;
                    int u=x+R(8*Sin(i*14)+p*(18+i%15)*Cos(i*9));
                    int v=feet-R(i*.8f+56*p*p);
                    Box(u,v,1+i%2,2,Paper,1-p);
                    if(i%6==0){Box(u-2,v,5,1,Gold,1-p);Box(u,v-2,1,5,Gold,1-p);}
                }
                Glow(Door,Ground-136,34,42,Paper,release*.45f);
            }
            return rise;
        }

        // Trace each phalanx on the same pixel grid as the cast. Clip even
        // the nail at the near lip while the wrist is still below the floor.
        void Finger(int x,int y,int u,int v,int side,int joint)
        {
            int n=Max(1,Max(Abs(u-x),Abs(v-y)));
            for(int i=0;i<=n;i++){
                int a=x+R((u-x)*i/(float)n),b=y+R((v-y)*i/(float)n);
                if(b>Ground+2)continue;
                Box(a-1,b,3,1,Ink);
                Dot(a,b,joint==0?Wine:Ember);
                if(i==n)Dot(a+side,b,joint==2?Red:Wine);
            }
        }
        void Grasp(int x,int y,int side,int root,float curl,int size)
        {
            int rim=Ground+2;
            if(y>rim+18)return;
            for(int v=y;v<=rim;v++){
                float p=(v-y)/(float)(rim+1-y);
                int u=R(Lerp(x,root,p)+side*(4-3*curl)*Sin(p*PI));
                int w=2+size+R(p*p*2);
                Box(u-w,v,w*2+1,1,Ink);
                Dot(u+side*(w-1),v,Wine);
                if(p<.8f)Dot(u+side*w,v,Ember,.76f);
                if(p<.36f)Dot(u-side,v,Wine,.64f);
            }
            for(int j=-4;j<=2 && y+j<=rim;j++){
                int w=3+size+(j<0?1:0)-(j==2?1:0);
                Box(x-w,y+j,2*w+1,1,Ink);
                Dot(x+side*w,y+j,Ember);
                Dot(x+side*(w-1),y+j,Wine);
            }
            // The little finger closes first. Turn the knuckle line from
            // horizontal to vertical as the fingertips fold across the robe.
            for(int i=3;i>=0;i--){
                float c=Ease(curl,.06f*(3-i),1-.06f*i);
                float spread=i-1.5f;
                int a=x+side*R(spread*2.5f*(1-c));
                int b=y-4+R(c*(spread*2.6f+2));
                float len=3+size-(i==3?1:0);
                for(int j=0;j<3;j++){
                    float angle=Lerp(-spread*.23f+j*.19f,1.12f+j*.54f,c);
                    int u=a-side*R(len*Sin(angle)),v=b-R(len*Cos(angle));
                    Finger(a,b,u,v,side,j);
                    a=u;b=v;len-=.55f;
                }
            }
            int thumb=x-side*(6+size);
            Finger(x-side*2,y,thumb,y-2+R(4*curl),side,0);
            Finger(thumb,y-2+R(4*curl),thumb-side*2,y-5+R(6*curl),side,1);
        }
        void Seize(float t,int side,int x,int drop,float at,int height,int grip,int root,int size,float slip=0)
        {
            float emerge=Ease(t,at,at+.39f);
            if(emerge<=0)return;
            float reach=Ease(t,at+.29f,at+.69f);
            float curl=Ease(t,at+.59f,at+.81f)*(1-.65f*slip);
            float arc=Sin(PI*reach);
            int handX=R(Lerp(Door+side*root,x+side*grip,reach)+side*3*arc);
            int handY=Ground+21-R(18*emerge+reach*(height+3-drop)+arc*5);
            Grasp(handX,handY,side,Door+side*root,curl,size);
        }
        // D: stone leaves slide under the fixed bronze jambs. Coordinates
        // for the masonry are relative to the centre of the walking surface.
        static Color32 GateInk(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        const int Abyss=0x100b1b,Patina=0x250f23,Ochre=0x9c5037,
                  Brass=0xd88b45,Fire=0xff4323,Coal=0x901c28,Hot=0xffc275;
        void Mark(int x,int y,int rgb,float a=1)=>Dot(Door+x,Ground+y,GateInk(rgb),a);
        void Stone(int x,int y,int w,int h,int rgb)=>Box(Door+x,Ground+y,w,h,GateInk(rgb));
        void Inlay(int x,int y,int u,int v,int rgb,float a=1)
        {
            int n=Max(1,Max(Abs(u-x),Abs(v-y)));
            for(int i=0;i<=n;i++)Mark(x+R((u-x)*i/(float)n),y+R((v-y)*i/(float)n),rgb,a);
        }
        // Sample the lit court before either leaf moves, so joints meet at rest.
        readonly Color32[] deck=new Color32[101*16];
        static float Aperture(float t)=>Ease(t,14.94f,15.67f)*(1-Ease(t,20.04f,20.64f));
        void Gate(float t,float open,float power)
        {
            int gap=R(46*open);
            for(int y=-2;y<=13;y++){
                int row=(y+2)*101+50;
                if(gap>0)Array.Copy(frame,Index(Door-50,Ground+y),deck,row-50,101);
                int inset=Max(0,1-y)*2+Max(0,y-8)*3;
                for(int x=-50;x<=50;x++){
                    int side=x<0?-1:1, u=Abs(x), local=u-gap;
                    if(local<0){
                        int depth=-local;
                        bool wall=depth<=inset;
                        int rock=wall?0x311727:y<1?0x421323:y<4?0x200d1d:0x0e0915;
                        if(wall && (y==0||y==8||depth==inset))rock=0x190e1d;
                        Mark(x,y,rock);
                        if(y<2 && (x+gap)%13==0)Mark(x,y,Abyss,.65f);
                        if(y==1 && (x+gap)%13>1)Mark(x,y,Coal,.32f);
                        if(y==-2||depth==inset+1)
                            Mark(x,y,Fire,power*(.42f+.17f*Sin(t*5+x*.31f+y)));
                        if(y>=10)Dot(Door+x,Ground+y,deck[row+x],(y-9)*.25f);
                        continue;
                    }
                    if(gap>0 && y<12)
                        Dot(Door+x,Ground+y,deck[row+side*local]);
                    if(local==0 && y<12)Mark(x,y,Abyss,.85f);
                    if(local==1 && y<11)Mark(x,y,y<3?Brass:Ochre,.36f);
                    if(local<2 && y<10)Mark(x,y,local==0?Fire:Hot,power*(local==0?.92f:.38f));
                    // Split lozenge set into the front course, recessed under the jambs.
                    int d=local+Abs(y-6);
                    if(d<=6 && local>0 && u<49){
                        Mark(x,y,Patina,.86f);
                        if(d==5 || d==2){
                            Mark(x,y,y<6?0xb37340:0x693323,.82f);
                            Mark(x,y,d==5?Fire:Hot,power);
                        }
                    }
                    if(y==5 && local>6 && local<21 && u<49){
                        Mark(x,y-1,Abyss,.6f);
                        Mark(x,y,Ochre,.48f);
                        Mark(x,y,Fire,power*Clamp01(1.5f-local*.05f));
                    }
                }
            }
            for(int s=-1;s<=1;s+=2){
                // Stepped bronze straps with worn top edges and two sunken pins.
                for(int y=-2;y<=11;y++){
                    int w=y<=0?4:y<4?3:y<6?5:y<9?4:11-y;
                    for(int j=-w;j<=w;j++){
                        int x=s*(53+j);
                        bool rim=Abs(j)==w;
                        Mark(x,y,rim?Abyss:0x44222a,.79f);
                        if(!rim && (y==-2||y==4||y==8||j==1-w))
                            Mark(x,y,(j+y)%3==0?Ochre:0xb26a36,y==8?.4f:.74f);
                        if(y==6 && Abs(j)==2){
                            Mark(x,y,Brass,.63f);
                            Mark(x,y,Hot,power);
                        }
                    }
                }
            }
            if(power<=0)return;
            Glow(Door,Ground,84,38,Red,power*(.18f+.09f*open));
            Glow(Door,Ground-18,45,43,Red,.24f*open);
            for(int s=-1;s<=1;s+=2){
                // Chains tighten as the rear half of the seal ignites.
                for(int j=0;j<6;j++){
                    int u=s*(52-j*4),v=-4-R(j*3*open);
                    Box(Door+u-2,Ground+v,5,2,Ink,open);
                    Mark(u-1,v,Ochre,open);Mark(u+1,v,Hot,open);
                    Mark(u-s,v-1,Brass,open);
                }
                int h=R(14*open);
                for(int j=0;j<h;j++){
                    int u=s*(43+j/5)+R(j*.1f*Sin(t*4+s));
                    Stone(u-2,-5-h+j,5,1,j==0?Hot:j<12?0xc84626:0x7b2123);
                    if(j>1&&j<11)Stone(u-(j%3==0?1:0),-5-h+j,j%3==0?3:1,1,Patina);
                }
                Glow(Door+s*45,Ground-9,16,19,Red,power*(.29f+.09f*Sin(t*7)));
            }
        }
        void Sigil(float t,bool front,float strength)
        {
            if(strength<=0)return;
            int k=front?1:-1;
            float pulse=.81f+.19f*Sin(t*6);
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<3;i++){
                    int c=i==0?Fire:i==1?Coal:Brass;
                    int y=1+k*(12-i*2),x=s*(44-3*i);
                    float a=strength*(i==0?pulse:i==1?.72f:.64f*pulse);
                    Inlay(0,y,s*24,y,c,a);
                    Inlay(s*24,y,x,1+k*5,c,a);
                    Inlay(x,1+k*5,x,1,c,a);
                }
                for(int i=0;i<4;i++)Inlay(s*(6+i*4),1+k*14,s*(7+i*4),1+k*14,Hot,strength);
                int u=s*26,v=1+k*12;
                if(strength>.01f){
                    for(int j=-6;j<=6;j++){
                        int r=6-Abs(j);
                        Box(Door+u-r,Ground+v+j,2*r+1,1,GateInk(Patina),strength);
                        Mark(u+r,v+j,Fire,strength);Mark(u-r,v+j,Fire,strength);
                        if(r>=4)Mark(u,v+j,Hot,strength);
                    }
                    Glow(Door+u,Ground+v,12,9,Red,.42f*strength*pulse);
                }
            }
        }

        void Sentence(float clock,float step,float open)
        {
            // Hold the contact pose for three 24 Hz ticks before the first jerk.
            float t=clock<16.25f?clock:clock<16.375f?16.25f:clock-.125f;

            // A planted ankle stops the first step. Pull against the grip twice,
            // then lose the remaining support in two unequal drops.
            float resist=Pulse(t,16.47f,17.48f,.23f)+Pulse(t,17.72f,18.17f,.14f);
            float recoil=-5*Ease(t,16.25f,16.44f)+9*Ease(t,16.48f,17.09f)
                         -7*Ease(t,17.41f,17.58f)+6*Ease(t,17.65f,18.06f)
                         -5*Ease(t,18.12f,18.47f)+2*Ease(t,18.6f,19.12f);
            int x=R(Lerp(213,Door,step)+recoil+resist*.8f*Sin(t*23));
            int drop=R(7*Ease(t,16.25f,16.44f)-5*Ease(t,16.54f,17.13f)
                       +15*Ease(t,17.42f,17.61f)-6*Ease(t,17.69f,18.04f)
                       +22*Ease(t,18.11f,18.34f)+13*Ease(t,18.39f,18.61f)
                       -3*Ease(t,18.63f,18.85f)+6*Ease(t,18.9f,19.12f)
                       +23*Ease(t,19.12f,19.37f));
            Shadow(x,1-open);
            if(open>.8f){
                for(int side=-1;side<=1;side+=2){
                    float at=side<0?15.61f:16.03f;
                    float rise=Ease(t,at,at+.84f);
                    float reach=Ease(t,at+.77f,at+1.66f);
                    // Keep the far hands behind the shoulders until the fingers close.
                    int wrist=R(Lerp(Door+side*(33-6*rise),x+side*12,reach));
                    int lift=R((side<0?51:56)*rise+5*Sin(PI*reach)+drop*(1-reach));
                    Grasp(wrist,Ground+20-lift+drop,side,Door+side*34,Ease(t,at+1.43f,at+1.76f),1);
                }
                for(int i=0;i<18;i++){
                    float p=Repeat(t*.76f+i*.39f,1);
                    int u=Door+R((20+12*p)*Sin(i*5+p));
                    Glow(u,Ground-R(38*p),9,14,Ink,Clamp01((open-.8f)*5)*(1-p)*.56f);
                }
            }
            float impact=Pulse(t,17.42f,17.64f,.06f)+Pulse(t,18.12f,18.48f,.08f);
            int pose=t<15.14f?3:t<15.47f?4:t<16.29f?14:t<16.52f?15:
                     t<16.71f?14:t<17.15f?PushAway:t<17.32f?14:t<17.48f?15:
                     t<17.68f?16:t<17.84f?15:t<18.12f?PushAway:t<18.24f?14:
                     t<18.37f?15:t<18.53f?16:t<18.97f?17:t<19.09f?ClosingHand:LostGrip;
            Actor(pose,x,Ground+drop,t,1,Ground+2,step,6,flash:.11f*impact,distance:74);
            if(open>.8f){
                Seize(t,-1,x,drop,15.47f,5,8,17,0);
                Seize(t, 1,x,drop,15.72f,10,7,19,0);
                // The free hand pries one grasp loose. It lunges back at the ribs.
                float slip=Ease(t,16.94f,17.24f)*(1-Ease(t,17.34f,17.59f));
                slip+=.76f*Pulse(t,17.77f,18.22f,.14f);
                Seize(t, 1,x+R(8*slip),drop+R(6*slip),16.26f,19,9,25,1,slip);
                Seize(t,-1,x,drop,16.66f,28,11,27,1);
                // Catch the last raised wrist after the shoulders disappear.
                // Pose 17 keeps the sleeve 13 px to the right of the pivot.
                float last=Ease(t,18.49f,19.04f);
                if(last>0 && t<19.4f){
                    int wrist=R(Lerp(Door+26,x+14,last));
                    int depth=R(Lerp(13,drop-48,last)-6*Sin(PI*last));
                    Grasp(wrist,Ground+depth,1,Door+27,Ease(t,18.91f,19.13f),0);
                }
            }
            if(open>0){
                for(int i=0;i<36;i++){
                    float p=Repeat(t*.76f+i*.37f,1);
                    int u=Door+R(Sin(i*31+p*2)*open*39);
                    Glow(u,Ground+R(Cos(i*36+p*4)*2)+4,8,5,GateInk(Abyss),open*.54f);
                    if(Abs(u-Door)>13)Box(u,Ground-R(p*51),1,1+i%2,i%4==0?Gold:Red,(1-p)*open);
                }
                Glow(Door,Ground-8,34,17,Red,.16f*open);
            }
            float slam=Pulse(clock,20.58f,20.94f,.09f);
            Glow(Door,Ground,65,22,Red,.29f*impact+.72f*slam);
            if(clock>20.6f){
                float p=InverseLerp(20.6f,21.19f,clock);
                for(int i=0;i<36;i++){
                    int u=Door+R((12+49*p)*Sin(i*7));
                    int v=Ground-R(4*p*(1-p)*(4+i%15));
                    Box(u,v,1+i%3,1,i%4==0?Gold:Haze,1-p);
                }
            }
        }

        readonly PixelCinema cinema=new PixelCinema(W,H);

        // Eight setups in authored beats. Keep both speakers in frame across replies.
        void CourtShots(float t,int rise)
        {
            if(t<4.46f)
                cinema.Focus(PixelCinema.Pan(t,.45f,3.85f,321,376),
                             PixelCinema.Pan(t,.38f,2.72f,96,221),2);
            else if(t<8.25f)
                cinema.Focus(355,221-Min(119,rise*.75f),2);
            else if(t<20.92f)
                cinema.Focus(365,225-PixelCinema.Kick(t,20.63f,1.15f,.14f),2);
            else if(t<22.75f)
                cinema.Focus(230,242,3);
            else if(t<34.8f)
                // Start on the clerk's call, track the walk, leave space for the ascent.
                cinema.Focus(PixelCinema.Pan(t,24,26.5f,321,369),
                             PixelCinema.Pan(t,30.25f,32.9f,222,199),2);
            else if(t<44.17f)
                cinema.Focus(391,211-PixelCinema.Kick(t,38.02f,1,.14f),2);
            else if(t<FreezeShot)
                cinema.Focus(453,241,3);
            else
                // The clerk remains visible after Ihyeon vanishes.
                cinema.Focus(344,241,3);
        }


        void RebirthLight(float t,float light,float release,int x,int feet)
        {
            if(light>0){
                float chime=Pulse(t,5.07f,5.72f,.15f);
                Glow(Door,Ground,58,13,Gold,light*.6f);
                Glow(x,feet-29,49,66,Gold,light*.46f+release*.32f);
                for(int i=-30;i<=30;i++){
                    float a=1-Abs(i)/31f;
                    Box(Door+i,0,1,Ground,Gold,light*a*a*(.25f+.13f*Cos(i*1.3f+t*4)+chime*.25f));
                }
                Ring(Door,Ground,5+R(28*Ease(t,4.65f,5.3f)),Gold,light,false);
                Ring(Door,Ground,12+R(38*Ease(t,5.1f,5.72f)),Paper,chime,false);
                Ring(Door,Ground,12+R(38*Ease(t,5.1f,5.72f)),Paper,chime,true);
                for(int i=0;i<42;i++){
                    float p=Repeat(i*.619f+t*(.33f+.035f*(i%6)),1);
                    int u=Door+R((24-12*p)*Sin(i*32+t*2+p*5));
                    Box(u,Ground-R(p*Ground),1,2+i%5,Gold,light*(1-p));
                }
            }
        }
        // The same light as the first verdict, interrupted before dissolution.
        static readonly string[] orderMark={
            ".....#.....","....###....","...##.##...","..##...##..",
            "##..###..##","...........","..#######..",".......#...",
            "....#..#...","....####...","....#......","....#......"
        };
        void Appointment(float t)
        {
            float seal=Pulse(t,35.72f,38.14f,.3f);
            if(seal<=0)return;
            float strike=Ease(t,35.76f,36.02f);
            float fade=Ease(t,37.54f,38.14f);
            int y=Ground-92-R(23*(1-strike))+R(62*fade);
            int r=18-R(11*fade);
            Glow(Door,y,49,46,Red,seal*.5f);
            Box(Door-r,y-r,2*r+1,2*r+1,Ink,.94f*seal);
            for(int k=0;k<2;k++){
                int w=r-k*3;
                for(int side=-1;side<=1;side+=2){
                    Box(Door-w,y+side*w,2*w+1,1,k==0?Red:Ember,seal);
                    Box(Door+side*w,y-w,1,2*w+1,k==0?Red:Ember,seal);
                }
            }
            for(int j=0;j<orderMark.Length;j++)for(int i=0;i<11;i++)
                if(orderMark[j][i]=='#')Box(Door-11+2*i,y-12+2*j,2,2,Paper,seal*(1-fade));
            float p=InverseLerp(36,36.48f,t);
            if(p>0 && p<1){
                Box(Door-38,y,77,1,Gold,(1-p)*(1-p));
                for(int i=0;i<22;i++){
                    float a=i*2.4f;
                    int radius=20+R((23+i%9)*(2*p-p*p));
                    Box(Door+R(Cos(a)*radius),y+R(Sin(a)*radius+p*p*9),2,2,i%4==0?Gold:Red,1-p);
                }
            }
        }

        // Use court time for reactions. Story time slows during the execution.
        static int Witness(float clock)
        {
            float startle=Pulse(clock,16.37f,16.94f,.12f)+Pulse(clock,17.56f,18.04f,.11f)
                         +Pulse(clock,18.27f,18.83f,.14f)+Pulse(clock,20.64f,21.13f,.11f);
            float tremor=.7f*Pulse(clock,16.88f,17.47f,.16f)+Pulse(clock,18.74f,19.38f,.13f)
                         +1.18f*Pulse(clock,19.52f,20.53f,.19f)+Pulse(clock,20.91f,21.69f,.16f)
                         +.87f*Pulse(clock,21.85f,22.66f,.21f)+.68f*Pulse(clock,22.94f,23.56f,.2f);
            float tremble=tremor*Sin(24*clock+1.4f*Sin(7*clock));
            return startle>.32f || tremble<-.38f ? -1 : 0;
        }

        // Authored beats, sampled without state so frame seeking stays deterministic.
        static readonly (float until,Feeling pose)[] performance={
            (4.74f,0),(4.86f,Feeling.Blink),(5.14f,0),(7.91f,Feeling.Look),
            (8.12f,Feeling.Blink),(13.21f,0),(13.32f,Feeling.Blink),
            (14.83f,Feeling.Stunned),(15.12f,Feeling.DrawIn),(16.33f,Feeling.Brace),
            (16.55f,Feeling.Reel),(16.71f,Feeling.Stunned),(16.9f,Feeling.DrawIn),
            (17.54f,Feeling.Brace),(17.74f,Feeling.Fear),(18.25f,Feeling.Brace),
            (18.53f,Feeling.Fear),(19.34f,Feeling.Bow),(19.56f,Feeling.Brace),
            (20.64f,Feeling.Bow),(21.02f,Feeling.Fear),(21.44f,Feeling.Bow),
            (21.69f,Feeling.Tight),(21.84f,Feeling.Squeeze),(22.26f,Feeling.Tight),
            (22.64f,Feeling.Bow),(23.38f,Feeling.Brace),(23.62f,Feeling.DrawIn),
            (24.14f,Feeling.Stunned),(24.4f,Feeling.Plead),(26.55f,0),
            (26.79f,Feeling.DrawIn),(28.21f,Feeling.Clasp),(28.47f,Feeling.Fear),
            (30.55f,Feeling.Bow),(30.87f,Feeling.Brace),(31.24f,Feeling.DrawIn),
            // Let the fingers uncurl before both arms drop on the exhale.
            (31.54f,Feeling.Loosen),(31.78f,Feeling.Sigh),(32.42f,Feeling.Exhale),
            (33.28f,Feeling.Relax),(33.73f,Feeling.Exhale),(35.08f,Feeling.Relax),
            (35.21f,Feeling.Loosen),(35.38f,Feeling.Stunned),(35.68f,Feeling.Reel),
            (35.94f,Feeling.Flail),(36.16f,Feeling.Stunned),(36.33f,Feeling.DrawIn),
            (36.55f,Feeling.Fear),(36.81f,Feeling.Bow),(37.08f,Feeling.DrawIn),
            (37.41f,Feeling.Question),(37.51f,Feeling.Doubt),(37.82f,Feeling.Question),
            (38.04f,Feeling.Stunned),(38.22f,Feeling.DrawIn),(38.4f,Feeling.Fear),
            (39.2f,Feeling.Brace),(41.78f,Feeling.Clasp),(42.18f,Feeling.DrawIn),
            (42.64f,Feeling.Question),(42.74f,Feeling.Doubt),(43.21f,Feeling.Question),
            (43.86f,Feeling.Plead),(44.24f,Feeling.Loosen),(47.45f,Feeling.Relax),
            (47.75f,Feeling.DrawIn),(Recoil,Feeling.Brace),
            // The held close-up breaks only on the delayed double take.
            (51.79f,Feeling.Fear),(51.91f,Feeling.DrawIn),(52.04f,Feeling.Stunned),
            (52.31f,Feeling.Reel),(52.53f,Feeling.Stunned),(52.94f,Feeling.Question),
            (53.05f,Feeling.Doubt),(53.36f,Feeling.Protest),(53.75f,Feeling.Reach),
            (54.1f,Feeling.Protest),(54.35f,Feeling.Question),(54.51f,Feeling.Protest),
            (56,Feeling.Reach)
        };
        static int Reaction(float clock){
            foreach(var key in performance)if(clock<key.until)return (int)key.pose;
            return 0;
        }

        void TransferSeal(int x,float clock,float cut,bool front)
        {
            clock-=Departure;
            float light=Ease(clock,-.02f,.36f)*(1-Ease(clock,.96f,1.42f));
            if(light<=0)return;
            int radius=R(29*Ease(clock,-.02f,.43f)*(1-Ease(clock,.82f,1.18f)));
            if(!front){
                Glow(x,Ground,54,11,Jade,.48f*light);
                Glow(x,Ground-30,33,64,Jade,.37f*light);
            }
            Ring(x,Ground,radius,Jade,light,front);
            Ring(x,Ground,R(radius*.76f),Paper,.67f*light,front);
            for(int i=front?0:1;i<32;i+=2){
                float p=InverseLerp( .13f+i%7*.048f,1.03f+i%5*.07f,clock);
                if(p<=0||p>=1)continue;
                int u=x+R((1-p*p)*radius*Sin(i*4.3f+p));
                int v=Ground-R((35+i%6*11)*p*p);
                Box(u,v,1,1+i%4,i%3==0?Paper:Jade,light*Sin(PI*p));
            }
            if(!front)return;
            if(cut>0 && cut<1)
                Glow(x,Ground-4-R(60*cut),23,9,Paper,.56f*Sin(PI*cut));
            float snap=Pulse(clock,.8f,1.24f,.14f);
            if(snap>0){
                Glow(x,Ground-42,13,74,Jade,.78f*snap);
                Box(x,Ground-92,1,92,Paper,snap);
                Glow(x,Ground-36,27,4,Paper,snap);
            }
        }
        int Summon(float t,ref int hero,float step,float next,float clock)
        {
            float lift=Ease(t,29.55f,30.66f);
            float flight=InverseLerp(30.54f,33.1f,t);
            float halt=Pulse(t,33.06f,33.49f,.09f);
            float down=InverseLerp(33.66f,34.34f,t);
            float bounce=Pulse(t,34.34f,34.65f,.14f);
            int rise=R((10*lift+58*flight*flight+3*halt)*(1-down*down)+4*bounce);
            float light=Ease(t,28.86f,29.54f)*(1-Ease(t,33.08f,33.32f));
            int pose=Reaction(clock);
            int headOffset=clock<24?Witness(clock):pose==(int)Feeling.Stunned || pose==(int)Feeling.Reel?-1:
                           pose==(int)Feeling.Reach || pose==(int)Feeling.Doubt?1:0;
            float retreat=Ease(clock,16.36f,16.64f)-Ease(clock,23.37f,23.73f);
            hero-=R(8*retreat);
            rise+=R(2*Pulse(clock,16.36f,16.64f,.13f)+3*Pulse(clock,23.37f,23.73f,.16f));
            float cut=Ease(clock-Departure,.42f,.93f);
            hero+=R(3*Sin((t-30)*3)*lift*(1-down));
            Shadow(hero,(1-cut)*(1-Clamp01(rise/22f)));
            TransferSeal(hero,clock,cut,false);
            if(light>0)RebirthLight(4.62f+(t-28.86f)*.97f,light,0,hero,Ground-rise);
            if(halt>0){
                Glow(hero,Ground-rise-28,57,39,Red,.65f*halt);
                int half=R(34*halt);
                Box(hero-half,Ground-rise+2,2*half+1,2,Red,halt);
                Ring(hero,Ground-rise+2,half,Paper,halt,true);
            }
            float fall=InverseLerp(33.1f,34.52f,t);
            if(fall>0 && fall<1)for(int i=0;i<38;i++){
                int x=Door+R(Sin(12*i+fall)*(15+fall*25));
                int y=Ground-71-i%11*10+R(fall*fall*190);
                if(y<Ground)Box(x,y,1,2+i%3,Gold,(1-fall)*.95f);
            }
            float land=InverseLerp(34.33f,34.8f,t);
            if(land>0 && land<1)for(int side=-1;side<=1;side+=2)
                for(int i=0;i<9;i++){
                    int x=Door+side*R(6+(12+3*i)*(2*land-land*land));
                    Box(x,Ground-1-R((3+i%5)*Sin(PI*land)),2,1,Gold,1-land);
                }
            float oath=Pulse(t,37.91f,38.48f,.15f);
            int shock=R(5*Pulse(clock,Recoil,Recoil+.32f,.13f));
            rise+=shock;
            // Keep the soul costume through dismissal. Uniform issue happens at HQ.
            bool stepping=retreat>0 && retreat<1;
            float stride=stepping?(clock<20?retreat:1-retreat):next>0?next:step;
            if(cut<1)Actor(pose,hero,Ground-rise,t,1,H,stride,retreat>0?1:next>0?6:4,
                  .44f*flight*light+.35f*oath+.57f*cut,1,distance:stepping?(clock<20?-8:8):next>0?81:46,
                  headOffset:headOffset,transfer:cut);
            TransferSeal(hero,clock,cut,true);
            if(light>0)Ring(Door,Ground,5+R(28*Ease(t,28.89f,29.56f)),Gold,light,true);
            Appointment(t);
            if(oath>0)Glow(hero,Ground-30,21,21,Jade,oath*.8f);
            return rise;
        }
        // NightHall/Wind is sampled on its native grid, with positive Y downward.
        readonly float[] plume=new float[512],current=new float[512];
        static readonly Color32 Mist=new Color32(147,104,164,255),Haze=new Color32(114,56,85,255);
        void InitAir()
        {
            for(int i=0;i<512;i++){
                float a=i*(2*PI/512);
                plume[i]=.52f+.21f*Sin(3*a)+.16f*Sin(7*a+1.3f)+.10f*Sin(17*a);
                current[i]=.48f+.23f*Sin(11*a)+.17f*Cos(25*a)+.11f*Sin(57*a);
            }
            BuildRavine();
        }
        static float Breeze(float t,int x)
        {
            float u=t-x*.0027f;
            return .64f*Sin(u*1.68f)+.26f*Sin(u*2.81f+.7f)+.1f*Sin(u*.73f);
        }
        void ClothRow(int u,int v,int width,int x,int y,float light)
        {
            int k=(191-v)*192+u;
            for(int i=0;i<width;i++){
                Color32 c=windPixels[k+i];
                if(c.a==0)continue;
                float alpha=c.a/255f;
                c.r=(byte)Min(255,c.r*light);
                c.g=(byte)Min(255,c.g*light);
                c.b=(byte)Min(255,c.b*light);
                c.a=255;
                Dot(x+i,y,c,alpha);
            }
        }
        void Banner(float t,int x)
        {
            for(int y=0;y<90;y++){
                float u=Max(0,y-6)/83f;
                float wave=Sin(t*4.3f-u*5.2f-x*.013f);
                int dx=R(u*(6*Breeze(t-.49f*u,x)+1.7f*wave));
                ClothRow(0,y,35,x+dx,y,1+u*.11f*wave);
            }
        }
        void Lamp(float t,int x)
        {
            int shift=R(5.5f*Breeze(t-.26f,x)+1.45f*Sin(t*2.2f+x*.02f));
            float pulse=Sin(t*3.5f+x)+.38f*Sin(t*8.2f+x*.73f);
            int y=86-(Abs(shift)>=6?1:0);
            for(int v=0;v<y+4;v++){
                int u=x+R(shift*Clamp01(v/(float)y));
                Dot(u-1,v,new Color32(22,14,33,255));
                Dot(u,v,v<10?Ink:new Color32(105,53,55,255));
            }
            for(int row=0;row<43;row++){
                int tail=R(Max(0,row-33)*.3f*Breeze(t-.53f,x));
                ClothRow(35,row,18,x-9+shift+tail,y+row,row>=9&&row<27?1+.055f*pulse:1);
            }
            Glow(x+shift,y+18,34,40,Gold,.16f+.033f*pulse);
            Glow(x+shift,y+18,15,21,Gold,.13f+.032f*pulse);
        }
        // Replace only the original 92px lunar disk. The two cloud banks
        // cross the rim without displacing the eaves or the distant palace.
        // Open bays of the painted courtroom. Keep the brackets, bases,
        // procession bridge, rail and records cabinet in the foreground.
        static bool BeyondCourt(int x,int y)
        {
            if((uint)x>=W || (uint)y>=229)return false;
            int d=Min(Abs(x-202),Abs(x-486));
            if(d<=(y>=160&&y<=183?34:32))return false;
            int beam=y<10?98:y<24?63:y<34?52:y<47?43:32;
            if(d<=beam || y<24 && (x<40-y || x>610+y))return false;
            if(x<170 && y>=166+Max(0,x-60)*Max(0,x-60)/338)return false;
            if(x>=537 && y>=177)return false;
            return true;
        }
        static int Basalt(int x,int y)
        {
            unchecked {
                uint h=(uint)(x*374761393+y*668265263);
                h=(h^(h>>13))*1274126177u;
                return (int)((h^(h>>16))&255);
            }
        }
        static readonly (int x,int y,int width,int foot)[] falls={
            (24,81,5,163),(32,83,2,162),(144,119,4,176),
            (260,112,3,183),(384,71,9,183),(397,75,3,182),
            (431,125,4,182),(563,97,6,171),(624,62,3,173)
        };
        void BuildRavine()
        {
            // Bake the rock strata once. Only molten streaks and cinders
            // need to move at the court's 24 Hz presentation rate.
            for(int x=0;x<W;x++){
                float heat=.55f+.45f*Pow(Max(0,1-Abs(x-324)/155f),2);
                int ridge=105+R(13*Sin(x*.067f)+7*Sin(x*.21f))+Basalt(x/3,5)%6;
                int near=192+R(6*Sin(x*.08f)+3*Sin(x*.19f))+Basalt(x/4,7)%4;
                nearBank[x]=near;
                farBank[x]=178+R(2*Sin(x*.1f))+Basalt(x/7,1)%3;
                foreach(var outlet in falls)
                    farBank[x]=Min(farBank[x],outlet.foot+Max(0,Abs(x-outlet.x-outlet.width/2)-6)/2);
                for(int y=0;y<229;y++){
                    float ash=plume[(x+y*4)&511]*current[(x/2-y*6)&511];
                    float fire=Clamp01((y-12+ash*13)/106f);
                    Color32 c=Color32.Lerp(Ink,GateInk(0xb22c28),fire*fire*heat);
                    if(y>=ridge)c=Color32.Lerp(GateInk(0x54182b),GateInk(0xbb3424),Clamp01((y-ridge)/72f)*heat);
                    if(y>=169){
                        int grain=Basalt(x/7,y);
                        c=GateInk(grain<65?0x551425:grain<209?0x912024:0xbc361e);
                    }
                    if(y>=near)c=Color32.Lerp(GateInk(0x2c1122),Ink,Clamp01((y-near)/22f));
                    frame[Index(x,y)]=c;
                }
            }
            // Jagged basalt fins around a firelit gap in the distant ridge.
            for(int layer=0;layer<2;layer++)
            for(int x=0;x<W;x++){
                int q=x+layer*43;
                float shelter=Clamp01(Abs(x-321)/79f);
                int ledge=(layer==0?125:164)-R(shelter*(46+24*Cos(q*.045f)+12*Sin(q*.14f)));
                int foot=(layer==0?168:185)+Basalt(x/9,layer)%5;
                int vein=Basalt(q/6,layer);
                int top=ledge-vein%22-Basalt(q/2,3)%6;
                for(int y=top;y<foot;y++){
                    int dx=q+(y-top)/14;
                    float face=(Basalt(dx/5,layer)/255f)*.17f+(Basalt(dx/13,y/8)%7)*.012f;
                    if(y-top<2 || dx%7==0 && y-top<29)face+=.13f;
                    float bounce=Pow(Clamp01(1-(foot-y)/55f),2);
                    Dot(x,y,Color32.Lerp(GateInk(layer==0?0x441428:0x201021),GateInk(0xb12d22),face+.52f*bounce));
                }
            }
            // A narrow stone causeway and a barred punishment gate.
            for(int x=268;x<=371;x++){
                int a=(x-268)%21-10;
                int arch=R(Sqrt(Max(0,81-a*a)));
                int h=135+Abs(x-320)/14;
                Box(x,h,1,15-arch,GateInk(0x260f20));
                if(Abs(a)>=9)Box(x,h,1,41,GateInk(0x311122));
                if(x%7==0)Box(x,h-4,1,5,GateInk(0x260f20));
                Dot(x,h-2,GateInk(0x421428));
            }
            for(int x=-23;x<=23;x++){
                int a=Abs(x);
                int y=104+Min(5,a/3)-Max(0,a-17)/2;
                Box(320+x,y,1,3,GateInk(0x241021));
                if(a<=17)Box(320+x,y+3,1,136-y-3,GateInk(0x341122));
                if(a<=7)Box(320+x,118+a*a/12,1,18-a*a/12,GateInk(x%3==0?0x681122:0xe64922));
                if(a>=12 && a<=15)Box(320+x,100,1,36,GateInk(0x220f1e));
            }
            Glow(320,130,29,31,Red,.38f);
            for(int i=-19;i<=19;i++){
                int a=Abs(i),v=96+a/3-Max(0,a-13);
                Box(320+i,v,1,3,GateInk(0x210e20));
                if(a<12)Box(320+i,v+3,1,6,GateInk(a%4==0?0x321021:0x611925));
                Dot(320+i,v,GateInk(0x832124),.72f);
            }
            foreach(var f in falls){
                // A spillway cut into the rock, with a hot lip and dark crust.
                for(int j=-9;j<f.width+9;j++){
                    int x=f.x+j;
                    if(x<0 || x>=W)continue;
                    int dist=Max(-j,j-f.width+1);
                    int y=f.y+(dist>0?Basalt(x/3,4)%7-6:0);
                    int bottom=Min(f.foot,y+23+Basalt(x/3,7)%29);
                    for(int v=y;v<bottom;v++){
                        float shade=Clamp01(1-(v-y)/(float)(bottom-y));
                        Dot(x,v,GateInk(j%4==0?0x481326:0x210f1d),shade*.95f);
                    }
                    Dot(x,y-1,GateInk(dist<1?0xff7921:0xbc351e),Clamp01(1-dist*.11f));
                }
                Glow(f.x,f.y+24,26,61,Red,.24f);
                Glow(f.x,f.foot,28,25,Red,.54f);
            }
            for(int y=0;y<229;y++)for(int x=0;x<W;x++)
                if(BeyondCourt(x,y)){
                    int rim=y-nearBank[x];
                    if(rim>=0 && rim<5)
                        Dot(x,y,GateInk(0xed4218),(.36f-.07f*rim)*(.35f+Basalt(x/4,1)/360f));
                    backdrop[Index(x,y)]=frame[Index(x,y)];
                }
        }
        // Screen-space banks are fixed. Advect only the molten surface.
        readonly int[] farBank=new int[W],nearBank=new int[W];
        void LavaRiver(float t)
        {
            int travel=FloorToInt(t*11);
            for(int y=155;y<206;y++){
                for(int x=0;x<W;x++){
                    if(y<farBank[x] || y>nearBank[x] || !BeyondCourt(x,y))continue;
                    int bank=Min(y-farBank[x],nearBank[x]-y);
                    if(bank<0)continue;
                    int u=x-travel;
                    float v=y+2*Sin(.046f*u)+Sin(.091f*u+.6f*y);
                    float crust=Sin(u*.135f+v*.59f)+.62f*Sin(u*.24f-v*.94f+t*.35f);
                    float heat=.38f+.16f*Sin(u*.093f+v*1.53f)+.12f*Sin(.17f*u-v*2.1f)
                              +.1f*Sin(x*.08f+t*2.1f)+.23f*crust+.08f*current[(u+y*17)&511];
                    if(bank<=1)heat-=.23f;
                    int hue=heat<.24f?0x481326:heat<.46f?0x831626:heat<.69f?0xbc261c:
                            heat<.87f?0xe74518:0xff7923;
                    Dot(x,y,GateInk(hue),.86f);
                }
            }
        }
        void Ravine(float t)
        {
            LavaRiver(t);
            foreach(var f in falls){
                int mid=f.x+f.width/2;
                float pulse=FallPulse(t,mid);
                int span=f.foot-f.y;
                for(int h=0;h<=span;h++){
                    int y=f.y+h;
                    // A constant phase accelerates down the cliff. The stream
                    // narrows past the lip and spreads again at the impact.
                    float phase=2.5f*Sqrt(9+h)-t*5.6f+mid;
                    float surge=Sin(phase)+.48f*Sin(phase*2.33f);
                    float spread=Clamp01(1-h/12f)+2*Clamp01(1-(span-h)/7f);
                    float half=f.width*.41f+.32f*surge+spread;
                    float axis=mid+.68f*Sin(h*.08f+mid)+.35f*Sin(phase*.52f);
                    int radius=9+f.width;
                    for(int j=-radius;j<=radius;j++){
                        int x=mid+j;
                        if(!BeyondCourt(x,y))continue;
                        float d=Abs(x-axis);
                        if(d>half){
                            // Broken bands of light catch the edges of basalt slabs.
                            int facet=x+h/17;
                            float edge=facet%5==(j<0?4:0)?.48f:.12f;
                            float exposure=edge+.22f*Basalt(facet/4,y/11)/255f;
                            float falloff=Clamp01(1-(d-half)/radius);
                            Dot(x,y,GateInk(0xf44619),falloff*falloff*exposure*(pulse+.095f*surge));
                            continue;
                        }
                        float streak=.52f+.23f*Sin(phase+j*1.2f)+.13f*Sin(phase*1.7f-j*2)
                                     +.16f*surge-.35f*d/half;
                        int col=streak<.04f?0x9d1a1b:streak<.28f?0xd83015:streak<.55f?0xf55715:
                                streak<.8f?0xff8321:0xffbd54;
                        Dot(x,y,GateInk(col),.91f);
                    }
                }
                for(int j=-21;j<=21;j++){
                    int x=mid+j;
                    for(int k=-11;k<=10;k++){
                        int y=f.foot+k;
                        if(!BeyondCourt(x,y)||y>=nearBank[x])continue;
                        float r=Sqrt(j*j+4*k*k);
                        float glow=Clamp01(1-r/21);
                        Dot(x,y,GateInk(0xff4717),glow*glow*pulse);
                        if(k>=-1 && k<=5 && r<18 && (r<4 || Sin(r*.87f-t*5+mid)>.59f))
                            Dot(x,y,GateInk(0xffad35),glow*pulse);
                    }
                }
            }
            for(int i=0;i<86;i++){
                float p=Repeat(t*(.12f+.012f*(i%9))+i*.618f,1);
                int x=(i*137+R(7*Sin(p*6+i))+640)%640,y=182-R(p*(65+i%8*13));
                if(BeyondCourt(x,y))Dot(x,y,GateInk(0xff8033),Sin(p*PI)*.75f);
            }
        }
        static float FallPulse(float t,int mid)=>.81f+.12f*Sin(t*2.6f+mid)+.07f*Sin(t*4.3f-mid);
        readonly float[] fromLeft=new float[W],fromRight=new float[W];
        static Color32 Warm(Color32 c,float light)
        {
            // Preserve the local value steps and alpha of the source sprite.
            return new Color32((byte)Min(255,c.r+R((255-c.r)*light)),
                (byte)Min(255,c.g+R((255-c.g)*light*.34f)),
                (byte)Max(0,c.b-R(c.b*light*.19f)),c.a);
        }
        Color32 SoulLight(Color32 c,int id,int u,int v,int x)
        {
            if((uint)x>=W)return c;
            float left=fromLeft[x],right=fromRight[x];
            float rim=0;
            if(u==0 || Texel(id,u-1,v).a==0)rim=left;
            if(u==63 || Texel(id,u+1,v).a==0)rim=Max(rim,right);
            if(v==0 || Texel(id,u,v-1).a==0)rim=Max(rim,.57f*Max(left,right));
            float strength=.038f*(left+right)+.59f*rim;
            bool official=id>=6 && id<=8;
            if(v>=18 && v<30 && (official?u>=21 && u<=37:u>=29))strength*=.32f;
            if(v>55)strength*=.45f;
            return StageTint(Warm(c,strength),x);
        }
        // World-space lighting, sampled before framing. Keep UI and emissive
        // effects out of the exposure pass, including the seal and transfer.
        readonly float[] shade=new float[W];
        static readonly Color32 Night=new Color32(14,10,26,255);
        Color32 StageTint(Color32 c,int x)=>Color32.Lerp(c,Night,shade[x]);

        void StageLight(float t,int hero)
        {
            float first=Pulse(t,4.26f,8.54f,.6f);
            float judgment=Pulse(t,10.74f,15.64f,.68f);
            float pit=Pulse(t,14.28f,21.37f,.91f);
            float fear=Pulse(t,20.28f,23.35f,.62f);
            float second=Ease(t,30.24f,30.82f)*(1-Ease(t,35.08f,35.4f));
            float halt=Pulse(t,34.95f,36.83f,.24f);
            float stamp=Pulse(t,37.42f,42.04f,.5f);
            float order=Pulse(t,43.87f,50.74f,.41f);
            float reaction=Max(Pulse(t,41.51f,44.39f,.33f),Pulse(t,50.19f,54.18f,.36f));
            float transfer=Pulse(t,53.65f,55.63f,.43f);
            float clerk=Max(Pulse(t,1.95f,4.48f,.55f),Pulse(t,54.81f,56,.41f));
            clerk=Max(clerk,Max(Pulse(t,8.1f,9.84f,.35f),Pulse(t,22.52f,24.22f,.38f)));
            float gold=Max(first,second);
            float bench=Max(Max(judgment,order),.76f*Pulse(t,26.65f,30.93f,.65f));
            float witness=Max(Max(fear,reaction),.68f*Pulse(t,23.85f,27.45f,.52f));
            float centre=Max(Max(gold,pit),Max(stamp,transfer));
            float strength=Max(clerk*.63f,Max(centre,Max(bench,Max(witness,halt))));
            float ambient=.14f*Ease(t,1.48f,3.5f);
            for(int x=0;x<W;x++){
                float subject=Max(centre*(1-Ease(Abs(x-Door),28,122)),
                                  witness*(1-Ease(Abs(x-hero),21,80)));
                float judge=Max(bench, .87f*stamp*Ease(t,37.96f,38.68f))*(1-Ease(Abs(x-493),28,122));
                float both=halt*(1-Ease(Min(Abs(x-Door),Abs(x-493)),30,100));
                float key=Max(Max(subject,Max(judge,both)),clerk*.63f*(1-Ease(Abs(x-407),21,89)));
                shade[x]=.42f*(strength-key);
            }
            // Cool the distant lava more than the playable plane. Attenuate
            // channels independently to retain texture in the darkest stone.
            for(int y=0;y<H;y++){
                float far=1-Ease(y,182,253);
                float baseShade=ambient*(.37f+.63f*far)+strength*(.18f+.29f*far)+pit*.11f;
                int k=Index(0,y);
                for(int x=0;x<W;x++,k++){
                    int a=(int)(256*(baseShade+shade[x]*(.73f-.55f*far)));
                    Color32 c=frame[k];
                    c.r=(byte)(c.r+(((Night.r-c.r)*a+128)>>8));
                    c.g=(byte)(c.g+(((Night.g-c.g)*a+128)>>8));
                    c.b=(byte)(c.b+(((Night.b-c.b)*a+256)>>9));
                    frame[k]=c;
                }
            }
            if(clerk>0)Glow(407,252,54,38,Gold,.12f*clerk);
            if(bench>0){
                Glow(493,248,61,57,GateInk(0xff9543),.13f*bench);
                Glow(493,Ground,47,6,Gold,.18f*bench);
            }
            if(witness>0)Glow(hero,250,45,52,GateInk(0x637898),.16f*witness);
            if(gold>0)Glow(Door,Ground,68,9,Gold,.26f*gold);
            if(pit>0)Glow(Door,Ground-5,92,45,Red,.2f*pit);
            if(stamp>0)Glow(Door,226,65,84,Red,.16f*stamp);
            if(transfer>0)Glow(Door,Ground,70,10,Jade,.23f*transfer);
        }
        void FurnishingLight(int x,int top,int bottom)
        {
            float left=fromLeft[x],right=fromRight[x];
            for(int y=top;y<=bottom;y++){
                int k=Index(x,y);
                Color32 c=backdrop[k];
                // Exclude the open space behind the scrolls and the dark
                // joints between drawers. Sample unlit bevels, never feedback.
                if(c.r<32 || c.r<c.b || c.g<13)continue;
                float bevel=Max(left*Clamp01((c.r-backdrop[k-1].r)/58f),
                                x==W-1?0:right*Clamp01((c.r-backdrop[k+1].r)/58f));
                float upper=Clamp01((c.r-backdrop[k+W].r)/60f);
                bool brass=c.r>68 && c.g*2>c.r && c.b*2<c.g;
                float surface=brass?.85f:c.b>55?.32f:.54f;
                float light=(.055f+.19f*upper)*(left+right)+surface*bevel;
                frame[k]=Warm(frame[k],Min(.65f,light));
            }
        }
        void CourtLight(float t)
        {
            // Evaluate the falls once per column. Both walking actors and
            // masonry sample the same world-space light before camera shake.
            for(int x=0;x<W;x++){
                fromLeft[x]=fromRight[x]=.14f+.044f*Sin(x*.08f+t*2.1f);
            }
            foreach(var f in falls){
                int mid=f.x+f.width/2;
                float power=FallPulse(t,mid)*(.35f+.051f*f.width);
                for(int x=Max(0,mid-131);x<=Min(W-1,mid+131);x++){
                    float d=1-Abs(x-mid)/132f;
                    float weight=power*d*d;
                    float side=Clamp01(.5f+(x-mid)/48f);
                    fromLeft[x]+=weight*side;
                    fromRight[x]+=weight*(1-side);
                }
            }
            for(int x=0;x<W;x++){
                float total=fromLeft[x]+fromRight[x];
                if(x>=349 && x<=435)FurnishingLight(x,249,280);
                if(x>=537)FurnishingLight(x,x>=553 && x<=599 || x>=623?178:186,280);
                int d=Min(Abs(x-202),Abs(x-486));
                float pool=total*(1-.72f*Clamp01((49-d)/18f));
                for(int y=281;y<=295;y++){
                    int k=Index(x,y);
                    Color32 c=frame[k];
                    float face=y<=286?.48f:y==287?.25f:.12f;
                    float grain=.48f+.52f*Clamp01(c.r/120f);
                    frame[k]=Warm(c,pool*face*grain);
                }
                if(d>47)continue;
                float side=x<(x<344?202:486)?fromLeft[x]:fromRight[x];
                for(int y=65;y<=280;y++){
                    int edge=y>=267?47:y>=249?42:y>=235?38:y>=160 && y<=183?34:32;
                    if(d>edge)continue;
                    int k=Index(x,y);
                    Color32 c=frame[k];
                    float facing=Clamp01(1-(edge-d)/16f);
                    float height=Clamp01(1-Abs(y-185)/125f);
                    float metal=Clamp01(c.r/135f);
                    float light=side*height*(.08f+facing*facing*(.63f+.8f*metal));
                    if(d==edge || d==edge-1)light+=side*height*.4f;
                    frame[k]=Warm(c,Min(.76f,light));
                }
            }
        }
        void Atmosphere(float t)
        {
            Ravine(t);
            CourtLight(t);
            int drift=FloorToInt(t*9);
            for(int x=0;x<W;x++){
                // Far mist is confined to the three open bays behind the columns.
                int gap=x<200?163-x:x<490?Min(x-240,450-x):x-522;
                if(gap>0){
                    int u=x-drift/3;
                    int centre=140+R(17*plume[u&511]);
                    float amount=.21f*Clamp01(gap/24f);
                    for(int j=-15;j<=15;j++){
                        float noise=plume[(u+j*2)&511]+current[((u+512)/2+j)&511];
                        Dot(x,centre+j,Haze,amount*(1-j*j/225f)*Max(0,noise-.48f));
                    }
                }
                int baseY=281-R(10*plume[(x-drift)&511]);
                for(int j=-18;j<=18;j++){
                    float noise=plume[(x-drift+j*2)&511]+current[(x/2-drift+j)&511];
                    Dot(x,baseY+j,Mist,.15f*(1-j*j/324f)*Max(0,noise-.45f));
                }
            }
            Banner(t,55);Banner(t,566);
            Lamp(t,124);Lamp(t,422);Lamp(t,609);
        }

        // Fixed 640x360 coordinates. All movements resolve to integer pixels.
        void RenderAt(float elapsedTime)
        {
            Array.Copy(backdrop,frame,frame.Length);
            float t=Beat(elapsedTime);
            Atmosphere(elapsedTime);
            // The longer execution delays the remaining blocking by two seconds.
            float story=t-2*Ease(t,18.8f,23.6f);
            float step=Ease(t,8.4f,10.4f),next=Ease(story,22,24.5f);
            int hero=R(160+step*46+next*81);
            StageLight(t,hero);
            for(int i=0;i<queue.Length;i++){
                float delay=.055f*i;
                float advance=Ease(t,8.4f+delay,10.4f)+Ease(story,22+delay,24.5f);
                int x=114+R(advance*38)-i*38;
                if(x<-30)continue;
                Shadow(x);
                Actor(queue[i],x,Ground,t,.85f,Ground,advance%1,3,phase:i*1.7f,distance:38);
            }
            Shadow(493);
            officials.Evaluate(actors,t);
            Actor(7,493,Ground,t);
            Actor(6,407,Ground-1,t,1,263,phase:.4f);

            float opening=Aperture(t);
            float power=Ease(t,14.27f,14.94f)*(1-Ease(t,20.64f,21.05f));
            float seal=Ease(t,15.06f,15.61f)*(1-Ease(t,19.93f,20.49f));
            Gate(t,opening,power);
            Sigil(t,false,seal);
            int rise=t<8.4f?Rebirth(t):0;
            if(t<21.2f)Sentence(t,step,opening);
            Sigil(t,true,seal);
            int heroRise=Summon(story,ref hero,step,next,t);
            CourtShots(t,rise);
            cinema.Compose(frame);
            if(t<1.2f)Box(0,0,W,H,Ink,1-Ease(t,0,1.2f));
            foreach(var cue in cues)if(elapsedTime>=cue.start&&elapsedTime<cue.end){
                int x=cue.x==0?hero:cue.x;
                int lift=cue.id==3?rise:cue.x==0?heroRise:0;
                int anchor=cinema.ScreenY(Ground-60-lift)-9;
                Bubble(cue.id,cue.id==0?W/2:cinema.ScreenX(x),cue.id==0?52:anchor,elapsedTime);break;
            }
            if(t>=55.45f)Box(0,0,W,H,new Color32(0,0,0,255),Ease(t,55.45f,55.94f));
            screen.SetPixels32(frame);screen.Apply(false);
        }
        static readonly (float start,float end,int id,int x)[] cues={
            (At(.5f),At(1.78f),0,320),(At(1.98f),At(4.32f),1,407),(At(4.5f),At(5.93f),2,493),(At(6.08f),At(7.47f),3,Door),
            (At(8.25f),At(9.56f),4,407),(At(11),At(13),5,493),(At(13.15f),At(15.1f),6,493),(At(15.28f),At(16.96f),7,Door),
            (At(21f),At(22.55f),8,0),(At(22.76f),At(23.95f),9,407),(At(24.15f),At(25.6f),10,0),(At(27),At(29.55f),11,493),
            (At(30.25f),At(32.05f),12,493),(At(32.25f),At(34.9f),13,0),(At(35.1f),At(36.24f),14,493),
            (At(36.48f),At(37.7f),15,0),(At(38.22f),At(41.53f),16,493),(At(41.88f),At(43.98f),17,0),
            (At(44.29f),At(46.52f),18,493),(At(46.95f),At(VerdictEnd),19,493),(At(Answer),At(53.69f),20,0),
            (At(54.19f),At(55.45f),21,407)
        };
        // The top 16 rows of each 56-row block contain Galmuri glyphs at 1:1.
        const int AtlasWidth=768;
        int Row(int id,int y)=>lettering.Length-(id*56+y+1)*AtlasWidth;
        readonly int[] widths=new int[cues.Length];
        readonly int[,] revealed=new int[cues.Length,64];
        static readonly Color32 Plum=new Color32(39,22,41,255);
        static bool Shout(int id)=>id==7 || id==10 || id==14 || id==20;
        static bool Nervous(int id)=>id==8 || id==15 || id==17;
        void Plate(int x,int y,int w,int h,int cut,Color32 color)
        {
            for(int j=0;j<h;j++){
                int d=Max(0,cut-Min(j,h-1-j));
                Box(x+d,y+j,w-2*d,1,color);
            }
        }
        void Diamond(int x,int y,int r,Color32 color)
        {
            for(int i=-r;i<=r;i++)Box(x-r+Abs(i),y+i,2*(r-Abs(i))+1,1,color);
        }
        void Bubble(int id,int x,int y,float t)
        {
            var cue=cues[id];
            float age=t-cue.start;
            float enter=1-Ease(age,0,.135f);
            int dy=R(4*enter+3*Ease(t,cue.end-.09f,cue.end));
            if(Shout(id))dy-=R(5*Pulse(age,0,.26f,.105f));
            if(Nervous(id) || (id==7 && age>.2f))x+=R(.9f*Sin(age*32));
            y=Max(48,y+dy);
            Color32 accent=cue.x==493?Gold:cue.x==407?Paper:cue.x==Door?SoulTint:Jade;
            if(id==0)accent=Gold;
            int half=widths[id]/2+20+R((Shout(id)?5:-3)*enter);
            int cx=Clamp(x,half+4,W-half-4),left=cx-half,w=2*half+1,top=y-30;
            Plate(left-2,top-4,w+4,40,6,Ink);
            Plate(left,top-3,w,36,5,Color32.Lerp(Plum,accent,.65f));
            Plate(left+1,top-2,w-2,34,4,Plum);
            for(int side=-1;side<=1;side+=2){
                int u=cx+side*(half-7);
                Box(u,top+3,1,24,Color32.Lerp(Plum,accent,.38f));
                Diamond(u,y-15,5,Plum);Diamond(u,y-15,3,accent);Diamond(u,y-15,1,Plum);
                Box(u-3,top+1,7,1,accent);Box(u-3,y-1,7,1,accent);
                if(Shout(id) && age<.27f){
                    int edge=cx+side*(half+6+R(12*age));
                    for(int k=0;k<5;k++)Box(edge+side*k,top+6-k,2,2,accent);
                    Box(edge-2,top+12,6,1,accent);
                }
            }
            if(id!=0){
                int tab=widths[id]<52?cx:left+36;
                Plate(tab-25,top-16,50,17,3,Ink);
                Plate(tab-24,top-15,48,15,2,accent);
                int n=lettering[Row(id,20)].a;
                for(int j=0;j<12;j++)for(int i=0;i<n;i++)
                    if(lettering[Row(id,j)+384+i].a!=0)Dot(tab-n/2+i,top-13+j,Ink);
                Diamond(x,y+3,5,Ink);Diamond(x,y+3,3,accent);
            }
            int count=revealed[id,Clamp(R(t*24)-CeilToInt(cue.start*24),0,63)];
            for(int j=0;j<16;j++){
                int row=Row(id,j);
                for(int i=0;i<count;i++){
                    Color32 p=lettering[row+i];
                    if(p.a!=0)Dot(cx-widths[id]/2+i,y-23+j,p.r==0?accent:Paper);
                }
            }
        }
        static readonly Color32 SoulTint=new Color32(218,183,227,255);
        const int detailRate=24000;
        static void Reflections(float[] mix,int frame,float value,float pan)
        {
            // Unequal first arrivals from the walls, followed by a softer return.
            int p=frame*2;
            if(p+2*1968+1>=mix.Length)return;
            mix[p+2*696]+=value*(.78f+.24f*pan);
            mix[p+2*1032+1]+=value*(.72f-.24f*pan);
            mix[p+2*1776]+=value*.32f;
            mix[p+2*1968+1]+=value*.29f;
        }
        void RoomReturns(float[] mix,float[] data,int rate,int channels,int asset)
        {
            for(int k=0;k<tracks.Length;k++){
                var cue=tracks[k];
                if(cue.asset!=asset)continue;
                float wet=asset==1 || asset==9?.19f:asset==4 || asset==5?.075f:.13f;
                int start=R(cue.start*detailRate);
                float filtered=0,level=0,pan=0;
                for(int i=0;i<(cue.end-cue.start)*detailRate;i++){
                    int src=(int)((long)i*rate/detailRate)*channels;
                    if(src+channels>data.Length)break;
                    if(i%120==0){
                        float t=cue.start+i/(float)detailRate;
                        level=wet*TrackGain(k,t);
                        pan=TrackPan(k,t);
                    }
                    float mono=0;
                    for(int c=0;c<channels;c++)mono+=data[src+c];
                    filtered+=.38f*(mono/channels-filtered);
                    Reflections(mix,start+i,filtered*level,pan);
                }
            }
        }
        readonly System.Collections.Generic.List<float> keyTimes=new System.Collections.Generic.List<float>();
        void MixDetails(float[] mix,float[] data,int rate,int channels,bool steps)
        {
            void Place(float at,float onset,float length,float gain,float x)
            {
                float position=Bearing(x,at);
                float pan=position*(steps?.58f:.21f);
                if(steps)gain*=1-.31f*Abs(position);
                int start=R((at-.035f)*detailRate);
                for(int i=0;i<length*detailRate;i++){
                    int src=R((onset-.035f+i/(float)detailRate)*rate)*channels;
                    if(src+channels>data.Length || start+i>=mix.Length)break;
                    float value=0;
                    for(int c=0;c<channels;c++)value+=data[src+c];
                    float t=i/(float)detailRate;
                    float sample=value/channels*gain*Pulse(t,0,length,.014f);
                    int p=(start+i)*2;
                    mix[p]+=sample*Sqrt(1-pan);
                    mix[p+1]+=sample*Sqrt(1+pan);
                    if(steps)Reflections(mix,start+i,sample*.14f,pan);
                }
            }
            if(!steps){
                for(int i=0;i<keyTimes.Count;i++){
                    float at=keyTimes[i];
                    foreach(var cue in cues)if(at>=cue.start && at<cue.end){
                        float x=cue.x==0?SoulX(Beat(at)):cue.x;
                        Place(at,.044f,.165f,i%3==0?.15f:.125f,x);
                        break;
                    }
                }
                return;
            }
            // Invert the same eased stride cycle used by Actor, at 24 Hz.
            void Walk(float start,float end,int count,float level,int from,int to)
            {
                int landed=0;
                for(int frame=CeilToInt(At(start)*24);frame<=CeilToInt(At(end)*24);frame++){
                    float t=frame/24f;
                    float phase=Ease(Beat(t),start,end);
                    if(FloorToInt(phase*count)<=landed)continue;
                    bool left=landed++%2==0;
                    Place(t,left?.773f:1.388f,.254f,level,Lerp(from,to,phase));
                }
            }
            Walk(8.4f,10.4f,6,2.25f,213,Door);
            Walk(8.4f,10.4f,4,1.35f,160,206);
            Walk(24,26.5f,6,2.35f,206,Door);
            foreach(float start in new[]{8.4f,24f}){
                float end=start<10?10.4f:26.5f;
                int first=start<10?114:152;
                Walk(start+.11f,end,3,.78f,first-76,first-38);
                Walk(start+.275f,end,3,.56f,first-190,first-152);
            }
        }

        // Ihyeon's soul. Whole pose cells share the native head, knot and hem.
        // Row art begins at x=16. No row scaling, rotations or pose blending.
        enum Feeling { Idle, Clasp, Look=18, Brace, Relax, Exhale, Plead, Reel, Flail, Stunned, Blink, Fear, Bow,
                       Tight, Squeeze, DrawIn, Loosen, Sigh, Question, Doubt, Protest, Reach }
        const int PushAway=(int)Feeling.Reach+1, ClosingHand=PushAway+1, LostGrip=ClosingHand+1;
        readonly Color32[][] acting=new Color32[LostGrip-18+1][];
        void PrepareActing()
        {
            Color32[] Pose(Feeling key,int source=0)=>Cell((int)key,source);
            Color32[] Cell(int key,int source)
            {
                var cell=new Color32[64*64];
                for(int v=0;v<64;v++)for(int u=0;u<64;u++)
                    cell[v*64+u]=Texel(source,u,v);
                acting[key-18]=cell;
                return cell;
            }
            const string inks="01237abcdeghjlmnopqr";
            int[] rgb={0x100c19,0x6f5070,0x191326,0x21182e,0xd37a60,0xf6b67f,
                0xf2e2de,0xfff9ee,0x843b32,0xffd58e,0xbb96ac,0xe0c4cb,0x997299,
                0x073640,0x08555e,0x08767b,0x09a499,0x50ddbd,0x875044,0xffe0b1};
            void Paint(Color32[] cell,int x,int y,string row){
                foreach(char p in row)cell[y*64+x++]=p=='.'?default:GateInk(rgb[inks.IndexOf(p)]);
            }
            void Body(Color32[] cell,params string[] rows){
                for(int j=0;j<rows.Length;j++){
                    Array.Clear(cell,64*(29+j),64);
                    Paint(cell,16,29+j,rows[j]);
                    // Lock the belt and right hip to the approved standing pose.
                    if(j>=9)for(int x=29;x<=39;x++)
                        cell[64*(29+j)+x]=Texel(1,x,29+j);
                }
            }
            void Shut(Color32[] cell){
                Paint(cell,29,24,"7aaaeaaa");
                Paint(cell,29,25,"a333ea33");
            }
            void Wide(Color32[] cell){
                Paint(cell,29,24,"7bc2abc2");
                Paint(cell,29,25,"acc2ecc2");
                Paint(cell,30,26,"eeeeeee");
            }
            // The condemned soul uses its own shadow, robe and cuff palette.
            // Replace the right sleeve from the shoulder to the palm in cell 15.
            var push=Cell(PushAway,15);
            int[] earth={0x100c19,0x875044,0xb56643,0x5a302d,0x503853,0x6f5070,
                         0x997299,0xbb96ac,0xe0c4cb,0xd37a60,0xf6b67f,0xffd58e};
            void Sleeve(int y,string row){
                Array.Clear(push,64*y+40,24);
                int u=40;
                foreach(char ch in row)push[64*y+u++]=ch=='.'?default:GateInk(earth["0123456789ab".IndexOf(ch)]);
            }
            for(int y=20;y<=40;y++)Sleeve(y,"");
            Sleeve(31,"00");
            Sleeve(32,"220");
            Sleeve(33,"2220");
            Sleeve(34,"22220");
            Sleeve(35,"122220");
            Sleeve(36,"1122220");
            Sleeve(37,"03122220");
            Sleeve(38,"003122220");
            Sleeve(39,".00312220");
            Sleeve(40,"..003315660");
            Sleeve(41,"....03057870");
            Sleeve(42,"......046760");
            Sleeve(43,".......0409aa0");
            Sleeve(44,".........0abb90");
            Sleeve(45,"..........9aa0");
            // The wrist remains fixed in the cuff while the fingers crumple.
            var closing=Cell(ClosingHand,17);
            var lost=Cell(LostGrip,17);
            for(int y=8;y<14;y++){
                Array.Clear(closing,64*y+40,10);
                Array.Clear(lost,64*y+40,10);
            }
            Paint(closing,43,8,".a");
            Paint(closing,42,9,"7.a.7");
            Paint(closing,41,10,"07a7aa70");
            Paint(closing,41,11,"0aaaaa0");
            Paint(closing,40,12,"007ae770");
            Paint(closing,40,13,"00q7aa0");
            Paint(lost,44,8,"a");
            Paint(lost,43,9,"07a0");
            Paint(lost,42,10,"07a7a0");
            Paint(lost,41,11,"0aa7aa0");
            Paint(lost,40,12,"007aea0");
            Paint(lost,40,13,"00q7aa0");
            var look=Pose(Feeling.Look);
            Paint(look,29,24,"bc22ec22");
            Paint(look,29,25,"achaecha");
            Paint(look,30,26,"aeeeeea");
            var brace=Pose(Feeling.Brace,1);
            Wide(brace);
            var fear=Pose(Feeling.Fear,1);
            Shut(fear);
            var bow=Pose(Feeling.Bow,1);
            Paint(bow,29,24,"7aaa7aaa");
            Paint(bow,29,25,"ab22eb22");
            Paint(bow,30,26,"ee2eee2");
            var relaxed=Pose(Feeling.Relax);
            Body(relaxed,
                "............01gh2d00",
                ".........01jghg20hg10",
                "........0jhbbhg1gcbjg0",
                ".......0jhcbbhg1hbg1hg0",
                "......0jhbbbbg1jhc1hgh0",
                "......0gbbhgj01hbg1ghhg0",
                ".....0gbbhg1jgcbg1hghhg0",
                ".....0hbhg10jcbhghb1hbh0",
                ".....0hbhg10jgggggj1hbh0",
                ".....0hbhg10jlmnnml0hbg0",
                ".....0hbhg1000opnl00ghg0",
                ".....0gbbg10j0nmljhg10j0",
                ".....0jhhgj010mn0jbbhj00",
                "......011100apo0ghbbbg0",
                "......07ea0j00nn0hcbbbg0",
                ".......0a70ghjnm1hcbbbh0");
            var exhale=Pose(Feeling.Exhale);
            Array.Copy(relaxed,exhale,4096);
            Shut(exhale);
            var plead=Pose(Feeling.Plead);
            Body(plead,
                "............01gh2d00",
                ".........01jghg20hg10",
                "........0jhbbhg1gcbjg0",
                ".......0jhcbbhg1hbg1hg0....07a0",
                "......0jhbbbbg1jhc1ghhg0.07aee0",
                ".....0gbbhgjg01hbg1ghbbh0aea70",
                "....0gbbhg11jgcbg1h0ghbbhg10",
                "....0hbhg1jjjcbhghb10ghhhg0",
                "....0ghccbhgj0gggggj00jgg0",
                ".....0hcccbh10lmnnml0.000",
                ".....0gbhhgj000opnl00",
                ".....01gg1jggj0nmljhg10",
                "......01j1jjqe0mn0jbbhj0",
                "..........01qapo0ghbbbg0");
            var reel=Pose(Feeling.Reel);
            Body(reel,
                "............01gh2d00......07a0",
                ".........01jghg20hg10....07ee0",
                "........0jhbbhg1gcbjg0..0hha0",
                "......01ghcbbhg1hbg1hb00hbh0",
                "....01ghhbbbg1jhc1ghhbbbhg0",
                "..01ghbbbhgj01hbg1hgghhhj0",
                "01ghbbbhgj1jgcbg1hb101j10",
                "0hhhgj110.jjcbhghbb10.00",
                "0ggj10..00jgggggggj0",
                "0700.....01gjjlmnnml0",
                "0ea0.....01g00opnl00",
                ".07.......01j0nmljhg10",
                "...........010mn0jbbhj0",
                "..........01japo0ghbbbg0");
            Wide(reel);
            var flail=Pose(Feeling.Flail);
            Body(flail,
                "..0gg0......01gh2d00",
                "...0bh0..01jghg20hg10",
                "...0hbg00jhbbhg1gcbjg0",
                "....0hbbhcbbhg1hbg1hbg0",
                "....0ghbbbbbg1jhc1ghbhg0",
                ".....0ghhhgj01hbg1hghbbhg10",
                "......01gg1jgcbg1hgj1ghhbbhg0",
                ".......000jjcbhghbb10.01ghbbh0",
                ".........0jgggggggj0....011107a0",
                ".........01gjjlmnnml0.......0ae0",
                ".........01g00opnl00.........00",
                "..........01j0nmljhg10",
                "...........010mn0jbbhj0",
                "..........01japo0ghbbbg0");
            Paint(flail,18,26,"7.70");Paint(flail,17,27,"0aea0");Paint(flail,18,28,"0aa0");
            Wide(flail);
            foreach(var cell in new[]{reel,flail}){
                Paint(cell,25,37,"0jgg");
                Paint(cell,25,38,"01jl");
                Paint(cell,25,39,"01gg");
                Paint(cell,25,40,"0jhg");
                Paint(cell,25,41,"0ghb");
                Paint(cell,26,42,"0jh");
            }
            var shocked=Pose(Feeling.Stunned);
            Array.Copy(plead,shocked,4096);Wide(shocked);
            var blink=Pose(Feeling.Blink);Shut(blink);

            // Replace complete sleeve contours down to the sash. The core,
            // foot contacts and hem stay on the same 64x64 source grid.
            Color32[] Variant(Feeling key,Color32[] basis,params string[] rows){
                var cell=Pose(key);
                Array.Copy(basis,cell,cell.Length);
                for(int j=0;j<rows.Length;j++){
                    Array.Clear(cell,64*(30+j),64);
                    Paint(cell,16,30+j,rows[j]);
                }
                return cell;
            }
            var tight=Variant(Feeling.Tight,bow,
                ".........01jg07ae00a70",
                "........0jhbg0are0are0",
                ".......0jhc0jgaa70ha70",
                "......0jhb0jbch10jcbhg0",
                ".....0gb0jhbbhj0jbcchg0",
                "....0gb0gbcbhg0h0hbhgj0",
                "....0h0jhbhgj0gg01ggj0",
                "....001ggj1010gg00110");
            Shut(Variant(Feeling.Squeeze,tight));
            var draw=Variant(Feeling.DrawIn,brace,
                ".........01jghg20hg10",
                "........0jhbbhg1gcbjg0",
                ".......0jhcbbhg107ae00a70",
                "......0jhbbbbg10arre0are0",
                ".....0gbbhgj01jgaa70jha70",
                "....0gbbhg10jbbch10jcbhg0",
                "....0hbhg0jhcbbhj0hbhgj0",
                "....0ghg0gbcbhgj001ggj0",
                ".....01jhbhgj0jlmnnml0",
                ".....01ggj1000opnl00",
                "......000jgpol0jhg0");
            var loose=Variant(Feeling.Loosen,relaxed,
                ".........01jghg20hg10",
                "........0jhbbhg1gcbjg0",
                ".......0jhcbbhg1hbg1hg0",
                "......0jhbbbbg1jhc1hgh0",
                ".....0gbbhgj01hbg1ghhhg0",
                "....0gbbhg11jgcbg1hghbbg0",
                "....0hbhg1jjjcbhghb10ghg0",
                "....0ghccbhg0jgggggj00110",
                ".....0hcccbh10jlmnnml0ae0",
                ".....0gbhhgj000opnl00.070",
                ".....01gg1jggj0nmljhg10",
                "......01j1jjqe0mn0jbbhj0",
                "..........01qapo0ghbbbg0",
                "..........0j00nn0hcbbbg0",
                ".........0gghjnm1hcbbbh0");
            Shut(Variant(Feeling.Sigh,loose));
            var question=Variant(Feeling.Question,draw,
                ".........01jghg20hg10",
                "........0jhbbhg1gcbjg0",
                ".......0jhcbbhg107ae0g0",
                "......0jhbbbbg10arre0hg0",
                ".....0gbbhgj01jgaa70bhg0",
                "....0gbbhg10jbbch10hbhg0",
                "....0hbhg0jhcbbhj0b1hbg0",
                "....0ghg0gbcbhgj0ggj1gg0",
                ".....01jhbhgj0jlmnnml0a0",
                ".....01ggj1000opnl00.070");
            Paint(question,31,27,"ee2ea");
            Shut(Variant(Feeling.Doubt,question));
            var protest=Variant(Feeling.Protest,question,
                ".........01jghg20hg10",
                "........0jhbbhg1gcbjg0.....07a0",
                ".......0jhcbbhg1hbg1hg0...07ee0",
                "......0jhbbbbg1jhc1ghhg0.0aea0",
                ".....0gbbhgj01hbg1hghbbh0hha0",
                "....0gbbhg11jgcbg1h0ghbbbhg0",
                "....0hbhg1jjjcbhghb10ghhhg0",
                "....0ghccbhgj0gggggj001110",
                ".....0hcccbh10jlmnnml0",
                ".....0gbhhgj000opnl00",
                ".....01gg1jggj0nmljhg10",
                "......01j1jjqe0mn0jbbhj0",
                "..........01qapo0ghbbbg0");
            var reach=Variant(Feeling.Reach,protest,
                ".........01jghg20hg10..........07a",
                "........0jhbbhg1gcbjgh111100..0ae70",
                ".......0jhcbbhg1hbg1hhbbbhhg00aeea0",
                "......0jhbbbbg1jhc1ghbbbbbbbhha770",
                ".....0gbbhgj01hbg1hghhhhhhhhg100",
                "....0gbbhg11jgcbg1h011jjjj110",
                "....0hbhg1jjjcbhghb1..0000",
                "....0ghccbhgj0gggggj0");
            Paint(reach,31,27,"e22ea");
        }
        // Keep glyph timing independent of the audio tracks.
        void PrepareDialogue()
        {
            PrepareListener();
            PrepareActing();
            keyTimes.Clear();
            foreach(var cue in cues){
                int id=cue.id,adv=Row(id,18),pause=Row(id,19);
                int length=0,units=0;
                widths[id]=0;
                while(length<64 && lettering[adv+length].a!=0){
                    units+=lettering[pause+length].a;
                    widths[id]+=lettering[adv+length].a;
                    length++;
                }
                if(length==0)throw new InvalidOperationException("Rebuild the conscription lettering atlas.");
                int frames=FloorToInt((cue.end-cue.start)*24);
                // Reserve a readable hold after the last glyph, even for quick replies.
                int hold=id==19?48:Clamp(18+length/2,20,34);
                float speed=Min(Shout(id) ? .93f:cue.x==493?1.17f:1.02f,Max(1,frames-1-hold)/(float)units);
                int weight=0,visible=0,lastKey=-3;
                for(int i=0;i<length;i++){
                    int kind=lettering[pause+i].a;
                    int at=id==0?0:1+R(weight*speed);
                    visible+=lettering[adv+i].a;
                    for(int f=at;f<64;f++)revealed[id,f]=visible;
                    if(id!=0 && kind==2 && at-lastKey>=3){
                        keyTimes.Add((CeilToInt(cue.start*24)+at)/24f);
                        lastKey=at;
                    }
                    weight+=kind;
                }
            }
        }
    }
}
