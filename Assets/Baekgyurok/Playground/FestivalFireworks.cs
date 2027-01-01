using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// FestivalBattle.cs가 확정한 폭죽 시각을 경고 범위와 점화음, 연속 섬광으로 표시
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(AudioSource))]
    public sealed class FestivalFireworks : MonoBehaviour
    {
        // GDD-013 폭죽 지연 1.5초, 범위와 연속 연출 간격은 첫 방 시험값
        internal const float Radius = 3.25f, Delay = 1.5f, Interval = .14f;
        internal const int Bursts = 4;
        internal const float End = Delay + (Bursts - 1) * Interval + .5f;
        internal float X => transform.position.x;

        // 경고선과 폭발 파편에 재사용할 작은 도트
        private readonly SpriteRenderer[] sparks = new SpriteRenderer[72];
        private SpriteRenderer body;
        private Sprite pixel;
        private AudioSource source;
        private AudioClip hiss, pop;
        private int lastBeat = -1;


        // 피해와 연출이 공유하는 각 폭발 시점
        internal static float BurstTime(int i) => Delay + Interval * i;


        // 점화음과 파편 생성은 씬마다 한 번만 수행
        private void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            source = GetComponent<AudioSource>();
            hiss = Noise(.105f, false);
            pop = Noise(.32f, true);
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 32);
            for (int i = 0; i < sparks.Length; i++)
            {
                var dot = new GameObject("Spark").AddComponent<SpriteRenderer>();
                dot.transform.SetParent(transform, false);
                dot.sprite = pixel;
                dot.sortingOrder = 7;
                dot.enabled = false;
                sparks[i] = dot;
            }
        }


        // 다른 방에서 같은 상자를 재사용할 때 이전 폭발의 표시 상태 제거
        private void OnEnable()
        {
            lastBeat = -1;
            body.enabled = true;
            body.color = Color.white;
            foreach (var dot in sparks) dot.enabled = false;
        }


        // 짧은 잡음 감쇠로 타는 심지와 폭죽 파열음 합성
        private static AudioClip Noise(float seconds, bool burst)
        {
            const int rate = 24000;
            var samples = new float[Mathf.RoundToInt(seconds * rate)];
            var random = new System.Random(31);
            float low = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float noise = (float)random.NextDouble() * 2 - 1;
                low += (noise - low) * .16f;
                samples[i] = (burst ? low + noise * .3f : (noise - low) * .09f) * Mathf.Exp(-6f * i / samples.Length);
            }
            var clip = AudioClip.Create(burst ? "Firecracker" : "Fuse", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }


        // 프레임 속도나 수신 간격에 관계없이 같은 경과 시간에 같은 범위 표시
        internal void Display(float time)
        {
            if (time <= 0 || lastBeat == int.MaxValue) return;
            // 폭발 시 상자 제거 후 마지막 파편까지만 재생
            bool warning = time < Delay;
            body.enabled = warning;
            if (time >= End)
            {
                foreach (var dot in sparks) dot.enabled = false;
                lastBeat = int.MaxValue;
                return;
            }

            // 점화음의 간격을 좁히다가 연속 폭발로 전환
            int beat = warning ? Mathf.FloorToInt(time * (4 + time * 2)) :
                16 + Mathf.Min(Bursts - 1, Mathf.FloorToInt((time - Delay) / Interval));
            if (beat > lastBeat)
            {
                lastBeat = beat;
                source.PlayOneShot(warning ? hiss : pop);
            }
            body.color = beat % 2 == 0 ? new Color(1, .28f, .13f) : Color.white;
            for (int i = 0; i < sparks.Length; i++)
            {
                var dot = sparks[i];
                // 점화 중에는 반원과 지면 표시, 이후에는 모든 입자가 부채꼴로 분산
                float angle = Mathf.PI * i / (warning ? 53 : sparks.Length - 1);
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                if (warning)
                {
                    dot.enabled = true;
                    dot.transform.localPosition = i < 54 ? dir * Radius :
                        Vector3.right * Mathf.Lerp(-Radius, Radius, (i - 54) / 17f);
                    dot.transform.localScale = new Vector3(3, 2, 1);
                    dot.color = beat % 2 == 0 ? new Color(1, .24f, .09f) : new Color(1, .79f, .26f);
                    continue;
                }

                // 각 파열마다 불티가 바깥으로 퍼졌다가 아래로 낙하
                float t = (time - BurstTime(i % Bursts)) / .49f;
                dot.enabled = t >= 0 && t < 1;
                if (!dot.enabled) continue;
                float distance = Radius * (1 - (1 - t) * (1 - t)) * (.6f + .1f * (i % 5));
                dot.transform.localPosition = dir * distance + Vector3.up * (.45f - t * t * 1.2f);
                dot.transform.localScale = Vector3.one * (6 - 5 * t);
                dot.color = Color.Lerp(new Color(1, 1, .7f), new Color(1, .12f, .03f, 0), t);
            }
        }


        // 동적으로 만든 도트와 음원 해제
        private void OnDestroy()
        {
            if (pixel) Destroy(pixel);
            if (hiss) Destroy(hiss);
            if (pop) Destroy(pop);
        }
    }
}
