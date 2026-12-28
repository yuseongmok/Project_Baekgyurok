using UnityEngine;

namespace Baekgyurok.Playground
{
    // One reusable point-filtered canvas and world-space particle emitter per effect.
    abstract class PixelTrailLayer
    {
        protected const int W=320,H=128,Base=24;
        protected readonly int Origin;
        // 궤적의 폭과 광량 범위만 변경한다. 무기 끝과 손의 접점은 그대로 둔다.
        internal float effectSize=1;
        protected const float Step=1f/30f;
        protected readonly Color32[] pixels=new Color32[W*H];
        protected readonly Texture2D texture;
        protected readonly SpriteRenderer layer;
        protected readonly ParticleSystem sparks;

        protected PixelTrailLayer(Transform root,string name,string emitter,int origin){
            Origin=origin;
            layer=new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(root,false);
            texture=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            layer.sprite=Sprite.Create(texture,new Rect(0,0,W,H),new Vector2(Origin/(float)W,Base/(float)H),32,0,SpriteMeshType.FullRect);
            layer.enabled=false;
            var go=new GameObject(emitter);
            go.transform.SetParent(root,false);
            sparks=go.AddComponent<ParticleSystem>();
            sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=sparks.main;
            main.playOnAwake=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=96;
            var emission=sparks.emission; emission.enabled=false;
            var shape=sparks.shape; shape.enabled=false;
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=layer.sharedMaterial;
            renderer.sortingOrder=4;
            renderer.maxParticleSize=.05f;
            var size=sparks.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,.35f));
        }


        // Local falloff around the blade or ground contact. Never tint solid pixels.
        protected void Glow(int x,int y,int radius,Color32 color,int alpha){
            if(effectSize!=1)radius=Mathf.RoundToInt(radius*effectSize);
            int limit=radius*radius;
            for(int dy=-radius;dy<=radius;dy++)for(int dx=-radius;dx<=radius;dx++){
                int u=Origin+x+dx,v=Base+y+dy;
                if(u<0 || u>=W || v<Base || v>=H)continue;
                int d=dx*dx+dy*dy;
                if(d>=limit)continue;
                float f=1-d/(float)limit;
                color.a=(byte)(alpha*f*f);
                if(color.a>pixels[u+v*W].a)pixels[u+v*W]=color;
            }
        }

        public void Dispose(){
            Object.Destroy(layer.sprite);
            Object.Destroy(texture);
            Object.Destroy(layer.gameObject);
            Object.Destroy(sparks.gameObject);
        }
    }
}
