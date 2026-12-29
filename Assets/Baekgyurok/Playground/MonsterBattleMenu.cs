using UnityEngine;
using UnityEngine.InputSystem;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// BaekgyurokMonsterBattle 전용 요괴 크기 비교 메뉴
    /// 망자병1 생성 시 Mangjabyeong.cs에 VillageGangrim.cs의 전투 대상 전달
    /// </summary>
    public sealed class MonsterBattleMenu : MonoBehaviour
    {
        // 전투 객체와 등급별 원본

        // 망자병1의 전투 대상
        [SerializeField] private VillageGangrim player;

        // 대상 연결 전까지 비활성 상태인 원본
        [SerializeField] private Mangjabyeong soldier;

        // 일반 요괴
        [SerializeField] private Sprite mangjabyeong, agwi, bidugwi, hwagwi, yacha, changgwi, deungronggwi, talgwi;

        // 정예 요괴
        [SerializeField] private Sprite gwangdaegwi, gosugwi, munyeogwi;

        // 상급 요괴
        [SerializeField] private Sprite kkokdugaksi;

        // 사자탈의 두 모습
        [SerializeField] private Sprite sajatal1, sajatal2;

        // 표시 상태

        // 교체 및 삭제 대상
        private GameObject current;

        // P 키로 전환하는 메뉴 상태
        private bool open;

        // 사자탈 이미지 선택
        private bool secondForm;

        // 한글 표시용 시스템 글꼴
        private Font font;

        // 메뉴 전용 스타일
        private GUIStyle button, title;


        // 메뉴 입력과 그리기

        // 전투 씬에서만 P 키 처리
        private void Update()
        {
            if (gameObject.scene.name != "BaekgyurokMonsterBattle") return;
            if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
                open = !open;
        }


        // 화면 왼쪽에 등급별 4열 버튼 배치
        private void OnGUI()
        {
            if (!open) return;

            // 기본 스킨을 변경하지 않고 한글 스타일 재사용
            if (button == null)
            {
                font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 18);
                button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 16 };
                title = new GUIStyle(GUI.skin.label) { font = font, fontSize = 17, fontStyle = FontStyle.Bold };
            }

            // 저해상도에서도 삭제 버튼까지 보이도록 메뉴만 축소
            float scale = Mathf.Min(1f, Mathf.Min(Screen.width / 460f, Screen.height / 338f));

            // 다른 GUI에 영향을 주지 않도록 원래 행렬 보관
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.BeginGroup(new Rect(10, 10, 440, 318));
            GUI.DrawTexture(new Rect(0, 0, 440, 318), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, new Color(.05f, .07f, .13f, .96f), 0, 0);
            GUI.Label(new Rect(14, 9, 260, 28), "요괴 생성    [P] 닫기", title);

            // 일반 9종
            GUI.Label(new Rect(14, 50, 54, 28), "일반", title);
            Choice(0, 0, "망자병1", null);
            Choice(1, 0, "망자병2", mangjabyeong);
            Choice(2, 0, "아귀", agwi);
            Choice(3, 0, "비두귀", bidugwi);
            Choice(0, 1, "화귀", hwagwi);
            Choice(1, 1, "야차", yacha);
            Choice(2, 1, "창귀", changgwi);
            Choice(3, 1, "등롱귀", deungronggwi);
            Choice(0, 2, "탈귀", talgwi);

            // 정예와 상급
            GUI.Label(new Rect(14, 183, 54, 28), "정예", title);
            Choice(0, 3, "광대귀", gwangdaegwi);
            Choice(1, 3, "고수귀", gosugwi);
            Choice(2, 3, "무녀귀", munyeogwi);
            GUI.Label(new Rect(14, 227, 54, 28), "상급", title);
            Choice(0, 4, "꼭두각시", kkokdugaksi);

            // 사자탈은 한 종류로 두고 생성할 모습만 전환
            GUI.Label(new Rect(14, 271, 54, 28), "보스", title);
            Choice(0, 5, "사자탈", secondForm ? sajatal2 : sajatal1);
            if (GUI.Button(new Rect(158, 264, 128, 38), secondForm ? "모습 2 → 1" : "모습 1 → 2", button))
                secondForm = !secondForm;

            // 현재 요괴 제거
            if (GUI.Button(new Rect(340, 6, 86, 32), "삭제", button))
                Clear();

            GUI.EndGroup();
            GUI.matrix = previous;
        }


        // 선택 즉시 교체하고 메뉴를 닫아 전체 크기 표시
        private void Choice(int column, int row, string label, Sprite sprite)
        {
            if (!GUI.Button(new Rect(68 + column * 90, 44 + row * 44, 86, 38), label, button)) return;

            Spawn(label, sprite);
            open = false;
        }


        // 생성과 정리

        // 씬의 지정 지점에서 원본 배율로 생성
        private void Spawn(string label, Sprite sprite)
        {
            Clear();

            // 첫 번째 망자병만 전투 로직 활성화
            if (sprite == null)
            {
                // 전투 대상 등록 전 위치 확정
                Mangjabyeong instance = Instantiate(soldier, transform.position, Quaternion.identity, transform);
                current = instance.gameObject;
                current.name = label;
                instance.Activate(player);
                return;
            }

            // 나머지는 충돌체와 전투 상태 없이 그림만 표시
            current = new GameObject(label);
            current.transform.SetParent(transform, false);

            // 고수귀 원본의 하단 투명 여백 14픽셀 보정
            if (sprite == gosugwi)
                current.transform.localPosition = Vector3.down * (14f / sprite.pixelsPerUnit);

            // 강림 쪽을 바라보도록 좌우 반전
            SpriteRenderer body = current.AddComponent<SpriteRenderer>();
            body.sprite = sprite;
            body.flipX = true;
            body.sortingOrder = 2;
        }


        // 지연 파괴 전에 전투 대상과 체력바 해제
        private void Clear()
        {
            if (!current) return;

            current.SetActive(false);
            Destroy(current);
            current = null;
        }


        // 씬 종료 시 동적 글꼴 반환
        private void OnDestroy()
        {
            if (font) Destroy(font);
        }
    }
}
