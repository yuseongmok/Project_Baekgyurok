using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class VillageRite
    {
        // Local presentation only. The encounter clock also pauses during hit stop.
        sealed class WetFooting
        {
            readonly SpriteRenderer layer;
            readonly Material ink;
            readonly bool heavy;
            float lastTime, lastX, lastHeight, travel;
            bool tracking;
            Vector4 recent, older;

            public WetFooting(Sprite strip, Shader shader, Texture lane, bool boss)
            {
                heavy=boss;
                ink=new Material(shader);
                ink.SetTexture("_Road",lane);
                layer=new GameObject("Village wet footing").AddComponent<SpriteRenderer>();
                layer.sprite=strip;
                layer.sharedMaterial=ink;
                layer.sortingOrder=0;
                layer.transform.position=At(320,289)+Vector3.back*.12f;
                layer.enabled=false;
            }

            public void Release()
            {
                if(layer)Destroy(layer.gameObject);
                Destroy(ink);
            }

            public void Sample(SpriteRenderer source,float time,bool battle)
            {
                bool visible=source && source.enabled && source.gameObject.activeInHierarchy && source.sprite && !source.forceRenderingOff;
                layer.enabled=visible;
                if(!visible){tracking=false;return;}
                var sprite=source.sprite;
                var pos=source.transform.position;
                float x=Round(320+pos.x*32);
                float height=Max(0,Round(109+pos.y*32));
                float dx=x-lastX;
                float dt=time-lastTime;
                if(!tracking || dt<0 || dt>.24f || Abs(dx)>96)
                {
                    recent=older=default;
                    travel=0;
                }
                else if(height<=1)
                {
                    bool landed=lastHeight>1;
                    travel+=Abs(dx);
                    if(landed || travel>=(heavy?19:12))
                    {
                        float direction=dx==0?(source.flipX?-1:1):Sign(dx);
                        float strength=landed?1:Clamp(.5f+Abs(dx)*.045f,.55f,1);
                        older=recent;
                        recent=new Vector4(x-direction*(heavy?14:5),time,direction,strength);
                        travel=0;
                    }
                }
                else travel=0;
                lastTime=time;
                lastX=x;
                lastHeight=height;
                tracking=true;

                Rect r=sprite.rect;
                Vector2 pivot=sprite.pivot;
                ink.SetTexture("_Body",sprite.texture);
                ink.SetVector("_Rect",new Vector4(r.x,r.y,r.width,r.height));
                ink.SetVector("_Pose",new Vector4(x,height,pivot.x,pivot.y));
                ink.SetVector("_Clock",new Vector4(time,source.flipX?-1:1,heavy?1:0,battle?1:0));
                ink.SetVector("_Recent",recent);
                ink.SetVector("_Older",older);
            }
        }

        WetFooting gangrimFeet, ihyeonFeet, fiendFeet;
        Sprite footingStrip;

        void PrepareFooting(Texture lane)
        {
            var shader=Resources.Load<Shader>("VillageFooting");
            if(!shader || !shader.isSupported)return;
            footingStrip=Sprite.Create(exposure.texture,new Rect(0,0,640,40),new Vector2(.5f,.25f),32,0,SpriteMeshType.FullRect);
            gangrimFeet=new WetFooting(footingStrip,shader,lane,false);
            ihyeonFeet=new WetFooting(footingStrip,shader,lane,false);
            fiendFeet=new WetFooting(footingStrip,shader,lane,true);
        }

        internal void ShowFooting(SpriteRenderer first,SpriteRenderer second,float now)
        {
            bool dark=now>=Rupture;
            gangrimFeet?.Sample(first,now,dark);
            ihyeonFeet?.Sample(second,now,dark);
            fiendFeet?.Sample(fiend,now,dark);
        }

        void ReleaseFooting()
        {
            gangrimFeet?.Release();
            ihyeonFeet?.Release();
            fiendFeet?.Release();
            if(footingStrip)Destroy(footingStrip);
        }
    }
}