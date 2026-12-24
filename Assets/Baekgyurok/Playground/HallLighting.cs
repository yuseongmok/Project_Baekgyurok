using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        [SerializeField] Shader hallRim;
        readonly SpriteRenderer[] shadows = new SpriteRenderer[2];
        readonly Material[] lights = new Material[2], originals = new Material[2];
        readonly Sprite[] footprints = new Sprite[9];
        Texture2D shadowMap;
        static readonly int RimId=Shader.PropertyToID("_Rim"), SidesId=Shader.PropertyToID("_Sides");
        static readonly int[] Lamps={223,820,939,1435,1574,1748,1894,2010,2150};

        void BuildLighting(){
            if(!hallRim)return;
            shadowMap=new Texture2D(48,72,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            for(int k=0;k<9;k++){
                for(int y=0;y<8;y++)for(int x=0;x<48;x++){
                    float u=(x-23.5f)/(22-k), v=(y-3.5f)/(3-.12f*k);
                    float r=u*u+v*v;
                    shadowMap.SetPixel(x,8*k+y,new Color32(18,7,24,(byte)(r>1?0:r>.64f?85:r>.25f?158:219)));
                }
            }
            shadowMap.Apply(false,true);
            for(int k=0;k<9;k++)footprints[k]=Slice(shadowMap,0,k*8,48,8,Vector2.one*.5f);
            for(int i=0;i<2;i++){
                shadows[i]=Place("Contact shadow "+i,footprints[0],1152,289,-1);
                originals[i]=players[i].sharedMaterial;
                lights[i]=new Material(hallRim){name="Night reflections "+i};
                players[i].sharedMaterial=lights[i];
            }
        }

        // Positions in source pixels. Blend neighbouring sources before evaluating the sprite edge.
        void UpdateLighting(){
            if(!shadowMap)return;
            float t=Floor(Time.time*16)/16f;
            for(int i=0;i<2;i++){
                var p=walkers[i];
                Vector3 pos=players[i].transform.position;
                float x=pos.x*32+1152,y=180-pos.y*32-27;
                Vector3 tint=Vector3.zero, sides=Vector3.zero;
                float sum=0;
                void Add(float sx,float sy,float radius,float power,Vector3 color){
                    float dx=sx-x,dy=y-sy;
                    float w=Clamp01(1-(dx*dx+dy*dy)/(radius*radius));
                    w=w*w*(3-2*w)*power;
                    float side=Clamp(dx/38,-1,1);
                    sides+=new Vector3(Clamp01(.65f-side),Clamp01(.65f+side),Clamp(.5f+dy/200,.08f,.86f))*w;
                    tint+=color*w;
                    sum+=w;
                }
                for(int lamp=0;lamp<Lamps.Length;lamp++){
                    int sx=Lamps[lamp];
                    bool jade=sx==1748||sx==1894;
                    Add(sx+lampShift[lamp],98+sx%36,244,jade?.61f:.52f,jade?new Vector3(.39f,.94f,.86f):new Vector3(1,.62f,.32f));
                }
                Add(608,222,310,.79f+.042f*Sin(t*7)+.026f*Sin(t*13.1f),new Vector3(1,.54f,.2f));
                Add(1152,148,230,.79f+.055f*Sin(t*3),new Vector3(1,.28f,.20f));
                Add(1745,275,67,.28f,new Vector3(1,.49f,.22f));
                tint/=Max(.001f,sum);
                lights[i].SetVector(RimId,new Vector4(tint.x,tint.y,tint.z,Min(.81f,sum)));
                lights[i].SetVector(SidesId,sides/Max(.001f,sum));
                float height=Clamp01(p.y*32/104);
                var shadow=shadows[i];
                shadow.enabled=players[i].gameObject.activeSelf;
                shadow.sprite=footprints[RoundToInt(height*8)];
                shadow.transform.position=new Vector3(pos.x,Floor+StairHeight(p.stairs),0);
                shadow.color=new Color(1,1,1,Lerp(.86f,.16f,height)*(.82f+.18f*Clamp01(sum)));
            }
        }
        void DisposeLighting(){
            if(!shadowMap)return;
            for(int i=0;i<2;i++){
                if(players[i])players[i].sharedMaterial=originals[i];
                Destroy(lights[i]);
            }
            Destroy(shadowMap);
        }
    }
}
