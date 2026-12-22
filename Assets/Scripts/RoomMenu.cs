using Fusion;
using UnityEngine;
using UnityEngine.UI;

namespace Baekgyurok
{
    public sealed class RoomMenu : MonoBehaviour
    {
        public InputField code;
        public Button create, join;
        public Text status;
        Font font;

        void Awake()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 32);
            if (font)
                foreach (var label in GetComponentsInChildren<Text>(true)) label.font = font;
            code.onValidateInput = (_, _, c) =>
            {
                c = char.ToUpperInvariant(c);
                return (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') ? c : '\0';
            };
            create.onClick.AddListener(() => StartRoom(true));
            join.onClick.AddListener(() => StartRoom(false));
            if (!string.IsNullOrEmpty(RoomSession.Notice)) status.text = RoomSession.Notice;
            RoomSession.Notice = null;
        }

        void OnDestroy()
        {
            if (font) Destroy(font);
        }

        async void StartRoom(bool host)
        {
            if (!create.interactable || RoomSession.Current) return;
            if (!host && !RoomSession.Valid(code.text))
            {
                status.text = "영문과 숫자로 된 6자리 코드를 입력하세요.";
                code.ActivateInputField();
                return;
            }
            create.interactable = join.interactable = code.interactable = false;
            status.text = host ? "방을 만드는 중입니다…" : "방을 찾는 중입니다…";
            ShutdownReason reason = ShutdownReason.Error;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                reason = await RoomSession.Connect(host, host ? RoomSession.GenerateCode() : code.text);
                if (!this || reason == ShutdownReason.Ok) return;
                if (!host || reason != ShutdownReason.GameIdAlreadyExists) break;
            }
            status.text = reason switch
            {
                ShutdownReason.GameNotFound => "방을 찾지 못했습니다. 코드를 확인하세요.",
                ShutdownReason.GameIsFull => "이미 두 명이 참가한 방입니다.",
                ShutdownReason.GameClosed => "닫힌 방입니다.",
                _ => $"연결 실패 ({reason})"
            };
            create.interactable = join.interactable = code.interactable = true;
        }
    }
}
