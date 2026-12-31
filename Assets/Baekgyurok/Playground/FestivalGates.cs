using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// FestivalNetwork.cs에서 방 번호와 함께 복제할 두 귀문의 출현 및 개방 상태
    /// </summary>
    internal struct FestivalPassage : INetworkStruct
    {
        internal float age, left, right;
        // 이동 승인 후 경과 시간(초), 0이면 평상시
        internal float travel;
        // 완전히 검은 구간의 한가운데서 방 교체
        private const float Darken = .13f, Hold = .08f, Reveal = .17f;
        internal const float SwapAt = Darken + Hold / 2;
        internal const float Duration = Darken + Hold + Reveal;
        internal float Blackout => travel < Darken ? Mathf.SmoothStep(0, 1, travel / Darken)
            : Mathf.SmoothStep(1, 0, (travel - Darken - Hold) / Reveal);
    }


    /// <summary>
    /// FestivalBattle.cs에서 전멸을 확인한 뒤 두 GuimunPortal.cs의 개폐와 출현 효과를 함께 재생
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class FestivalGates : MonoBehaviour
    {
        // 야시장 바닥을 원점으로 하는 왼쪽과 오른쪽 귀문
        [SerializeField] private GuimunPortal left, right;
        // GDD-004 귀문 출현 연출의 시험 시간과 도트 높이
        private const float RiseSeconds = 2.5f;
        private const int Height = 58;
        private const float Reach = 1.5f;
        private int frame = -1;
        // 두 문이 땅을 뚫을 때 한 번만 재생하는 효과음
        private AudioClip rumble;


        // GDD-004 두 사자가 같은 문 앞에 서 있을 때만 개방, 이전 틱부터 열린 문에서만 입력 허용
        internal bool Step(ref FestivalPassage state, FestivalMotion first, FestivalMotion second, bool talk, float dt)
        {
            state.age += dt;
            bool ready = state.age >= RiseSeconds && !first.combat.fighter.Down && !second.combat.fighter.Down;
            bool atLeft = ready && Near(left, first) && Near(left, second);
            bool atRight = ready && Near(right, first) && Near(right, second);
            bool enter = talk && ((atLeft && state.left >= 1) || (atRight && state.right >= 1));
            state.left = GuimunPortal.Progress(state.left, atLeft, dt);
            state.right = GuimunPortal.Progress(state.right, atRight, dt);
            return enter;
        }


        // 문틀 중심의 가로 거리와 바닥 접지 확인
        private static bool Near(GuimunPortal gate, FestivalMotion player) =>
            player.y == 0 && Mathf.Abs(player.x - gate.transform.position.x) <= Reach;


        // 방마다 같은 문틀과 효과음 재사용
        private void OnEnable()
        {
            frame = -1;
            if (!rumble) rumble = CreateRumble();
            GetComponent<AudioSource>().PlayOneShot(rumble);
        }


        // 두 화면에서 동일한 출현 시각과 개방률로 본부 귀문 재생
        internal void Display(FestivalPassage state)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            int current = Mathf.FloorToInt(state.age * 30);
            if (current == frame && left.IsOpen == (state.left >= 1) && right.IsOpen == (state.right >= 1)) return;
            frame = current;
            float progress = Mathf.SmoothStep(0, 1, state.age / RiseSeconds);
            int height = Mathf.RoundToInt(Mathf.Lerp(-64, Height, progress));
            Show(left, height, state.age, state.left);
            Show(right, height, state.age, state.right);
        }


        // 지면과 같은 높이에서 먼지와 파편 발생
        private void Show(GuimunPortal gate, int height, float age, float opening)
        {
            var position = gate.transform.localPosition;
            position.y = height / 32f;
            gate.transform.localPosition = position;
            gate.ShowMarket(age, -height, opening);
            gate.SampleDebris(age, transform.position.y);
        }


        // 미니맵에서 사용할 두 문틀의 월드 가로 좌표
        internal Vector2 Positions => new Vector2(left.transform.position.x, right.transform.position.x);


        // GDD-013 지면 진동에 돌이 갈라지는 짧은 마찰음을 겹침
        private static AudioClip CreateRumble()
        {
            const int rate = 24000;
            var samples = new float[Mathf.RoundToInt(rate * RiseSeconds)];
            var noise = new System.Random(13);
            float low = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                // 저역 진동과 불규칙한 파열음 감쇠
                float t = i / (float)rate;
                float raw = (float)noise.NextDouble() * 2 - 1;
                low += .028f * (raw - low);
                float chip = Mathf.Exp(-70 * Mathf.Repeat(t + .009f * Mathf.Sin(27 * t), .13f));
                samples[i] = Mathf.Sin(t / RiseSeconds * Mathf.PI) * (low * 1.3f + raw * chip * .22f);
            }
            var clip = AudioClip.Create("Guimun stone", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }


        // 씬 종료 시 동적 음원 해제
        private void OnDestroy()
        {
            if (rumble) Destroy(rumble);
        }
    }
}
