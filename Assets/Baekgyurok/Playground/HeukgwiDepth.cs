using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class VillageRite
    {
        // C안. 시트는 한 번만 자르고 재생 위치는 동기화된 공격 시각에서 복원한다.
        SpriteRenderer arcNear, arcFar, lowDust, leftDust, rightDust, veil, echo, behind, slamImpact;
        Sprite[] nearKeys, farKeys, dustKeys, veilKeys, slamImpactKeys, rakeMistKeys;
        Texture2D behindMap;
        SpriteRenderer leftFog, rightFog;
        SpriteRenderer pressureRift,pressureCore;
        Sprite[] riftKeys,chargeKeys;
        bool rotatedMalice;
        readonly SpriteRenderer[] malice=new SpriteRenderer[18];
        readonly Sprite[] collapse=new Sprite[6];
        readonly Color32[] rearInk=new Color32[CutWidth*CutHeight];

        SpriteRenderer MakeDepthLayer(string label,int order)
        {
            var part=new GameObject(label).AddComponent<SpriteRenderer>();
            part.transform.SetParent(cutLayer.transform.parent,false);
            part.sortingLayerID=cutLayer.sortingLayerID;
            part.sortingOrder=order;
            part.enabled=false;
            return part;
        }

        static Sprite[] DepthFrames(Texture2D sheet,int width,int height,int count,int bottom,int rows)
        {
            int cols=sheet.width/width;
            var frames=new Sprite[count];
            for(int i=0;i<count;i++)
            {
                var rect=new Rect(i%cols*width,sheet.height-(1+i/cols)*height+bottom,width,rows);
                frames[i]=Sprite.Create(sheet,rect,new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            }
            return frames;
        }

        static Texture2D DepthCanvas(SpriteRenderer part)
        {
            var map=new Texture2D(CutWidth,CutHeight,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            part.sprite=Sprite.Create(map,new Rect(0,0,CutWidth,CutHeight),
                new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            return map;
        }

        void LoadAttackDepth()
        {
            LoadMistFlow();
            pressureRift=MakeDepthLayer("Last stand ground fracture",-1);
            pressureCore=MakeDepthLayer("Last stand palm charge",2);
            riftKeys=DepthFrames(Resources.Load<Texture2D>("MaliceRift"),288,64,48,0,64);

            chargeKeys=DepthFrames(Resources.Load<Texture2D>("MaliceCharge"),120,86,48,0,86);
            var sheet=Resources.Load<Texture2D>("HeukgwiE/VillageCollapse");
            for(int i=0;i<collapse.Length;i++)
                collapse[i]=Sprite.Create(sheet,new Rect(i%3*192,(1-i/3)*144,192,144),
                    new Vector2(.5f,5f/144),32,0,SpriteMeshType.FullRect);
            for(int i=0;i<malice.Length;i++)
                malice[i]=MakeDepthLayer("Last stand "+i,i<6?-2:i<14?2:4);
            var spin=Resources.Load<Texture2D>("HeukgwiSpin");
            nearKeys=DepthFrames(spin,208,104,25,0,39);
            farKeys=DepthFrames(spin,208,104,25,39,65);
            dustKeys=DepthFrames(Resources.Load<Texture2D>("HeukgwiDust"),176,80,49,0,80);
            veilKeys=DepthFrames(Resources.Load<Texture2D>("HeukgwiVeil"),260,176,30,0,176);
            slamImpactKeys=DepthFrames(Resources.Load<Texture2D>("HeukgwiSlamImpact"),288,144,36,0,144);
            slamImpact=MakeDepthLayer("Slam rocks and dust",7);
            arcNear=MakeDepthLayer("Near current",4);
            arcFar=MakeDepthLayer("Far current",-1);
            lowDust=MakeDepthLayer("Contact dust",2);
            leftDust=MakeDepthLayer("Left drift",-3);
            rightDust=MakeDepthLayer("Right drift",-3);
            veil=MakeDepthLayer("Lingering mist",-2);
            leftFog=MakeDepthLayer("Roar mist left",-4);
            rightFog=MakeDepthLayer("Roar mist right",-4);
            behind=MakeDepthLayer("Rear ink",-2);
            echo=MakeDepthLayer("Claw afterimage",2);
            behindMap=DepthCanvas(behind);
            rakeMistKeys=DepthFrames(Resources.Load<Texture2D>("HeukgwiRakeMist"),224,160,20,0,160);
        }

        void ReleaseAttackDepth()
        {
            foreach(var mesh in mistFlow)if(mesh)Destroy(mesh.gameObject);
            if(mistMaterial)Destroy(mistMaterial);
            foreach(var pose in collapse)if(pose)Destroy(pose);
            foreach(var part in malice)if(part)Destroy(part.gameObject);
            foreach(var set in new[]{nearKeys,farKeys,dustKeys,veilKeys,slamImpactKeys,rakeMistKeys,riftKeys,chargeKeys})
                if(set!=null)foreach(var frame in set)if(frame)Destroy(frame);
            if(behind)Destroy(behind.sprite);

            if(behindMap)Destroy(behindMap);

            foreach(var part in new[]{arcNear,arcFar,lowDust,leftDust,rightDust,veil,behind,echo,slamImpact,leftFog,rightFog,pressureCore,pressureRift})
                if(part)Destroy(part.gameObject);
        }

        void HideAttackDepth()
        {
            foreach(var mesh in mistFlow)if(mesh)mesh.enabled=false;
            pressureCore.enabled=pressureRift.enabled=false;
            for(int i=0;i<malice.Length;i++)
            {
                if(rotatedMalice)malice[i].transform.localRotation=Quaternion.identity;
                malice[i].enabled=false;
                malice[i].sortingOrder=i<6?-2:i<14?2:4;
            }
            rotatedMalice=false;
            arcNear.enabled=arcFar.enabled=lowDust.enabled=leftDust.enabled=false;
            rightDust.enabled=veil.enabled=behind.enabled=echo.enabled=slamImpact.enabled=false;
            leftFog.enabled=rightFog.enabled=false;
        }

        static void DepthKey(SpriteRenderer part,Sprite[] frames,int index,int x,int bottom,float opacity,int dir)
        {
            if((uint)index>=frames.Length||opacity<=0)return;
            part.sprite=frames[index];
            part.transform.position=At(x,bottom);
            part.flipX=dir>0;
            part.color=new Color(1,1,1,opacity);
            part.enabled=true;
        }

        const float FirstKnee=2.33f, SecondKnee=3.06f;
        internal static float LastStrain(float t)=>
            SmoothStep(0,1,InverseLerp(3.31f,3.74f,t))*(1-SmoothStep(0,1,InverseLerp(4.11f,4.52f,t)));

        Sprite ResistVortex(float t)
        {
            // After buckling, draw both arms in and hold the push through the impact cut.
            if(t<.19f)return collapse[2];
            if(t<.36f)return collapse[1];
            if(t<.54f)return attackFrames[VolleyStart+9];
            if(t<.91f)return attackFrames[VolleyStart+10];
            if(t<1.28f)return collapse[0];
            if(t<1.46f)return collapse[1];
            if(t<1.62f)return collapse[0];
            if(t<1.91f)return attackFrames[VolleyStart+10];
            if(t<2.12f)return collapse[0];
            if(t<FirstKnee)return collapse[1];
            if(t<2.62f)return collapse[2];
            if(t<2.84f)return collapse[1];
            if(t<SecondKnee)return collapse[2];
            if(t<3.24f)return collapse[3];
            if(t<3.49f)return collapse[4];
            if(t<3.72f)return collapse[3];
            if(t<3.96f)return collapse[2];
            if(t<4.14f)return collapse[1];
            if(t<4.29f)return attackFrames[VolleyStart+8];
            if(t<4.41f)return attackFrames[VolleyStart+9];
            if(t<4.49f)return collapse[0];
            return attackFrames[VolleyStart+10];
        }

        void ScatterMalice(TrainingPlayground.Encounter f)
        {
            int x=320+RoundToInt(f.x*32);
            const int center=289-TrainingPlayground.SealHeight;
            if(f.joint.step==TrainingPlayground.JointStep.Burn)
            {
                float t=f.joint.age;
                float knee=t<SecondKnee?t-FirstKnee:t-SecondKnee;
                if(knee>=0 && knee<.6f)
                    DepthKey(lowDust,dustKeys,FloorToInt(knee*64),x,297,.65f*(1-knee/.6f),f.dir);
                float strain=LastStrain(t);
                if(strain>0)
                {
                    int key=FloorToInt((t-3.31f)*24);
                    DepthKey(arcFar,farKeys,key,x,249,strain*.92f,f.dir);
                    DepthKey(arcNear,nearKeys,key,x,288,strain*.64f,f.dir);
                }
                // Pull the last strands of malice against the fire before both burst.
                float pull=TrainingPlayground.Gather(t);
                float surge=SmoothStep(0,1,InverseLerp(3.24f,3.89f,t));
                if(surge>0)
                    SpiralMist(x,f.dir,t*1.42f,1,surge*(1-.64f*pull),pull,true);
                if(pull>0)
                {

                    for(int i=0;i<malice.Length;i++)
                    {
                        float angle=i*2.4f+pull*3;
                        int radius=RoundToInt((1-pull)*(57+8*(i%4)));
                        var strand=malice[i];
                        strand.transform.localScale=Vector3.one*(.44f-.36f*pull);
                        DepthKey(strand,rakeMistKeys,FloorToInt(pull*16),x+RoundToInt(Cos(angle)*radius),
                            center+RoundToInt(Sin(angle)*radius*.55f),pull,f.dir);
                        strand.color=new Color(.69f,.32f,1,Sin(PI*pull)*.93f);
                    }
                }
                return;
            }
            float burst=f.endTime-TrainingPlayground.SealBreakDelay;
            if(burst<0 || burst>1.85f)return;
            if(burst<.51f)
            {
                int key=FloorToInt(burst*48);
                float strength=1-SmoothStep(0,1,InverseLerp(.18f,.51f,burst));
                DepthKey(arcFar,farKeys,key,x,center+13,strength,f.dir);
                DepthKey(arcNear,nearKeys,key,x,center+52,strength,f.dir);
            }
            for(int i=0;i<malice.Length;i++)
            {
                float u=(burst-.009f*(i%6))/(1.16f+.14f*(i%5));
                if(u<=0 || u>=1)continue;
                int side=i%2==0?-1:1;
                int dx=RoundToInt((1-Pow(1-u,5))*(60+i%5*37));
                int rise=RoundToInt(u*(24+i%6*12)+(1-Pow(1-u,6))*(i%6-2)*14);
                var puff=malice[i];
                puff.sortingOrder=i%3==0?9:2;
                float scale=.46f+.09f*(i%4)+.19f*u;
                puff.transform.localScale=new Vector3(scale*(1+1.35f*Sin(PI*Sqrt(u))),scale*(.72f+u*.58f),1);
                float alpha=SmoothStep(0,1,u*18)*(1-SmoothStep(0,1,(u-.45f)/.55f));
                bool wisp=i%3==0;
                if(wisp)DepthKey(puff,chargeKeys,FloorToInt(47*u),x+side*dx,center-rise,alpha,-side);
                else DepthKey(puff,veilKeys,13+FloorToInt(16*u),x+side*dx,center-rise,alpha,side);
                puff.color=Color.Lerp(new Color(.83f,.4f,1,alpha),new Color(.22f,.12f,.3f,alpha*.65f),Clamp01(u*1.6f));
            }
        }

        static bool DrawingMalice(TrainingPlayground.Encounter f) =>
            f.result==0 && (f.joint.step==TrainingPlayground.JointStep.Brief ||
                f.joint.step>=TrainingPlayground.JointStep.Wind && f.joint.step<=TrainingPlayground.JointStep.Impact);

        // No local emitters or timers. Both views sample the same pose clock.
        void DrawMalice(TrainingPlayground.Encounter f)
        {
            var step=f.joint.step;
            float age=f.joint.age;
            if(step==TrainingPlayground.JointStep.Brief)
            {
                GatherStrike(f,age,1);
                return;
            }
            float fade=step==TrainingPlayground.JointStep.Impact?1-Clamp01(age/.13f):1;
            int palm=320+RoundToInt(f.x*32)+f.dir*29;
            float clock=f.poseTime;
            SpiralMist(palm,f.dir,clock,.8f,fade);
            float pulse=Repeat(clock*1.26f,1);
            DepthKey(arcNear,nearKeys,13-FloorToInt(pulse*9),palm,300,
                Sin(PI*pulse)*fade*.53f,f.dir);
        }

        readonly MeshRenderer[] mistFlow=new MeshRenderer[8];
        Material mistMaterial;
        MaterialPropertyBlock mistProperties;

        void LoadMistFlow()
        {
            var helix=Resources.Load<Mesh>("SealHelix");
            var shader=Resources.Load<Shader>("MaliceFlow");
            if(!helix || !shader || !shader.isSupported)return;
            mistMaterial=new Material(shader){mainTexture=Resources.Load<Texture2D>("HeukgwiVeil")};
            mistMaterial.SetTexture("_Jet",Resources.Load<Texture2D>("SealJet"));
            mistProperties=new MaterialPropertyBlock();
            for(int i=0;i<mistFlow.Length;i++)
            {
                var obj=new GameObject("Malice flow "+i);
                obj.transform.SetParent(cutLayer.transform.parent,false);
                obj.layer=cutLayer.gameObject.layer;
                obj.AddComponent<MeshFilter>().sharedMesh=helix;
                var view=mistFlow[i]=obj.AddComponent<MeshRenderer>();
                view.enabled=false;
                view.sharedMaterial=mistMaterial;
                view.sortingLayerID=cutLayer.sortingLayerID;
                view.sortingOrder=i==6?-1:i==7?2:i%2==0?-2:1;
                view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                view.receiveShadows=false;
                obj.transform.localScale=Vector3.one/32;
                view.localBounds=new Bounds(Vector3.zero,new Vector3(500,260,500));
            }
        }

        // Effect sockets on the ten approved VillageHeukgwi airborne cels (176 x 112).
        static readonly Vector4[] rushHands={
            new(34,53,109,63),new(28,53,89,70),new(37,28,95,71),new(34,26,120,68),
            new(34,29,135,59),new(30,37,131,59),new(31,39,130,58),new(32,48,130,64),
            new(29,48,129,65),new(29,54,122,69),new(29,54,122,69),
            new(28,56,84,78),new(26,56,88,78),new(27,57,72,81)
        };

        void RushMalice(TrainingPlayground.Encounter f)
        {
            if(!mistMaterial)return;
            bool breaking=f.joint.step==TrainingPlayground.JointStep.Lightning;
            bool advancing=f.joint.step==TrainingPlayground.JointStep.Advance;
            float age=f.joint.age;
            float progress=advancing?TrainingPlayground.ClashStride(age):1;
            float fade=advancing?SmoothStep(0,1,age/.105f):breaking?1-SmoothStep(0,1,InverseLerp(.09f,.46f,age)):1;
            if(fade<=0)return;
            float time=advancing?age:TrainingPlayground.ClashRun;
            float clock=progress*.82f+f.poseTime*.21f;
            int x=320+RoundToInt(f.x*32);
            int floor=289-RoundToInt(14*Sin(PI*progress)+6*progress);
            int cel=System.Array.IndexOf(heukgwi,fiend.sprite);
            var hands=rushHands[cel>=0 && cel<rushHands.Length?cel:9];
            mistProperties.SetFloat("_Break",breaking?SmoothStep(0,1,InverseLerp(.035f,.46f,age)):0);
            mistProperties.SetFloat("_Rush",1);
            mistProperties.SetFloat("_Squeeze",0);
            mistProperties.SetVector("_Flow",new Vector4(clock,SmoothStep(0,1,time/.26f),fade,f.dir));
            for(int i=0;i<mistFlow.Length;i++)
            {
                var mesh=mistFlow[i];
                if(breaking && i>=6)break;
                float px=i==6?hands.x:i==7?hands.z:88;
                float py=i==6?hands.y:i==7?hands.w:58;
                int anchor=x+f.dir*(88-(int)px);
                int bottom=floor-112+(int)py;
                mesh.transform.position=At(anchor,bottom);
                if(i>=6)
                {
                    var aura=malice[i+6];
                    aura.transform.localScale=new Vector3(.51f,.51f,1);
                    DepthKey(aura,chargeKeys,FloorToInt(Repeat(clock*39+i*13,48)),anchor,bottom+14,fade,f.dir);
                }
                mistProperties.SetFloat("_Arm",i<6?i/2:i-3);
                mistProperties.SetFloat("_Side",i%2==0?1:-1);
                mesh.SetPropertyBlock(mistProperties);
                mesh.enabled=true;
            }
        }

        void BreakMalice(TrainingPlayground.Encounter f)
        {
            RushMalice(f);
            int x=320+RoundToInt(f.x*32);
            for(int i=0;i<malice.Length;i++)
            {
                float u=(f.joint.age-.075f-.029f*(i%5))/(.52f+.07f*(i%4));
                if(u<=0 || u>=1)continue;
                float angle=i*2.399963f;
                float spread=1-Pow(1-u,3);
                float radius=18+spread*(72+23*(i%5));
                int dx=RoundToInt(Cos(angle)*radius);
                int height=RoundToInt(Sin(angle)*radius*.72f-32*u*u);
                float opacity=SmoothStep(0,1,u*8)*(1-SmoothStep(0,1,u));
                var puff=malice[i];
                if(i%2==1)
                {
                    // Stretch the palm charge along the outward path and fade with the ash.
                    rotatedMalice=true;
                    float dy=Sin(angle)*.72f;
                    puff.transform.localRotation=Quaternion.Euler(0,0,Atan2(dy,f.dir*Cos(angle))*Rad2Deg);
                    float length=(.45f+.26f*(i%3))*(1-u);
                    puff.transform.localScale=new Vector3(length,.18f*(1-u),1);
                    DepthKey(puff,chargeKeys,FloorToInt(u*47),x+f.dir*dx,Min(293,236-height),opacity,-1);
                    puff.color=new Color(1.28f,.78f,1.44f,opacity);
                    continue;
                }
                float size=(.18f+.06f*(i%4))*(.65f+u);
                puff.transform.localScale=new Vector3(size,size*.82f,1);
                DepthKey(puff,veilKeys,10+FloorToInt(19*u),x+f.dir*dx,Min(298,244-height),opacity,f.dir);
                puff.color=Color.Lerp(new Color(3.6f,1.8f,5,opacity),new Color(.64f,.38f,.93f,opacity),spread);
            }
        }

        void SpiralMist(int palm,int dir,float clock,float power,float fade,float squeeze=0,bool finalCoil=false)
        {
            if(!mistMaterial)
            {
                SpriteMist(palm,dir,clock,power,fade);
                return;
            }
            mistProperties.SetFloat("_Break",0);
            mistProperties.SetFloat("_Rush",0);
            mistProperties.SetFloat("_Squeeze",squeeze);
            mistProperties.SetVector("_Flow",new Vector4(clock,power,fade,dir));
            for(int i=0;i<6;i++)
            {
                var mesh=mistFlow[i];
                mesh.sortingOrder=i%2==0?-2:finalCoil?6:1;
                mesh.transform.position=At(palm,finalCoil?281-RoundToInt(46*squeeze):281);
                mistProperties.SetFloat("_Arm",i/2);
                mistProperties.SetFloat("_Side",i%2==0?1:-1);
                mesh.SetPropertyBlock(mistProperties);
                mesh.enabled=fade>0;
            }
        }

        // Three coils of the existing Smoke Bomb sheet converge at the palms.
        // Depth changes at the sides, away from the silhouette and eyes.
        void SpriteMist(int palm,int dir,float clock,float power,float fade)
        {
            for(int i=0;i<malice.Length;i++)
            {
                int arm=i/6;
                float u=Repeat(clock*.38f+(i%6+.27f*arm)/6f,1);
                float radius=(1-u)*(1-u*.36f);
                float angle=2*PI*(arm/3f+clock*.36f+u*(.32f+.18f*u));
                float depth=Sin(angle);
                float front=.5f+.5f*depth;
                float reach=radius*(192+arm*16);
                int x=palm+dir*RoundToInt(reach*Cos(angle)-radius*22);
                float lift=(1-front)*(56+arm*16)+5;
                float width=(.32f+.72f*radius)*(.86f+.3f*front);
                float height=width*(.34f+.18f*(1-front));
                int bottom=RoundToInt(288-lift*Sin(PI*u)+height*54+depth*10*radius);
                float opacity=fade*SmoothStep(0,1,u*5)*SmoothStep(0,1,(1-u)*6)
                    *(.72f+.27f*power);
                var puff=malice[i];
                puff.sortingOrder=depth>0?2:-2;
                puff.transform.localScale=new Vector3(width,height,1);
                DepthKey(puff,veilKeys,22-FloorToInt(17*u),x,bottom,opacity,dir);
                float light=1.07f+.5f*front+1.18f*u*power;
                puff.color=new Color(light,light*.79f,light*1.28f,opacity);
            }
        }

        // The floor stays anchored at the original handprint when the boss springs forward.
        void GatherStrike(TrainingPlayground.Encounter f,float age,float fade)
        {
            int palm=320+RoundToInt(f.x*32)+f.dir*29;
            float power=SmoothStep(0,1,age/TrainingPlayground.BriefEnd);
            float clock=age*(.46f+.028f*age);
            float pull=fade*SmoothStep(0,1,(age-.18f)/1.25f);
            float beat=.5f+.5f*Sin(clock*6.28f);
            float launch=age-TrainingPlayground.BriefEnd;
            float squeeze=SmoothStep(0,1,InverseLerp(-.54f,-.10f,launch));
            float burst=SmoothStep(0,1,launch/.12f);
            int origin=320-f.dir*89;
            // Keep the original low banks behind the spiral until the last intake.
            for(int i=0;i<6;i++)
            {
                float u=Repeat(clock*.34f+i/6f,1);
                int side=i%2==0?-1:1;
                var bank=malice[i];
                float spread=(1-squeeze)*(.7f+.32f*u);
                bank.transform.localScale=new Vector3(spread,.25f*spread,1);
                DepthKey(bank,veilKeys,23-FloorToInt(14*u),origin+side*RoundToInt((178-109*u)*(1-squeeze)),
                    301-RoundToInt(20*squeeze),pull*.68f*Sin(PI*u)*(1-squeeze),side);
            }
            SpiralMist(origin,f.dir,clock+.24f*squeeze,power,pull*(1-squeeze),squeeze);
            if(squeeze>0)
            {
                for(int i=0;i<2;i++)
                {
                    var hand=malice[14+i];
                    float scale=.52f+.32f*(1-squeeze)+burst*.56f;
                    hand.transform.localScale=new Vector3(scale,scale,1);
                    DepthKey(hand,chargeKeys,FloorToInt(Repeat(clock*44+i*19,48)),
                        origin+(i==0?-1:1)*RoundToInt(15*squeeze),281+RoundToInt(28*scale),
                        squeeze*fade*(1-burst),f.dir);
                }
            }
            if(launch>=0)
            {
                DepthKey(slamImpact,slamImpactKeys,FloorToInt(launch*62),origin,301,fade,f.dir);
                slamImpact.color=new Color(.84f,.56f,1.28f,fade);
            }
            float fracture=6*SmoothStep(0,1,InverseLerp(4.91f,5.56f,age))
                +10*SmoothStep(0,1,InverseLerp(7.22f,7.76f,age))
                +10*SmoothStep(0,1,InverseLerp(15.42f,15.98f,age))
                +21*SmoothStep(0,1,InverseLerp(15.98f,16.89f,age));
            DepthKey(pressureRift,riftKeys,FloorToInt(fracture),320-f.dir*89,302,
                fade*(.55f+.25f*power+.16f*beat),f.dir);
            float dustAge=age-(age>=15.32f?15.32f:age>=7.22f?7.22f:age>=4.91f?4.91f:.21f);
            DepthKey(lowDust,dustKeys,FloorToInt(dustAge*40),palm,296,.72f*fade,f.dir);
            float size=(.32f+.58f*power)*(1-.55f*squeeze+1.42f*burst);
            pressureCore.transform.localScale=new Vector3(size,size,1);
            DepthKey(pressureCore,chargeKeys,FloorToInt(Repeat(clock*30,48)),origin,
                275+RoundToInt(28*size+6*squeeze),pull*(.28f+.54f*power)*(1-squeeze+burst),f.dir);
            if(squeeze>0)pressureCore.color*=new Color(1+squeeze,1+squeeze,1+squeeze,1);
            int ring=16-FloorToInt(Repeat(clock,1)*13);
            float glow=pull*(1-squeeze)*(.21f+.5f*power)*Sin(PI*Repeat(clock,1));
            DepthKey(arcFar,farKeys,ring,palm,260,glow,f.dir);
            DepthKey(arcNear,nearKeys,ring,palm,299,glow,f.dir);
        }

        void AttackDepth(TrainingPlayground.Encounter f,int x,float age)
        {
            int dir=f.dir;
            bool slam=f.pattern==HeukgwiMove.Slam;
            if(slam||f.pattern==HeukgwiMove.Rake)
            {
                int center=slam?320+RoundToInt(f.target*32)+dir*18:x+dir*6;
                int ring=FloorToInt((age+(slam?.015f:.085f))*36);
                int bottom=slam?319:284;
                DepthKey(arcFar,farKeys,ring,center,bottom-39,slam?.54f:.43f,dir);
                DepthKey(arcNear,nearKeys,ring,center,bottom,slam?.77f:.62f,dir);
                int plume=FloorToInt((age-.05f)*(slam?38:50));
                DepthKey(lowDust,dustKeys,plume,center,306,slam?.61f:.38f,dir);
                if(slam)
                {
                    // 착지 경과 시간으로 전경 파편과 후방 먼지를 함께 복원한다.
                    float opacity=1f-SmoothStep(0f,1f,InverseLerp(.36f,.80f,age));
                    DepthKey(slamImpact,slamImpactKeys,FloorToInt(age*45),center,304,opacity,dir);
                    int spread=42+RoundToInt(SmoothStep(0,36,age*2.6f));
                    DepthKey(leftDust,dustKeys,plume-2,center+dir*spread,305,.95f,dir);
                    DepthKey(rightDust,dustKeys,plume-3,center-dir*spread,305,.95f,dir);
                }
                else if(age>=.10f)
                {
                    // 손톱이 내려온 자리에 고정한다. 틱을 건너뛰어도 같은 잔광과 안개를 표시한다.
                    int frame=FloorToInt((age-.10f)*42f);
                    DepthKey(echo,rakeMistKeys,frame,x,302,1f,dir);
                }
                DepthKey(veil,veilKeys,FloorToInt((age-.08f)*(slam?22:28)),center,309,slam?.72f:.39f,dir);
                return;
            }
            if(f.pattern==HeukgwiMove.Barrage && f.phase<HeukgwiTiming.Howl)
            {
                float roarAge=f.phase-HeukgwiTiming.RoarStart;
                if(roarAge<0 || f.phase>=HeukgwiTiming.RoarRest)return;
                float settle=1-SmoothStep(0,1,InverseLerp(.68f,.93f,roarAge));
                int current=FloorToInt(roarAge*30);
                DepthKey(arcFar,farKeys,current,x,249,.42f*settle,dir);
                DepthKey(arcNear,nearKeys,current,x,288,.57f*settle,dir);
                DepthKey(veil,veilKeys,FloorToInt(roarAge*27),x,309,.75f*settle,dir);
                DepthKey(lowDust,dustKeys,FloorToInt((roarAge-.06f)*46),x,306,.48f*settle,dir);
                // 포효 중심에서 양쪽으로 진행한다. 방향 전환이나 프레임 누락에 독립적이다.
                float p=Clamp01(roarAge/.92f);
                int reach=RoundToInt(216*p*(2-p));
                float fade=1-SmoothStep(0,1,InverseLerp(.38f,.92f,roarAge));
                int dust=FloorToInt((roarAge-.025f)*44);
                DepthKey(leftDust,dustKeys,dust,x-reach,306,.92f*fade,-1);
                DepthKey(rightDust,dustKeys,dust,x+reach,306,.92f*fade,1);
                int fog=FloorToInt((roarAge-.055f)*29);
                int bank=RoundToInt(1.24f*reach);
                DepthKey(leftFog,veilKeys,fog,x-bank,310,.85f*fade,-1);
                DepthKey(rightFog,veilKeys,fog,x+bank,310,.85f*fade,1);
                return;
            }
            // 투사체를 따라가는 먼지와 발사 지점에 남는 안개를 구분한다.
            float contact=age-HeukgwiTiming.GroundContact;
            if(contact<0||age>=HeukgwiTiming.Active(f.pattern))return;
            int shot=HeukgwiTiming.BarrageShot(f);
            int tip=x+dir*HeukgwiTiming.LaunchTip(shot).x;
            int front=x+dir*RoundToInt(32*HeukgwiTiming.Front(age,shot));
            DepthKey(veil,veilKeys,FloorToInt(contact*40),tip,308,shot==3?.65f:.36f,dir);
            DepthKey(lowDust,dustKeys,FloorToInt(contact*58),front-dir*34,306,shot==3?.62f:.41f,dir);
        }

        void SplitAttackInk(bool slam,bool wave,int x,float age)
        {
            if(age<0||wave&&age<HeukgwiTiming.GroundContact)return;
            float blend=wave?InverseLerp(HeukgwiTiming.GroundContact,HeukgwiTiming.Unfold,age):1;
            System.Array.Clear(rearInk,0,rearInk.Length);
            for(int i=0;i<cutPixels.Length;i++)
            {
                Color32 c=cutPixels[i];
                if(c.a==0)continue;
                int y=CutBottom-1-i/CutWidth;
                bool core=wave?c.r>=182&&c.a>95:slam?y>=282&&c.b>=198&&c.a>90:c.b>168&&c.a>95;
                bool mid=slam?c.b>=173&&c.a<92&&y<281:c.b>88;
                Color32 tone=core?Color32.Lerp(new Color32(183,108,255,c.a),new Color32(255,240,255,c.a),InverseLerp(slam?190:164,244,c.b)):
                    mid?Color32.Lerp(new Color32(68,22,112,c.a),new Color32(174,87,255,c.a),c.b/255f):
                    Color32.Lerp(new Color32(9,5,21,c.a),new Color32(141,116,157,c.a),c.b/200f);
                if(slam&&mid)tone.a=(byte)Min(145,c.a*1.8f);
                if(core)tone.a=(byte)Min(255,c.a*1.17f);
                if(wave)
                {
                    // 참격에는 이미 중심광이 있어 청색 대신 적색 성분으로 밝은 선만 구분한다.
                    if(core)tone=Color32.Lerp(c,new Color32(251,237,255,c.a),.35f);
                    else if(mid)tone=Color32.Lerp(c,tone,.26f);
                    tone=Color32.Lerp(c,tone,blend);
                }
                if(core||(!slam&&mid&&(wave||y>=213)))cutPixels[i]=tone;
                else {rearInk[i]=tone;cutPixels[i]=default;}
            }
            behind.transform.position=At(x,CutBottom);
            behindMap.SetPixels32(rearInk);
            behindMap.Apply(false,false);
            behind.enabled=true;
            cutLayer.sortingOrder=6;
        }
    }
}

