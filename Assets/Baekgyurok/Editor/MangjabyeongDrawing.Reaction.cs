using UnityEngine;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// 망자병의 피격과 사망 자세, 재로 흩어지는 몸과 빠져나가는 요기
    ///
    /// 연관 스크립트
    /// - MangjabyeongDrawing.cs의 부위별 그리기에 자세표를 전달하고 완성된 몸을 재로 변경
    /// - MangjabyeongDrawing.Attack.cs의 환도를 쥔 팔을 함께 사용
    /// - BuildMangjabyeong.cs에 프레임 픽셀 제공
    /// </summary>
    public sealed partial class MangjabyeongDrawing
    {
        // 반응 규격, 시간은 MangjabyeongMotion.cs에서 관리

        // 떨어져 나온 재가 사라질 때까지의 소멸 진행량
        private const float AshLife = .35f;


        // 반응 자세표

        // 정면에서 맞아 상체가 젖혀졌다가 되돌아오는 피격
        private static readonly PoseTable Hit = new PoseTable
        {
            SoundFoot = new[] { 8, 9, 9, 8, 8, 8 },
            SoundLift = new[] { 0, 2, 3, 1, 0, 0 },
            SoundPitch = new[] { -8, -22, -22, -8, -8, 0 },
            DragFoot = new[] { -9, -12, -12, -11, -11, -9 },
            DragLift = new[] { 0, 0, 0, 0, 0, 0 },
            DragPitch = new[] { 0, 0, 0, 0, 0, 0 },
            BodyDrop = new[] { 1, 1, 1, 2, 3, 1 },
            Lean = new[] { -5, -7, -8, -5, -2, 1 },
            HeadDrop = new[] { 0, 0, 1, 3, 4, 2 },
            HeadTilt = new[] { -2, -3, -4, -2, 0, 1 },
            HandSwing = new[] { 0, 0, 0, 0, 0, 1 },
            ArmAngle = new[] { 48, 65, 76, 56, 30, 0 },
            HandX = new[] { 9, 12, 14, 13, 10, 7 },
            HandY = new[] { 11, 7, 4, 7, 11, 14 },
            SwordAngle = new[] { 44, 17, -9, 14, 37, 51 },
            SwordBehind = new[] { false, false, false, false, false, false },
            SweepFrom = new[] { NoSweep, NoSweep, NoSweep, NoSweep, NoSweep, NoSweep },
            Gust = new[] { -.3f, -.5f, -.5f, 0, 0, 0 },
            Neck = 1, Hem = 75, SkirtBack = 3, SkirtFront = 3
        };

        // 칼집과 손잡이를 붙잡은 채 뒤로 젖혀졌다가 준비 자세로 복귀
        private static readonly PoseTable HitSheathed = new PoseTable
        {
            SoundFoot = new[] { 10, 11, 11, 10, 10, 10 },
            SoundLift = new[] { 0, 2, 3, 1, 0, 0 },
            SoundPitch = new[] { -8, -18, -20, -10, 0, 0 },
            DragFoot = new[] { -11, -11, -11, -11, -11, -11 },
            DragLift = new int[6],
            DragPitch = new[] { 8, 0, 0, 0, 8, 15 },
            BodyDrop = new[] { 2, 1, 1, 3, 5, 4 },
            Lean = new[] { -2, -6, -8, -3, 4, 7 },
            HeadDrop = new[] { 1, 0, 1, 4, 6, 5 },
            HeadTilt = new[] { -2, -3, -4, -2, 1, 0 },
            GripX = new[] { -6, -4, -3, -5, -7, -8 },
            GripY = new[] { 12, 11, 10, 11, 12, 13 },
            SheathAngle = new[] { 169, 163, 158, 163, 170, 172 },
            ElbowSway = new[] { 0, 1, 1, 0, -1, 0 },
            Gust = new[] { -.3f, -.5f, -.5f, 0, 0, 0 },
            Neck = 2, Hem = 74, SkirtBack = 3, SkirtFront = 4, BentLegs = true
        };

        // 칼을 짚고 무릎부터 무너진 뒤 재로 흩어지는 사망
        private static readonly PoseTable Death = new PoseTable
        {
            SoundFoot = new[] { 9, 11, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 },
            SoundLift = new[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            SoundPitch = new[] { -20, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            DragFoot = new[] { -12, -11, -14, -15, -15, -15, -15, -15, -15, -15, -15, -15 },
            DragLift = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            DragPitch = new[] { 0, 35, 65, 75, 75, 75, 75, 75, 75, 75, 75, 75 },
            BodyDrop = new[] { 1, 4, 9, 11, 13, 13, 13, 13, 13, 13, 13, 13 },
            Lean = new[] { -8, 3, 7, 9, 11, 12, 12, 12, 12, 12, 12, 12 },
            HeadDrop = new[] { 0, 5, 11, 13, 18, 19, 19, 19, 19, 19, 19, 19 },
            HeadTilt = new[] { -4, 1, 2, 2, 4, 4, 4, 4, 4, 4, 4, 4 },
            HandSwing = new[] { 0, 2, 4, 6, 7, 7, 7, 7, 7, 7, 7, 7 },
            ArmAngle = new[] { 80, 45, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },

            // 3번째 프레임부터 몸이 내려앉아도 바닥에 짚은 칼은 같은 자리에 유지
            HandX = new[] { 15, 13, 12, 11, 9, 8, 8, 8, 8, 8, 8, 8 },
            HandY = new[] { -5, 7, 4, 2, 0, 0, 0, 0, 0, 0, 0, 0 },
            SwordAngle = new[] { -50, 60, 90, 90, 90, 90, 90, 90, 90, 90, 90, 90 },
            SwordBehind = new bool[12],
            SweepFrom = new[]
            {
                NoSweep, NoSweep, NoSweep, NoSweep, NoSweep, NoSweep,
                NoSweep, NoSweep, NoSweep, NoSweep, NoSweep, NoSweep
            },
            Gust = new[] { -.5f, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            Fade = new[] { 0, 0, 0, 0, 0, .18f, .36f, .54f, .72f, .9f, 1.1f, 2 },
            Neck = 1, Hem = 75, HemLimit = 82, SkirtBack = 5, SkirtFront = 4
        };


        // 프레임 생성

        // 피격 프레임 한 장의 픽셀 생성
        public static Color32[] DrawHit(Color32[] idle, int frame)
        {
            return Draw(idle, Hit, frame, AttackWidth);
        }


        // 검집에 칼을 넣은 상태의 피격 프레임
        public static Color32[] DrawHitSheathed(Color32[] idle, int frame)
        {
            return Draw(idle, HitSheathed, frame, AttackWidth);
        }


        // 사망 프레임 한 장의 픽셀 생성, 마지막 프레임은 빈 그림
        public static Color32[] DrawDeath(Color32[] idle, int frame)
        {
            return Draw(idle, Death, frame, AttackWidth);
        }


        // 소멸 표현

        // GDD-006 처치 연출에 따라 몸을 재로 흩고 요기 방출
        private void Dissolve()
        {
            float fade = pose.Fade != null ? pose.Fade[frame] : 0;
            if (fade <= 0) return;

            // 완성된 몸을 따로 보관한 뒤 남은 부분과 날리는 재를 다시 기록
            var body = (Color32[])image.Clone();
            System.Array.Clear(image, 0, image.Length);
            DrawSpirit(fade);

            // 기준이 되는 가장 높은 행
            int top = 0;
            while (top < Ground && !HasPixel(body, top)) top++;

            int offset = (width - Width) / 2;
            for (int y = top; y < Height; y++)
            for (int x = 0; x < width; x++)
            {
                Color32 color = body[(Height - 1 - y) * width + x];
                if (color.a == 0) continue;

                // 위에서 아래로 무너지며 두 픽셀 덩어리마다 시점이 어긋남
                float height = Mathf.InverseLerp(top, Ground, y);
                float age = fade - height * .6f - Noise(x / 2, y / 2, 1) * .35f;
                if (age <= 0)
                {
                    Put(x - offset, y, color);
                    continue;
                }

                // 오래된 재일수록 성기고 멀리 떠오름
                if (age > AshLife || Noise(x, y, 2) > .6f * (1 - age / AshLife)) continue;
                float speed = .5f + Noise(x, y, 3);
                int driftX = Mathf.RoundToInt(age * 55 * speed), driftY = Mathf.RoundToInt(age * 65 * speed);
                Put(x - offset - driftX, y - driftY,
                    age < .08f ? color : age < .18f ? Pixel(38, 51) : age < .27f ? Pixel(39, 50) : Pixel(40, 60));
            }
        }


        // 무너진 몸에서 구불거리며 떠오르는 요기 세 줄기
        private void DrawSpirit(float fade)
        {
            if (fade > 1.2f) return;
            for (int stream = 0; stream < 3; stream++)
            {
                // 줄기마다 다른 높이에서 시작하여 소멸이 진행될수록 상승
                float bottom = 74 - fade * 42 + stream * 7;
                int length = Mathf.RoundToInt(24 * Mathf.Min(1, fade * 3) * Mathf.Clamp01((1.3f - fade) * 2));
                for (int i = 0; i < length; i++)
                {
                    float swing = Mathf.Sin(i * .3f + stream * 2.1f + fade * 7) * (1.5f + i * .1f);
                    int x = Mathf.RoundToInt(44 + stream * 9 + swing), y = Mathf.RoundToInt(bottom - i);

                    // 가운데는 밝고 굵으며 양 끝은 가늘고 어두움
                    float edge = Mathf.Min(i, length - 1 - i) / (length * .5f);
                    if (edge > .7f) Put(x - 2, y, Pixel(40, 60));
                    if (edge > .25f) Put(x - 1, y, Pixel(39, 50));
                    if (edge > .45f) Put(x + 1, y, Pixel(39, 50));
                    if (edge > .6f) Put(x + 2, y, Pixel(40, 60));
                    Put(x, y, edge > .3f ? Pixel(38, 51) : Pixel(39, 50));
                }
            }
        }


        // 한 행에 그려진 픽셀이 있는지 확인
        private bool HasPixel(Color32[] pixels, int y)
        {
            for (int x = 0; x < width; x++)
                if (pixels[(Height - 1 - y) * width + x].a != 0) return true;
            return false;
        }


        // 다시 생성해도 같은 그림이 나오는 0~1 좌표 난수
        private static float Noise(int x, int y, int seed)
        {
            unchecked
            {
                uint value = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                value = (value ^ (value >> 13)) * 1274126177;
                return ((value ^ (value >> 16)) & 1023) / 1023f;
            }
        }
    }
}
