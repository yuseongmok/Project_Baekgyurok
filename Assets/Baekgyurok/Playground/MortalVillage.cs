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
        // Real playback seconds, independent of the speed ramps on the story clock.
        [System.Serializable]
        sealed class SoundCue
        {
            public AudioClip clip;
            public float start, end, gain, pan, offset, attack, fade;
            public bool loop;
            AudioSource source;
            bool active;

            public void Stop()
            {
                if (active && source) source.Stop();
                active = false;
            }

            public void Tick(GameObject host, double seconds)
            {
                if (!clip || seconds < start || (end > 0 && seconds >= end))
                {
                    Stop();
                    return;
                }
                float age = (float)(seconds - start);
                if (!source)
                {
                    source = host.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.clip = clip;
                    source.loop = loop;
                    source.panStereo = pan;
                }
                float level = gain;
                if (attack > 0) level *= Mathf.SmoothStep(0, 1, age / attack);
                if (fade > 0 && end > 0) level *= Mathf.SmoothStep(0, 1, (end - start - age) / fade);
                source.volume = level;
                if (active) return;
                active = true;
                if (!loop && age + offset >= clip.length) return;
                source.time = (offset + age) % clip.length;
                source.Play();
            }
        }

        [SerializeField] SoundCue[] soundtrack = System.Array.Empty<SoundCue>();

        void OnDisable()
        {
            foreach (var cue in soundtrack) cue.Stop();
        }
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

        internal TrainingPlayground battle;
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
            double elapsed = battle ? battle.VillageClock : Time.timeAsDouble - origin;
            Sample(elapsed);
            PlaySoundtrack(elapsed);
            if(battle && rite.BossIntroComplete) battle.ShowBattle();
        }

        void PlaySoundtrack(double elapsed)
        {
            foreach (var cue in soundtrack) cue.Tick(gameObject, elapsed);
        }

        // Two adjoining copies of each strip keep the loop continuous at the viewport edge.
        public void Sample(double seconds)
        {
            double story = rite ? VillageRite.StoryTime(seconds) : seconds;
            if (rite) seconds = VillageRite.DuelClock(story);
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

