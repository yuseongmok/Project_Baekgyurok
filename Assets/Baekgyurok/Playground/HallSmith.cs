using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        [SerializeField] Texture2D cheolsanSheet;
        const int SmithX=363;
        SpriteRenderer smith;
        Material smithLight;
        readonly Sprite[] smithFrames=new Sprite[20];
        // Timings in 1/24 s ticks. Hold the lift, accelerate through contact, then recoil.
        static readonly int[] Rest={0,0,3,1,1,2,1,3,0,0,3,1,1,3,0,0};
        static readonly int[] Forge={4,4,5,5,6,6,7,7,8,8,9,9,9,10,11,12,13,14,15,15,16,16,17,17,18,18,19,19,19,19};
        internal static int SmithPose(float seconds,out int impact){
            int tick=Mathf.FloorToInt(seconds*24)%120;
            impact=-1;
            if(tick<48)return Rest[tick/3];
            int strike=tick<84?tick-48:tick-84;
            if(strike>=Forge.Length)return 0;
            if(strike>=17&&strike<26)impact=strike-17;
            return Forge[strike];
        }
        void BuildSmith(){
            if(!cheolsanSheet)return;
            for(int i=0;i<smithFrames.Length;i++)
                smithFrames[i]=Slice(cheolsanSheet,i%5*96,(3-i/5)*96,96,96,new Vector2(40/96f,8/96f));
            smith=Place("Cheolsan - civilian smith",smithFrames[0],SmithX,286,-7);
            if(!hallRim)return;
            var contact=Place("Smith contact",footprints[0],SmithX,286,-8);
            contact.transform.localPosition+=Vector3.back*.1f;
            contact.color=new Color(1,1,1,.75f);
            smithLight=new Material(hallRim){name="Forge bounce"};
            smithLight.SetVector(SidesId,new Vector4(.08f,1,.48f,0));
            smith.sharedMaterial=smithLight;
            UpdateSmith();
        }
        void UpdateSmith(){
            if(!smith)return;
            smith.sprite=smithFrames[SmithPose(Time.time,out int impact)];
            float glow=.42f+.035f*Mathf.Sin(Time.time*7);
            if(impact>=0)glow+=.29f*(1-impact/9f);
            if(smithLight)smithLight.SetVector(RimId,new Vector4(1,.54f,.2f,glow));
        }
    }
}
