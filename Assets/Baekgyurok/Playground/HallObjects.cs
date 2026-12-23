using UnityEngine;
using System.Collections.Generic;

namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        [SerializeField] Texture2D objectSheet;
        [SerializeField] Texture2D[] strikeSheets;
        static readonly int[] Posts = {84,1004,1298,1955};
        static readonly int[] Crates = {144,512,771,1412,1643,2030};
        static readonly float[] CutEnds = {.085f,.19f,.26f,.35f,.50f,.68f,.84f,1};
        readonly List<Sprite> pieces = new();
        readonly SpriteRenderer[] guards = new SpriteRenderer[Posts.Length];
        readonly SpriteRenderer[] boxes = new SpriteRenderer[Crates.Length];
        readonly SpriteRenderer[] chips = new SpriteRenderer[Crates.Length*10];
        readonly Sprite[] poses = new Sprite[3], debris = new Sprite[3];
        readonly Sprite[,] cuts = new Sprite[2,8];
        readonly PixelSwordTrail[] trails = new PixelSwordTrail[2];
        readonly float[] elapsed = {-1,-1};
        readonly float[] broken = new float[Crates.Length];
        bool built;

        Sprite Slice(Texture2D tex,int x,int y,int w,int h,Vector2 pivot){
            var sprite=Sprite.Create(tex,new Rect(x,y,w,h),pivot,32,0,SpriteMeshType.FullRect);
            pieces.Add(sprite);
            return sprite;
        }
        SpriteRenderer Place(string label,Sprite image,int x,int y,int order){
            var r=new GameObject(label).AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform,false);
            r.transform.localPosition=new Vector3(x-1152,180-y,0)/32;
            r.sprite=image;
            r.sortingOrder=order;
            return r;
        }
        void BuildObjects(){
            for(int i=0;i<3;i++)poses[i]=Slice(objectSheet,i*32,5,31,59,Vector2.zero);
            for(int i=0;i<Posts.Length;i++){
                bool flip=Posts[i]>1152;
                guards[i]=Place("Sentry "+i,poses[0],Posts[i]+(flip?31:0),284,-7);
                guards[i].flipX=flip;
            }
            var crate=Slice(objectSheet,96,38,30,26,new Vector2(.5f,0));
            debris[0]=Slice(objectSheet,96,29,7,3,Vector2.zero);
            debris[1]=Slice(objectSheet,104,29,3,3,Vector2.zero);
            debris[2]=Slice(objectSheet,109,30,2,2,Vector2.zero);
            for(int i=0;i<boxes.Length;i++)boxes[i]=Place("Supply crate "+i,crate,Crates[i],286,-4);
            for(int i=0;i<chips.Length;i++)chips[i]=Place("Splinter",debris[i%3],0,0,4);
            for(int i=0;i<2;i++){
                for(int f=0;f<8;f++)cuts[i,f]=Slice(strikeSheets[i],144*f,0,144,128,new Vector2(.5f,.125f));
                trails[i]=new PixelSwordTrail(transform,"Hall "+i);
            }
            BuildLighting();
            BuildSmith();
            BuildMedic();
            BuildRegistry();
            BuildSupply();
            BuildDrill();
            BuildCommander();
            BuildWind();
            built=true;
        }
        void ResetObjects(){
            if(!objectSheet)return;
            if(!built)BuildObjects();
            for(int i=0;i<2;i++){
                elapsed[i]=-1;
                trails[i].Clear();
                players[i].GetComponent<Animator>().enabled=true;
            }
            foreach(var chip in chips)chip.enabled=false;
            for(int i=0;i<boxes.Length;i++){boxes[i].enabled=true;broken[i]=-1;}
        }
        bool HandleStrike(int i,bool pressed,bool dash,int move,float dt){
            if(!built)return false;
            var p=walkers[i];
            var actor=players[i];
            if(elapsed[i]<0){
                if(!pressed || dash || p.dash>0 || p.stairs>0 || p.y>0)return false;
                if(move!=0)p.dir=move;
                actor.flipX=p.dir<0;
                p.animator.enabled=false;
                p.idle=p.landing=0;
                elapsed[i]=0;
            }
            if(dash || elapsed[i]>=.35f){
                elapsed[i]=-1;
                p.animator.enabled=true;
                p.pose=null;
                trails[i].Clear();
                return false;
            }
            int frame=0;
            while(frame<7 && elapsed[i]>=CutEnds[frame]*.35f)frame++;
            actor.sprite=cuts[i,frame];
            actor.sortingOrder=i==selected?3:2;
            trails[i].Render(actor,new HwandoTraining.Combat{weapon=1,move=0,frame=frame,clock=elapsed[i]},false,true,dt);
            if(frame>=3 && frame<=5){
                for(int j=0;j<boxes.Length;j++){
                    float ahead=(Crates[j]-1152-p.x*32)*p.dir;
                    if(boxes[j].enabled && ahead>=-10 && ahead<=70){
                        boxes[j].enabled=false;
                        broken[j]=0;
                    }
                }
            }
            elapsed[i]+=dt;
            p.trail.Tick(dt,false,actor.transform.position);
            return true;
        }
        void LateUpdate(){
            if(!built)return;
            UpdateSmith();
            UpdateDrill();
            if (commander) commander.sprite = commanderFrames[CommanderPose(Time.time)];
            if (supply) supply.sprite = supplyFrames[SupplyPose(Time.time)];
            if (registry) registry.sprite = registryFrames[RegistryPose(Time.time)];
            if (medic) medic.sprite = medicFrames[MedicPose(Time.time)];
            UpdateWind();
            UpdateLighting();
            for(int i=0;i<guards.Length;i++){
                float phase=Mathf.Repeat(Time.time+i*.83f,3.6f);
                guards[i].sprite=poses[phase<1.6f?0:phase>2.2f && phase<2.85f?2:1];
            }
            for(int i=0;i<boxes.Length;i++){
                float t=broken[i];
                if(t<0)continue;
                for(int k=0;k<10;k++){
                    var chip=chips[i*10+k];
                    chip.enabled=t<.36f+.025f*k;
                    if(!chip.enabled)continue;
                    float x=Crates[i]-1152+(k-4.5f)*(2+17*t);
                    float y=-89+(65+23*(k%5))*t-340*t*t;
                    chip.transform.localPosition=new Vector3(Mathf.Round(x),Mathf.Max(-106,Mathf.Round(y)),0)/32;
                    chip.transform.localRotation=Quaternion.Euler(0,0,90*Mathf.Floor(t*12+k));
                }
                broken[i]=t>.62f?-1:t+Time.deltaTime;
            }
        }
        void DisposeObjects(){
            DisposeWind();
            if(smithLight)Destroy(smithLight);
            DisposeLighting();
            foreach(var trail in trails)trail?.Dispose();
            foreach(var s in pieces)Destroy(s);
        }
    }
}
