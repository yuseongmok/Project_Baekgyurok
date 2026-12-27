using UnityEngine;

namespace Baekgyurok.Playground
{
    [RequireComponent(typeof(Camera))]
    public sealed class MortalVillage : MonoBehaviour
    {
        [System.Serializable]
        public struct Drift
        {
            public Transform strip;
            public int cycles;
        }

        [System.Serializable]
        public struct Reaper
        {
            public SpriteRenderer body, light;
            public Sprite[] frames, rims;
            public int phase;
        }

        public VillageRite rite;
        public Drift[] layers;
        public Reaper[] reapers;
        public SpriteRenderer soulGlow;
        const int Width = 640, Height = 360;
        Camera lens;
        int width, height;
        double origin;

        void OnEnable()
        {
            lens = GetComponent<Camera>();
            origin = Time.timeAsDouble;
            width = 0;
        }

        void LateUpdate()
        {
            if (width != Screen.width || height != Screen.height)
            {
                width = Screen.width;
                height = Screen.height;
                float fit = Mathf.Min(width / (float)Width, height / (float)Height);
                if (fit >= 1) fit = Mathf.Floor(fit);
                float w = Width * fit, h = Height * fit;
                lens.pixelRect = new Rect(Mathf.Floor((width-w)/2), Mathf.Floor((height-h)/2), w, h);
            }
            Sample(Time.timeAsDouble - origin);
        }

        // Two adjoining copies of each strip keep the loop continuous at the viewport edge.
        public void Sample(double seconds)
        {
            if (soulGlow)
            {
                float pulse = Mathf.Sin((float)(seconds % 5.0) * Mathf.PI * .4f);
                soulGlow.color = new Color(1, 1, 1, .82f + .18f * pulse);
            }
            foreach (var layer in layers)
            {
                int pixel = (int)System.Math.Round(seconds * layer.cycles) % Width;
                layer.strip.localPosition = new Vector3(pixel / 32f, 0, 0);
            }
            foreach (var actor in reapers)
            {
                int frame = ((int)(seconds * 5) + actor.phase) % actor.frames.Length;
                actor.body.sprite = actor.frames[frame];
                actor.light.sprite = actor.rims[frame];
            }
            if (rite) rite.Sample(this, (float)seconds);
        }
    }
}

