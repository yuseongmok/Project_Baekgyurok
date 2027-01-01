using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class TrainingPlayground
    {
        // Two electric orbits, each split around the stone. Blades share one folded surface per ray.
        const int OrbitParts=4;
        static readonly int StormParams=Shader.PropertyToID("_Storm");
        static readonly int OrbitParams=Shader.PropertyToID("_Orbit");
        MeshRenderer[] stormParts;
        Material stormArc,stormBlade;
        MaterialPropertyBlock stormProperties;

        void LoadStormDepth()
        {
            if(stormParts!=null)return;
            var mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var shader=Resources.Load<Shader>("StormDepth");
            if(!mesh || !shader || !shader.isSupported)return;
            stormProperties=new MaterialPropertyBlock();
            stormArc=new Material(shader){mainTexture=spellFrames[(int)Art.Discharge,0].texture};
            stormBlade=new Material(shader){mainTexture=spellFrames[(int)Art.Blade,0].texture};
            stormParts=new MeshRenderer[OrbitParts+SpellSystem.Reaction(ResonanceId.StormBlades).rays];
            for(int i=0;i<stormParts.Length;i++)
            {
                var go=new GameObject(i<OrbitParts?"Thunder orbit":"Storm edge");
                go.transform.SetParent(runtimeRoot,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var part=stormParts[i]=go.AddComponent<MeshRenderer>();
                part.enabled=false;
                part.sharedMaterial=i<OrbitParts?stormArc:stormBlade;
                part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                part.receiveShadows=false;
            }
        }

        void HideStormDepth()
        {
            if(stormParts==null)return;
            foreach(var part in stormParts)if(part)part.enabled=false;
        }

        void StormPart(int id,Vector3 origin,Quaternion rotation,Vector3 scale,int order,Vector4 sample)
        {
            if(sample.y<=0)return;
            var part=stormParts[id];
            part.transform.SetPositionAndRotation(origin,rotation);
            part.transform.localScale=scale;
            part.sortingOrder=order;
            stormProperties.SetVector(StormParams,sample);
            part.SetPropertyBlock(stormProperties);
            part.enabled=true;
        }

        void ElectricOrbits(float x,float y,float clock,float power,float visibility,bool burst)
        {
            if(stormParts==null || visibility<=0)return;
            var center=new Vector3(Round(x*32)/32,Floor+Round(y*32)/32,0);
            for(int i=0;i<OrbitParts;i++)
            {
                bool rear=i%2==0,second=i>=2;
                float direction=second?-1:1;
                float diameter=burst?Lerp(1.36f,5.3f,power):(second?1.44f:1.82f)+.4f*power;
                var rotation=Quaternion.Euler(0,0,direction*(second?39:17)+8*Sin(clock*4))
                    *Quaternion.Euler(second?27:-18,0,0)*Quaternion.Euler(0,clock*direction*224,0);
                float frame=Floor(Repeat(clock*30+(second?14:0),36));
                stormProperties.SetVector(OrbitParams,new Vector4(burst?9:5,diameter*3.3f,y,diameter*.5f));
                StormPart(i,center,rotation,Vector3.one*diameter,rear?-1:7,
                    new Vector4(frame,visibility*(second?.67f:1)*(burst?.74f:1),rear?1:-1,power));
            }
        }

        void StormEdge(int ray,SpriteRenderer blade,float age)
        {
            float depth=ray%2==0?1:-1;
            float roll=depth*(32+52*Sin(age*13+ray));
            float width=1+depth*.18f;
            var rotation=blade.transform.rotation*Quaternion.Euler(roll,0,0);
            var size=blade.sprite.bounds.size*blade.transform.localScale.x;
            StormPart(OrbitParts+ray,blade.transform.position,rotation,
                new Vector3(size.x,size.y*width,size.y*.54f),depth>0?7:-1,
                new Vector4(Floor(10+age*32),blade.color.a,0,depth));
        }
    }
}
