using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Baekgyurok.Playground
{
    // Each cutscene owns its own barrier. Old acknowledgements cannot advance a new scene.
    public sealed class StoryGate : NetworkBehaviour
    {
        [Networked] public PlayerRef Partner { get; set; }
        [Networked] public NetworkBool Playing { get; set; }
        bool prepared, announced, hostFinished, guestFinished, advancing;
        string destination;
        GUIStyle caption;

        internal bool CanPlay => Object && Object.IsValid && Playing;
        internal void Prepared(string path)
        {
            destination = path;
            prepared = true;
        }

        void Update()
        {
            var room = RoomSession.Current;
            if (!room) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) room.Leave();
            if (!prepared || !Object || !Object.IsValid || announced) return;
            announced = true;
            // 호스트와 참가자 모두 현세 씬을 보유해야 대련 뒤 같은 씬으로 이동할 수 있다.
            if (TrainingRoute.VillageIndex < 0)
            {
                room.EndPrologue(TrainingRoute.MissingVillage);
                return;
            }
            if (!HasStateAuthority) RPC_Ready(false);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        void RPC_Ready(NetworkBool finished, RpcInfo info = default)
        {
            if (info.Source == PlayerRef.None || info.Source == Runner.LocalPlayer) return;
            if (!Playing && !finished) Partner = info.Source;
            if (Playing && finished && info.Source == Partner) guestFinished = true;
        }

        internal void Finish()
        {
            if (!CanPlay) return;
            if (HasStateAuthority) hostFinished = true;
            else RPC_Ready(true);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || advancing || Partner == PlayerRef.None) return;
            if (!Runner.IsPlayerValid(Partner))
            {
                if (!Playing) { Partner = PlayerRef.None; return; }
                advancing = true;
                RoomSession.Current.EndPrologue();
                return;
            }
            if (!prepared) return;
            Playing = true;
            if (!hostFinished || !guestFinished) return;
            int index = SceneUtility.GetBuildIndexByScenePath(destination);
            advancing = true;
            if (destination == TrainingRoute.Yard) RoomSession.Current.StartYardLesson = true;
            if (index >= 0)
            {
                var op = Runner.LoadScene(SceneRef.FromIndex(index), LoadSceneMode.Single);
                if (!op.IsDone || op.Error == null) return;
            }
            if (RoomSession.Current)
                RoomSession.Current.EndPrologue("다음 장면을 불러올 수 없습니다.");
        }

        void OnGUI()
        {
            var room = RoomSession.Current;
            if (!room || CanPlay || Event.current.type != EventType.Repaint) return;
            if (caption == null)
                caption = new GUIStyle(GUI.skin.label) {
                    alignment = TextAnchor.MiddleCenter,
                    font = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR"},24)
                };
            int scale = Mathf.Max(1, Mathf.Min(Screen.width/640,Screen.height/360));
            caption.fontSize = 12*scale;
            var old = GUI.color;
            GUI.color = new Color(.08f,.04f,.09f,1);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color = new Color(1,.85f,.6f);
            GUI.Label(new Rect(0,Screen.height/2-50*scale,Screen.width,100*scale),
                $"방 코드   {room.Code}\n\n상대 사자를 기다리는 중입니다   ·   Esc 나가기",caption);
            GUI.color = old;
        }

        void OnDestroy()
        {
            if (caption != null && caption.font) Destroy(caption.font);
        }
    }
}
