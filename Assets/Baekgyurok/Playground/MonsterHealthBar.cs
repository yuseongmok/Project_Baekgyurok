using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// 일반, 정예, 상급 요괴의 발밑을 따라다니는 도트 체력바
    ///
    /// 연관 스크립트
    /// - YokaiView.cs에서 위치와 체력을 전달받음
    /// - VillageBossGauge.cs와 같은 보라색 계열로 요괴의 체력임을 표시
    /// </summary>
    internal sealed class MonsterHealthBar
    {
        // 그림 규격

        // 양끝 장식과 테두리를 포함한 전체 크기 (픽셀)
        private const int Width = 48, Height = 7;

        // 체력이 채워지는 영역의 왼쪽 위치와 길이 (픽셀)
        private const int Inset = 4, Length = 40;

        // 발바닥에서 체력바 위쪽까지의 간격 (유닛)
        private const float Gap = 3 / 32f;

        // 피해 잔량 연출, 조정 가능한 초기값

        // 줄어든 체력을 밝게 남겨 두는 시간 (초)
        private const float HoldSeconds = .3f;

        // 밝게 남은 체력이 줄어드는 속도 (픽셀/초)
        private const float DrainSpeed = 60;

        // 색상

        // 바깥 윤곽과 비어 있는 체력, 방금 줄어든 체력
        private static readonly Color32 Ink = new Color32(15, 8, 28, 255);
        private static readonly Color32 Empty = new Color32(38, 23, 50, 255);
        private static readonly Color32 Lost = new Color32(255, 232, 214, 255);

        // 테두리와 양끝 장식
        private static readonly Color32 Frame = new Color32(104, 78, 66, 255);
        private static readonly Color32 Tip = new Color32(186, 150, 104, 255);

        // 아래에서 위로 갈수록 밝아지는 체력 세 줄
        private static readonly Color32[] Fill =
        {
            new Color32(108, 47, 168, 255), new Color32(160, 78, 226, 255), new Color32(214, 156, 255, 255)
        };

        // 표시 자원

        // 체력바를 그리는 픽셀과 텍스처, 화면 표시
        private readonly Color32[] pixels = new Color32[Width * Height];
        private readonly Texture2D texture;
        private readonly SpriteRenderer surface;

        // 표시 상태

        // 현재 그려진 체력과 밝은 잔량의 길이 (픽셀), -1은 아직 그리지 않음
        private int fill = -1, drawnLost = -1;

        // 밝은 잔량의 실제 길이 (픽셀)과 줄어들기 전까지 남은 시간 (초)
        private float lost, hold;


        // 생성과 해제

        // 캐릭터보다 앞, 플레이어 체력 UI보다 뒤에 표시
        internal MonsterHealthBar(Transform parent)
        {
            texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            surface = new GameObject("Monster health bar").AddComponent<SpriteRenderer>();
            surface.transform.SetParent(parent, false);
            surface.sprite = Sprite.Create(texture, new Rect(0, 0, Width, Height), new Vector2(.5f, 1),
                32, 0, SpriteMeshType.FullRect);
            surface.sortingOrder = 8;
        }


        // 생성한 텍스처와 오브젝트 제거
        internal void Dispose()
        {
            if (surface)
            {
                Object.Destroy(surface.sprite);
                Object.Destroy(surface.gameObject);
            }

            if (texture) Object.Destroy(texture);
        }


        // 표시

        // 발 위치를 따라가며 체력이 바뀐 경우에만 다시 그림
        internal void Show(Vector2 feet, float health, float maximum, float dt)
        {
            surface.transform.position = new Vector3(feet.x, feet.y - Gap, 0);

            // 살아 있으면 최소 1픽셀은 남겨 처치 여부를 구분
            int next = Mathf.Clamp(Mathf.CeilToInt(Length * health / Mathf.Max(1, maximum)), 0, Length);
            if (next < fill) hold = HoldSeconds;
            else if (next > fill) lost = next;
            hold -= dt;
            if (hold <= 0) lost = Mathf.MoveTowards(lost, next, DrainSpeed * dt);

            // 처음 피해를 입은 뒤부터 보이고, 처치되면 남은 잔량이 모두 줄어든 뒤 숨김
            int lostEnd = Mathf.CeilToInt(lost);
            surface.enabled = health < maximum && lostEnd > 0;
            if (next == fill && lostEnd == drawnLost) return;
            fill = next;
            drawnLost = lostEnd;
            Draw();
        }


        // 윤곽과 장식, 체력 순서로 픽셀 생성
        private void Draw()
        {
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                // 중앙 줄이 가장 긴 뾰족한 양끝
                int side = Mathf.Min(x, Width - 1 - x), rise = Mathf.Abs(y - Height / 2);
                bool edge = rise == Height / 2;
                pixels[y * Width + x] = side < rise ? default :
                    edge || side == rise ? Ink :
                    side < Inset ? (rise == 0 ? Tip : Frame) :
                    rise == Height / 2 - 1 ? Frame : Level(x - Inset, y - 2);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
        }


        // 체력 영역 한 픽셀의 색
        private Color32 Level(int x, int row)
        {
            return x < fill ? Fill[row] : x < drawnLost ? Lost : Empty;
        }
    }
}
