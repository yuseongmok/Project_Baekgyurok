using UnityEngine;
using UnityEngine.InputSystem;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// FestivalNetwork.cs의 이동과 타이틀 표시, 직접 실행 시 FestivalMotion.cs의 두 키보드 배치 미리보기
    /// </summary>
    public sealed partial class FestivalView : MonoBehaviour
    {
        // 야시장 레이어와 개인 카메라
        [SerializeField] private Camera lens;
        [SerializeField] private Transform sky, street;
        // 긴 거리 씬의 추가 시차 레이어와 등불, 직접 실행 시 좌우 이동 한계(유닛)
        [SerializeField] private Transform rooftops, foreground;
        [SerializeField] private SpriteRenderer[] glows;
        [SerializeField, Min(0)] private float streetLimit;
        // 본부와 같은 캐릭터, 식별 표식, 대시 잔상
        [SerializeField] private SpriteRenderer[] players;
        [SerializeField] private Transform[] markers;
        [SerializeField] private Sprite[] smoke, dust;
        private readonly DashTrail[] trails = new DashTrail[2];
        private readonly Animator[] animators = new Animator[2];
        private readonly string[] poses = new string[2];
        // 직접 실행 전용 이동 상태
        private readonly FestivalMotion[] preview = new FestivalMotion[2];
        // 로컬 표시 상태
        private RoomSession room;
        private bool online, paired;
        private int selected;
        private float cameraX = -10;
        // 카메라에 고정된 입장 두루마리와 전체 화면 암전
        [SerializeField] private UnityEngine.UI.Image scroll, blackout;
        [SerializeField] private UnityEngine.UI.Text chapter, destination;
        [SerializeField] private CanvasGroup inscription;
        // 상점2는 직전 방과 진행 번호가 같으므로 실제 방 ID로 입장 구분
        private int announcedRoom;
        private float announcedAt, scrollWidth, scrollY;
        private const float UnrollSeconds = .28f, CloseAt = 2.15f, CloseSeconds = .35f;

        // 타이틀과 대기 안내에 공유할 글꼴
        private Font font;
        private GUIStyle label;
        // 로컬 및 온라인에서 같은 전투 표시 사용
        private FestivalBattle battle;
        private VillagePlayerHud hud;
        private int shownRoom;
        // 방마다 한 번 작성하는 좌우 목적지 안내
        private int shownLeft, shownRight;
        private string leftTitle, rightTitle;
        // 야시장 원본 좌판을 재사용하는 추가 발판
        [SerializeField] private Texture2D market;
        private Sprite platform, post;
        private readonly System.Collections.Generic.List<SpriteRenderer> ledges = new();


        // 네트워크 스폰 전에도 로딩 대기 화면 준비
        private void Awake()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Batang", "바탕", "Malgun Gothic", "AppleMyungjo", "Noto Serif CJK KR" }, 32);
            chapter.font = destination.font = font;
            scrollWidth = scroll.rectTransform.sizeDelta.x;
            scrollY = scroll.rectTransform.anchoredPosition.y;
            hud = new VillagePlayerHud();
            room = RoomSession.Current;
            battle = GetComponent<FestivalBattle>();
            online = room;
            selected = online && !room.Host ? 1 : 0;
            lens.aspect = 16f / 9;
            for (int i = 0; i < 2; i++)
            {
                preview[i] = FestivalMotion.Spawn(i);
                animators[i] = players[i].GetComponent<Animator>();
                trails[i] = new DashTrail(transform, players[i], smoke, dust);
            }
            Show(preview[0], preview[1], false);
        }


        // 두 캐릭터의 환도 원본이 준비된 뒤 직접 실행용 상태 초기화
        private void Start()
        {
            if (online) return;
            // 긴 거리에서 직접 시작할 때만 전투 편성 없이 야시장 입구 표시
            if (streetLimit > 0)
            {
                StartPreview(new FestivalRoute { number = 1, current = 1 }, streetLimit);
                return;
            }
#if UNITY_EDITOR
            if (gameObject.scene == launchScene)
            {
                StartPreview(TestRoute(testStartRoom));
                return;
            }
#endif
            StartPreview(FestivalRoute.Start());
        }


        // 같은 방을 다시 선택해도 이전 전투와 카메라, 두루마리 상태 초기화
        private void StartPreview(FestivalRoute route, float previewLimit = 0)
        {
            battle.LoadRoom(route, previewLimit);
            shownRoom = announcedRoom = 0;
            for (int i = 0; i < preview.Length; i++)
            {
                trails[i].Clear();
                poses[i] = null;
                preview[i] = battle.Spawn(i);
            }
        }


        // 온라인 입력은 RoomSession.cs에서 수집하고 직접 실행만 로컬 처리
        private void Update()
        {
            // 직접 실행과 온라인 퇴장에 사용할 로컬 키보드
            var keys = Keyboard.current;
            if (online)
            {
                if (room && keys != null && keys.escapeKey.wasPressedThisFrame) room.Leave();
                return;
            }

#if UNITY_EDITOR
            // 전야제 씬에서 플레이를 시작한 경우에만 방 선택 중 전투와 귀환 대기
            if (gameObject.scene == launchScene && SelectTestRoom(keys)) return;
#endif
            // 직접 실행 시 본부와 동일한 두 조작 배치
            float dt = Mathf.Min(.05f, Time.deltaTime);
            if (keys != null && keys.tabKey.wasPressedThisFrame) selected = 1 - selected;
            battle.Step(ref preview[0], ref preview[1], ReadKeys(keys, selected == 0), ReadKeys(keys, selected == 1), dt);
            if (battle.ReturnReady)
            {
                if (TrainingRoute.ReturnFromFestival(null)) enabled = false;
                return;
            }
            battle.Display(false);
            Show(preview[0], preview[1], true);
        }


        // 직접 실행 시 방향키와 JKL 조작을 동일한 이동 입력으로 변환
        private static PlayerCommand ReadKeys(Keyboard keys, bool main)
        {
            if (keys == null) return default;
            // 누른 순간과 유지 시간을 함께 수집
            var jump = main ? keys.spaceKey : keys.iKey;
            return new PlayerCommand
            {
                Direction = ((main ? keys.rightArrowKey : keys.lKey).isPressed ? 1 : 0)
                    - ((main ? keys.leftArrowKey : keys.jKey).isPressed ? 1 : 0),
                Climb = (main ? keys.downArrowKey : keys.kKey).isPressed ? -1 : 0,
                Jump = jump.wasPressedThisFrame, Hold = jump.isPressed,
                Attack = (main ? keys.aKey : keys.pKey).wasPressedThisFrame,
                HoldingAttack = (main ? keys.aKey : keys.pKey).isPressed,
                Spell = (main ? keys.dKey : keys.yKey).wasPressedThisFrame,
                Talk = main && keys.fKey.wasPressedThisFrame,
                Skill = (main ? keys.sKey : keys.oKey).wasPressedThisFrame,
                Dash = (main ? keys.shiftKey : keys.uKey).wasPressedThisFrame
            };
        }


        // GDD-005 개인 추적 카메라와 정수 픽셀 단위 배경 시차
        internal void Show(FestivalMotion first, FestivalMotion second, bool together)
        {
            paired = together;
            // 두 사자가 겹치는 동안 식별 표식 분리
            bool overlap = Mathf.Abs(first.x - second.x) < .6f;
            Pose(0, first, overlap);
            Pose(1, second, overlap);
            if (first.combat.armed) battle.Dress(first, second);

            // 긴 거리 양 끝에서는 화면 중앙 256픽셀 안에 사자를 두어 HUD와 무기 겹침 방지
            float edge = battle.Exploring ? Mathf.Max(0, battle.MoveLimit - 4) : 10;
            float target = Mathf.Clamp(selected == 0 ? first.x : second.x, -edge, edge);
            if (shownRoom != battle.Route.current)
            {
                shownRoom = battle.Route.current;
                cameraX = target;
                Layout();
            }
            // 클리어 후 처음 목적지가 정해질 때와 상점 입장 시에만 새 문구 준비
            if (shownLeft != battle.Route.left || shownRight != battle.Route.right)
            {
                shownLeft = battle.Route.left;
                shownRight = battle.Route.right;
                leftTitle = FestivalRoute.Name(shownLeft);
                rightTitle = FestivalRoute.Name(shownRight);
            }
            cameraX = Mathf.Lerp(cameraX, target, 1 - Mathf.Exp(-10 * Time.deltaTime));
            // 32 PPU 격자에 맞춘 카메라 위치
            int px = Mathf.RoundToInt(cameraX * 32);
            lens.transform.position = new Vector3(px / 32f, 0, -10);
            if (rooftops) ShowStreet(px);
            else
            {
                sky.localPosition = Vector3.right * ((px - Mathf.Round(px * .12f) + 360) / 32f);
                street.localPosition = Vector3.right * ((px - Mathf.Round(px * .72f)) / 32f);
            }
            hud.FollowShake(Vector3.right * (px / 32f));
            hud.SampleFestival(selected, paired, first, second, battle);
            ShowEffects(first, second);
            ShowEntrance();
            // 넓거나 좁은 화면의 여백 보정
            float aspect = Screen.width * 9f / (16 * Mathf.Max(1, Screen.height));
            lens.rect = aspect > 1 ? new Rect((1 - 1 / aspect) / 2, 0, 1 / aspect, 1)
                : new Rect(0, (1 - aspect) / 2, 1, aspect);
        }


        // 보행로와 상점은 월드 좌표에 고정하고 하늘·원경·근경 시차와 등불 밝기만 갱신
        private void ShowStreet(int px)
        {
            Shift(sky, .965f);
            Shift(rooftops, .54f);
            Shift(foreground, -.17f);
            for (int i = 0; i < glows.Length; i++)
            {
                // 화면 안에 있는 등불의 투명도만 변경
                var glow = glows[i];
                if (!glow || !glow.isVisible) continue;
                var color = glow.color;
                color.a = .72f + .12f * Mathf.Sin(Time.time * 2.1f + i * 7.7f) + .055f * Mathf.Sin(Time.time * 5.3f + i);
                glow.color = color;
            }

            // 32 PPU 기준 픽셀 단위 정렬
            void Shift(Transform layer, float ratio)
            {
                var position = layer.localPosition;
                position.x = Mathf.Round(px * ratio) / 32;
                layer.localPosition = position;
            }
        }


        // 방 전환은 호스트의 진행률로 가리고 두루마리는 각 화면에서 같은 시간 동안 표시
        private void ShowEntrance()
        {
            // HUD까지 덮는 검은 막은 대기 화면과 분리
            float alpha = paired ? battle.Blackout : 0;
            blackout.enabled = alpha > 0;
            if (blackout.enabled) blackout.color = new Color(0, 0, 0, alpha);
            if (!paired || battle.Travelling || battle.Finished || shownRoom == 0)
            {
                scroll.gameObject.SetActive(false);
                return;
            }

            // 첫 입장과 이어하기, 다음 방 진입에 공통 적용
            if (announcedRoom != shownRoom)
            {
                announcedRoom = shownRoom;
                announcedAt = Time.time;
                // 보스 체력과 공격 예고 아래에 방 이름 표시
                scroll.rectTransform.anchoredPosition = new Vector2(0, battle.Boss ? scrollY - 142 : scrollY);
                destination.text = battle.Exploring ? "1-1   야시장" :
                    shownRoom == FestivalRoute.Shop2 ? "경유   상점 2" :
                    $"1-{battle.Number}   {FestivalRoute.Name(shownRoom)}";
                scroll.gameObject.SetActive(true);
            }
            if (!scroll.gameObject.activeSelf) return;

            // 양쪽 봉은 고정 폭을 유지하고 글씨는 두루마리가 펼쳐진 뒤 나타남
            float age = Time.time - announcedAt;
            if (age >= CloseAt + CloseSeconds)
            {
                scroll.gameObject.SetActive(false);
                return;
            }
            float spread = Mathf.SmoothStep(0, 1, age / UnrollSeconds);
            float fade = Mathf.SmoothStep(1, 0, (age - CloseAt) / CloseSeconds);
            float width = Mathf.Lerp(96, scrollWidth, spread);
            scroll.rectTransform.sizeDelta = new Vector2(2 * Mathf.Round(width / 2), scroll.rectTransform.sizeDelta.y);
            scroll.color = new Color(1, 1, 1, Mathf.Clamp01(age / .1f) * fade);
            inscription.alpha = Mathf.SmoothStep(0, 1, (age - .18f) / .16f) * fade;
        }


        // NightMarket 원본의 좌판을 발판 판정과 같은 32 PPU 위치에 배치
        private void Layout()
        {
            var tops = battle.Platforms;
            // F2 전투방에서 배경에 그려져 있지 않은 중앙 좌판도 실제 발판으로 표시
            bool addCenter = rooftops && !battle.Exploring;
            int count = tops.Length + (addCenter ? 1 : 0);
            if (count > 0 && !platform)
            {
                // 상판은 원래 도트 높이를 유지하고 기둥만 바닥까지 연장
                platform = Sprite.Create(market, new Rect(560, 124, 160, 11), new Vector2(.5f, 1), 32, 0, SpriteMeshType.FullRect);
                post = Sprite.Create(market, new Rect(566, 123, 9, 1), new Vector2(.5f, 1), 32, 0, SpriteMeshType.FullRect);
            }
            while (ledges.Count < count)
            {
                var ledge = new GameObject("Market stand").AddComponent<SpriteRenderer>();
                ledge.transform.SetParent(transform, false);
                ledge.sprite = platform;
                ledge.sortingOrder = -5;
                for (int side = -1; side <= 1; side += 2)
                {
                    var leg = new GameObject("Post").AddComponent<SpriteRenderer>();
                    leg.transform.SetParent(ledge.transform, false);
                    leg.transform.localPosition = new Vector3(side * 69.5f, -11, 0) / 32;
                    leg.sprite = post;
                    leg.flipX = side > 0;
                    leg.sortingOrder = -5;
                }
                ledges.Add(ledge);
            }
            for (int i = 0; i < ledges.Count; i++)
            {
                ledges[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                // 추가 좌판 뒤에 중앙 좌판을 배치
                var top = i < tops.Length ? tops[i] : Vector2.up * FestivalMotion.PlatformHeight;
                foreach (Transform leg in ledges[i].transform)
                    leg.localScale = new Vector3(1, top.y * 32 - 11, 1);
                ledges[i].transform.position = top - Vector2.up * (109f / 32);
            }
        }


        // 본부 캐릭터 애니메이션과 DashTrail.cs의 잔상 재생
        private void Pose(int i, FestivalMotion state, bool overlap)
        {
            // 잔상 시작점과 스프라이트 위치 갱신
            var actor = players[i];
            bool airborne = state.y > 0 && !state.onPlatform;
            bool dash = state.dashPhase >= 0;
            if (dash && poses[i] != "Dash")
                trails[i].Start(actor.sprite, actor.transform.position, state.facing, !airborne);
            actor.transform.position = new Vector3(Mathf.Round(state.x * 32), Mathf.Round(state.y * 32) - 109, 0) / 32;
            actor.flipX = state.facing < 0;
            actor.sortingOrder = i == selected ? 3 : 2;
            markers[i].localPosition = new Vector3(overlap ? (i == 0 ? -7 : 7) : 0, 63, 0) / 32;
            trails[i].Tick(Time.deltaTime, dash, actor.transform.position);

            // 달리기와 공중 동작 전환
            string pose = dash ? "Dash" : airborne ?
                (state.jumps == 2 && state.air < .25f ? "DoubleJump" : state.vy > 1.65f ? "Rise" : state.vy < -1.65f ? "Fall" : "Apex") :
                state.landing > 0 ? "Land" : state.running ? "Run" : i == 0 ? "GangrimIdle" : "IhyeonIdle";
            // 같은 동작의 불필요한 재시작 방지
            var animator = animators[i];
            animator.SetBool("Running", pose == "Run");
            animator.speed = dash ? 0 : 1;
            if (poses[i] != pose || dash) animator.Play("Base Layer." + pose, 0, Mathf.Max(0, state.dashPhase));
            poses[i] = pose;
        }


        // 귀문 목적지와 동료 대기, 저장 오류 안내
        private void OnGUI()
        {
#if UNITY_EDITOR
            // 방 선택 버튼은 화면 갱신 외의 마우스 이벤트도 수신
            if (choosingRoom)
            {
                DrawRoomSelector();
                return;
            }
#endif
            if (Event.current.type != EventType.Repaint || (!paired && !room)) return;
            if (paired && battle.Travelling) return;
            label ??= new GUIStyle { font = font, alignment = TextAnchor.MiddleCenter };
            // 다른 UI에 색상과 배율이 남지 않도록 원본 보관
            var previous = GUI.color;
            var matrix = GUI.matrix;
            float scale = lens.pixelWidth / 640f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(lens.pixelRect.x, Screen.height - lens.pixelRect.yMax), Quaternion.identity, Vector3.one * scale);
            if (!paired)
            {
                Fill(0, 0, 640, 360, new Color(.035f, .018f, .06f, .92f));
                if (room) Text(180, 15, $"방 코드   {room.Code}     ·     동료 대기 중", Color.white);
            }
            else if (battle.Finished)
            {
                Text(180, 20, battle.Failed ? "임무 실패   ·   저승 본부 귀환" : "전야제   ·   집행 완료", Gold);
            }
            else if (shownLeft != 0)
            {
                // 두 문의 목적지를 화면 밖에서도 같은 좌우 순서로 안내
                var positions = battle.GatePositions;
                float x = 320 + (positions.x - lens.transform.position.x) * 32;
                float y = 144;
                GateTitle(Mathf.Clamp(x, 65, shownRight != 0 ? 445 : 575), y, leftTitle, (battle.OpenGate & 1) != 0);
                if (shownRight != 0)
                {
                    float other = 320 + (positions.y - lens.transform.position.x) * 32;
                    GateTitle(Mathf.Clamp(other, 195, 575), y, rightTitle, (battle.OpenGate & 2) != 0);
                }
            }
            if (paired && !battle.Finished) BattleHints();
            if (room && room.SaveFailed && !battle.Travelling) Text(82, 13, "저장 실패 · 재시도 중", Color.white);
            GUI.matrix = matrix;
            GUI.color = previous;
        }


        // 청동 테두리 위의 목적지 표식
        private void GateTitle(float x, float y, string title, bool open)
        {
            // 열린 문은 미니맵과 같은 청록색으로 구분
            Color ink = open ? new Color(.54f, 1, .91f) : new Color(1, .84f, .51f);
            Fill(x - 60, y - 11, 120, 22, new Color(.075f, .034f, .09f, .94f));
            Fill(x - 60, y + 10, 120, 1, ink);
            GUI.color = Color.white;
            label.fontSize = 13;
            label.normal.textColor = ink;
            GUI.Label(new Rect(x - 60, y - 11, 120, 22), title, label);
        }


        // 동료 대기 배경
        private static void Fill(float x, float y, float w, float h, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        }


        // 화면 가운데 정렬 문구
        private void Text(float y, int size, string value, Color color)
        {
            GUI.color = Color.white;
            label.normal.textColor = color;
            label.fontSize = size;
            GUI.Label(new Rect(0, y - 40, 640, 80), value, label);
        }


        // 동적 글꼴 해제
        private void OnDestroy()
        {
            hud?.Release();
            foreach (var sprite in spellFrames)
                if (sprite) Destroy(sprite);
            if (platform) Destroy(platform);
            if (post) Destroy(post);
            if (font) Destroy(font);
        }
    }
}
