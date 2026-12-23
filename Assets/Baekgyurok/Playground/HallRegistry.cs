using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        [SerializeField] Texture2D seogyeomSheet;
        readonly Sprite[] registryFrames = new Sprite[20];
        SpriteRenderer registry;
        static readonly int[] RegistryRest = {0,0,1,1,2,1,3,3,0,0,1,1,1,3,3,0};
        // Settle above the page, make three strokes, lift the brush and review the entry.
        static readonly int[] Inscribe = {
            4,5,6,7,7,8,9,10,11,11,12,13,14,15,16,17,18,19,19,19
        };
        static int RegistryPose(float seconds)
        {
            int tick = Mathf.FloorToInt(seconds * 24) % 144;
            if (tick < 48) return RegistryRest[tick / 3];
            return Inscribe[(tick - 48) * Inscribe.Length / 96];
        }

        void BuildRegistry()
        {
            if (!seogyeomSheet) return;
            Place("Ledger desk and inkstone", Slice(seogyeomSheet,0,0,58,36,Vector2.zero),911,286,-8);
            for (int i = 0; i < registryFrames.Length; ++i)
                registryFrames[i] = Slice(seogyeomSheet,i%5*96,36+(3-i/5)*96,96,96,new Vector2(32/96f,8/96f));
            registry = Place("Seogyeom - registrar",registryFrames[0],904,286,-7);
        }
    }
}
