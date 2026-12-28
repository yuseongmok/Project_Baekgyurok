using Baekgyurok.Playground;
using UnityEngine;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// 망자병의 전방 베기와 전진 베기 자세, 칼을 휘두르는 팔과 궤적
    ///
    /// 연관 스크립트
    /// - MangjabyeongDrawing.cs의 부위별 그리기에 공격 자세표 전달
    /// - MangjabyeongDrawing.Chase.cs의 칼집과 칼을 넣고 뽑는 팔 사용
    /// - BuildMangjabyeong.cs에 프레임 픽셀 제공
    /// </summary>
    public sealed partial class MangjabyeongDrawing
    {
        // 공격 규격, 시간과 이동 거리는 MangjabyeongMotion.cs에서 관리

        // 칼을 뻗는 공격 프레임의 가로 픽셀 수, 기준점은 이동 프레임과 같은 가운데
        public const int AttackWidth = 160;

        // 칼 궤적이 없는 프레임 표시
        private const int NoSweep = 999;

        // 원본 환도 팔의 어깨와 팔꿈치, 손목이 있는 행
        private const int ShoulderRow = 49, ElbowRow = 55, WristRow = 60;


        // 공격 자세표

        // 칼을 머리 위로 곧게 들어 예고한 뒤 크게 내디디며 팔을 펴고 내려 베는 공격
        private static readonly PoseTable Slash = new PoseTable
        {
            SoundFoot = new[] { 8, 8, 8, 7, 11, 14, 17, 17, 17, 16, 12, 9 },
            SoundLift = new[] { 0, 0, 0, 0, 5, 3, 0, 0, 0, 0, 0, 0 },
            SoundPitch = new[] { 0, 0, 0, 0, 14, 14, 0, 0, 0, 0, 0, 0 },
            DragFoot = new[] { -9, -9, -9, -9, -10, -11, -12, -13, -13, -12, -10, -9 },
            DragLift = new int[12],
            DragPitch = new[] { 0, 0, 0, 0, 15, 15, 32, 38, 38, 30, 12, 0 },
            BodyDrop = new[] { 1, 0, 0, 0, 1, 3, 5, 8, 9, 8, 4, 2 },
            Lean = new[] { 2, 0, -2, -3, 0, 5, 10, 13, 13, 12, 6, 3 },
            HeadDrop = new[] { 1, 1, 0, 0, 1, 3, 6, 9, 10, 10, 5, 2 },
            HeadTilt = new[] { 0, 0, 0, -1, -1, -1, 0, 1, 1, 1, 1, 0 },
            HandSwing = new[] { 1, 1, 2, 3, 2, 2, -5, -7, -7, -5, -2, 1 },

            // 7~9번째는 두 팔 마디의 합인 21픽셀 가까이 뻗어 팔꿈치를 폄
            HandX = new[] { 8, 15, 16, 8, 10, 17, 20, 19, 17, 16, 12, 8 },
            HandY = new[] { 14, 6, -6, -18, -18, -12, -6, 8, 12, 13, 13, 14 },
            SwordAngle = new[] { 50, 1, -60, -122, -102, -59, -12, 30, 24, 24, 40, 50 },
            SwordBehind = new bool[12],
            BladeSize = 23,

            // 9번째는 판정이 끝난 뒤 옅게 남는 잔상
            SweepFrom = new[] { NoSweep, NoSweep, NoSweep, NoSweep, NoSweep, NoSweep, -119, -97, -41, NoSweep, NoSweep, NoSweep },
            SweepSize = new[] { 0, 0, 0, 0, 0, 0, 1, 1, .35f, 0, 0, 0 },
            Gust = new[] { 0, 0, 0, 0, .2f, .2f, .9f, .7f, .3f, .1f, 0, 0 },
            HemRise = new[] { 0, 0, 0, 0, 4, 4, 4, 5, 5, 4, 2, 0 },
            Neck = 2, Hem = 75, SkirtBack = 4, SkirtFront = 4, HemLimit = 78, SmoothCloth = true, BentLegs = true
        };

        // 칼집을 쥐고 웅크려 예고한 뒤 앞무릎을 접고 뛰어들며 베고, 뒤꿈치부터 착지하여 칼을 칼집에 넣는 일섬
        private static readonly PoseTable Lunge = new PoseTable
        {
            // 4~9번째는 무릎을 앞으로 내밀며 정강이를 뒤로 접고, 10번째에 뒤꿈치, 11번째에 발바닥이 닿음
            SoundFoot = new[] { 10, 10, 10, 11, 11, 11, 11, 9, 15, 19, 16, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10 },
            SoundLift = new[] { 0, 0, 0, 2, 3, 4, 5, 6, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            SoundPitch = new[] { 0, 0, 0, 14, 14, 14, 14, 14, 0, -12, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            DragFoot = new[] { -11, -12, -13, -14, -15, -16, -17, -20, -20, -20, -16, -11, -11, -11, -11, -11, -11, -11, -11, -11, -11, -11, -11 },
            DragLift = new[] { 0, 0, 0, 0, 0, 0, 0, 3, 3, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            DragPitch = new[] { 15, 25, 30, 50, 50, 50, 50, 65, 60, 50, 35, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15 },
            BodyDrop = new[] { 4, 8, 10, 8, 7, 6, 5, 3, 4, 6, 10, 9, 8, 7, 7, 6, 6, 5, 5, 5, 5, 4, 4 },
            Lean = new[] { 8, 12, 14, 15, 15, 15, 15, 15, 15, 15, 14, 14, 12, 11, 10, 10, 10, 9, 9, 8, 8, 7, 7 },
            HeadDrop = new[] { 4, 8, 11, 9, 8, 7, 6, 3, 4, 6, 10, 10, 9, 8, 8, 7, 7, 6, 6, 6, 6, 5, 5 },
            HeadTilt = new[] { 0, 0, 0, -1, -1, -1, -1, -1, -1, -1, 0, 1, 0, 0, 0, 0, 0, 1, 1, 1, 1, 0, 0 },
            GripX = new[] { -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8, -8 },
            GripY = new[] { 13, 11, 10, 11, 11, 11, 11, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 13, 13 },
            SheathAngle = new[] { 172, 172, 172, 174, 174, 174, 174, 170, 168, 167, 166, 166, 166, 166, 166, 167, 167, 169, 169, 171, 171, 172, 172 },
            SheathBehind = new[] { false, false, false, false, false, true, true, true, true, true, true, true, true, true, true, false, false, false, false, false, false, false, false },

            // 뻗은 칼끝을 아래로 돌려 칼집 입구에 댄 뒤 밀어 넣음
            PullOut = MangjabyeongMotion.LungePullOut,
            ElbowSway = new int[23],

            // 8~12번째는 두 팔 마디의 합인 21픽셀까지 뻗어 팔꿈치를 완전히 폄
            HandX = new[] { 0, 0, 0, 0, 0, 16, 19, 21, 21, 21, 21, 21, 16, 14, 13, 0, 0, 0, 0, 0, 0, 0, 0 },
            HandY = new[] { 0, 0, 0, 0, 0, 4, 2, 3, 3, 3, 3, 3, 6, 4, 5, 0, 0, 0, 0, 0, 0, 0, 0 },
            SwordAngle = new[] { 0, 0, 0, 0, 0, 116, 57, 0, 0, 0, 0, 0, 40, 87, 132, 0, 0, 0, 0, 0, 0, 0, 0 },
            BladeSize = 23,

            // 섬광의 끝은 칼끝과 같은 열이고 10번째 프레임에는 등 뒤의 잔상만 남음
            FlashFrom = new[] { 0, 0, 0, 0, 0, 0, 0, -6, -28, -20, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            FlashTo = new[] { 0, 0, 0, 0, 0, 0, 0, 110, 110, 62, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            FlashSize = new[] { 0, 0, 0, 0, 0, 0, 0, 3.4f, 2.2f, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            Gust = new[] { 0, .1f, .2f, .9f, .9f, .9f, .9f, 1.5f, 1.4f, 1, .5f, .3f, .2f, .1f, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            HemRise = new[] { 0, 2, 3, 7, 7, 7, 7, 7, 7, 6, 6, 5, 5, 4, 2, 1, 1, 1, 1, 0, 0, 0, 0 },
            Neck = 2, Hem = 73, SkirtBack = 5, SkirtFront = 5, HemLimit = 77, SmoothCloth = true, BentLegs = true
        };


        // 프레임 생성

        // 전방 베기 프레임 한 장의 픽셀 생성
        public static Color32[] DrawSlash(Color32[] idle, int frame)
        {
            return Draw(idle, Slash, frame, AttackWidth);
        }


        // 전진 베기 프레임 한 장의 픽셀 생성
        public static Color32[] DrawLunge(Color32[] idle, int frame)
        {
            return Draw(idle, Lunge, frame, AttackWidth);
        }


        // 공격 전용 부위

        // 굽은 몸통을 따라 이동한 환도 쪽 어깨
        private Vector2 SwordShoulder => new Vector2(54 + LeanAt(48), 48 + pose.BodyDrop[frame]);


        // 현재 프레임의 칼끝 방향
        private Vector2 SwordDirection
        {
            get
            {
                float angle = pose.SwordAngle[frame] * Mathf.Deg2Rad;
                return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
        }


        // 어깨에서 손까지 굽은 팔과 쥔 환도
        private void DrawAttackArm()
        {
            Vector2 shoulder = SwordShoulder;
            Vector2 reach = new Vector2(pose.HandX[frame], pose.HandY[frame]);
            Vector2 hand = shoulder + Vector2.ClampMagnitude(reach, 21), direction = SwordDirection;
            DrawSwordSleeve(shoulder, hand);
            DrawBlade(Mathf.RoundToInt(hand.x), Mathf.RoundToInt(hand.y), direction.x, direction.y);
            DrawGlove(hand);
        }


        // 공격과 발도에서 같은 두 마디 길이로 팔꿈치 위치 계산
        private void DrawSwordSleeve(Vector2 shoulder, Vector2 hand)
        {
            Vector2 reach = hand - shoulder;
            const float bone = 10.5f;
            float bend = Mathf.Sqrt(Mathf.Max(0, bone * bone - reach.sqrMagnitude * .25f));
            Vector2 side = new Vector2(-reach.y, reach.x).normalized;
            // 허리 반대편에 놓인 손잡이를 잡으면 팔꿈치가 몸 바깥으로 돌아가는 만큼 단축 투영
            float turn = Mathf.SmoothStep(-1, 1, Mathf.InverseLerp(-4, 9, reach.x));
            Vector2 elbow = shoulder + reach * .5f + side * (bend * turn);

            // 위팔로 팔꿈치의 이음새를 덮음
            DrawSleeve(elbow, hand, ElbowRow, WristRow, false);
            DrawSleeve(shoulder, elbow, ShoulderRow, ElbowRow, false);
        }


        // 뛰어든 자리부터 칼끝까지 곧게 이어지는 일섬의 섬광
        private void DrawFlash()
        {
            float size = pose.FlashSize[frame];
            if (size <= 0) return;

            // 뻗은 손과 같은 높이, 칼끝에 가까운 쪽이 두껍고 양 끝은 가늘어짐
            int from = pose.FlashFrom[frame], to = pose.FlashTo[frame];
            int row = Mathf.RoundToInt(SwordShoulder.y + pose.HandY[frame]);
            for (int x = from; x <= to; x++)
            {
                float progress = (x - from) / (float)(to - from);
                float half = Mathf.Max(.4f, size * Mathf.Min(1, Mathf.Min(progress / .7f, (1 - progress) / .12f)));
                for (int y = -Mathf.FloorToInt(half); y <= half; y++)
                {
                    float depth = Mathf.Abs(y) / half;
                    Put(x, row + y, depth < .4f ? Pixel(49, 41) : depth < .7f ? Pixel(38, 51) : Pixel(39, 50));
                }
            }
        }


        // 칼끝이 지나간 자리에 남는 초승달 모양 궤적
        private void DrawSweep()
        {
            if (pose.SweepFrom[frame] == NoSweep) return;

            // 어깨를 중심으로 현재 칼끝까지의 각도와 반지름
            Vector2 center = SwordShoulder;
            Vector2 tip = new Vector2(pose.HandX[frame], pose.HandY[frame]) + SwordDirection * pose.BladeSize;
            float radius = tip.magnitude, from = pose.SweepFrom[frame];
            float to = Mathf.Atan2(tip.y, tip.x) / Mathf.Deg2Rad;

            for (int y = 0; y < Ground; y++)
            for (int x = -30; x < 126; x++)
            {
                float dx = x - center.x, dy = y - center.y;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                if (distance > radius || distance < radius * .35f) continue;

                float progress = (Mathf.Atan2(dy, dx) / Mathf.Deg2Rad - from) / (to - from);
                if (progress < 0 || progress > 1) continue;

                // 칼에 가까울수록 두껍고 바깥 날일수록 밝은 단계
                float depth = (radius - distance) / (1 + 15 * pose.SweepSize[frame] * progress * progress);
                if (depth > 1) continue;
                Put(x, y, depth < .3f && progress > .25f ? Pixel(49, 41) : depth < .6f ? Pixel(38, 51) :
                    depth < .85f ? Pixel(39, 50) : Pixel(40, 60));
            }
        }
    }
}
