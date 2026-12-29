namespace Baekgyurok.Playground
{
    /// <summary>
    /// 망자병 동작의 길이와 이동 거리, 칼이 닿는 범위
    ///
    /// 연관 스크립트
    /// - YokaiAttack.cs의 전진 베기 이동과 타격 판정에 시간과 거리 제공
    /// - MangjabyeongPose.cs의 자세 전환과 재생에 프레임 길이 제공
    /// - MangjabyeongDrawing.cs가 같은 값으로 프레임을 그려 그림과 판정 일치
    /// </summary>
    public static class MangjabyeongMotion
    {
        // 공통 단위, 모든 값은 조정 가능한 초기값

        // 그림의 유닛당 픽셀 수
        public const float PixelsPerUnit = 32;

        // 공격과 반응 프레임 길이의 단위가 되는 초당 틱 수
        public const int TickRate = 60;


        // 반복 동작

        // 대기와 걷기, 추격 한 주기의 프레임 수
        public const int LoopFrames = 8;

        // 대기의 초당 프레임 수
        public const int IdleRate = 6;

        // 걷기의 초당 프레임 수
        public const int WalkRate = 10;

        // 걷기 한 프레임에 이동하는 픽셀 수, 이동 속도 = 3 * 10 / 32 = 0.9375 유닛/초
        public const int WalkStep = 3;

        // 추격의 초당 프레임 수
        public const int ChaseRate = 12;

        // 추격 한 프레임에 이동하는 픽셀 수, 이동 속도 = 8 * 12 / 32 = 3 유닛/초
        public const int ChaseStep = 8;


        // 추격 앞뒤로 칼을 넣고 뽑는 연결 동작

        // 첫 감지와 전투 중 공통 납도 60틱(1초), 칼끝 정렬 16틱과 삽입 및 마무리 44틱
        public static readonly int[] SheatheTicks = { 4, 4, 4, 4, 5, 5, 7, 6, 7, 6, 5, 3 };

        // 추격 전 제자리 납도 60틱(1초)
        public static readonly int[] RunSheatheTicks = { 3, 3, 4, 3, 3, 3, 4, 4, 4, 4, 4, 4, 5, 5, 4, 3 };

        // 칼을 뽑는 프레임별 길이 (1/60초), 합계 10
        public static readonly int[] UnsheatheTicks = { 2, 2, 1, 1, 1, 1, 2 };

        // 추격 실패 후 멈춰 서서 검을 뽑고 대기 자세로 돌아오는 75틱(1.25초)
        public static readonly int[] ReturnIdleTicks = { 3, 3, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 5, 5, 6, 7, 2 };

        // 양발이 땅에 닿은 네 번째 프레임의 시작 시각 (초)
        public static readonly float ReturnIdleStandingStart =
            (ReturnIdleTicks[0] + ReturnIdleTicks[1] + ReturnIdleTicks[2]) / (float)TickRate;


        // 전방 베기

        // 프레임별 길이 (1/60초), 예고 35 뒤 7~8번째 프레임이 타격 구간
        public static readonly int[] SlashTicks = { 3, 2, 6, 18, 3, 3, 3, 4, 3, 8, 4, 4 };

        // 프레임별로 몸 중심에서 칼끝까지의 픽셀 수, 0은 판정이 없는 프레임
        public static readonly int[] SlashReach = { 0, 0, 0, 0, 0, 0, 57, 56, 0, 0, 0, 0 };


        // 전진 베기, 칼집에서 뽑아 벤 뒤 다시 칼집에 넣는 일섬

        // 예고 30틱 뒤 8~9번째에 타격, 10~11번째에 착지, 13번째부터 제자리 납도 60틱(1초)
        public static readonly int[] LungeTicks = { 5, 5, 16, 1, 1, 1, 1, 4, 4, 3, 3, 4, 6, 4, 6, 5, 5, 7, 6, 7, 6, 5, 3 };

        // 프레임별로 몸 중심에서 칼끝까지의 픽셀 수, 0은 판정이 없는 프레임
        public static readonly int[] LungeReach = { 0, 0, 0, 0, 0, 0, 0, 62, 62, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

        // 프레임별로 앞으로 이동하는 픽셀 수, 합계 40픽셀 = 1.25유닛
        public static readonly float[] LungeAdvance = { 0, 0, 0, 1.5f, 1.5f, 1.5f, 1.5f, 15, 14, 4, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };


        // 그림과 피격 판정에서 공유하는 칼의 위치

        // 칼끝까지 완전히 뽑아 칼집에서 분리된 프레임
        public const int NoSheath = -1;

        // 제자리 납도 중 칼집 밖에 드러난 칼날 길이 (픽셀)
        public static readonly int[] SheathePullOut = { NoSheath, NoSheath, NoSheath, NoSheath, 17, 15, 12, 9, 6, 3, 1, 0 };

        // 추격 전 납도 중 칼집 밖에 드러난 칼날 길이 (픽셀)
        public static readonly int[] RunSheathePullOut = { NoSheath, NoSheath, NoSheath, NoSheath, NoSheath, 17, 16, 14, 12, 10, 8, 6, 4, 2, 1, 0 };

        // 발도 중 칼집 밖에 드러난 칼날 길이 (픽셀)
        public static readonly int[] UnsheathePullOut = { 3, 10, 16, NoSheath, NoSheath, NoSheath, NoSheath };

        // 추격 실패 후 10번째 프레임부터 검집을 벗어난 칼날
        public static readonly int[] ReturnIdlePullOut = { 0, 0, 0, 0, 0, 3, 8, 13, 17, NoSheath, NoSheath, NoSheath, NoSheath, NoSheath, NoSheath, NoSheath, NoSheath, NoSheath };

        // 일섬 중 칼집 밖에 드러난 칼날 길이 (픽셀)
        public static readonly int[] LungePullOut = { 0, 0, 0, 9, 18, NoSheath, NoSheath, NoSheath, NoSheath, NoSheath, NoSheath, NoSheath, NoSheath, NoSheath, NoSheath, 18, 16, 13, 10, 7, 4, 2, 0 };


        // 반응

        // 피격 프레임별 길이 (1/60초), 합계 20
        public static readonly int[] HitTicks = { 3, 3, 3, 3, 3, 5 };

        // 사망 프레임별 길이 (1/60초), 1~5번째는 무너짐이고 6번째부터 소멸
        public static readonly int[] DeathTicks = { 5, 6, 6, 7, 18, 6, 6, 6, 7, 7, 8, 2 };


        // 길이 계산

        // 프레임별 길이를 합한 동작 전체 시간 (초)
        public static float Seconds(int[] ticks)
        {
            // 누적 틱 수
            int total = 0;
            foreach (int tick in ticks) total += tick;
            return total / (float)TickRate;
        }


        // 재생 비율을 틱으로 환산해 피격 직전의 칼 위치 판정
        public static bool BladeFree(int[] ticks, int[] pullOut, float progress)
        {
            float time = progress * Seconds(ticks) * TickRate;
            int end = 0;
            for (int i = 0; i < ticks.Length; i++)
            {
                end += ticks[i];
                if (time < end) return pullOut[i] == NoSheath;
            }

            return pullOut[pullOut.Length - 1] == NoSheath;
        }


        // 전진 베기를 시작한 뒤 지난 시간까지의 누적 이동 거리 (유닛)
        public static float LungeDistance(float seconds)
        {
            // 남은 틱과 누적 픽셀
            float left = seconds * TickRate, pixels = 0;
            for (int i = 0; i < LungeTicks.Length && left > 0; i++)
            {
                // 프레임 안에서는 일정한 속도로 이동하여 끊김 방지
                float share = left < LungeTicks[i] ? left / LungeTicks[i] : 1;
                pixels += LungeAdvance[i] * share;
                left -= LungeTicks[i];
            }

            return pixels / PixelsPerUnit;
        }


        // 두 시각 사이에 지나간 타격 프레임의 가장 긴 칼 길이 (유닛), 0은 판정 없음
        public static float Reach(int[] ticks, int[] reach, float from, float to)
        {
            // 프레임 시작 틱과 가장 긴 길이
            float start = 0, longest = 0;
            for (int i = 0; i < ticks.Length; i++)
            {
                // 긴 화면 프레임이 타격 구간을 건너뛰어도 판정 유지
                float end = start + ticks[i];
                if (reach[i] > longest && from * TickRate < end && to * TickRate >= start) longest = reach[i];
                start = end;
            }

            return longest / PixelsPerUnit;
        }
    }
}
