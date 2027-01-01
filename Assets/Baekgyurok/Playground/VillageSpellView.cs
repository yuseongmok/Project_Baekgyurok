using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class TrainingPlayground
    {
        enum Art { Wind, Fire, Volt, End, Pulse, Blade, Stone, Ring, Bolt, Sun, Inferno, Flare, Discharge, InfernoRear, InfernoVeil, SealHit, SealWave, SealAsh, SealVoid, SealContact, SealHeart, SealMantle, SealCinders, SealFar, SealWrap, SealDust }
        readonly Sprite[,] spellFrames=new Sprite[(int)Art.SealDust+1,36];
        internal static float VortexHitAge(SpellCast cast)
        {
            var rule=SpellSystem.Reaction(ResonanceId.FireVortex);
            return cast.ended?cast.age:Max(0,cast.age-rule.duration*cast.pulses/rule.hits);
        }
        // Six blades and their delayed wakes plus four light/ground layers.
        const int SpellLayers=36; // Ignition spiral, hot core, outer bands and debris can overlap.
        readonly MeshRenderer[] sealShell=new MeshRenderer[2];
        readonly MeshRenderer[] windShell=new MeshRenderer[2];
        Material sealMaterial;
        MaterialPropertyBlock sealProperties;

        void LoadSealShell()
        {
            if(sealMaterial)return;
            var mesh=Resources.Load<Mesh>("SealHelix");
            var shader=Resources.Load<Shader>("SealBrush");
            var jet=Resources.Load<Texture2D>("SealJet");
            if(!mesh || !shader || !shader.isSupported || !jet)return;
            sealMaterial=new Material(shader){mainTexture=jet};
            sealProperties=new MaterialPropertyBlock();
            CreateShell(sealShell,mesh,"Yeonok");
            CreateShell(windShell,mesh,"Vortex");
        }

        void CreateShell(MeshRenderer[] shell,Mesh mesh,string label)
        {
            for(int i=0;i<shell.Length;i++)
            {
                var part=new GameObject(label+(i==0?" rear":" front"));
                part.transform.SetParent(runtimeRoot,false);
                part.AddComponent<MeshFilter>().sharedMesh=mesh;
                var view=shell[i]=part.AddComponent<MeshRenderer>();
                view.enabled=false;
                view.sharedMaterial=sealMaterial;
                view.sortingOrder=i==0?-1:4;
                view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                view.receiveShadows=false;
            }
        }

        void HideSealShell()
        {
            foreach(var part in sealShell)if(part)part.enabled=false;
            foreach(var part in windShell)if(part)part.enabled=false;
        }

        void ShowSealShell(SpriteRenderer wrap,float age,float alpha,bool wind=false,float nearGain=1)
        {
            // Match the approved mesh to the expanding sprite at 32 PPU.
            var scale=wrap.transform.localScale;
            float sx=scale.x/2.1632f,sy=scale.y/1.9136f;
            var origin=wrap.transform.position-Vector3.up*(127.15f*sy/32);
            var shell=wind?windShell:sealShell;
            var rotation=Quaternion.Euler(-8,0,0)*Quaternion.Euler(0,-age*(wind?345:290),0);
            float ignition=wind && fight.joint.step==JointStep.Burn?InverseLerp(0,.35f,fight.joint.age):0;
            sealProperties.SetFloat("_Ignition",ignition);
            sealProperties.SetFloat("_Wind",wind?1:0);
            sealProperties.SetFloat("_Frame",Floor(Repeat(age*22.5f,36)));
            // Each half keeps its own opacity while sharing rotation and texture phase.
            for(int i=0;i<shell.Length;i++)
            {
                var part=shell[i];
                part.sortingOrder=i==0?-1:wind && wrap.sortingOrder<0?-1:4;
                part.gameObject.layer=wrap.gameObject.layer;
                part.sortingLayerID=wrap.sortingLayerID;
                part.transform.SetPositionAndRotation(origin,rotation);
                part.transform.localScale=new Vector3(sx,sy,sx)/32;
                sealProperties.SetFloat("_Alpha",i==0?alpha:alpha*nearGain);
                sealProperties.SetFloat("_FrontShade",i==1 && !wind && fight.joint.step==JointStep.Burn
                    ?SealSilhouette(fight.joint.age):0);
                sealProperties.SetFloat("_Side",i==0?1:-1);
                part.SetPropertyBlock(sealProperties);
                part.enabled=true;
            }
        }

        // The authority's five-second Burn clock includes the still beat before Finish.
        internal const float SealTime=4.76f;
        internal static float SealSilhouette(float age)=>
            SmoothStep(0,1,InverseLerp(SealTime-.53f,SealTime-.30f,age));
        internal const int SealHeight=56;
        internal const float SealBreakDelay=.067f;
        internal static float Gather(float age)=>SmoothStep(0,1,InverseLerp(4.06f,SealTime,age));
        internal float FinaleBedGain=>fight.joint.step==JointStep.Burn?
            1-SmoothStep(0,1,InverseLerp(4.38f,SealTime,fight.joint.age)):
            fight.joint.step==JointStep.Finish?0:1;
        internal float VillageReturnAge=>fight.joint.step==JointStep.Finish?Max(0,fight.endTime-.68f):0;

        static float ResonanceKick(SpellCast cast)
        {
            if(cast.reaction==ResonanceId.None || cast.age>=.23f)return 0;
            float strength=cast.reaction==ResonanceId.FireVortex && !cast.ended?3:5;
            return strength*Cos(cast.age*87)*Pow(1-cast.age/.23f,2);
        }

        readonly Sprite[] prayerGust=new Sprite[14];
        Texture2D prayerWindSheet;

        void LoadSpells()
        {
            LoadSealShell();
            var gust=Data.CombatAssets.Load().Wind;
            if(gust)
            {
                prayerWindSheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
                if(prayerWindSheet.LoadImage(gust.bytes))
                {
                    prayerWindSheet.filterMode=FilterMode.Point;
                    for(int i=0;i<prayerGust.Length;i++)
                        prayerGust[i]=Sprite.Create(prayerWindSheet,new Rect(i%7*84,(1-i/7)*64,84,64),
                            Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
                }
            }
            for(int i=0;i<spellFrames.GetLength(0);i++)
            {
                var tex=Resources.Load<Texture2D>("Spell"+(Art)i);
                int w=tex.width/6,h=tex.height/6;
                for(int j=0;j<36;j++)
                    spellFrames[i,j]=Sprite.Create(tex,new Rect(j%6*w,(5-j/6)*h,w,h),
                        Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            }
            LoadStormDepth();
        }

        internal static float ShockEnergy(float t)
        {
            float fall=ShockDrop+KneeContact;
            float fade=1-SmoothStep(0,1,InverseLerp(.32f,fall+.82f,t));
            float flicker=.78f+.22f*Cos((t-.24f)*PI/.12f);
            return fade*flicker;
        }

        void ShowSpells()
        {
            HideSealShell();
            HideStormDepth();
            foreach(var fx in spells)fx.enabled=false;
            if((!training.showWake || fight.result!=0) && fight.joint.step==JointStep.None)return;
            var first=fight.firstSpell;
            if(fight.joint.step==JointStep.Finish)first.age=fight.endTime;
            if(fight.joint.step==JointStep.Finish || fight.joint.step==JointStep.Burn)
                first.x=fight.x;
            ShowCast(first,0);
            var second=fight.secondSpell;
            if(fight.joint.step==JointStep.Blade)
                second.age=fight.joint.age;
            ShowCast(second,SpellLayers);
        }

        void ShowCast(SpellCast c,int slot)
        {
            bool finale=c.reaction==ResonanceId.FireVortex && fight.joint.step==JointStep.Finish;
            if(c.serial==0 || (c.ended && c.age>(finale?5.6f:.85f) && !(c.reaction==ResonanceId.StormBlades &&
                (fight.joint.step==JointStep.Lightning || fight.joint.step==JointStep.Stunned))))return;
            float t=c.age;
            const float blastDelay=SealBreakDelay;
            float expansion=0;
            const float core=SealHeight/32f;
            float opacity=c.reaction==ResonanceId.None?ViewOpacity(c.owner):1;
            void Layer(Art art,float frame,float x,float y,float scale,float alpha,int order,float angle=0,float width=1,float height=1)
            {
                if(alpha<=0)return;
                if(expansion>0)
                {
                    float spread=1+.56f*expansion;
                    x*=spread;
                    width*=spread;
                    y*=1+.10f*expansion;
                    height*=1+.10f*expansion;
                }
                var fx=spells[slot++];
                fx.enabled=true;
                fx.sprite=spellFrames[(int)art,Clamp(FloorToInt(frame),0,35)];
                fx.sortingOrder=order;
                fx.transform.SetPositionAndRotation(new Vector3(Round((c.x+x)*32)/32,Floor+Round(y*32)/32,0),
                    Quaternion.Euler(0,0,angle));
                fx.transform.localScale=new Vector3(width*scale,height*scale,1);
                fx.color=new Color(1,1,1,alpha*opacity);
            }
            if(c.reaction==ResonanceId.StormBlades)
            {
                bool lesson=fight.joint.step==JointStep.Lightning || fight.joint.step==JointStep.Stunned;
                if(lesson)
                {
                    float elapsed=fight.joint.age;
                    bool down=fight.joint.step==JointStep.Stunned;
                    float shock=down?elapsed+ShockDrop:elapsed;
                    float energy=ShockEnergy(shock);
                    float drop=SmoothStep(0,1,InverseLerp(.72f,ShockDrop+KneeContact+.14f,shock));
                    float x=fight.x-c.x;
                    float y=Lerp(2.06f,.54f,drop);
                    Layer(Art.Volt,Repeat(shock*33,36),x,y,1.42f,.52f*energy,-1);
                    // Short staggered forks follow the recoil, discharging at knee contact.
                    for(int i=0;i<3;i++)
                    {
                        float phase=Repeat(shock*3.3f-i*.28f,1);
                        float side=i==1?-fight.dir:fight.dir;
                        float reach=(.44f+.24f*phase)*(1-.31f*drop);
                        float height=Lerp(y+.22f-.28f*drop,.16f,(i+phase)/3);
                        Layer(Art.Discharge,5+phase*22,x+side*reach,height,
                            (1.06f-.48f*drop),Sin(phase*PI)*energy,6,-side*(53-32*drop),1,.72f);
                    }
                    float ground=InverseLerp(KneeContact,KneeContact+.36f,elapsed);
                    if(down && ground>0 && ground<1)
                        Layer(Art.Discharge,4+ground*25,x,.13f,1.22f,.6f*(1-ground),5,0,1.28f,.34f);
                    if(down || t>=.85f)return;
                }
                // Lightning lands behind the fighters, the six edges cross in front.
                ElectricOrbits(c.x,1.2f,t,1-Pow(1-Clamp01(t/.42f),3),
                    opacity*(1-SmoothStep(0,1,t/.51f)),true);
                Layer(Art.Bolt,10+t*32,0,4.68f,1.48f,Clamp01((.78f-t)*3),4);
                Layer(Art.Pulse,t*42,0,1.65f,1.2f,.98f,5);
                Layer(Art.Sun,7+t*48,0,1.2f,1.78f,Clamp01((.36f-t)*4),6);
                Layer(Art.Volt,t*55%36,0,1.2f,2,Clamp01(1-t*2.4f),7);
                int rays=SpellSystem.Reaction(c.reaction).rays;
                for(int j=0;j<rays;j++)
                {
                    var direction=SpellSystem.Ray(j,rays);
                    for(int echo=1;echo>=0;echo--)
                    {
                        float age=t-echo*.0625f;
                        if(age<0 || age>=.53f)continue;
                        float travel=SpellSystem.RayLength*(1-Pow(1-Clamp01(age/.34f),3));
                        Vector2 p=direction*Max(0,travel-1.55f);
                        Layer(Art.Blade,10+age*32,p.x,1.2f+p.y,echo==0?1.55f:1.18f,
                            Clamp01((.53f-age)*6)*(echo==0?1:.48f),echo==0?7:5,j*360f/rays);
                        if(echo==0 && stormParts!=null)
                        {
                            var blade=spells[slot-1];
                            StormEdge(j,blade,age);
                            blade.enabled=false;
                        }
                    }
                }
                return;
            }
            bool fire=c.reaction==ResonanceId.FireVortex;
            // Read the replicated pulse counter, including the last pulse when age resets.
            if(fire && c.pulses>0)
            {
                var rule=SpellSystem.Reaction(c.reaction);
                float hit=VortexHitAge(c);
                // Leave the final compression silent after the ninth pulse.
                float burstTime=fight.joint.step==JointStep.Burn && c.pulses==rule.hits-1 ? .25f : .39f;
                if(hit<burstTime && Abs(fight.x-c.x)<=SpellSystem.Rule(c.id).radius*rule.radiusScale)
                {
                    float side=(c.pulses%2==0?1:-1)*c.direction;
                    float u=hit/burstTime;
                    float target=fight.x-c.x;
                    if(hit<.22f)
                    {
                        float sizeHit=c.ended?1.72f:1.14f;
                        float level=finale?.62f:fight.joint.step==JointStep.Burn && t>2.32f?.94f:1.56f;
                        Layer(Art.SealContact,hit*160,target+side*(.75f*sizeHit-.28f),
                            level,sizeHit,(1-SmoothStep(0,1,hit/.22f))*
                            (fight.joint.step==JointStep.Burn?1-.7f*VillageRite.LastStrain(fight.joint.age):1),9,width:side);
                    }
                    float burstAlpha=1-SmoothStep(0,1,InverseLerp(.28f,1,u));
                    if(c.ended || fight.joint.step!=JointStep.Burn)
                    {
                        float scale=c.ended?1.86f:1.42f+.09f*(c.pulses%3);
                        float offset=c.ended?0:side*(.58f+.79f*SmoothStep(0,1,u*3));
                        if(!finale || hit>=blastDelay)
                        {
                            if(finale)u=(hit-blastDelay)/(burstTime-blastDelay);
                            Layer(Art.SealHit,2+u*33,target+offset,(finale?core:1.52f)+1.02f*scale,
                                scale,burstAlpha,7,width:side);
                        }
                    }
                    else
                    {
                        // The large lobes pass behind the resisting silhouette (order 0).
                        bool clash=c.pulses>=7;
                        float radius=clash?1.16f:c.pulses<=3?1.23f+.13f*c.pulses:1.27f;
                        float spread=SmoothStep(0,1,u*2.6f);
                        float x=target+side*(clash?1.85f-1.56f*spread:.38f+1.15f*spread);
                        Layer(Art.SealHit,2+u*33,x,1.37f+radius,radius,burstAlpha,-1,width:side);
                        if(c.pulses>=4 && !clash && hit>.095f)
                        {
                            float echo=(hit-.095f)/.295f;
                            Layer(Art.SealHit,2+echo*33,target-side*(.61f+1.35f*SmoothStep(0,1,echo*2)),
                                2.45f,1.13f,1-SmoothStep(0,1,echo),-1,width:-side);
                        }
                        if(clash)
                        {
                            Layer(Art.SealVoid,3+u*32,target-side*(1.2f-.98f*spread),3.27f,
                                1.58f,burstAlpha,-1,width:-side,height:.79f);
                            Layer(Art.Pulse,4+u*29,target,1.26f,.79f,Sin(PI*u)*.76f,5,width:1.55f,height:.5f);
                        }
                        Layer(Art.SealHit,4+u*32,target+side*1.29f,1.15f,.58f,
                            .68f*Clamp01(1-u*2.7f),5,width:side);
                    }
                }
            }
            if(finale)
            {
                // Let the finishing white silhouette read before the opaque plume.
                t-=blastDelay;
                // Carry the full plume through the impact flash, then vent it outwards.
                if(t<.48f)
                {
                    float age=5+c.age;
                    float open=SmoothStep(0,1,Clamp01(t/.48f));
                    float flame=.63f*(1-SmoothStep(0,1,Clamp01(t/.18f)));
                    Layer(Art.SealHeart,Repeat(age*27,36),0,4.37f,1.664f,flame,2,0,1.54f,1.265f);
                    Layer(Art.SealMantle,Repeat(age*18,36),0,4.37f,1.664f,flame,3,0,2.03f+open,1.265f);
                    Layer(Art.SealDust,Repeat(age*18,36),0,4.37f,1.664f,1-open,7,0,3.53f+open,1.265f);
                    Layer(Art.SealDust,Repeat(age*18+17,36),0,4.25f,1.664f,1-open,7,0,-2.1f-open,1.265f);
                }
                if(t<0)return;
                if(t<.55f)
                {
                    float waveScale=2+1.55f*SmoothStep(0,1,t/.39f);
                    Layer(Art.SealWave,t*68,0,core+26*waveScale/32,waveScale,.38f,7);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        float u=t/.55f;
                        float reach=1-Pow(1-u,4);
                        Layer(Art.SealVoid,2+u*33,sign*reach*4.65f,3.58f,2.26f,
                            1-SmoothStep(0,1,u),8,width:sign*1.65f,height:.91f);
                        if(t>.06f)
                            Layer(Art.SealHit,2+(t-.06f)*67,sign*reach*2.54f,2.67f,1.28f,
                                1-SmoothStep(0,1,u),6,width:sign*1.33f);
                    }
                }
                float ash=SmoothStep(0,1,(t-.26f)/.74f)*(1-SmoothStep(0,1,(t-3.8f)/1.8f));
                Layer(Art.SealAsh,(t-.26f)*6.7f,-c.x,3.12f,2,ash,1);
                Layer(Art.SealAsh,(t-.26f)*6.7f,0,2.48f,1.46f,ash*.88f,5,width:-1);
                if(t<.85f)
                {
                    float wave=1-Pow(1-Clamp01(t/.46f),3);
                    Layer(Art.Ring,7+t*33,0,.62f,.78f+wave*.55f,Clamp01((.85f-t)*3),4,0,1.4f);
                    Layer(Art.End,6+t*34,0,3.8f,1.36f,1,6,0,1.85f+.32f*wave);
                    if(t<.29f)Layer(Art.Sun,7+t*48,0,core,1+wave,.88f*(1-t/.29f),7);
                    if(t<.55f)
                    {
                        Layer(Art.Pulse,4+t*52,0,core,.58f+wave,1,8,0,1.95f,.9f);
                        spells[slot-1].color=new Color(.72f,.23f,1,1-t/.55f);
                    }
                }
                if(t>=1.65f)return;
                for(int i=0;i<8;i++)
                {
                    float u=Clamp01((t-i*.034f)/1.4f);
                    float side=(i%2==0?-1:1)*(.9f+.39f*i);
                    Layer(Art.Flare,18+u*17,side*(1-Pow(1-u,4)),core+u*(i%3+1)*.7f,
                        .18f*(1-u),Sin(PI*u)*.78f,4);
                }
                return;
            }
            if(c.ended && c.id!=SpellId.Thunderstone)
            {
                if(fire)
                {
                    Layer(Art.Ring,7+t*33,0,.88f,.95f,Clamp01((.85f-t)*3),4,0,1.28f);
                    Layer(Art.End,6+t*34,0,3.8f,1.16f,1,6,0,1.65f);
                    if(t<.4f)Layer(Art.Fire,4+t*40,0,1.65f,.85f,1-t/.4f,5);
                }
                return;
            }
            float fade=Clamp01(t*7);
            if(c.id==SpellId.Thunderstone)
            {
                // Pulses hit on whole seconds. Keep the last discharge visible after expiry.
                const float center=1.09f;
                float phase=c.ended?t:Repeat(t,1);
                float age=phase>.78f?phase-1:phase;
                float release=c.ended?Clamp01(1-t/.24f):fade;
                if(!c.ended && (fight.joint.step==JointStep.Blade || fight.joint.step==JointStep.Cut))
                    release=SmoothStep(0,1,InverseLerp(.06f,PalmOpen,t));
                float charge=SmoothStep(0,1,Clamp01((phase-.56f)/.41f));
                float flash=t<.48f && !c.ended?0:Clamp01(1-Abs(age)/.19f);
                Layer(Art.Volt,t*23%36,0,center,1.36f,release*(.52f+.27f*charge),4);
                Layer(Art.Stone,t*21%36,0,center,1.55f,release,6);
                ElectricOrbits(c.x,center,fight.time,Max(charge,flash),release*opacity*(.76f+.24f*flash),false);
                if(!c.ended || t<.24f)
                {
                    Layer(Art.Pulse,Repeat(phase+.31f,1)*36,0,1.14f,.74f,
                        phase>.69f || c.ended || t>=1 && phase<.29f?.68f:0,3);
                    for(int j=0;j<8;j++)
                    {
                        float delay=(j%3)*.018f;
                        float arcTime=age+.075f-delay;
                        float spark=Clamp01(1-Abs(arcTime-.09f)/.15f);
                        if(!c.ended && t<.55f)spark=0;
                        float idle=!c.ended && (j+FloorToInt(t*9))%4==0?.48f:0;
                        float strength=Max(idle,spark);
                        if(strength<=0)continue;
                        float angle=j*45+9*Sin(j*13+FloorToInt(t*12));
                        float length=1.3f*Lerp(.42f,1,SmoothStep(0,1,arcTime/.065f))*strength;
                        if(Sin(angle*Deg2Rad)<-.8f)length*=.68f;
                        Vector2 tip=new Vector2(Cos(angle*Deg2Rad),Sin(angle*Deg2Rad))*(.75f*length);
                        Layer(Art.Discharge,(FloorToInt(t*30)+j*7)%36,tip.x,center+tip.y,
                            1,Sqrt(strength)*(c.ended?1:fade),j%2==0?5:-1,angle,length);
                    }
                    Layer(Art.Sun,10+phase*36,0,center,.69f,flash*.62f,5);
                }
                return;
            }
            // Both forms sample the same spiral without restarting it on resonance.
            float spin=Repeat(fight.time*30,36);
            if(fight.joint.step==JointStep.Flame)
                spin=Repeat((fight.time-fight.joint.age*.78f)*30,36);
            const float width=1.3f;
            const float growth=1.3f;
            const float heightScale=1.15f;
            // Reconstruct from the replicated lesson clock, including late snapshots.
            var joint=fight.joint;
            bool contact=joint.step==JointStep.Impact;
            bool merging=fire && (contact || joint.step==JointStep.Burn && joint.age<.76f);
            int dir=joint.facing;
            if(joint.step==JointStep.Rush || contact)
            {
                float pull=contact?1:SmoothStep(0,1,state[1].combat.clock/.19f);
                var point=PixelFireTrail.RushTip(state[1].combat.frame);
                float tip=(state[1].x-c.x)*dir+point.x/32f;
                float rider=state[1].x-c.x;
                float strike=contact?1:SmoothStep(0,1,InverseLerp(.08f,.19f,state[1].combat.clock));
                // Leave the face and forward grip clear as wind streams toward the spear.
                for(int i=0;i<3;i++)
                {
                    float u=Clamp01(pull*1.25f-i*.12f);
                    if(u<=0 || u>=1)continue;
                    Layer(Art.Wind,0,dir*Lerp(-.65f,tip,u),.91f+.38f*(i-1)*(1-u),.74f,
                        Sin(PI*u)*.86f,2,0,-dir*1.4f,.43f);
                    spells[slot-1].sprite=prayerGust[FloorToInt(u*13)];
                }
                if(!contact)
                {
                    Layer(Art.Pulse,5+strike*17,rider-dir*.48f,.22f,.75f,strike*.92f,-1,0,dir*1.4f,.51f);
                    Layer(Art.Sun,7+pull*9,dir*tip,point.y/32f,.31f,pull*.83f,6,0,1.52f,.64f);
                }
                for(int i=0;i<5;i++)
                {
                    float u=Clamp01(strike*1.5f-i*.14f);
                    Layer(Art.Flare,5+u*20,dir*Lerp(tip,-1.04f,u),
                        Lerp(point.y/32f,.98f,u)+.22f*Sin(PI*u)+.08f*Sin(i*4),.34f,
                        strike*.76f*(1-u),6,-dir*68,1,1.65f);
                }
            }
            // Both halves use the replicated clock, even while waiting for the partner's input.
            void Wind(float sizeWind,float visibility,int order)
            {
                if(visibility<=0)return;
                Layer(Art.Wind,spin,0,1.66f*heightScale*sizeWind,.8f*sizeWind,
                    visibility*(sealMaterial?.78f:1),order,0,width,heightScale);
                if(sealMaterial)ShowSealShell(spells[slot-1],fight.time,visibility*opacity,true);
            }
            if(!fire)
            {
                if(joint.step==JointStep.Travel && joint.age<LaneCutIn)
                {
                    float age=joint.age;
                    float hand=state[0].x-c.x+.13f*dir;
                    float pull=SmoothStep(0,1,age/.32f);
                    float lift=SmoothStep(0,1,InverseLerp(.36f,.62f,age));
                    float crest=Sin(PI*InverseLerp(.46f,.96f,age));
                    // PVFX crescents converge on the existing prayer cel, then fan out.
                    for(int i=0;i<8;i++)
                    {
                        bool inhale=i<2;
                        float u=inhale?age/.32f:(age-.32f-(i-2)/2*.048f)/.49f;
                        if(u<=0 || u>=1)continue;
                        float side=i%2==0?-1:1;
                        float reach=inhale?1.26f*(1-pull):(.68f+i*.47f)*(1-Pow(1-u,3));
                        float center=inhale?hand:Lerp(hand,0,u);
                        float rise=inhale?.82f+.12f*Sin(PI*u):i<4?.28f:.8f+u*(i-3)*.69f;
                        float gustSize=inhale?.67f:.65f+u*.69f;
                        Layer(Art.Wind,0,center+side*reach,rise,gustSize,Sin(PI*u)*.94f,i<4?4:-1,
                            inhale?side*18:side*(i<4?0:26),inhale?-side:side,i<4?.49f:1);
                        var crescent=spells[slot-1];
                        crescent.sprite=prayerGust[FloorToInt(u*13)];
                        crescent.color*=new Color(.62f,1,.86f,1);
                    }
                    float wave=InverseLerp(.34f,.97f,age);
                    if(wave>0 && wave<1)
                        Layer(Art.Wind,spin,0,.17f,1,Sin(PI*wave)*.68f,3,0,.48f+3.5f*wave,.075f);
                    float snap=Clamp01(1-Abs(age-.34f)/.1f);
                    if(snap>0)Layer(Art.Wind,spin,hand,.81f,.25f,snap,8,0,1.65f,.33f);
                    if(snap>0)Layer(Art.Wind,spin,hand,.81f,.18f,snap,8,90,1,.36f);
                    fade=SmoothStep(0,1,InverseLerp(.35f,.45f,age));
                    Wind(growth*(.16f+.84f*lift+.035f*crest),fade*.85f,-1);
                    return;
                }
                if(joint.step==JointStep.None)
                    fade*=SmoothStep(0,1,(SpellSystem.Rule(c.id).duration-t)/.23f);
                bool closeUp=joint.step==JointStep.Travel && joint.age>=LaneCutIn && joint.age<LaneCutOut;
                Wind(growth,fade*.85f,closeUp?-1:3);
                return;
            }
            float burn=contact?0:joint.age;
            float ignite=merging?SmoothStep(0,1,InverseLerp(.02f,.22f,burn)):1;
            float size=growth*Lerp(1,1.6f,merging?SmoothStep(0,1,(burn-.1f)/.2f):SmoothStep(0,1,t/.14f));
            if(merging)
            {
                Wind(size,(1-ignite)*.87f,3);
                float flash=contact?joint.age/.13f:1+burn*7;
                Layer(Art.Sun,6+flash*6,-dir*1.04f,.98f,.48f,Clamp01(2-flash),6);
                if(flash<2)
                {
                    Layer(Art.SealWave,flash*13,-dir*1.04f,.98f,.09f+.21f*flash,Clamp01(1-flash*.64f),7,0,1,.65f);
                    Layer(Art.Sun,7+flash*7,-dir*1.04f,.98f,.55f,Clamp01(1-flash*.5f),7,0,2.34f,.36f);
                }
                // Follow the burning edge on the helix with the exported cinder sheet.
                float edge=InverseLerp(0,.38f,burn);
                if(edge>0 && edge<1)
                    Layer(Art.SealCinders,edge*32,0,.69f+edge*3.72f,.92f,Sin(PI*edge),5,0,1.24f,.56f);
                float wave=Clamp01((burn-.31f)/.42f);
                Layer(Art.SealWave,wave*30,0,1.47f,.24f+1.44f*wave,Sin(PI*wave)*.64f,5,0,1,.54f);
                Layer(Art.End,4+wave*27,0,1.68f,.64f+wave*.62f,Sin(PI*wave)*.87f,5);
                Layer(Art.Ring,6+wave*22,0,.56f,.65f+wave,Sin(PI*wave),4,0,1.5f);
            }
            float surge=Clamp01((t-4.58f)/.42f);
            bool struggle=joint.step==JointStep.Burn;
            float resistance=struggle?VillageRite.LastStrain(burn):0;
            float closing=struggle?SmoothStep(0,1,InverseLerp(4.02f,4.32f,burn)):0;
            float reveal=Max(resistance,closing);
            float nearGain=struggle?Lerp(1,.48f,SmoothStep(0,1,InverseLerp(.56f,1.1f,burn)))*(1-.93f*reveal):1;
            float shade=struggle?SealSilhouette(burn):0;
            nearGain*=1-.68f*shade;
            float front=struggle?.7f*nearGain:1;
            Layer(Art.Ring,9+Repeat(t*20,18),0,.61f*growth,.63f*growth,(.52f+.35f*surge)*front,3,0,.78608f);
            // Sandwich the struggling boss between the hot core and the near spiral.
            float pulse=c.pulses>0?HitCue.WhitePulse(HitWeight.Pulse,VortexHitAge(c)):0;
            float heat=ignite*(1-.72f*pulse);
            if(struggle)expansion=Pow(InverseLerp(3.85f,5,burn),1.6f);
            float centerY=1.66f*heightScale*size;
            // The two halves share one phase so their turns meet at the silhouette.
            float wrapFrame=Repeat(t*24,36);
            bool brush=sealMaterial && heat>0;
            float wrapAlpha=brush?.68f*heat:heat;
            Layer(Art.SealFar,wrapFrame,0,centerY,.8f*size,.83f*wrapAlpha,-1,0,width,heightScale);
            Layer(Art.Fire,t*33%36,0,1.14f*size*heightScale,.53f*size,(.70f+surge*.22f)*heat,struggle?-2:1,height:heightScale);
            Layer(Art.SealHeart,Repeat(t*27,36),0,centerY,.8f*size,.96f*heat,struggle?-2:2,0,width*.76f,heightScale);
            if(struggle)Layer(Art.SealMantle,spin,0,centerY,.8f*size,ignite,-1,0,width,heightScale);
            float mantle=struggle?heat*(.32f+.6f*expansion):heat;
            Layer(Art.SealMantle,spin,0,centerY,.8f*size,(brush?.45f*mantle:mantle)*nearGain,3,0,width,heightScale);
            Layer(Art.SealWrap,wrapFrame,0,centerY,.8f*size,wrapAlpha*nearGain,4,0,width,heightScale);
            if(brush)ShowSealShell(spells[slot-1],struggle?joint.age:t,heat*opacity,nearGain:nearGain);
            Layer(Art.SealCinders,Repeat(t*18,36),0,centerY,.8f*size,ignite*(1-.75f*reveal)*(1-.8f*shade),5,0,width*1.16f,heightScale);
            Layer(Art.SealDust,Repeat(t*18,36),0,centerY,.8f*size,ignite*(1-.92f*reveal),7,0,width*1.16f*1.5f,heightScale);
            Layer(Art.SealDust,Repeat(t*18+17,36),0,centerY-.11f,.8f*size,(brush?.36f*ignite:ignite)*(1-reveal),7,0,-width*1.04f,heightScale);
            // Tongues rise around the funnel, passing behind the far rim.
            for(int j=0;j<9;j++)
            {
                float u=Repeat(t*.87f+j/9f,1);
                float a=u*8+j*2.4f;
                float x=Cos(a)*(1.1422725f+.8577275f*u)*size/1.6f;
                float y=(.44f+u*3.95f*heightScale)*growth;
                Layer(Art.Flare,Repeat(t*33+j*7,36),x,y,(.42f+.23f*u)*growth,
                    Sin(PI*u)*.9f*ignite*(Sin(a)>0?front:1),Sin(a)>0?(struggle?1:6):-1,22*Sin(a));
            }
            if(!merging && t<.48f)Layer(Art.End,8+t*42,0,2.2f,.68f,.7f*(1-t/.48f),4);
            if(surge>0)Layer(Art.End,3+surge*6,0,2.7f,.83f,surge*.83f,struggle?-1:4);
        }
    }
}
