using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        [SerializeField] Texture2D deoksuSheet;
        readonly Sprite[] supplyFrames = new Sprite[20];
        SpriteRenderer supply;
        // Each slot lasts three ticks at 24 Hz. Pause for inspection and ease into the lift.
        static readonly int[] SupplyCycle = {
            0,0,0,1,1,1,2,1,3,3,0,0,1,1,3,3,0,0,3,3,
            4,5,6,6,7,8,9,10,10,10,11,12,12,13,13,14,
            14,15,16,17,17,18,18,18,19,19,3,3
        };
        static int SupplyPose(float seconds)
        {
            return SupplyCycle[Mathf.FloorToInt(seconds * 8) % SupplyCycle.Length];
        }

        void BuildSupply()
        {
            if (!deoksuSheet) return;
            // Chest top y=265. The moving bundle lands at local y=35 in the body frame.
            Place("Supply chest and ledger", Slice(deoksuSheet,0,0,54,36,Vector2.zero),1551,286,-8);
            for (int i = 0; i < supplyFrames.Length; ++i)
                supplyFrames[i] = Slice(deoksuSheet,i%5*96,36+(3-i/5)*96,96,96,new Vector2(32/96f,8/96f));
            supply = Place("Deoksu - quartermaster",supplyFrames[0],1544,286,-7);
        }
    }
}
