using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        public static readonly Vector2 InitialCharms=new Vector2(-1.75f,1.75f);
        public Vector2 charmPositions=InitialCharms;
        static readonly float[] charmTiming={ .11f,.23f,.40f,.495f,.61f,.74f,.86f,1f};
        const float SmallPulse=.15f, LargePulse=.24f, CharmSpeed=16f, CharmRange=7.5f;
        public struct CharmVolley : INetworkStruct
        {
            public CharmFlight first,second,third;
        }

        void AdvanceVolley(ref CharmVolley volley,int owner,float dt){
            AdvanceCharm(ref volley.first,owner,dt);
            AdvanceCharm(ref volley.second,owner,dt);
            AdvanceCharm(ref volley.third,owner,dt);
        }
        public struct CharmFlight : INetworkStruct
        {
            public int dir;
            public NetworkBool detonated;
            public float x,y,slope,travel,burst,delay;
        }

        void ReleaseCharms(ref Combat f,int owner,float x,float y,int dir){
            CharmFlight Launch(float slope,float height,float delay=0){
                var shot=new CharmFlight{x=x,y=y+height,dir=dir,slope=slope,delay=delay};
                if(delay==0)AdvanceCharm(ref shot,owner,.8f/CharmSpeed);
                return shot;
            }
            // A long shot can still be in flight at the next release. Its full
            // flight, stagger and pulse fit within two attack cycles.
            f.previousVolley=f.volley;
            f.volley=default;
            if(f.move==3){
                // Three equal-speed rays centered around the original descending shot.
                f.volley.first=Launch(-.28f,1.22f);
                f.volley.second=Launch(-.72f,1.22f);
                f.volley.third=Launch(-1.55f,1.22f);
            }else{
                f.volley.first=Launch(0,f.move==1?1.14f:1.03f);
                if(f.move==1)f.volley.second=Launch(0,.91f,.055f);
            }
        }

        void AdvanceCharm(ref CharmFlight shot,int owner,float dt){
            if(shot.dir==0)return;
            if(shot.delay>0){
                shot.delay-=dt;
                if(shot.delay>0)return;
                dt=.8f/CharmSpeed-shot.delay;
                shot.delay=0;
            }
            if(shot.burst>0){
                shot.burst-=dt;
                if(shot.burst<=0)shot=default;
                return;
            }
            float scale=Mathf.Sqrt(1+shot.slope*shot.slope);
            float limit=(CharmRange-shot.travel)/scale;
            if(shot.slope<0)limit=Mathf.Min(limit,(shot.y-.1f)/-shot.slope);
            float step=Mathf.Min(dt*CharmSpeed/scale,limit);
            int target=-1;
            for(int j=0;j<targets.Length;j++){
                if(Models[j].Defeated)continue;
                float d=(TargetX(j)-shot.x)*shot.dir;
                float contact=Mathf.Max(0,d-.25f);
                if(shot.slope<0)contact=Mathf.Max(contact,(shot.y-1.65f)/-shot.slope);
                if(contact>d+.25f || contact>step)continue;
                step=contact;
                target=j;
            }
            shot.x+=shot.dir*step;
            shot.y+=shot.slope*step;
            shot.travel+=step*scale;
            if(target<0){
                if(step>=limit)shot=default;
                return;
            }

            // Seals belong to the target. A splash never adds another seal.
            ref var hit=ref impacts[target];
            hit.attacker=owner;
            hit.damage=PracticeHit(owner,target,Data.Family.부적,false,0,shot.slope!=0);
            hit.flash=.36f;
            hit.facing=shot.dir;
            hit.height=shot.y-.5f;
            hit.spark=SealHit;
            if(++hit.seals<3){
                shot.burst=SmallPulse;
                return;
            }
            hit.seals=0;
            shot.detonated=true;
            shot.burst=LargePulse;
            for(int j=0;j<targets.Length;j++){
                if(Models[j].Defeated)continue;
                float dx=Mathf.Max(0,Mathf.Abs(TargetX(j)-shot.x)-.25f);
                float dy=Mathf.Max(0,shot.y-1.65f);
                if(dx*dx+dy*dy>1f)continue;
                ref var splash=ref impacts[j];
                if(j!=target)splash.damage=PracticeHit(owner,j,Data.Family.부적,false,0,shot.slope!=0);
                splash.attacker=owner;
                splash.flash=.36f;
                splash.facing=shot.dir;
                splash.height=hit.height;
                splash.spark=BreakHit;
            }
        }

        void ShowCharm(int i,float floor){
            var sprites=fighters[i].papers;
            void DrawVolley(CharmVolley volley,int offset){
                DrawPaper(i,floor,sprites[offset],volley.first);
                DrawPaper(i,floor,sprites[offset+1],volley.second);
                DrawPaper(i,floor,sprites[offset+2],volley.third);
            }
            DrawVolley(combat[i].volley,0);
            DrawVolley(combat[i].previousVolley,3);
        }
        void DrawPaper(int i,float floor,SpriteRenderer r,CharmFlight shot){
            var fighter=fighters[i];
            if(!r)return;

            r.enabled=shot.delay<=0 && shot.dir!=0 && fighter.actor.gameObject.activeSelf && shot.burst<=0;
            if(!r.enabled)return;
            int slot=(shot.slope<0?16:33)+((int)(shot.travel*1.6f)&3);
            r.sprite=fighter.charms[slot];
            r.flipX=shot.dir<0;
            r.transform.position=new Vector3(Mathf.Round(shot.x*32)/32,floor+Mathf.Round(shot.y*32)/32,0);
        }
    }
}
