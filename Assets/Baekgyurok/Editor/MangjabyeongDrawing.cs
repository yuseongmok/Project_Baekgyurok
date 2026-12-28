using System;
using Baekgyurok.Playground;
using UnityEngine;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// 망자병 대기 그림 한 장을 부위별로 나누어 이동과 공격, 피격과 사망 프레임을 그리는 도구
    ///
    /// 연관 스크립트
    /// - MangjabyeongDrawing.Chase.cs에서 칼집을 쥔 두 팔과 칼을 넣고 뽑는 자세표를 받음
    /// - MangjabyeongDrawing.Attack.cs에서 공격 자세표와 칼을 휘두르는 팔을 받음
    /// - MangjabyeongDrawing.Reaction.cs에서 피격과 사망 자세표를 받고 소멸 표현 호출
    /// - MangjabyeongMotion.cs에서 게임과 공유하는 동작 길이와 보폭을 받음
    /// - BuildMangjabyeong.cs에서 대기 그림 픽셀을 전달받아 완성 프레임 픽셀 반환
    /// </summary>
    public sealed partial class MangjabyeongDrawing
    {
        // 그림 규격, 좌표는 왼쪽 위 기준

        // 프레임 가로 픽셀 수
        public const int Width = 96;

        // 프레임 세로 픽셀 수
        public const int Height = 84;

        // 대기와 걷기, 추격 한 주기의 프레임 수
        public const int Frames = MangjabyeongMotion.LoopFrames;

        // 손에서 칼끝까지의 픽셀 수
        private const int BladeLength = 21;

        // 발바닥이 닿는 마지막 행
        private const int Ground = 83;

        // 두 발의 중심이 되는 골반 열
        private const int Hip = 47;


        // 동작별 자세표

        /// <summary>
        /// 한 동작의 프레임별 자세
        /// MangjabyeongDrawing.cs의 부위별 그리기 함수에 위치와 각도 전달
        /// </summary>
        private sealed class PoseTable
        {
            // 성한 발의 골반 기준 가로 위치
            public int[] SoundFoot;

            // 성한 발의 바닥에서 뜬 높이
            public int[] SoundLift;

            // 성한 발의 뒤꿈치가 들린 각도 (도)
            public int[] SoundPitch;

            // 끄는 발의 골반 기준 가로 위치
            public int[] DragFoot;

            // 끄는 발의 바닥에서 뜬 높이
            public int[] DragLift;

            // 끄는 발의 뒤꿈치가 들린 각도 (도)
            public int[] DragPitch;

            // 몸통이 내려앉은 픽셀 수
            public int[] BodyDrop;

            // 어깨가 앞으로 쏠린 픽셀 수
            public int[] Lean;

            // 몸통보다 늦게 떨어지는 머리의 세로 이동
            public int[] HeadDrop;

            // 갓 앞쪽이 숙은 픽셀 수
            public int[] HeadTilt;

            // 힘없이 늘어진 빈손의 가로 이동
            public int[] HandSwing;

            // 늘어뜨린 환도를 쥔 손의 가로 이동
            public int[] SwordHand;

            // 손을 축으로 늦게 흔들리는 칼끝의 가로 이동
            public int[] BladeSwing;

            // 앞으로 뻗은 팔의 각도, 0도는 아래쪽이고 90도는 정면
            public int[] ArmAngle;

            // 칼집 끝이 향하는 각도 (도), 0은 정면이고 180은 뒤쪽, 비어 있으면 칼을 뽑아 든 동작
            public int[] SheathAngle;

            // 환도 어깨에서 칼집에 꽂힌 손잡이까지의 가로 거리
            public int[] GripX;

            // 환도 어깨에서 칼집에 꽂힌 손잡이까지의 세로 거리
            public int[] GripY;

            // 보폭에 맞춰 팔꿈치가 흔들리는 방향
            public int[] ElbowSway;

            // 칼집에서 빠져나온 칼날의 픽셀 수, NoSheath는 완전히 뽑은 프레임, 비어 있으면 계속 꽂힌 상태
            public int[] PullOut;

            // 칼집이 옷 뒤에 가려지는 프레임, 비어 있으면 항상 앞에 표시
            public bool[] SheathBehind;

            // 어깨보다 앞으로 내민 머리의 픽셀 수
            public int Neck;

            // 옷자락 밑단의 원본 기준 행
            public int Hem;

            // 옷자락이 원본보다 뒤로 벌어지는 한도
            public int SkirtBack;

            // 옷자락이 원본보다 앞으로 벌어지는 한도
            public int SkirtFront;

            // 내디딘 무릎에 걸려 들린 앞쪽 밑단의 픽셀 수, 비어 있으면 평평한 밑단
            public int[] HemRise;

            // 발을 크게 벌려도 자연스럽도록 허벅지와 정강이를 무릎에서 굽혀 표시
            public bool BentLegs;

            // 천과 깃털이 맞바람에 뒤로 날리는 정도, 0은 늘어진 상태
            public float Stream;

            // 프레임마다 다른 맞바람, 비어 있으면 Stream을 계속 사용
            public float[] Gust;

            // 환도 어깨에서 손까지의 가로 거리, 공격과 피격, 사망 동작과 칼을 완전히 뽑은 프레임에서 사용
            public int[] HandX;

            // 환도 어깨에서 손까지의 세로 거리
            public int[] HandY;

            // 칼끝 방향 (도), 0은 정면이고 90은 아래쪽
            public int[] SwordAngle;

            // 손에서 칼끝까지의 픽셀 수
            public int BladeSize = BladeLength;

            // 칼과 쥔 팔이 몸 뒤에 놓이는 프레임
            public bool[] SwordBehind;

            // 어깨 기준 칼 궤적의 시작 각도 (도), NoSweep은 궤적 없음
            public int[] SweepFrom;

            // 칼 궤적의 두께 배율, 1은 타격 순간의 두께이고 작을수록 옅은 잔상
            public float[] SweepSize;

            // 일섬의 직선 섬광이 시작되고 끝나는 열, 비어 있으면 섬광 없음
            public int[] FlashFrom, FlashTo;

            // 섬광의 가장 두꺼운 부분의 절반 픽셀 수, 0은 섬광이 없는 프레임
            public float[] FlashSize;

            // 몸 높이가 크게 바뀌어도 천과 깃털이 끊기지 않도록 이전 프레임과 이어 표시
            public bool SmoothCloth;

            // 몸이 재로 흩어진 정도, 비어 있으면 소멸 없음
            public float[] Fade;

            // 옷자락 밑단이 내려갈 수 있는 마지막 행
            public int HemLimit = 78;
        }

        // 칼을 늘어뜨리고 숨 쉬다가 5번 프레임에서 고개가 튀는 대기
        private static readonly PoseTable Idle = new PoseTable
        {
            SoundFoot = new[] { 8, 8, 8, 8, 8, 8, 8, 8 },
            SoundLift = new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
            SoundPitch = new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
            DragFoot = new[] { -9, -9, -9, -9, -9, -9, -9, -9 },
            DragLift = new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
            DragPitch = new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
            BodyDrop = new[] { 0, 0, 1, 1, 1, 1, 0, 0 },
            Lean = new[] { 2, 2, 2, 3, 3, 3, 2, 2 },
            HeadDrop = new[] { 1, 1, 2, 3, 4, 1, 3, 2 },
            HeadTilt = new[] { 0, 0, 1, 2, 2, -2, 1, 0 },
            HandSwing = new[] { 1, 1, 1, 0, 0, -1, 0, 1 },
            SwordHand = new[] { 1, 1, 1, 1, 1, 0, 0, 1 },
            BladeSwing = new[] { 0, 0, -1, -1, 0, 1, 1, 0 },
            Neck = 1, Hem = 75, SkirtBack = 1, SkirtFront = 2
        };

        // 0번 프레임에서 성한 발이 착지하는 절뚝임, 성한 발은 0~5번이고 끄는 발은 5~1번이 디딤 구간
        private static readonly PoseTable Walk = new PoseTable
        {
            SoundFoot = new[] { 9, 6, 3, 0, -3, -6, -2, 6 },
            SoundLift = new[] { 0, 0, 0, 0, 0, 0, 3, 2 },
            SoundPitch = new[] { -14, 0, 0, 0, 0, 20, 34, -14 },
            DragFoot = new[] { -6, -9, -7, -4, 0, 3, 0, -3 },
            DragLift = new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
            DragPitch = new[] { 0, 20, 34, 34, 20, 0, 0, 0 },
            BodyDrop = new[] { 1, 2, 1, 0, 0, 1, 1, 0 },
            Lean = new[] { 4, 4, 3, 2, 1, 2, 3, 4 },
            HeadDrop = new[] { 1, 3, 3, 1, 1, 1, 2, 1 },
            HeadTilt = new[] { 0, 1, 2, 1, 0, -1, 0, 0 },
            HandSwing = new[] { 2, 2, 1, -1, -2, -2, -1, 1 },
            SwordHand = new[] { 1, 2, 2, 1, 0, 0, 0, 1 },
            BladeSwing = new[] { -2, -2, -1, 1, 1, 0, 0, -1 },
            Neck = 1, Hem = 75, SkirtBack = 1, SkirtFront = 2
        };

        // 칼집을 누르고 손잡이를 쥔 채 달리는 추격, 성한 발은 0~2번이고 끄는 발은 4~6번이 디딤 구간
        private static readonly PoseTable Chase = new PoseTable
        {
            SoundFoot = new[] { 9, 1, -7, -13, -12, -8, 5, 12 },
            SoundLift = new[] { 0, 0, 0, 3, 7, 4, 5, 2 },
            SoundPitch = new[] { -12, 0, 18, 45, 60, 35, 5, -14 },
            DragFoot = new[] { -11, -5, 3, 9, 7, -1, -9, -13 },
            DragLift = new[] { 5, 4, 2, 1, 0, 0, 0, 2 },
            DragPitch = new[] { 50, 40, 20, 0, 0, 0, 22, 45 },
            BodyDrop = new[] { 2, 3, 2, 0, 3, 4, 2, 0 },
            Lean = new[] { 9, 10, 10, 9, 9, 10, 10, 9 },
            HeadDrop = new[] { 5, 6, 5, 4, 5, 7, 6, 4 },
            HeadTilt = new[] { 0, 0, 0, -1, 0, 0, 0, -1 },
            GripX = new[] { -8, -9, -9, -8, -8, -9, -9, -8 },
            GripY = new[] { 13, 12, 12, 13, 12, 11, 12, 13 },
            SheathAngle = new[] { 172, 170, 171, 174, 172, 169, 171, 174 },
            ElbowSway = new[] { 1, 1, 0, -1, -1, -1, 0, 1 },
            Neck = 3, Hem = 71, SkirtBack = 4, SkirtFront = 4, Stream = 1, BentLegs = true
        };

        // 그림 상태

        // 대기 그림 픽셀, Unity 순서인 아래 행부터 저장
        private readonly Color32[] source;

        // 완성 중인 프레임 픽셀
        private readonly Color32[] image;

        // 완성 프레임의 가로 픽셀 수
        private readonly int width;

        // 그리는 중인 동작의 자세표
        private readonly PoseTable pose;

        // 그리는 중인 프레임 번호
        private readonly int frame;


        // 원본과 동작, 프레임 번호와 완성 너비 지정
        private MangjabyeongDrawing(Color32[] source, PoseTable pose, int frame, int width)
        {
            this.source = source;
            this.pose = pose;
            this.frame = frame;
            this.width = width;
            image = new Color32[width * Height];
        }


        // 대기 프레임 한 장의 픽셀 생성
        public static Color32[] DrawIdle(Color32[] idle, int frame)
        {
            return Draw(idle, Idle, frame, Width);
        }


        // 걷기 프레임 한 장의 픽셀 생성
        public static Color32[] DrawWalk(Color32[] idle, int frame)
        {
            return Draw(idle, Walk, frame, Width);
        }


        // 추격 프레임 한 장의 픽셀 생성
        public static Color32[] DrawChase(Color32[] idle, int frame)
        {
            return Draw(idle, Chase, frame, Width);
        }


        // 자세표에 맞춘 프레임 한 장의 픽셀 생성
        private static Color32[] Draw(Color32[] idle, PoseTable pose, int frame, int width)
        {
            // 다른 크기의 그림에는 부위 좌표를 적용할 수 없음
            if (idle.Length != Width * Height)
                throw new ArgumentException("Mangjabyeong idle must be 96x84");

            var drawing = new MangjabyeongDrawing(idle, pose, frame, width);
            drawing.Compose();
            drawing.Dissolve();
            return drawing.image;
        }


        // 뒤에서 앞 순서로 부위 합성
        private void Compose()
        {
            // 몸보다 한 프레임 늦은 천의 움직임
            bool once = pose.HandX != null || pose == HitSheathed;
            int late = once ? Mathf.Max(0, frame - 1) : (frame + Frames - 1) % Frames;

            // 추격과 칼을 넣고 뽑는 동작에는 칼집 표시
            bool sheathed = pose.SheathAngle != null;
            bool attacking = once && !sheathed;

            if (sheathed && SheathHidden) DrawSheath();
            if (pose.FlashSize != null) DrawFlash();
            if (attacking) DrawSweep();
            if (attacking && pose.SwordBehind[frame]) DrawAttackArm();
            DrawLeg(Hip + 1 + pose.SoundFoot[frame], pose.SoundLift[frame], pose.SoundPitch[frame], true);
            DrawLeg(Hip - 1 + pose.DragFoot[frame], pose.DragLift[frame], pose.DragPitch[frame], false);
            DrawSkirt(late);
            DrawCloth(late);
            DrawTorso();
            if (sheathed) DrawHiltArm();
            else if (!attacking) DrawSwordArm(late);
            if (attacking && !pose.SwordBehind[frame]) DrawAttackArm();
            DrawPlume(late);
            DrawHead();

            // 각도가 없으면 어깨에 매달린 팔로 표시
            if (sheathed) DrawSheathArm();
            else if (pose.ArmAngle != null && pose.ArmAngle[frame] > 0) DrawReachingArm();
            else DrawEmptyArm();
        }


        // 픽셀 접근

        // 왼쪽 위 기준 원본 픽셀, 범위 밖은 투명
        private Color32 Pixel(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return default;
            return source[(Height - 1 - y) * Width + x];
        }


        // 투명하지 않은 색을 프레임에 기록
        private void Put(int x, int y, Color32 color)
        {
            // 넓은 공격 프레임에서도 몸의 중심을 가운데로 유지
            x += (width - Width) / 2;
            if (color.a == 0 || x < 0 || x >= width || y < 0 || y >= Height) return;
            image[(Height - 1 - y) * width + x] = color;
        }


        // 원본에 있는 가장 어두운 색으로 가려졌던 안쪽 채움
        private void Fill(int x, int y)
        {
            Put(x, y, Pixel(40, 74));
        }


        // 부위 구분

        // 깃털과 허리천의 붉은색 여부
        private static bool Red(Color32 c)
        {
            return c.a != 0 && c.r > c.b + 20 && c.g < 60;
        }


        // 갓 뒤로 늘어진 붉은 깃털
        private bool IsPlume(int x, int y)
        {
            return y <= 41 && x <= 45 && Red(Pixel(x, y));
        }


        // 갓과 해골 얼굴, 턱수염
        private bool IsHead(int x, int y)
        {
            if (IsPlume(x, y)) return false;
            return y <= 41 || (y <= 45 && x >= 46 && x <= 53);
        }


        // 허리 뒤로 날리는 붉은 천
        private bool IsCloth(int x, int y)
        {
            return y >= 56 && y <= 73 && x <= 41 && Red(Pixel(x, y));
        }


        // 어깨 아래로 늘어진 빈팔
        private bool IsEmptyArm(int x, int y)
        {
            return y >= 50 && y <= 62 && x >= 35 && x <= (y < 54 ? 42 : 41) && !IsCloth(x, y);
        }


        // 환도를 쥔 팔
        private bool IsSwordArm(int x, int y)
        {
            return y >= 49 && y <= 66 && x >= (y < 61 ? 54 : y < 65 ? 57 : 60);
        }


        // 손 아래의 환도 날
        private bool IsBlade(int x, int y)
        {
            return y >= 67 && y <= 76 && x >= 60 && !(x == 60 && y == 73);
        }


        // 무릎까지 덮는 옷자락과 칼집
        private bool IsSkirt(int x, int y)
        {
            return y >= 61 && y <= 75 && x >= 32 && x <= 60 && !IsCloth(x, y) &&
                   !IsEmptyArm(x, y) && !IsSwordArm(x, y) && !IsBlade(x, y);
        }


        // 부위별 그리기

        // 발목 각도와 바닥 접점을 맞춘 다리
        private void DrawLeg(int ankle, int lift, int pitch, bool far)
        {
            // 원본 앞발의 발목 좌표를 회전축으로 사용
            const int pivotX = 54, pivotY = 80;
            float angle = pitch * Mathf.Deg2Rad;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);

            // 회전 후 가장 낮은 행을 찾아 발끝을 바닥에 고정
            int lowest = 0;
            for (int y = -8; y <= 8; y++)
            for (int x = -8; x <= 8; x++)
                if (Boot(x, y, cos, sin).a != 0) lowest = Mathf.Max(lowest, y);
            int ankleY = Ground - lift - lowest;

            // 옷자락 안의 무릎까지 정강이를 비스듬히 연결
            if (pose.BentLegs) DrawThighAndShin(new Vector2(ankle, ankleY), far);
            int knee = Hip + Mathf.RoundToInt((ankle - Hip) * .55f) + (pitch > 40 ? 5 : pitch > 10 ? 2 : 1);
            for (int y = pose.BentLegs ? Height : 66; y <= ankleY; y++)
            {
                float t = Mathf.InverseLerp(ankleY, 68, y);
                int shift = Mathf.RoundToInt(Mathf.Lerp(ankle, knee, t)) - pivotX;
                int row = Mathf.Clamp(pivotY - (ankleY - y), 77, pivotY);
                for (int x = 51; x <= 56; x++)
                    Put(x + shift, y, Shade(Pixel(x, row), far));
            }

            for (int y = -8; y <= 8; y++)
            for (int x = -8; x <= 8; x++)
                Put(ankle + x, ankleY + y, Shade(Boot(x, y, cos, sin), far));

            // 회전 좌표에 대응하는 원본 신발 픽셀
            Color32 Boot(int x, int y, float c, float s)
            {
                int sx = pivotX + Mathf.RoundToInt(x * c + y * s);
                int sy = pivotY + Mathf.RoundToInt(y * c - x * s);
                if (sx < 51 || sx > 59 || sy < 80 || sy > Ground) return default;

                // 밑창의 빈칸이 회전하며 발끝이 끊기는 현상 방지
                return sy == Ground && sx == 53 ? Pixel(52, Ground) : Pixel(sx, sy);
            }
        }


        // 골반과 발목 사이에서 앞으로 굽은 무릎을 찾아 허벅지와 정강이 연결
        private void DrawThighAndShin(Vector2 ankle, bool far)
        {
            // 발목과 골반을 잇는 선의 수직 이등분선 위에서 두 마디가 각각 13픽셀인 무릎 계산
            const float bone = 13;
            Vector2 hip = new Vector2(Hip + (far ? 4 : -1), 58 + pose.BodyDrop[frame]);
            Vector2 reach = ankle - hip;
            float bend = Mathf.Sqrt(Mathf.Max(0, bone * bone - reach.sqrMagnitude * .25f));
            // 뒤로 뻗은 다리는 무릎이 옆으로 벌어져 화면에서 보이는 굽힘이 줄어듦
            float forward = Mathf.SmoothStep(.32f, 1, Mathf.InverseLerp(-10, 12, reach.x));
            Vector2 knee = hip + reach * .5f + new Vector2(reach.y, -reach.x).normalized * (bend * forward);

            DrawLimb(knee, ankle, 2.6f, 2.1f, far);
            DrawLimb(hip, knee, 3.4f, 2.8f, far);
        }


        // 원본 바지 색으로 두 관절 사이를 채운 다리 한 마디
        private void DrawLimb(Vector2 from, Vector2 to, float start, float end, bool far)
        {
            Vector2 axis = (to - from).normalized, side = new Vector2(axis.y, -axis.x);
            float length = (to - from).magnitude;
            for (int y = Mathf.FloorToInt(Mathf.Min(from.y, to.y)) - 4; y <= Mathf.Max(from.y, to.y) + 4; y++)
            for (int x = Mathf.FloorToInt(Mathf.Min(from.x, to.x)) - 4; x <= Mathf.Max(from.x, to.x) + 4; x++)
            {
                // 마디 밖으로 넘친 거리까지 포함하여 관절을 둥글게 연결
                Vector2 offset = new Vector2(x, y) - from;
                float along = Vector2.Dot(offset, axis), across = Vector2.Dot(offset, side);
                float half = Mathf.Lerp(start, end, along / length);
                float over = Mathf.Max(0, Mathf.Max(-along, along - length));
                if (over * over + across * across > half * half) continue;

                // 앞쪽 면은 밝고 가장자리는 어두운 원본 바지의 색 단계
                float lit = across / half;
                Put(x, y, lit > .75f || lit < -.6f ? Pixel(40, 74) : lit > .1f ? Pixel(far ? 52 : 38, far ? 63 : 60) : Pixel(51, 63));
            }
        }


        // 먼 쪽 다리를 원본 색 단계 안에서 한 단계 어둡게 변경
        private Color32 Shade(Color32 color, bool far)
        {
            if (!far || color.a == 0) return color;
            int light = color.r + color.g + color.b;
            if (light > 420) return Pixel(38, 60);
            if (light > 220) return Pixel(52, 63);
            if (light > 140) return Pixel(51, 63);
            return color;
        }


        // 두 발의 폭을 따라 벌어지고 모이는 옷자락
        private void DrawSkirt(int late)
        {
            // 옷감이 늦게 따라오도록 이전 프레임의 보폭과 평균
            float back = Extent(frame, late, true), front = Extent(frame, late, false);
            float left = Mathf.Clamp((back + 9) * .5f, -pose.SkirtBack, 4);
            float right = Mathf.Clamp((front - 8) * .45f, -4, pose.SkirtFront);
            int drop = pose.BodyDrop[frame];
            int hem = Mathf.Min(pose.HemLimit, pose.Hem + (drop + pose.BodyDrop[late]) / 2);
            int backRise = pose.HemRise == null ? 0 : Mathf.RoundToInt(Mathf.InverseLerp(-10, -18, back) * 4);

            for (int y = 61 + drop; y <= hem; y++)
            {
                for (int x = 22; x <= 72; x++)
                {
                    // 내디딘 무릎 쪽으로 갈수록 밑단이 짧아짐
                    int end = hem - (pose.HemRise == null ? 0 : Mathf.RoundToInt(pose.HemRise[frame] * Mathf.InverseLerp(44, 60, x)));
                    end -= Mathf.RoundToInt(backRise * Mathf.InverseLerp(46, 32, x));
                    if (y > end) continue;
                    int sy = Mathf.RoundToInt(Mathf.Lerp(61, 75, Mathf.InverseLerp(61 + drop, end, y)));
                    float t = Mathf.InverseLerp(62, 75, sy);
                    float from = 34 + left * t, to = 58 + right * t;
                    int sx = Mathf.RoundToInt(34 + (x - from) * 24 / (to - from));

                    // 천과 빈손이 비켜난 자리의 빈틈 방지
                    if (sy <= 67 && sx >= 39 && sx <= 42) Fill(x, y);
                    if (IsSkirt(sx, sy)) Put(x, y, Pixel(sx, sy));
                }
            }
        }


        // 현재와 이전 프레임에서 뒤쪽 또는 앞쪽 발의 평균 위치
        private float Extent(int frame, int late, bool back)
        {
            float now = back ? Mathf.Min(pose.SoundFoot[frame], pose.DragFoot[frame]) : Mathf.Max(pose.SoundFoot[frame], pose.DragFoot[frame]);
            float before = back ? Mathf.Min(pose.SoundFoot[late], pose.DragFoot[late]) : Mathf.Max(pose.SoundFoot[late], pose.DragFoot[late]);
            return (now * 2 + before) / 3;
        }


        // 매듭에서 멀수록 늦고 크게 흔들리는 천의 세로 이동
        private int Wave(float trail, float size, float lag)
        {
            // 복귀 중에는 첫 디딤의 반동이 한 번 가라앉으며 대기 첫 장의 위상에 도달
            float time = Returning ? Mathf.PI * Mathf.Clamp01(frame / 15f) - Mathf.PI : frame * 2 * Mathf.PI / Frames;
            return Mathf.RoundToInt(trail * size * Mathf.Sin(time - lag * trail));
        }


        // 현재 프레임에서 천과 깃털이 받는 맞바람
        private float Wind => pose.Gust != null ? pose.Gust[frame] : pose.Stream;


        // 허리 뒤의 붉은 천
        private void DrawCloth(int late)
        {
            for (int y = 50; y < Height; y++)
            for (int x = 8; x <= 41; x++)
            {
                // 맞바람을 받으면 원본보다 길고 높게 날림
                int sx = Mathf.RoundToInt(41 - (41 - x) / (1 + Wind * .3f));
                float trail = Mathf.Clamp01((41 - sx) / 15f);
                int drop = pose.SmoothCloth ? Mathf.RoundToInt(Mathf.Lerp(pose.BodyDrop[frame], pose.BodyDrop[late], trail * .8f)) :
                    trail > .4f ? pose.BodyDrop[late] : pose.BodyDrop[frame];
                int sy = y - drop + Mathf.RoundToInt(trail * Wind * 6) - Wave(trail, 2.2f, 2.4f);
                if (IsCloth(sx, sy)) Put(x, y, Pixel(sx, sy));
            }
        }


        // 허리를 축으로 앞으로 굽은 몸통과 어깨
        private void DrawTorso()
        {
            for (int sy = 40; sy <= 60; sy++)
            {
                int shift = LeanAt(sy), y = sy + pose.BodyDrop[frame];

                // 머리와 두 팔이 움직이며 드러나는 안쪽
                if (sy <= 45) for (int x = 43; x <= 52; x++) Fill(x + shift, y);
                if (sy >= 49) for (int x = 40; x <= 55; x++) Fill(x + shift, y);

                for (int x = 34; x <= 58; x++)
                    if (sy >= 42 && !IsHead(x, sy) && !IsCloth(x, sy) && !IsEmptyArm(x, sy) && !IsSwordArm(x, sy))
                        Put(x + shift, y, Pixel(x, sy));
            }
        }


        // 허리에서 어깨까지 커지는 가로 쏠림
        private int LeanAt(int y)
        {
            return Mathf.RoundToInt(pose.Lean[frame] * Mathf.InverseLerp(61, 45, y));
        }


        // 늘어뜨린 환도와 쥔 팔
        private void DrawSwordArm(int late)
        {
            for (int sy = 49; sy <= 76; sy++)
            {
                // 어깨는 몸통, 손은 별도 흔들림, 날은 손보다 늦은 움직임 적용
                float reach = Mathf.InverseLerp(49, 64, sy);
                int shift = Mathf.RoundToInt(Mathf.Lerp(LeanAt(49), pose.SwordHand[frame], reach));
                shift += Mathf.RoundToInt(pose.BladeSwing[frame] * Mathf.InverseLerp(65, 76, sy));
                int y = sy + (sy < 56 ? pose.BodyDrop[frame] : Mathf.Max(pose.BodyDrop[frame], pose.BodyDrop[late]));
                for (int x = 54; x <= 72; x++)
                    if (IsSwordArm(x, sy) || IsBlade(x, sy))
                        Put(x + shift, y, Pixel(x, sy));
            }
        }


        // 머리 움직임을 늦게 따라가는 깃털
        private void DrawPlume(int late)
        {
            for (int y = 18; y < Height; y++)
            for (int x = 8; x <= 62; x++)
            {
                int sx = Mathf.RoundToInt(43 - (43 - x + HeadShift(frame)) / (1 + Wind * .25f));
                float trail = Mathf.Clamp01((43 - sx) / 14f);
                int near = pose.HeadDrop[frame] + TiltAt(sx);
                int drop = pose.SmoothCloth ? Mathf.RoundToInt(Mathf.Lerp(near, pose.HeadDrop[late], trail * .7f)) :
                    trail > .35f ? pose.HeadDrop[late] : near;
                int sy = y - drop + Mathf.RoundToInt(trail * Wind * 2) - Wave(trail, 1.8f, 2.8f);
                if (IsPlume(sx, sy)) Put(x, y, Pixel(sx, sy));
            }
        }


        // 고개가 앞으로 처진 갓과 해골
        private void DrawHead()
        {
            for (int y = 18; y < Height; y++)
            for (int x = 30; x <= 64 + HeadShift(frame); x++)
            {
                // 갓 앞쪽 끝은 원본 63열이므로 앞으로 내민 만큼 넓은 범위 확인
                int sx = x - HeadShift(frame);
                int sy = y - pose.HeadDrop[frame] - TiltAt(sx);
                if (IsHead(sx, sy)) Put(x, y, Pixel(sx, sy));
            }
        }


        // 어깨보다 앞에 놓인 머리의 가로 이동
        private int HeadShift(int frame)
        {
            return pose.Lean[frame] + pose.Neck;
        }


        // 갓 중심에서 멀수록 커지는 기울기
        private int TiltAt(int x)
        {
            return Mathf.RoundToInt(pose.HeadTilt[frame] * Mathf.Clamp((x - 47) / 12f, -1, 1));
        }


        // 어깨에 매달려 흔들리는 빈팔
        private void DrawEmptyArm()
        {
            for (int sy = 50; sy <= 62; sy++)
            {
                float reach = Mathf.InverseLerp(50, 62, sy);
                int shift = Mathf.RoundToInt(Mathf.Lerp(LeanAt(49), pose.HandSwing[frame], reach));
                for (int x = 35; x <= 42; x++)
                    if (IsEmptyArm(x, sy)) Put(x + shift, sy + pose.BodyDrop[frame], Pixel(x, sy));
            }
        }

        // 공격과 반응에서 함께 쓰는 부위

        // 상대를 움켜쥐려고 앞으로 뻗은 빈팔
        private void DrawReachingArm()
        {
            // 굽은 몸통을 따라 이동한 어깨와 팔꿈치
            int shoulderX = 40 + LeanAt(48), shoulderY = 48 + pose.BodyDrop[frame];
            int elbowX = shoulderX + 7, elbowY = shoulderY + 6;

            // 원본 아래팔을 지정한 각도로 뻗고 팔 보호대가 있는 위팔로 이음새를 덮음
            float angle = pose.ArmAngle[frame] * Mathf.Deg2Rad;
            float forwardX = Mathf.Sin(angle), forwardY = Mathf.Cos(angle);
            Vector2 elbow = new Vector2(elbowX, elbowY);
            DrawSleeve(elbow, elbow + new Vector2(forwardX, forwardY) * 12, 55, 62, true);
            DrawSleeve(new Vector2(shoulderX, shoulderY), elbow, 50, 55, true);

            // 손끝에서 벌어진 세 손가락
            for (int finger = -1; finger <= 1; finger++)
            {
                float spread = angle + finger * .5f;
                for (int i = 0; i < 3; i++)
                    Put(elbowX + Mathf.RoundToInt(forwardX * 12 + Mathf.Sin(spread) * i),
                        elbowY + Mathf.RoundToInt(forwardY * 12 + Mathf.Cos(spread) * i) + finger * -1,
                        i == 2 ? Pixel(38, 51) : Pixel(39, 50));
            }
        }


        // 손에서 칼끝 방향으로 이어지는 손잡이와 코등이, 칼날
        private void DrawBlade(int handX, int handY, float dirX, float dirY)
        {
            // 가파른 칼은 가로로, 완만한 칼은 세로로 두께 추가
            bool steep = Mathf.Abs(dirY) > Mathf.Abs(dirX);
            int sideX = steep ? -1 : 0, sideY = steep ? 0 : 1;

            // 밝은 칼날과 어두운 칼등을 두 줄로 표현
            int length = pose.BladeSize;
            for (int i = 0; i <= length; i++)
            {
                int x = handX + Mathf.RoundToInt(dirX * i), y = Mathf.Min(Ground - 1, handY + Mathf.RoundToInt(dirY * i));

                // 코등이보다 손에 가까운 부분은 어두운 손잡이로 표시
                if (i < 5)
                {
                    Fill(x, y);
                    Fill(x + sideX, y + sideY);
                    continue;
                }

                Put(x, y, i == length ? Pixel(69, 76) : i % 4 == 0 ? Pixel(67, 74) : Pixel(69, 75));
                Put(x + sideX, y + sideY, i == length ? Pixel(69, 76) : Pixel(62, 68));
            }

            // 칼날과 수직인 금색 코등이
            for (int i = -1; i <= 1; i++)
                Put(handX + Mathf.RoundToInt(dirX * 5 - dirY * i), handY + Mathf.RoundToInt(dirY * 5 + dirX * i),
                    i == 0 ? Pixel(60, 63) : Pixel(60, 61));
        }
    }
}
