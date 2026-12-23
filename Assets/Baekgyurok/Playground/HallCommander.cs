using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        [SerializeField] Texture2D taegyeomSheet;
        readonly Sprite[] commanderFrames = new Sprite[20];
        SpriteRenderer commander;

        // 8 samples per second. Both rollers stay in the hand poses as the route unfolds.
        static readonly int[] BriefingCycle = {
            0,0,0,1,1,2,1,1,3,3,0,0,1,1,3,3,
            4,5,6,7,8,9,10,10,10,11,10,10,
            12,12,13,13,13,13,14,14,14,15,15,15,
            16,17,18,19,3,3,0,0
        };

        static int CommanderPose(float seconds)
        {
            return BriefingCycle[Mathf.FloorToInt(seconds * 8) % BriefingCycle.Length];
        }

        void BuildCommander()
        {
            if (!taegyeomSheet) return;
            for (int i = 0; i < commanderFrames.Length; i++)
                commanderFrames[i] = Slice(taegyeomSheet, i%5*96, (3-i/5)*96, 96,96, new Vector2(32/96f,8/96f));
            commander = Place("Taegyeom - commander", commanderFrames[0],1052,286,-6);
        }
    }
}
