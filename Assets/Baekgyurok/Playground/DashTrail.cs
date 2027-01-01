using UnityEngine;

namespace Baekgyurok.Playground
{
    // Detached from the moving actor so a second dash cannot drag the first one's smoke.
    internal sealed class DashTrail
    {
        struct Puff
        {
            public SpriteRenderer renderer;
            public Sprite[] sequence;
            public float age, lifetime;
            public Vector3 origin;
            public int facing;
        }

        readonly Puff[] pool=new Puff[14];
        readonly Sprite[] smoke, dust;
        int next, facing;
        float lastX;
        const float Spacing=24f/32;

        public DashTrail(Transform root, SpriteRenderer actor, Sprite[] smoke, Sprite[] dust)
        {
            this.smoke=smoke;
            this.dust=dust;
            var group=new GameObject(actor.name+" - dash trail").transform;
            group.SetParent(root,false);
            for(int i=0;i<pool.Length;i++){
                var r=new GameObject("Wisp").AddComponent<SpriteRenderer>();
                r.transform.SetParent(group,false);
                r.sortingLayerID=actor.sortingLayerID;
                r.enabled=false;
                pool[i].renderer=r;
            }
        }

        public void Clear()
        {
            foreach(var puff in pool)puff.renderer.enabled=false;
        }

        void Emit(Vector3 origin, Sprite[] sequence, Sprite echo, float life, float age=0)
        {
            if(!echo && (sequence==null || sequence.Length==0))return;
            ref var puff=ref pool[next];
            next=(next+1)%pool.Length;
            puff.age=age;
            puff.origin=origin;
            puff.lifetime=life;
            puff.sequence=sequence;
            puff.facing=facing;
            var r=puff.renderer;
            r.enabled=true;
            r.sprite=echo;
            r.sortingOrder=echo ? 0 : 1;
            r.flipX=facing<0;
        }

        public void Start(Sprite sprite, Vector3 position, int direction, bool grounded)
        {
            facing=direction;
            lastX=position.x;
            Emit(position,null,sprite,.155f);
            Emit(position,smoke,null,.40f);
            if(grounded)Emit(position,dust,null,.31f);
        }

        public void Tick(float dt,bool bursting,Vector3 position,float opacity=1f)
        {
            while(bursting && (position.x-lastX)*facing>=Spacing){
                lastX+=Spacing*facing;
                Emit(new Vector3(lastX,position.y,0),smoke,null,.33f,.025f);
            }
            for(int i=0;i<pool.Length;i++){
                ref var p=ref pool[i];
                var r=p.renderer;
                if(!r.enabled)continue;
                float t=p.age/p.lifetime;
                if(t>=1){r.enabled=false;continue;}
                bool echo=p.sequence==null;
                if(!echo)r.sprite=p.sequence[(int)(t*p.sequence.Length)];
                r.color=echo ? new Color(.15f,.09f,.21f,.78f*(1-t)*opacity)
                             : new Color(1,1,1,(1-t*t)*opacity);
                int drift=p.sequence==smoke ? 9 : 0;
                r.transform.position=p.origin+new Vector3(-p.facing*Mathf.Round(drift*t),Mathf.Round(drift*t*t),0)/32;
                p.age+=dt;
            }
        }
    }
}
