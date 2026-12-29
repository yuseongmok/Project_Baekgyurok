using Baekgyurok.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// 전투 씬의 등급별 생성 메뉴
    /// YokaiProfile.cs 목록의 원본을 공통 YokaiActor.cs에 전달하고 사자탈은 외형만 표시
    /// </summary>
    public sealed class MonsterBattleMenu : MonoBehaviour
    {
        // 공통 전투 대상과 비활성 프리팹
        [SerializeField] private VillageGangrim player;
        [SerializeField] private YokaiActor template;

        // 표시 순서와 외형은 목록에서, 등급과 이름은 데이터 표에서 결정
        [SerializeField] private YokaiProfile[] roster;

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


        // 등급과 선택 외형별로 한 번만 구성하는 버튼
        private struct Entry
        {
            internal YokaiProfile profile;
            internal string label;
            internal bool sword;
            internal int column, row;
        }

        // 네 열을 넘으면 다음 줄로 자동 확장
        private Entry[] entries;
        private readonly int[] rows = new int[4];


        // 편집 중 데이터 표와 씬의 비보스 요괴가 일대일로 연결됐는지 검사
        [ContextMenu("요괴 목록 검사")]
        private void ValidateRoster()
        {
            // 프리팹이 활성 상태이면 대상 지정 전에 초기화되므로 조기 검출
            if (!template || template.gameObject.activeSelf || !player)
                throw new System.InvalidOperationException("비활성 공통 프리팹과 강림 연결 확인 필요");

            // 이름 대신 요괴 ID로 중복과 누락 검출
            var data = CombatAssets.Load().Database;
            var ids = new System.Collections.Generic.HashSet<int>();
            foreach (var source in roster)
            {
                if (!source || !ids.Add(source.Resolve(data).Id))
                    throw new System.InvalidOperationException($"요괴 목록에 빈 항목 또는 중복된 원본 존재 {source}");
            }

            foreach (var monster in data.MonsterTable)
                if ((monster.Rank is Rank.일반 or Rank.정예 or Rank.상급) && !ids.Contains(monster.Id))
                    throw new System.InvalidOperationException($"요괴 목록 누락 {monster.Name} ({monster.Id})");

            Debug.Log($"요괴 목록 검사 통과 {ids.Count}종", this);
        }


        // 원본 목록으로부터 등급별 행 구성
        private void Awake()
        {
            var data = CombatAssets.Load().Database;
            var buttons = new System.Collections.Generic.List<Entry>();
            int row = 0;
            for (int group = 0; group < 3; group++)
            {
                rows[group] = row;
                int count = 0;
                foreach (var source in roster)
                {
                    var monster = source.Resolve(data);
                    if ((int)monster.Rank != group + 1) continue;

                    // 전용 환도 외형은 같은 원본의 첫 번째 모습
                    if (source.swordController)
                    {
                        buttons.Add(new Entry { profile = source, label = monster.Name + "1", sword = true,
                            column = count % 4, row = row + count / 4 });
                        count++;
                    }

                    buttons.Add(new Entry { profile = source, label = source.swordController ? monster.Name + "2" : monster.Name,
                        column = count % 4, row = row + count / 4 });
                    count++;
                }

                row += Mathf.Max(1, (count + 3) / 4);
            }

            rows[3] = row;
            entries = buttons.ToArray();
        }


        // 전투 씬의 메뉴 열기와 닫기
        private void Update()
        {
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
            float height = 54 + (rows[3] + 1) * 44;
            float scale = Mathf.Min(1f, Mathf.Min(Screen.width / 460f, Screen.height / (height + 20)));

            // 다른 GUI에 영향을 주지 않도록 원래 행렬 보관
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.BeginGroup(new Rect(10, 10, 440, height));
            GUI.DrawTexture(new Rect(0, 0, 440, height), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, new Color(.05f, .07f, .13f, .96f), 0, 0);
            GUI.Label(new Rect(14, 9, 260, 28), "요괴 생성    [P] 닫기", title);

            GUI.Label(new Rect(14, 50 + rows[0] * 44, 54, 28), "일반", title);
            GUI.Label(new Rect(14, 50 + rows[1] * 44, 54, 28), "정예", title);
            GUI.Label(new Rect(14, 50 + rows[2] * 44, 54, 28), "상급", title);
            for (int i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                if (GUI.Button(new Rect(68 + entry.column * 90, 44 + entry.row * 44, 86, 38), entry.label, button))
                    Spawn(i);
            }

            // 보스는 기존 외형 비교 기능만 유지
            int y = 44 + rows[3] * 44;
            GUI.Label(new Rect(14, y + 7, 54, 28), "보스", title);
            if (GUI.Button(new Rect(68, y, 86, 38), "사자탈", button)) PreviewBoss();
            if (GUI.Button(new Rect(158, y, 128, 38), secondForm ? "모습 2 → 1" : "모습 1 → 2", button))
                secondForm = !secondForm;

            // 현재 요괴 제거
            if (GUI.Button(new Rect(340, 6, 86, 32), "삭제", button))
                Clear();

            GUI.EndGroup();
            GUI.matrix = previous;
        }


        // 모든 등급과 외형에 동일한 생성 경로 사용
        private void Spawn(int index)
        {
            Clear();
            var entry = entries[index];
            var instance = Instantiate(template, transform.position, Quaternion.identity, transform);
            current = instance.gameObject;
            current.name = entry.label;
            instance.Activate(entry.profile, entry.sword, player);
            open = false;
        }


        // 사자탈은 전투 대상으로 등록하지 않음
        private void PreviewBoss()
        {
            Clear();
            current = new GameObject("사자탈");
            current.transform.SetParent(transform, false);
            var body = current.AddComponent<SpriteRenderer>();
            body.sprite = secondForm ? sajatal2 : sajatal1;
            body.flipX = true;
            body.sortingOrder = 2;
            open = false;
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
