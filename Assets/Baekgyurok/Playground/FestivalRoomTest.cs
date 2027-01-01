#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// 전야제 씬 직접 실행 전용 방 선택기
    /// FestivalRoute.cs로 이전 방의 진행을 재현하고 FestivalView.cs에서 두 사자를 새로 배치
    /// </summary>
    public sealed partial class FestivalView
    {
        // 본부에서 귀문으로 출격한 경우와 에디터에서 전야제를 직접 실행한 경우 구분
        private static Scene launchScene;
        // 에디터에서 플레이를 시작할 진행 번호
        [Header("전야제 직접 실행 테스트 · 플레이 중 F2로 방 선택")]
        [Tooltip("6번 상점 1, 7번 꼭두각시, 15번 사자탈. 시작할 때 일반 맵은 무작위이며 F2에서 직접 선택 가능")]
        [SerializeField, Range(1, FestivalRoute.LastStage)] private int testStartRoom = 1;
        // 선택 창이 열린 동안 로컬 전투 일시 정지
        private bool choosingRoom;
        // 일반 맵 또는 사자탈 페이즈를 선택 중인 진행 번호, 0이면 방 번호 선택 화면
        private int mapStage;
        // 다음 Update에서 입장할 방 번호와 일반 맵 ID, 맵 ID가 0이면 기존 추첨 사용
        private int requestedRoom, requestedMap;
        // 이번 사자탈 입장에서만 전환 직후부터 시작할지 여부
        private bool requestedSecondPhase;
        // 방 번호와 맵 선택에 공통으로 사용하는 버튼 글꼴
        private GUIStyle roomButton;
        // 상점2는 진행 번호와 별도로 선택하는 경유지
        private const int Shop2Request = -1;
        // 경유 가능 구간 밖에서는 가장 가까운 구간 재현
        private int Shop2From => Mathf.Clamp(battle.Number, FestivalRoute.PuppetStage, FestivalRoute.LastStage - 1);


        // 플레이를 시작할 때 한 번만 최초 씬 기록
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RememberLaunchScene() => launchScene = SceneManager.GetActiveScene();


        // 실제 귀문 추첨으로 이전 방만 소비하고 번호에 포함되지 않는 상점2는 곧바로 통과
        private static FestivalRoute TestRoute(int stage)
        {
            // 기존 저장 데이터와 독립된 임시 진행
            var route = FestivalRoute.Start();
            stage = Mathf.Clamp(stage, 1, FestivalRoute.LastStage);
            while (route.number < stage)
            {
                route = route.Clear();
                route = route.Move(route.left);
            }
            return route;
        }


        // 30% 추첨 없이 상점2로 진입하고, 이미 경유 중이면 예약된 목적지 유지
        private FestivalRoute TestShop2()
        {
            // 현재 진행의 복사본에서 직전 방을 완료하고 왼쪽 귀문 목적지 하나만 예약
            var route = battle.Number == Shop2From ? battle.Route : TestRoute(Shop2From);
            route = route.Clear();
            route.current = FestivalRoute.Shop2;
            route.right = 0;
            return route;
        }


        // 선택 창을 연 동안만 로컬 전투 진행 보류
        private bool SelectTestRoom(Keyboard keys)
        {
            if (requestedRoom != 0)
            {
                // 세부 선택을 마친 뒤에만 임시 진행 생성
                var route = requestedRoom == Shop2Request ? TestShop2() : TestRoute(requestedRoom);
                StartPreview(requestedMap == 0 ? route : route.WithTestMap(requestedMap));
                if (route.current == FestivalRoute.Lion) battle.Boss.TestSecondPhaseOnSpawn = requestedSecondPhase;
                requestedSecondPhase = false;
                requestedRoom = requestedMap = mapStage = 0;
                choosingRoom = false;
                return false;
            }

            // F2는 어느 화면에서든 닫기, Esc는 한 단계 뒤로 이동
            if (keys == null) return choosingRoom;
            if (keys.f2Key.wasPressedThisFrame)
            {
                mapStage = 0;
                choosingRoom = !choosingRoom;
            }
            else if (choosingRoom && keys.escapeKey.wasPressedThisFrame)
            {
                if (mapStage == 0) choosingRoom = false;
                else mapStage = 0;
            }
            return choosingRoom;
        }


        // 방 번호, 일반 맵, 사자탈 페이즈 선택 화면의 공통 배경과 배율
        private void DrawRoomSelector()
        {
            // 전야제 화면의 기본 해상도에 맞춘 마우스 좌표와 글꼴
            var matrix = GUI.matrix;
            var color = GUI.color;
            float scale = Mathf.Min(Screen.width / 640f, Screen.height / 360f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width / 2f - 320 * scale, Screen.height / 2f - 180 * scale),
                Quaternion.identity, Vector3.one * scale);
            label ??= new GUIStyle { font = font, alignment = TextAnchor.MiddleCenter };
            roomButton ??= new GUIStyle { font = font, fontSize = 14, alignment = TextAnchor.MiddleCenter };

            // 일반 방과 사자탈의 세부 선택 화면 구분
            Fill(0, 0, 640, 360, Ink);
            if (mapStage == 0) DrawStageChoices();
            else if (mapStage == FestivalRoute.LastStage) DrawPhaseChoices();
            else DrawMapChoices();
            GUI.matrix = matrix;
            GUI.color = color;
        }


        // 진행 순서대로 5열 배치, 상점과 꼭두각시는 선택 즉시 입장
        private void DrawStageChoices()
        {
            Text(36, 20, "전야제  ·  테스트할 방 선택", Gold);
            Text(65, 12, "일반 방은 맵을, 사자탈은 페이즈를 선택하세요. 입장 시 두 사자의 체력과 기술이 초기화됩니다.", Color.white);

            // 경유 중에는 이전 방 대신 상점2만 강조
            bool inShop2 = battle.Route.current == FestivalRoute.Shop2;
            for (int n = 1; n <= FestivalRoute.LastStage; n++)
            {
                // 진행 번호별 위치와 고정방의 실제 목적지
                var rect = new Rect(52 + (n - 1) % 5 * 108, 88 + (n - 1) / 5 * 55, 104, 50);
                int fixedRoom = FestivalRoute.FixedRoom(n);
                string title = fixedRoom == FestivalRoute.Lion ? $"{n}  사자탈" :
                    fixedRoom == 0 ? n.ToString() : $"{n}  {FestivalRoute.Name(fixedRoom)}";
                if (!RoomChoice(rect, title, !inShop2 && n == battle.Number)) continue;
                if (fixedRoom == 0 || fixedRoom == FestivalRoute.Lion) mapStage = n;
                else requestedRoom = n;
            }

            // 번호가 없는 상점2는 별도 행에 경유 구간과 함께 표시
            if (RoomChoice(new Rect(52, 254, 536, 42), $"상점 2   ·   {Shop2From}번과 {Shop2From + 1}번 사이", inShop2))
                requestedRoom = Shop2Request;
            Text(324, 13, "F2  또는  Esc   ·   닫기", Gold);
        }


        // GDD-013 사자탈의 두 장단 중 시험할 시작 지점 선택
        private void DrawPhaseChoices()
        {
            Text(36, 20, $"{mapStage}번 방  ·  광란의 사자탈", Gold);
            Text(65, 13, "2페이즈는 전환 연출을 건너뛰고 불꽃놀이부터 시작합니다.", Color.white);

            // 현재 진행 중인 사자탈의 페이즈만 강조
            bool fighting = battle.Route.current == FestivalRoute.Lion && !battle.Finished;
            if (RoomChoice(new Rect(52, 92, 536, 68), "1페이즈   ·   처음부터", fighting && !battle.Lion.second))
                requestedRoom = mapStage;
            if (RoomChoice(new Rect(52, 168, 536, 68), "2페이즈   ·   전환 직후", fighting && battle.Lion.second))
            {
                requestedRoom = mapStage;
                requestedSecondPhase = true;
            }
            if (RoomChoice(new Rect(52, 254, 536, 42), "방 번호 다시 선택", false)) mapStage = 0;
            Text(324, 13, "Esc   ·   뒤로      /      F2   ·   닫기", Gold);
        }


        // 같은 진행 번호에서 일반 맵 12개 중 하나를 지정하거나 기존 무작위 입장 선택
        private void DrawMapChoices()
        {
            Text(32, 20, $"전야제  ·  {mapStage}번 방 맵 선택", Gold);
            DrawMapColumn(52, "무기/아이템(요기)", 1, FestivalRoute.EquipmentCount);
            DrawMapColumn(232, "요술(스킬)", 1 + FestivalRoute.EquipmentCount, FestivalRoute.SpellCount);
            DrawMapColumn(412, "엽전(재화)", 1 + FestivalRoute.EquipmentCount + FestivalRoute.SpellCount, FestivalRoute.CoinCount);
            if (RoomChoice(new Rect(52, 254, 266, 42), "방 번호 다시 선택", false)) mapStage = 0;
            if (RoomChoice(new Rect(322, 254, 266, 42), "무작위 입장", false)) requestedRoom = mapStage;
            Text(324, 13, "Esc   ·   뒤로      /      F2   ·   닫기", Gold);
        }


        // 종류별 고유 맵 ID를 두루마리와 같은 명칭으로 표시
        private void DrawMapColumn(float x, string category, int first, int count)
        {
            label.fontSize = 14;
            label.normal.textColor = Gold;
            GUI.color = Color.white;
            GUI.Label(new Rect(x, 51, 176, 28), category, label);
            for (int i = 0; i < count; i++)
            {
                // 진행 번호와 분리된 실제 맵 ID
                int id = first + i;
                bool current = mapStage == battle.Number && id == battle.Route.current;
                if (!RoomChoice(new Rect(x, 83 + 42 * i, 176, 38), FestivalRoute.Name(id), current)) continue;
                requestedRoom = mapStage;
                requestedMap = id;
            }
        }


        // 현재 위치 및 마우스 강조, 클릭 여부 반환
        private bool RoomChoice(Rect rect, string title, bool current)
        {
            // 마우스가 가리키는 버튼만 금색 배경 사용
            bool hover = rect.Contains(Event.current.mousePosition);
            Fill(rect.x, rect.y, rect.width, rect.height, hover ? Gold : new Color(.21f, .14f, .25f));
            if (current) Fill(rect.x, rect.yMax - 2, rect.width, 2, Gold);
            GUI.color = Color.white;
            roomButton.normal.textColor = hover ? Ink : current ? Gold : Color.white;
            return GUI.Button(rect, title, roomButton);
        }
    }
}
#endif
