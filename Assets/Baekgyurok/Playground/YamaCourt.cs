using UnityEngine;
using UnityEngine.InputSystem;

namespace Baekgyurok.Playground
{
    public sealed class YamaCourt : MonoBehaviour
    {
        [SerializeField] Texture2D soulSheet, mistSheet;
        [SerializeField] SpriteRenderer leftFire, rightFire, rearMist, stairMist, highCloud, lowCloud, curtain;
        [SerializeField] Camera lens;
        Sprite[] flames, fog;
        float elapsed;
        int width, height;

        void Awake()
        {
            flames=Slice(soulSheet,9,5);
            fog=Slice(mistSheet,6,12);
            FitDisplay();
            Sample(0);
        }

        static Sprite[] Slice(Texture2D sheet,int columns,int rows)
        {
            int w=sheet.width/columns, h=sheet.height/rows;
            var frames=new Sprite[columns*rows];
            for(int i=0;i<frames.Length;i++)
                frames[i]=Sprite.Create(sheet,new Rect(i%columns*w,(rows-1-i/columns)*h,w,h),
                    new Vector2(.5f,.5f),32,0,SpriteMeshType.FullRect);
            return frames;
        }

        void FitDisplay()
        {
            width=Screen.width;
            height=Screen.height;
            float ratio=width*9f/(16*Mathf.Max(1,height));
            lens.rect=ratio>=1 ? new Rect((1-1/ratio)*.5f,0,1/ratio,1)
                : new Rect(0,(1-ratio)*.5f,1,ratio);
        }

        void Update()
        {
            if(width!=Screen.width || height!=Screen.height)FitDisplay();
            if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame && RoomSession.Current)
                RoomSession.Current.Leave();
            elapsed+=Time.deltaTime;
            Sample(elapsed);
        }

        // Only local scenery. No gameplay state or network events depend on the animation clock.
        void Sample(float t)
        {
            int frame=Mathf.FloorToInt(t*15);
            leftFire.sprite=flames[frame%flames.Length];
            rightFire.sprite=flames[(frame+19)%flames.Length];
            rearMist.sprite=fog[Mathf.FloorToInt(t*6)%fog.Length];
            stairMist.sprite=fog[(Mathf.FloorToInt(t*6)+31)%fog.Length];
            Drift(rearMist,153+21*Mathf.Sin(t*.32f));
            Drift(stairMist,482+16*Mathf.Sin(t*.32f+.62f));
            Drift(highCloud,295+90*Mathf.Sin(t*.105f));
            Drift(lowCloud,355+78*Mathf.Sin(t*.135f-.3f));
            curtain.enabled=t<.85f;
            if(curtain.enabled)curtain.color=new Color(0,0,0,1-Mathf.SmoothStep(0,1,t/.85f));
        }

        static void Drift(SpriteRenderer layer,float pixelX)
        {
            var p=layer.transform.localPosition;
            p.x=(Mathf.Round(pixelX)-320)/32;
            layer.transform.localPosition=p;
        }

        void OnDestroy()
        {
            if(flames!=null)foreach(var sprite in flames)Destroy(sprite);
            if(fog!=null)foreach(var sprite in fog)Destroy(sprite);
        }
    }
}
