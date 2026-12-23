using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        [SerializeField] Texture2D mucheolSheet;
        readonly Sprite[] drillFrames = new Sprite[20], postFrames = new Sprite[4];
        SpriteRenderer drill, drillPost;
        static readonly int[] GuardStance = {0,0,1,1,2,1,3,3,0,0,1,1,3,3,0,0};
        // At 24 Hz, hold above the shoulder and accelerate through the cut.
        static readonly int[] Cut = {
            4,4,4,5,5,6,6,7,7,8,8,9,9,9,9,10,
            11,12,13,14,14,15,15,16,16,16,17,17,18,18,19,19
        };
        static int DrillPose(float seconds, out int post)
        {
            int tick = Mathf.FloorToInt(seconds * 24) % 144;
            post = 0;
            if (tick < 48) return GuardStance[tick/3];
            int phase = (tick - 48) % 48;
            if (phase >= Cut.Length) return GuardStance[phase - Cut.Length];
            if (phase >= 19 && phase < 27)
                post = phase < 22 ? 1 : phase < 24 ? 2 : 3;
            return Cut[phase];
        }

        void BuildDrill()
        {
            if (!mucheolSheet) return;
            for (int i = 0; i < drillFrames.Length; ++i)
                drillFrames[i] = Slice(mucheolSheet,i%5*96,56+(3-i/5)*96,96,96,new Vector2(36/96f,8/96f));
            for (int i = 0; i < postFrames.Length; ++i)
                postFrames[i] = Slice(mucheolSheet,i*32,0,32,56,new Vector2(.5f,0));
            drillPost = Place("Straw practice post",postFrames[0],317,286,-8);
            drill = Place("Mucheol - instructor",drillFrames[0],264,286,-7);
        }

        void UpdateDrill()
        {
            if (!drill) return;
            drill.sprite = drillFrames[DrillPose(Time.time, out int post)];
            drillPost.sprite = postFrames[post];
        }
    }
}
