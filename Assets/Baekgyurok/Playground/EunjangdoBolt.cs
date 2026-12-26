using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        // GDD-007 p.34, rare Eunjangdo. One cast summons the entire fan.
        const int BoltMove=9;
        const float BoltDuration=.72f,Summon=.21f,Flight=.26f;
        internal const float Spacing=.09f;
        static readonly float[] boltEnds={.06f,.14f,Summon,.29f,.39f,.50f,.61f,BoltDuration};
        public struct ThunderFan : INetworkStruct {
            public float age,x,y;
            public int dir,target,landed;
        }
        public bool Bolting(int i)=>combat[i].move==BoltMove;
        public bool BoltGlide(int i)=>Bolting(i) && combat[i].clock<.55f;

        bool StepBolt(int i,bool tap,int dir,ref int facing,float x,float y,float dt){
            ref var c=ref combat[i];
            if(!Bolting(i)){
                if(!tap || c.move>=0 || c.boltCooldown>0 || !fighters[i].knives[8])return false;
                int target=-1;
                float nearest=KnifeRange;
                for(int j=0;j<targets.Length;j++){
                    if(Models[j].Defeated)continue;
                    float dx=TargetX(j)-x;
                    float distance=Mathf.Sqrt(dx*dx+y*y);
                    if(distance>nearest || distance==nearest && dx*(dir!=0?dir:facing)<0)continue;
                    target=j;
                    nearest=distance;
                }
                if(dir!=0)facing=dir;
                if(target>=0 && TargetX(target)!=x)facing=TargetX(target)>x?1:-1;
                Begin(ref c,BoltMove);
                c.boltCooldown=SkillCooldown(i);
                c.fan=new ThunderFan{target=target,age=-Summon,x=x,y=y+1,dir=facing};
                AdvanceFan(ref c.fan,i,dt);
            }
            c.clock+=dt;
            if(c.clock>=BoltDuration){Cancel(i);return true;}
            int key=0;
            while(c.clock>=boltEnds[key])key++;
            c.frame=(y>0?88:8)+key;
            return true;
        }

        void AdvanceFan(ref ThunderFan fan,int owner,float dt){
            if(fan.dir==0)return;
            fan.age+=dt;
            while(fan.landed<5 && fan.age>=Flight+Spacing*fan.landed){
                int n=fan.landed++;
                if(fan.target<0 || Models[fan.target].Defeated)continue;
                ref var hit=ref impacts[fan.target];
                hit.damage=PracticeHit(owner,fan.target,Data.Family.암기,true);
                hit.attacker=owner;
                hit.facing=fan.dir;
                hit.flash=.36f;
                hit.height=.4f+Lane(n)*.13f;
                hit.spark=n==4?FinisherHit:BoltHit;
            }
            if(fan.landed==5)fan=default;
        }

        static int Lane(int n)=>n switch{0=>2,1=>-2,2=>1,3=>-1,_=>0};
        void ShowFan(int i,float floor){
            var f=fighters[i];
            var fan=combat[i].fan;
            for(int n=0;n<5;n++){
                var r=f.blades[n+3];
                if(!r)continue;
                r.enabled=fan.dir!=0 && fan.age>=0 && n>=fan.landed && f.actor.gameObject.activeSelf;
                if(!r.enabled)continue;
                int lane=Lane(n);
                float t=Mathf.Clamp01((fan.age-Spacing*n)/Flight);
                float u=t*(.35f+.65f*t);
                var start=new Vector2(fan.x+fan.dir*(1.32f-.085f*Mathf.Abs(lane)),fan.y+lane*.37f);
                var end=fan.target<0?new Vector2(fan.x+fan.dir*KnifeRange,fan.y+lane*.55f)
                    :new Vector2(TargetX(fan.target)-fan.dir*.25f,.9f+lane*.13f);
                var arc=Vector2.up*(lane<0?-.095f:lane*.32f);
                var pos=Vector2.Lerp(start,end,u)+arc*(4*u*(1-u));
                var tangent=Vector2.Lerp(new Vector2(fan.dir,lane*.14f),end-start+arc*(4-8*u),Mathf.Clamp01(t*6));
                r.sprite=f.knives[33];
                r.flipX=fan.dir<0;
                r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(tangent.y*fan.dir,tangent.x*fan.dir)*Mathf.Rad2Deg);
                r.transform.position=new Vector3(Mathf.Round(pos.x*32)/32,floor+Mathf.Round(pos.y*32)/32,0);
            }
        }
    }
}
