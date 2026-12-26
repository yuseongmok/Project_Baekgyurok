using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        public static readonly Vector2 InitialKnives=new Vector2(-5.35f,5.35f);
        public Vector2 knifePositions=InitialKnives;
        // GDD-007 암기 평타의 발사 순서와 공중 여부 보존
        static readonly float[] knifeTiming={.14f,.25f,.37f,.48f,.61f,.73f,.86f,1f};
        const float KnifeSpeed=21f, KnifeRange=6.5f;

        public struct KnifeFlight : INetworkStruct
        {
            public float x,y,travel;
            public int dir,step;
            public NetworkBool airborne;
        }

        void ThrowKnives(ref Combat f,int owner,float x,float y,int dir,int key){
            // Catch up any releases crossed by a long simulation tick.
            while(f.hits<3 && key>=1+2*f.hits){
                int n=f.hits++;
                float height=n==0?33:n==1?27:31;
                var blade=new KnifeFlight{step=n,airborne=f.move==3,x=x,y=y+height/32f,dir=dir};
                FlyKnife(ref blade,owner,.72f+KnifeSpeed*Mathf.Max(0,f.clock-knifeTiming[n*2]*f.Length));
                if(n==0)f.firstKnife=blade;
                else if(n==1)f.secondKnife=blade;
                else f.thirdKnife=blade;
            }
        }

        void FlyKnife(ref KnifeFlight blade,int owner,float step){
            if(blade.dir==0)return;
            step=Mathf.Min(step,KnifeRange-blade.travel);
            for(int k=0;k<targets.Length;k++){
                int j=blade.dir>0?k:1-k;
                if(Models[j].Defeated)continue;
                float d=(TargetX(j)-blade.x)*blade.dir;
                if(d<-.25f || d>step+.25f || blade.y>1.65f)continue;
                ref var hit=ref impacts[j];
                hit.damage=PracticeHit(owner,j,Data.Family.암기,false,blade.step,blade.airborne);
                hit.attacker=owner;
                hit.facing=blade.dir;
                hit.flash=.36f;
                hit.spark=KnifeHit;
                hit.height=blade.y-.5f;
                blade=default;
                return;
            }
            blade.x+=blade.dir*step;
            blade.travel+=step;
            if(blade.travel>=KnifeRange)blade=default;
        }

        void ShowKnives(int i,float floor){
            var f=fighters[i];
            ShowFan(i,floor);
            for(int n=0;n<3;n++){
                var r=f.blades[n];
                if(!r)continue;
                var blade=n==0?combat[i].firstKnife:n==1?combat[i].secondKnife:combat[i].thirdKnife;
                r.enabled=blade.dir!=0 && f.actor.gameObject.activeSelf;
                if(!r.enabled)continue;
                // Separate projectile and live trail.
                r.sprite=f.knives[33];
                r.flipX=blade.dir<0;
                r.transform.position=new Vector3(Mathf.Round(blade.x*32)/32,
                    floor+Mathf.Round(blade.y*32)/32,0);
            }
        }
    }
}
