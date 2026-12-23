using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        [SerializeField] Texture2D yeonhwaSheet;
        readonly Sprite[] medicFrames = new Sprite[20];
        SpriteRenderer medic;
        static readonly int[] MedicRest = {0,0,1,1,2,1,3,3,0,0,1,1,1,3,3,0};

        // 24 ticks/s. Inspect, lower, stir twice, lift back to the resting position.
        static int MedicPose(float seconds)
        {
            int tick = Mathf.FloorToInt(seconds * 24) % 144;
            if (tick < 48) return MedicRest[tick / 3];
            if (tick < 60) return 4 + (tick - 48) / 3;
            if (tick < 132) return 8 + ((tick - 60) / 3 + 3) % 12;
            return 7 - (tick - 132) / 3;
        }

        void BuildMedic()
        {
            if (!yeonhwaSheet) return;
            // The bottom strip holds the stationary step, independent of the breathing cycle.
            Place("Apothecary step", Slice(yeonhwaSheet,0,0,46,36,Vector2.zero),1674,286,-8);
            for (int i = 0; i < medicFrames.Length; ++i)
                medicFrames[i] = Slice(yeonhwaSheet, i%5*96, 36+(3-i/5)*96, 96,96, new Vector2(32/96f,8/96f));
            medic = Place("Yeonhwa - medical officer", medicFrames[0],1697,250,-7);
        }
    }
}
