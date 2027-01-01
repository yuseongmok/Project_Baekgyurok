using Baekgyurok.Data;
using Fusion;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public enum HitWeight { None, Pulse, Light, Follow, Heavy, Critical, Skill, Resonance, Finish }

    /// <summary>
    /// VillageBattle.cs에서 확정한 명중 한 건. 발동 당시의 월드 접점과 방향을 보관한다.
    /// 지속 피해와 직접 공격은 별도 슬롯을 사용한다.
    /// </summary>
    public struct HitCue : INetworkStruct
    {
        public HitWeight weight;
        public Element element;
        public Vector2 point;
        public int direction;
        public float time;

        // 정지 시간, 최대 진동(px), 파편 수, 피격 섬광 시간
        static readonly (float stop, int shake, int shards, float flash)[] Levels =
        {
            (0,0,0,0), (0,0,3,.06f), (.035f,1,5,.05f), (.045f,1,7,.065f),
            (.075f,2,10,.08f), (.08f,2,12,.09f), (.09f,3,14,.10f),
            (.12f,3,17,.14f), (.20f,3,20,.14f)
        };

        public float Stop => Levels[(int)weight].stop;
        public int Shake => Levels[(int)weight].shake;
        public int Shards => Levels[(int)weight].shards;
        public float Flash => Levels[(int)weight].flash;

        // Sample from the replicated hit time, without restarting on repeated snapshots.
        public static float WhitePulse(HitWeight strength,float elapsed)
        {
            float duration=Levels[(int)strength].flash;
            if(elapsed<0 || elapsed>=duration)return 0;
            float peak=strength>=HitWeight.Resonance?1:strength==HitWeight.Pulse?.91f:.84f;
            return peak*(1-SmoothStep(0,1,InverseLerp(.032f,duration,elapsed)));
        }

        public float WhiteAt(float now)=>WhitePulse(weight,now-time);


        public void Record(float now, Vector2 contact, int facing, Element ink, HitWeight strength)
        {
            // 한 틱의 마지막 지속 피해가 공명 폭발이나 처치를 덮지 않도록 한다.
            if(time==now && weight>strength)return;
            time=now;
            point=contact;
            direction=facing;
            element=ink;
            weight=strength;
        }
    }

    /// <summary>
    /// HitCue의 시각과 전투 시각으로 파편과 진동을 복원한다. PixelSwordTrail.cs,
    /// PixelFireTrail.cs, PixelWindTrail.cs의 팔레트를 사용하며 전투 상태는 변경하지 않는다.
    /// </summary>
    internal sealed class HitFeedback : System.IDisposable
    {
        // 슬롯마다 최대 파편과 섬광 중심 두 줄을 재사용한다.
        const int Capacity=22;
        readonly SpriteRenderer[] pool;
        readonly Sprite pixel;
        readonly GameObject root;


        internal HitFeedback(Transform parent,int slots)
        {
            root=new GameObject("Hit feedback");
            root.transform.SetParent(parent,false);
            pixel=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.zero,32,0,SpriteMeshType.FullRect);
            pool=new SpriteRenderer[slots*Capacity];
            for(int i=0;i<pool.Length;i++)
            {
                var part=new GameObject("Spark").AddComponent<SpriteRenderer>();
                part.transform.SetParent(root.transform,false);
                part.sprite=pixel;
                part.sortingOrder=7;
                part.enabled=false;
                pool[i]=part;
            }
        }


        public void Dispose()
        {
            Object.Destroy(root);
            Object.Destroy(pixel);
        }


        void Dot(int index,Vector2 point,int w,int h,Color32 color)
        {
            // 32 PPU 격자에 맞춰 광점과 파편을 불투명하게 표시한다.
            var part=pool[index];
            part.transform.position=new Vector3(Round(point.x)/32,Round(point.y)/32,0);
            part.transform.localScale=new Vector3(w,h,1);
            part.color=color;
            part.enabled=true;
        }


        internal Vector2 Render(int slot,HitCue hit,float now,bool weaponContact=false,float spread=1f,Color32[] overrideInk=null,float opacity=1f)
        {
            // 같은 스냅샷을 다시 그려도 입자가 재발사되지 않는다.
            int index=slot*Capacity, end=index+Capacity;
            float age=now-hit.time;
            Vector2 kick=default;
            if(hit.weight!=HitWeight.None && age>=0 && age<.27f)
            {
                var center=hit.point*32;
                int power=hit.Shake;
                var ink=overrideInk ?? (hit.element switch
                {
                    Element.화염 => PixelFireTrail.fire,
                    Element.바람 => PixelWindTrail.windInks,
                    Element.독기 => PixelVenomTrail.violet,
                    Element.냉기 => PixelFrostSeal.ice,
                    Element.전기 => PixelVoltTrail.gold,
                    _ => PixelSwordTrail.steel
                });
                // 60Hz 기준 첫 두 표본에만 흰 중심을 둔다.
                if(!weaponContact && age<2f/30 && power>0)
                {
                    int radius=RoundToInt((2+power*2)*spread);
                    Dot(index++,center-Vector2.right*radius,2*radius+1,1,Color.white);
                    Dot(index++,center-Vector2.up*radius,1,2*radius+1,Color.white);
                }
                for(int j=0;j<hit.Shards;j+=weaponContact?2:1)
                {
                    float u=age/(.105f+.025f*power+.017f*(j%6));
                    if(u>=1)continue;
                    // 처음에는 공격 방향으로 빠르게 튀며 철편은 떨어지고 불씨는 떠오른다.
                    float angle=(j*2.4f+.4f);
                    float reach=(7+hit.Shards+j%5*3)*u*(2-u)*spread;
                    var delta=new Vector2((.58f+Cos(angle))*hit.direction,Sin(angle))*reach;
                    delta.y+=(hit.element==Element.화염?12:-11)*u*u;
                    int tone=Clamp(4-(int)(u*4),1,ink.Length-1);
                    if(hit.element==Element.검기 && j%6==5)tone=Min(6,ink.Length-1);
                    Dot(index++,center+delta,u<.45f?2+power/2:1,1,ink[tone]);
                }
                // 짧은 충격 이후 감쇠하며 원점에 복귀한다.
                if(power>0 && age<1f/30)kick=new Vector2(hit.direction*power,power>1?1:0);
                else if(power>0 && age<2f/30)kick=Vector2.left*hit.direction;
            }
            // Dot resets each visible sprite before the local camera tint is applied.
            if (opacity < 1f)
                for (int i=slot*Capacity; i<index; i++)
                {
                    var color=pool[i].color;
                    color.a*=opacity;
                    pool[i].color=color;
                }
            while(index<end)
            {
                if(pool[index].enabled)pool[index].enabled=false;
                index++;
            }
            return kick;
        }
    }
}
