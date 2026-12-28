using Baekgyurok.Playground;
using UnityEngine;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// 망자병이 칼을 넣고 추격하다 다시 뽑을 때의 자세와 칼집, 두 팔
    ///
    /// 연관 스크립트
    /// - MangjabyeongDrawing.cs의 자세표에서 손잡이 위치와 칼집 각도를 받고 합성 순서에 맞춰 호출됨
    /// - MangjabyeongDrawing.Attack.cs의 환도 쪽 어깨 위치와 칼을 완전히 뽑은 팔 사용
    /// - BuildMangjabyeong.cs에 칼을 넣고 뽑는 프레임 픽셀 제공
    /// </summary>
    public sealed partial class MangjabyeongDrawing
    {
        // 칼집 규격

        // 손잡이를 쥔 손에서 코등이까지의 픽셀 수
        private const int HiltLength = 4;

        // 손잡이를 쥔 손에서 칼집 끝까지의 픽셀 수
        private const int SheathLength = 31;

        // 칼이 칼집에서 완전히 빠져나온 프레임 표시
        private const int NoSheath = MangjabyeongMotion.NoSheath;


        // 연결 자세표

        // 칼을 칼집에 넣은 채 숨을 고르며 다음 공격을 기다리는 자세
        private static readonly PoseTable Ready = new PoseTable
        {
            SoundFoot = new[] { 10, 10, 10, 10, 10, 10, 10, 10 },
            SoundLift = new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
            SoundPitch = new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
            DragFoot = new[] { -11, -11, -11, -11, -11, -11, -11, -11 },
            DragLift = new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
            DragPitch = new[] { 15, 15, 15, 15, 15, 15, 15, 15 },
            BodyDrop = new[] { 4, 4, 5, 5, 5, 5, 4, 4 },
            Lean = new[] { 7, 7, 7, 8, 8, 8, 7, 7 },
            HeadDrop = new[] { 5, 5, 6, 7, 7, 6, 6, 5 },
            HeadTilt = new[] { 0, 0, 0, 1, 1, 0, 0, 0 },
            GripX = new[] { -8, -8, -8, -8, -8, -8, -8, -8 },
            GripY = new[] { 13, 13, 13, 12, 12, 12, 13, 13 },
            SheathAngle = new[] { 172, 172, 171, 171, 171, 171, 172, 172 },
            ElbowSway = new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
            Neck = 2, Hem = 74, SkirtBack = 3, SkirtFront = 4, BentLegs = true
        };

        // 제자리에서 칼을 되돌려 넣고 몸을 낮추는 추격 예고
        private static readonly PoseTable Sheathe = new PoseTable
        {
            SoundFoot = new[] { 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8 },
            SoundLift = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            SoundPitch = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            DragFoot = new[] { -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9 },
            DragLift = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            DragPitch = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            BodyDrop = new[] { 0, 0, 1, 1, 2, 2, 2, 2, 2, 3, 3, 3 },
            Lean = new[] { 2, 2, 3, 3, 3, 4, 4, 5, 5, 6, 6, 7 },
            HeadDrop = new[] { 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 5, 5 },
            HeadTilt = new[] { 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0 },
            GripX = new[] { -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8 },
            GripY = new[] { 13, 13, 12, 12, 12, 12, 12, 12, 12, 12, 13, 13 },
            SheathAngle = new[] { 151, 156, 161, 165, 168, 169, 170, 171, 171, 172, 173, 172 },
            SheathBehind = new[] { true, true, true, true, false, false, false, false, false, false, false, false },
            PullOut = MangjabyeongMotion.SheathePullOut,
            ElbowSway = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            HandX = new[] { 7, 12, 15, 14, 0, 0, 0, 0, 0, 0, 0, 0 },
            HandY = new[] { 13, 9, 7, 6, 0, 0, 0, 0, 0, 0, 0, 0 },
            SwordAngle = new[] { 49, 79, 111, 143, 0, 0, 0, 0, 0, 0, 0, 0 },
            Gust = new[] { 0, 0, 0, 0, .2f, .2f, .2f, .2f, .2f, .6f, .6f, .6f },
            Neck = 2, Hem = 74, SkirtBack = 2, SkirtFront = 4, BentLegs = true
        };

        // 추격 전 양발을 고정하고 칼을 넣으며 상체만 앞으로 기울이는 동작
        private static readonly PoseTable RunSheathe = new PoseTable
        {
            SoundFoot = new[] { 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8 },
            SoundLift = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            SoundPitch = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            DragFoot = new[] { -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9 },
            DragLift = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            DragPitch = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            BodyDrop = new[] { 0, 0, 0, 1, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3 },
            Lean = new[] { 2, 2, 2, 3, 3, 3, 3, 4, 4, 5, 5, 5, 6, 6, 7, 7 },
            HeadDrop = new[] { 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 5 },
            HeadTilt = new[] { 0, 0, 0, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0 },
            GripX = new[] { -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8 },
            GripY = new[] { 13, 13, 13, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 13, 13, 13 },
            SheathAngle = new[] { 151, 155, 159, 163, 166, 168, 169, 169, 170, 170, 171, 171, 171, 172, 172, 172 },
            SheathBehind = new[] { true, true, true, true, true, false, false, false, false, false, false, false, false, false, false, false },
            PullOut = MangjabyeongMotion.RunSheathePullOut,
            ElbowSway = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            HandX = new[] { 7, 11, 14, 15, 14, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            HandY = new[] { 13, 10, 7, 6, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            SwordAngle = new[] { 49, 74, 99, 124, 149, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            Gust = new[] { 0, 0, 0, 0, 0, 0, 0, 0, .1f, .1f, .1f, .1f, .2f, .2f, .3f, .4f },
            Neck = 2, Hem = 74, SkirtBack = 2, SkirtFront = 4, BentLegs = true
        };

        // 발을 디뎌 멈추며 칼을 앞으로 뽑는 동작
        private static readonly PoseTable Unsheathe = new PoseTable
        {
            SoundFoot = new[] { 12, 12, 10, 10, 10, 9, 9 },
            SoundLift = new[] { 0, 0, 0, 0, 0, 0, 0 },
            SoundPitch = new[] { -8, -8, 0, 0, 0, 0, 0 },
            DragFoot = new[] { -11, -11, -10, -10, -10, -9, -9 },
            DragLift = new[] { 0, 0, 0, 0, 0, 0, 0 },
            DragPitch = new[] { 25, 25, 10, 10, 10, 0, 0 },
            BodyDrop = new[] { 4, 4, 3, 3, 3, 2, 2 },
            Lean = new[] { 9, 8, 7, 6, 5, 4, 3 },
            HeadDrop = new[] { 5, 5, 3, 3, 3, 2, 2 },
            HeadTilt = new[] { 0, 0, 0, 0, 0, 0, 0 },
            GripX = new[] { -8, -8, -8, -8, -8, -8, -8 },
            GripY = new[] { 13, 13, 12, 12, 12, 13, 13 },
            SheathAngle = new[] { 172, 171, 170, 166, 162, 157, 151 },
            SheathBehind = new[] { false, false, false, true, true, true, true },
            PullOut = MangjabyeongMotion.UnsheathePullOut,
            ElbowSway = new[] { 0, 0, 0, 0, 0, 0, 0 },
            HandX = new[] { 0, 0, 0, 14, 16, 14, 9 },
            HandY = new[] { 0, 0, 0, 6, 6, 9, 13 },
            SwordAngle = new[] { 0, 0, 0, 140, 107, 74, 46 },
            Gust = new[] { .9f, .9f, .5f, .5f, .5f, .2f, .2f },
            Neck = 2, Hem = 74, SkirtBack = 2, SkirtFront = 4, BentLegs = true
        };


        // 멀어진 대상을 끝까지 바라보는 복귀와 쓰러진 대상을 내려다보는 복귀
        private static readonly PoseTable ReturnIdle = ReturnPose(false);

        private static readonly PoseTable ReturnIdleDown = ReturnPose(true);

        // 검을 뽑은 뒤 칼집이 허리 뒤로 돌아가며 화면에 투영되는 길이
        private static readonly int[] ReturnSheathLength = { 31, 31, 31, 31, 31, 31, 31, 31, 31, 31, 30, 28, 25, 21, 17, 13, 9 };


        // 대상 상실 후 복귀 자세 여부
        private bool Returning => pose == ReturnIdle || pose == ReturnIdleDown;


        // 한 번만 디디고 양발을 고정한 채 검을 뽑으며 몸을 일으키는 자세
        private static PoseTable ReturnPose(bool down)
        {
            return new PoseTable
            {
                SoundFoot = new[] { 10, 9, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8 },
                SoundLift = new int[17],
                SoundPitch = new[] { -10, -4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                DragFoot = new[] { -12, -11, -10, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9 },
                DragLift = new[] { 4, 2, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                DragPitch = new[] { 45, 32, 16, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                BodyDrop = new[] { 2, 4, 5, 4, 4, 3, 3, 3, 2, 2, 2, 1, 1, 1, 0, 0, 0 },
                Lean = new[] { 10, 10, 9, 8, 7, 7, 6, 6, 5, 5, 4, 4, 3, 3, 2, 2, 2 },
                HeadDrop = down ? new[] { 5, 6, 7, 7, 7, 7, 7, 6, 6, 6, 5, 5, 4, 3, 2, 1, 1 } :
                    new[] { 5, 6, 6, 5, 4, 4, 3, 3, 3, 3, 2, 2, 2, 2, 1, 1, 1 },
                HeadTilt = down ? new[] { 0, 1, 2, 3, 4, 4, 4, 4, 4, 4, 3, 3, 2, 1, 1, 0, 0 } :
                    new[] { 0, 0, 0, 0, -1, -1, -1, -1, -1, 0, 0, 0, 0, 0, 0, 0, 0 },
                GripX = new[] { -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8 },
                GripY = new[] { 13, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12 },
                SheathAngle = new[] { 172, 171, 170, 170, 170, 170, 170, 170, 169, 167, 164, 161, 157, 153, 149, 145, 141 },
                SheathBehind = new[] { false, false, false, false, false, false, false, false, false, true, true, true, true, true, true, true, true },
                PullOut = MangjabyeongMotion.ReturnIdlePullOut,
                ElbowSway = new int[17],
                HandX = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 13, 15, 16, 15, 13, 10, 6, 3 },
                HandY = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 7, 6, 6, 7, 9, 11, 13, 14 },
                SwordAngle = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 151, 129, 106, 86, 70, 57, 50, 46 },
                Gust = new[] { 1, .75f, .5f, .3f, .2f, .1f, .05f, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                Neck = 1, Hem = 75, SkirtBack = 2, SkirtFront = 3, SmoothCloth = true
            };
        }


        // 프레임 생성

        // 칼을 넣은 채 기다리는 프레임 한 장의 픽셀 생성
        public static Color32[] DrawReady(Color32[] idle, int frame)
        {
            return Draw(idle, Ready, frame, Width);
        }


        // 제자리에서 칼을 넣는 프레임 한 장의 픽셀 생성
        public static Color32[] DrawSheathe(Color32[] idle, int frame)
        {
            return Draw(idle, Sheathe, frame, AttackWidth);
        }


        // 추격 직전 제자리에서 칼을 넣는 프레임 한 장의 픽셀 생성
        public static Color32[] DrawRunSheathe(Color32[] idle, int frame)
        {
            return Draw(idle, RunSheathe, frame, AttackWidth);
        }


        // 칼을 뽑는 프레임 한 장의 픽셀 생성
        public static Color32[] DrawUnsheathe(Color32[] idle, int frame)
        {
            return Draw(idle, Unsheathe, frame, AttackWidth);
        }


        // 추격 거리 이탈 후 복귀
        public static Color32[] DrawReturnIdle(Color32[] idle, int frame)
        {
            return DrawReturn(idle, ReturnIdle, frame);
        }


        // 모든 대상이 전투불능일 때의 복귀
        public static Color32[] DrawReturnIdleDown(Color32[] idle, int frame)
        {
            return DrawReturn(idle, ReturnIdleDown, frame);
        }


        // 마지막 장은 대기 첫 장과 같은 픽셀을 넓은 시트 중앙에 배치
        private static Color32[] DrawReturn(Color32[] idle, PoseTable pose, int frame)
        {
            if (frame == MangjabyeongMotion.ReturnIdleTicks.Length - 1)
                return Draw(idle, Idle, 0, AttackWidth);

            return Draw(idle, pose, frame, AttackWidth);
        }


        // 위치 계산

        // 환도 손잡이의 중심
        private Vector2 Grip => SwordShoulder + new Vector2(pose.GripX[frame], pose.GripY[frame]);


        // 손잡이에서 칼집 끝을 향하는 방향
        private Vector2 SheathDirection
        {
            get
            {
                float angle = pose.SheathAngle[frame] * Mathf.Deg2Rad;
                return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
        }


        // 현재 프레임에서 칼집 밖으로 나온 칼날의 픽셀 수
        private int Pulled => pose.PullOut == null ? 0 : pose.PullOut[frame];


        // 칼집이 옷 뒤에 놓이는지 여부
        private bool SheathHidden => pose.SheathBehind != null && pose.SheathBehind[frame];


        // 칼집과 두 팔

        // 허리에 찬 칼집과 손잡이를 쥔 팔
        private void DrawHiltArm()
        {
            // 완전히 뽑은 칼은 공격 동작과 같은 팔로 표시
            if (Pulled == NoSheath)
            {
                if (!SheathHidden) DrawSheath();
                DrawAttackArm();
                return;
            }

            DrawPulledBlade();
            DrawSheath();
            DrawGuard();

            // 발도 전후에 같은 팔 길이로 손잡이를 따라가는 팔
            Vector2 hand = Grip - SheathDirection * (1 + Pulled);
            DrawSwordSleeve(SwordShoulder, hand);
            DrawGlove(hand);
        }


        // 뛰는 동안 칼집이 흔들리지 않도록 입구를 누르는 원본 빈팔
        private void DrawSheathArm()
        {
            // 원본 장갑의 중심을 칼집 입구에 맞춤
            Vector2 hand = Grip + SheathDirection * 7;
            int top = 50 + pose.BodyDrop[frame], bottom = Mathf.RoundToInt(hand.y) + 1;
            for (int y = top; y <= bottom; y++)
            {
                // 보폭에 맞춰 팔꿈치 부근만 조금 흔들림
                float reach = Mathf.InverseLerp(top, bottom, y);
                int sy = Mathf.RoundToInt(Mathf.Lerp(50, 62, reach));
                float shift = Mathf.Lerp(LeanAt(49), hand.x - 40, reach) - pose.ElbowSway[frame] * Mathf.Sin(reach * Mathf.PI);
                for (int x = 35; x <= 42; x++)
                    if (IsEmptyArm(x, sy)) Put(x + Mathf.RoundToInt(shift), y, Pixel(x, sy));
            }
        }


        // 허리 뒤로 뻗은 칼집
        private void DrawSheath()
        {
            Vector2 grip = Grip, direction = SheathDirection;
            int length = Returning ? ReturnSheathLength[frame] : SheathLength;
            for (int i = HiltLength; i <= length; i++)
            {
                int x = Mathf.RoundToInt(grip.x + direction.x * i), y = Mathf.RoundToInt(grip.y + direction.y * i);

                // 어두운 윤곽 사이에 칼집 면과 금색 고리, 끝 장식 표시
                Fill(x, y - 1);
                Fill(x, y + 1);
                Put(x, y, i >= length - 1 || i == 14 ? Pixel(60, 63) : i % 6 == 0 ? Pixel(39, 50) : Pixel(39, 60));
            }
        }


        // 칼집과 나란한 손잡이와 칼집 입구까지 드러난 칼날
        private void DrawPulledBlade()
        {
            Vector2 grip = Grip, direction = SheathDirection;
            for (int i = -HiltLength - Pulled; i < HiltLength; i++)
            {
                int x = Mathf.RoundToInt(grip.x + direction.x * i), y = Mathf.RoundToInt(grip.y + direction.y * i);
                if (i < HiltLength - Pulled)
                {
                    Fill(x, y);
                    Put(x, y + 1, Pixel(51, 63));
                    continue;
                }

                // 밝은 칼날과 어두운 칼등을 두 줄로 표현
                Put(x, y, Pixel(69, 75));
                Put(x, y + 1, Pixel(62, 68));
            }
        }


        // 칼날과 함께 움직이는 금색 코등이
        private void DrawGuard()
        {
            Vector2 guard = Grip + SheathDirection * (HiltLength - Pulled);
            int x = Mathf.RoundToInt(guard.x), y = Mathf.RoundToInt(guard.y);
            for (int i = -1; i <= 2; i++) Put(x, y + i, i == 0 ? Pixel(60, 63) : Pixel(60, 61));
        }


        // 원본 팔의 한 마디를 지정한 두 관절 사이로 회전, free는 팔 보호대가 넓은 빈팔
        private void DrawSleeve(Vector2 from, Vector2 to, int top, int bottom, bool free)
        {
            // 원본 팔의 중심 열과 가장 넓은 부분의 절반 폭
            int center = free ? 39 : 56;
            float half = free ? 3.4f : 2.3f;

            Vector2 axis = (to - from).normalized, side = new Vector2(axis.y, -axis.x);
            float length = (to - from).magnitude;
            for (int y = Mathf.FloorToInt(Mathf.Min(from.y, to.y)) - 4; y <= Mathf.Max(from.y, to.y) + 4; y++)
            for (int x = Mathf.FloorToInt(Mathf.Min(from.x, to.x)) - 4; x <= Mathf.Max(from.x, to.x) + 4; x++)
            {
                Vector2 offset = new Vector2(x, y) - from;
                float along = Vector2.Dot(offset, axis), across = Vector2.Dot(offset, side);
                if (along < -1 || along > length || Mathf.Abs(across) > half) continue;

                // 비어 있는 원본 픽셀은 어두운 안쪽으로 채워 배경이 비치는 틈 방지
                if (Mathf.Abs(across) <= 2.3f) Fill(x, y);
                int sy = Mathf.RoundToInt(Mathf.Lerp(top, bottom, along / length));
                int sx = center + Mathf.RoundToInt(across);
                if (free ? IsEmptyArm(sx, sy) : IsSwordArm(sx, sy)) Put(x, y, Pixel(sx, sy));
            }
        }


        // 원본 빈손의 장갑으로 감싼 손잡이
        private void DrawGlove(Vector2 hand)
        {
            int handX = Mathf.RoundToInt(hand.x), handY = Mathf.RoundToInt(hand.y);
            for (int x = -2; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                Put(handX + x, handY + y, Pixel(40 + x, 61 + y));
        }
    }
}
