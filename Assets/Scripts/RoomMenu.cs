using System;
using System.IO;
using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Baekgyurok
{
    /// <summary>
    /// MainMenu에서 SaveFiles.cs의 슬롯을 선택하고 RoomSession.cs에 방 생성 또는 참가 요청 전달
    /// </summary>
    public sealed class RoomMenu : MonoBehaviour
    {
        // 씬에 연결한 메뉴 및 안내

        // 기본 메뉴와 슬롯 선택
        [SerializeField] Button newGame, loadGame, exit, invitation, back;
        [SerializeField] Button[] slots;

        // 방 생성 및 참가
        [SerializeField] InputField code;
        [SerializeField] Button create, join;
        [SerializeField] Text heading, detail, status;

        // 하위 화면의 안내 문구 뒤에만 표시하는 배경
        [SerializeField] Image subMenuPanel;

        // 화면 전환 상태
        enum Page { Home, Slots, Create, Join, Delete }
        Page page;
        bool starting, fresh;
        int selected;
        Font font;

        // 슬롯별 삭제 요청과 최종 확인 버튼
        readonly Button[] removeButtons = new Button[SaveFiles.SlotCount];
        Button delete;

        // 불러오기 숨김 전의 홈 버튼 배치
        Vector2 newGamePosition, statusPosition;

        // 방 생성과 참가 등 다른 하위 화면에서 복원할 패널 크기
        Vector2 panelSize;

        // 에디터와 빌드 각각의 홈 목록과 실제 저장 위치 일치
#if UNITY_EDITOR
        const string Folder = "SaveData_Editor";
#else
        const string Folder = "SaveData";
#endif
        string SaveDirectory => Path.Combine(Application.persistentDataPath, Folder);

        // 로컬 프로필과 화면에 표시한 슬롯 정보
        SaveFiles files;
        readonly CampaignSave[] saves = new CampaignSave[SaveFiles.SlotCount];


        // 한글 폰트와 메뉴 입력 연결
        void Awake()
        {
            // 홈에 돌아올 때마다 기준 위치에서 재배치
            newGamePosition = ((RectTransform)newGame.transform).anchoredPosition;
            statusPosition = status.rectTransform.anchoredPosition;
            panelSize = subMenuPanel.rectTransform.sizeDelta;

            // 기존 하위 메뉴 버튼의 크기와 전환 효과 재사용
            delete = Instantiate(back, back.transform.parent);
            delete.name = "영구 삭제";
            // 행 오른쪽의 삭제 위치를 연속 클릭해도 최종 확인이 눌리지 않도록 폭 제한
            ((RectTransform)delete.transform).anchoredPosition = new Vector2(0, -30);
            ((RectTransform)delete.transform).sizeDelta = new Vector2(280, 46);
            delete.GetComponentInChildren<Text>(true).rectTransform.sizeDelta = new Vector2(270, 44);
            delete.GetComponentInChildren<Text>(true).text = "영구 삭제";
            delete.GetComponentInChildren<Text>(true).color = new Color32(255, 161, 146, 255);
            delete.onClick.AddListener(DeleteSelected);

            // OS별 한글 폰트 선택
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 32);
            if (font)
                foreach (var label in GetComponentsInChildren<Text>(true)) label.font = font;

            // 초대 코드 정규화
            code.onValidateInput = (_, _, c) =>
            {
                c = char.ToUpperInvariant(c);
                return (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') ? c : '\0';
            };

            // 홈과 하위 화면 연결
            newGame.onClick.AddListener(() => OpenSlots(true));
            loadGame.onClick.AddListener(() => OpenSlots(false));
            invitation.onClick.AddListener(() => Show(Page.Join, "동료의 방 코드 6자리를 입력하세요."));
            exit.onClick.AddListener(Quit);
            back.onClick.AddListener(Back);
            create.onClick.AddListener(() => StartRoom(true));
            join.onClick.AddListener(() => StartRoom(false));
            for (int i = 0; i < slots.Length; i++)
            {
                // 각 버튼의 고정 슬롯 인덱스
                int index = i;
                BuildSlotRow(index);
                slots[i].onClick.AddListener(() => SelectSlot(index));
            }

            // 직전 연결 종료 사유는 한 번만 표시
            Show(Page.Home, RoomSession.Notice);
            RoomSession.Notice = null;
        }


        // 메인 버튼과 동일한 슬롯 너비 유지, 오른쪽에 삭제 버튼 배치
        void BuildSlotRow(int index)
        {
            // 기존 슬롯의 세로 배치와 높이 유지
            var row = (RectTransform)slots[index].transform;
            var summary = slots[index].GetComponentInChildren<Text>(true);
            summary.rectTransform.sizeDelta = new Vector2(325, row.sizeDelta.y - 2);
            summary.resizeTextForBestFit = true;
            summary.resizeTextMinSize = 12;
            summary.resizeTextMaxSize = 15;

            // 슬롯 선택과 별개로 바로 삭제 확인 화면을 여는 버튼
            var button = removeButtons[index] = Instantiate(delete, row.parent);
            button.name = $"슬롯 {index + 1:00} 삭제";
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(211.65f, row.anchoredPosition.y);
            rect.sizeDelta = new Vector2(58, row.sizeDelta.y);
            var label = button.GetComponentInChildren<Text>(true);
            label.rectTransform.sizeDelta = rect.sizeDelta;
            label.fontSize = 15;
            label.text = "삭제";
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => ConfirmDelete(index));
        }


        // 하위 화면에서 이전 단계로 복귀
        void Update()
        {
            // 캠페인 슬롯과 독립된 연무장 방 개설
            if (page == Page.Home && Keyboard.current?.f8Key.wasPressedThisFrame == true)
                StartRoom(true, true);

            if (page != Page.Home && Keyboard.current?.escapeKey.wasPressedThisFrame == true) Back();
        }


        // 동적 폰트 해제
        void OnDestroy()
        {
            if (font) Destroy(font);
        }


        // 빌드에서는 프로세스 종료, 에디터에서는 재생 종료
        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }


        // 연결 중 중복 이동 차단
        void Back()
        {
            if (starting) return;
            if (page == Page.Delete || page == Page.Create) OpenSlots(fresh);
            else Show(Page.Home, "");
        }


        // 슬롯 세 줄과 돌아가기를 메인 메뉴의 네 줄에 맞춰 배치
        void LayoutPanel(Page next)
        {
            // 슬롯 선택과 방 생성은 동일한 버튼 및 글자 크기 적용
            bool choosingSlot = next == Page.Slots;
            bool compact = choosingSlot || next == Page.Create;

            // 방 생성 창은 기존 중앙 배치 유지
            var panel = subMenuPanel.rectTransform;
            var first = (RectTransform)newGame.transform;
            panel.anchorMin = panel.anchorMax = choosingSlot ? first.anchorMin : Vector2.one * .5f;
            panel.sizeDelta = next switch
            {
                Page.Slots => new Vector2(507, 432),
                Page.Create => new Vector2(451, 432),
                _ => panelSize
            };

            // 저장 기록이 없어서 새 게임이 이동했어도 원래 첫 줄을 기준으로 정렬
            var row = (RectTransform)slots[0].transform;
            panel.anchoredPosition = choosingSlot
                ? newGamePosition - row.anchoredPosition
                : Vector2.zero;

            // 여러 화면에서 공유하는 버튼과 문구만 화면별 실제 치수 적용
            var backRect = (RectTransform)back.transform;
            backRect.anchoredPosition = Vector2.down * (compact ? 114.75f : 135);
            backRect.sizeDelta = compact ? new Vector2(349, 39) : new Vector2(410, 46);
            var backLabel = back.GetComponentInChildren<Text>(true);
            backLabel.rectTransform.sizeDelta = compact ? new Vector2(340, 37) : new Vector2(400, 44);
            backLabel.fontSize = compact ? 15 : 18;
            heading.rectTransform.anchoredPosition = Vector2.up * (compact ? 148.75f : 175);
            heading.rectTransform.sizeDelta = compact ? new Vector2(418, 65) : new Vector2(492, 77);
            heading.fontSize = compact ? 41 : 48;
            detail.rectTransform.sizeDelta = compact ? new Vector2(418, 32) : new Vector2(492, 38);
            detail.rectTransform.anchoredPosition = Vector2.up * (compact ? 46.75f : 55);
            detail.fontSize = compact ? 20 : 24;
            status.fontSize = compact ? 14 : 17;
            status.rectTransform.sizeDelta = compact ? new Vector2(423, 53) : new Vector2(498, 62);
        }


        // 화면마다 유효한 입력만 노출
        void Show(Page next, string message)
        {
            // 홈과 슬롯 선택
            page = next;
            LayoutPanel(next);
            subMenuPanel.enabled = next != Page.Home;
            heading.gameObject.SetActive(next != Page.Home);
            newGame.gameObject.SetActive(next == Page.Home);

            // 하단 버튼과 겹치지 않도록 홈 안내만 위로 이동
            status.rectTransform.anchoredPosition = next switch
            {
                Page.Home => Vector2.up * 84,
                Page.Slots or Page.Create => Vector2.down * 171.7f,
                _ => statusPosition
            };

            // 저장 데이터가 없으면 새 게임을 한 칸 내려 하단 여백 유지
            bool hasSlots = next == Page.Home && SaveFiles.HasSlots(SaveDirectory);
            loadGame.gameObject.SetActive(hasSlots);
            if (next == Page.Home)
            {
                ((RectTransform)newGame.transform).anchoredPosition = hasSlots
                    ? newGamePosition : ((RectTransform)loadGame.transform).anchoredPosition;
            }
            exit.gameObject.SetActive(next == Page.Home);
            invitation.gameObject.SetActive(next == Page.Home);
            foreach (var slot in slots) slot.gameObject.SetActive(next == Page.Slots);
            foreach (var button in removeButtons) button.gameObject.SetActive(false);

            // 멀티플레이 하위 화면
            back.gameObject.SetActive(next != Page.Home);
            detail.gameObject.SetActive(next == Page.Create || next == Page.Delete);
            create.gameObject.SetActive(next == Page.Create);
            delete.gameObject.SetActive(next == Page.Delete);
            code.gameObject.SetActive(next == Page.Join);
            join.gameObject.SetActive(next == Page.Join);
            heading.text = next switch
            {
                Page.Home => "",
                Page.Slots => fresh ? "새 게임" : "불러오기",
                Page.Create => $"슬롯  {selected:00}",
                Page.Delete => $"슬롯 {selected:00} 삭제",
                _ => "방 참가"
            };
            status.text = next == Page.Home && string.IsNullOrEmpty(message) ? "F8  온라인 연무장 열기" : message;
            if (next == Page.Join) code.ActivateInputField();
        }


        // 첫 이용 시 개인 프로필 열기
        bool OpenProfile()
        {
            try
            {
                // 홈 화면에서 확인한 경로의 개인 프로필 사용
                files ??= new SaveFiles(SaveDirectory);
                return true;
            }
            catch (Exception error)
            {
                // 손상된 개인 파일은 덮어쓰지 않고 연결 중단
                Debug.LogException(error);
                status.text = error is InvalidDataException ? error.Message : "개인 기록을 열 수 없습니다.";
                return false;
            }
        }


        // 새 게임과 불러오기에서 동일한 슬롯 목록 및 백업 여부 표시
        void OpenSlots(bool startNew)
        {
            // 개인 기록이 없는 경우에만 새 프로필 생성
            if (!OpenProfile()) return;
            fresh = startNew;
            Show(Page.Slots, fresh ? "저장할 슬롯을 선택하세요. 개인 성장은 유지됩니다." : "이어서 진행할 슬롯을 선택하세요.");

            // 손상된 슬롯이 다른 슬롯의 사용을 막지 않도록 개별 조회
            for (int i = 0; i < slots.Length; i++)
            {
                // 표시용 슬롯 번호
                int number = i + 1;
                string summary;
                try
                {
                    // 빈 슬롯은 불러오기 금지
                    var save = saves[i] = files.Load(number, out bool recovered);
                    removeButtons[i].gameObject.SetActive(save != null);
                    slots[i].interactable = fresh || save != null;
                    summary = save == null ? "빈 슬롯" : (recovered ? "백업 · " : "") + Describe(save);
                }
                catch (Exception error)
                {
                    // 인식할 수 없는 파일은 원본 보호
                    Debug.LogWarning(error.Message);
                    saves[i] = null;
                    removeButtons[i].gameObject.SetActive(true);
                    slots[i].interactable = false;
                    summary = "저장 파일 읽기 실패";
                }

                // 불러올 수 없는 슬롯은 글자도 흐리게 표시
                var label = slots[i].GetComponentInChildren<Text>();
                label.text = $"슬롯 {number:00}     {summary}";
                label.color = slots[i].interactable ? heading.color : new Color32(168, 162, 183, 255);

            }
        }


        // 저장 위치와 최종 기록 날짜 표시
        static string Describe(CampaignSave save)
        {
            // 본부와 진행 중인 지역 구분
            string location = save.region == 1 && save.festival.current == Playground.FestivalRoute.Shop2
                ? $"1지역 {save.stage}방 후 상점 2" : save.region > 0 ? $"{save.region}지역 {save.stage}방" :
                save.current.cleared == 0 ? "저승 본부" : $"{save.current.cleared}지역 완료";
            return $"{location}    {new DateTime(save.utcTicks, DateTimeKind.Utc).ToLocalTime():yy.MM.dd HH:mm}";
        }


        // 기존 데이터가 있으면 덮어쓰기 여부를 방 생성 직전에 명시
        void SelectSlot(int index)
        {
            // 아직 디스크의 슬롯은 변경하지 않음
            selected = index + 1;
            var save = saves[index];
            bool replace = fresh && save != null;
            Show(Page.Create, replace ? "기존 진행도가 교체됩니다. 개인 성장은 유지됩니다." : "방을 만든 뒤 동료에게 코드를 알려주세요.");
            detail.text = save == null ? "새로운 이야기" : Describe(save);
            create.GetComponentInChildren<Text>().text = replace ? "덮어쓰고 방 생성" : "방 생성";
        }


        // 행의 삭제 버튼을 누르면 해당 슬롯 정보와 삭제 범위 표시
        void ConfirmDelete(int index)
        {
            if (page != Page.Slots || !removeButtons[index].gameObject.activeSelf) return;
            selected = index + 1;
            Show(Page.Delete, "진행도와 백업을 삭제하면 복구할 수 없습니다.\n개인 공적과 영구 성장은 유지됩니다.");
            detail.text = saves[index] == null ? "저장 파일을 읽을 수 없습니다." : Describe(saves[index]);
        }


        // 최종 확인 후 목록 갱신
        void DeleteSelected()
        {
            if (starting || RoomSession.Current) return;
            if (page != Page.Delete) return;

            // 실패한 슬롯은 삭제 완료로 표시하지 않음
            try
            {
                files.DeleteSlot(selected);
            }
            catch (Exception error)
            {
                Debug.LogWarning(error.Message);
                status.text = "삭제하지 못했습니다. 파일 접근 권한을 확인하세요.";
                return;
            }

            // 마지막 기록 삭제 후 빈 불러오기 화면에 머무르지 않도록 홈으로 복귀
            if (!fresh && !SaveFiles.HasSlots(SaveDirectory)) Show(Page.Home, "");
            else OpenSlots(fresh);
            status.text = $"슬롯 {selected:00}의 진행도를 삭제했습니다.";
        }


        // 슬롯을 소유하는 호스트와 개인 프로필만 사용하는 참가자 분리
        async void StartRoom(bool host, bool training = false)
        {
            // 코드 검증 및 중복 연결 방지
            if (starting || RoomSession.Current) return;
            if (!host && !RoomSession.Valid(code.text))
            {
                status.text = "영문과 숫자로 된 6자리 코드를 입력하세요.";
                code.ActivateInputField();
                return;
            }
            if (!OpenProfile()) return;

            // 방 생성 실패 시 교체 예정이던 슬롯 유지
            starting = true;
            create.interactable = join.interactable = code.interactable = back.interactable = false;
            status.text = host ? "방을 만드는 중입니다…" : "방을 찾는 중입니다…";
            CampaignSave campaign = host && !training ? (fresh ? CampaignSave.New(files.Profile.Id) : saves[selected - 1]) : null;
            ShutdownReason reason = ShutdownReason.Error;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                // 방 코드 충돌만 자동 재시도
                reason = await RoomSession.Connect(host ? RoomSession.GenerateCode() : code.text, files,
                    host && !training ? selected : 0, campaign, training, host && !fresh);
                if (!this || reason == ShutdownReason.Ok) return;
                if (!host || reason != ShutdownReason.GameIdAlreadyExists) break;
            }

            // 실패 시 같은 화면에서 수정 및 재시도 허용
            status.text = reason switch
            {
                ShutdownReason.GameNotFound => "방을 찾지 못했습니다. 코드를 확인하세요.",
                ShutdownReason.GameIsFull => "이미 두 명이 참가한 방입니다.",
                ShutdownReason.GameClosed => "닫힌 방입니다.",
                ShutdownReason.ConnectionRefused => "프로필 중복, 전투 데이터 불일치 또는 참가 거절입니다.",
                _ => $"연결 실패 ({reason})"
            };
            starting = false;
            create.interactable = join.interactable = code.interactable = back.interactable = true;
        }
    }
}
