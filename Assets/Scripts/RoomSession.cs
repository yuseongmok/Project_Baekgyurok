using System;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Baekgyurok.Combat;

namespace Baekgyurok
{
    public struct PlayerCommand : INetworkInput
    {
        public int Direction, Climb;
        public NetworkBool Talk, Cancel, PrimaryClick;
        public NetworkBool Jump, Hold, Dash, Attack, Drop, Reset, Skill, Spell, HoldingAttack;
        // 연무장 모형 전환 요청
        public NetworkBool ChangeModel, SkipLesson;
    }

    /// <summary>
    /// RoomMenu.cs의 방 연결과 HallNetwork.cs의 호스트 진행도 저장 수명 관리
    /// </summary>
    public sealed class RoomSession : MonoBehaviour
    {
        public static RoomSession Current { get; private set; }
        public static string Notice;
        public string Code { get; private set; }
        public bool Host { get; private set; }
        internal bool StartYardLesson { get; set; }

        internal async void EndPrologue(string message = "상대 사자가 퇴장하여 훈련이 중단되었습니다.")
        {
            await Awaitable.NextFrameAsync();
            if (!this || Current != this || leaving) return;
            Notice = message;
            Leave();
        }
        const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        NetworkRunner runner;
        bool connected, leaving;
        PlayerCommand pending;

        // 로컬 프로필과 전투 데이터 버전
        private byte[] registration;

        // 개인 프로필과 호스트 전용 진행도
        internal SaveFiles Files { get; private set; }
        internal CampaignSave Campaign { get; private set; }
        internal int Slot { get; private set; }

        // 변경 시에만 일정 간격으로 저장하고 실패하면 재시도
        const float SaveInterval = 5f;
        float nextSave;
        bool dirty;
        internal bool SaveFailed { get; private set; }


        // 호스트에서 확정한 변경만 다음 저장 대상으로 지정
        internal void MarkChanged()
        {
            if (Host && Campaign != null) dirty = true;
        }


        // 연결 성공 전이나 참가자 세션에서는 슬롯 쓰기 차단
        internal void Flush()
        {
            if (!connected || !Host || !dirty) return;
            nextSave = Time.unscaledTime + SaveInterval;
            try
            {
                // 저장 성공 시에만 변경 표시 제거
                Files.Save(Slot, Campaign);
                dirty = SaveFailed = false;
            }
            catch (Exception error)
            {
                // 반복 실패 시 로그 중복 방지
                if (!SaveFailed) Debug.LogException(error);
                SaveFailed = true;
            }
        }


        // 창 종료 전 마지막 확정 상태 저장
        void OnApplicationQuit() => Flush();


        // 연결 토큰을 본부와 동일한 영속 ID로 변환
        internal static string GuestId(byte[] token) => CombatRegistration.Id(token);


        // 호스트와 게스트의 수련을 동일한 등록 형식으로 복원
        internal TrainingLevels TrainingFor(PlayerRef player) =>
            CombatRegistration.Levels(player == runner.LocalPlayer ? registration : runner.GetPlayerConnectionToken(player));


        // 호스트와 같은 프로필이거나 ID가 없는 참가 요청 거절
        void CheckGuest(NetworkRunner source, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
            // 현재 방에서만 게스트 프로필 확인
            string id = GuestId(token);
            if (!Host || leaving || id == null || id == Files.Profile.Id ||
                !CombatRegistration.Compatible(registration, token)) request.Refuse();
            else request.Accept();
        }

        internal static string GenerateCode()
        {
            var chars = new char[6];
            do
            {
                for (int i = 0; i < chars.Length; i++)
                    chars[i] = Alphabet[UnityEngine.Random.Range(0, Alphabet.Length)];
            } while (!Array.Exists(chars, char.IsDigit) || !Array.Exists(chars, char.IsLetter));
            return new string(chars);
        }

        internal static bool Valid(string code)
        {
            if (code == null || code.Length != 6) return false;
            foreach (var c in code)
                if (Alphabet.IndexOf(c) < 0) return false;
            return true;
        }


        // 캠페인 선택 여부에 따라 호스트 또는 참가자로 연결
        internal static async Task<ShutdownReason> Connect(string code, SaveFiles files, int slot, CampaignSave campaign,
            bool training = false, bool resume = false)
        {
            // 참가자는 로컬 캠페인을 전달하지 않음
            bool host = campaign != null || training;
            var root = new GameObject("Room session");
            DontDestroyOnLoad(root);
            var session = root.AddComponent<RoomSession>();
            Current = session;
            session.Host = host;
            session.Code = code;
            session.Files = files;
            session.Slot = slot;
            session.Campaign = campaign;
            try
            {
                session.registration = CombatRegistration.Create(files.Profile);
                var peer = new GameObject("Fusion peer");
                DontDestroyOnLoad(peer);
                var events = peer.AddComponent<NetworkEvents>();
                events.OnInput ??= new NetworkEvents.InputEvent();
                events.OnShutdown ??= new NetworkEvents.ShutdownEvent();
                events.OnInput.AddListener(session.SendInput);
                events.OnShutdown.AddListener(session.Disconnected);
                if (host)
                {
                    events.OnConnectRequest ??= new NetworkEvents.ConnectRequestEvent();
                    events.OnConnectRequest.AddListener(session.CheckGuest);
                }
                var runner = session.runner = peer.AddComponent<NetworkRunner>();
                runner.ProvideInput = true;
                var settings = PhotonAppSettings.Global.AppSettings.GetCopy();
                // Photon room names are scoped to a region. Both peers must use the same one.
                settings.FixedRegion = "asia";
                var args = new StartGameArgs
                {
                    GameMode = host ? GameMode.Host : GameMode.Client,
                    SessionName = code,
                    ConnectionToken = host ? null : session.registration,
                    PlayerCount = 2,
                    IsVisible = false,
                    EnableClientSessionCreation = false,
                    CustomPhotonAppSettings = settings,
                    SceneManager = peer.AddComponent<NetworkSceneManagerDefault>()
                };
                if (host)
                {
                    var scenes = new NetworkSceneInfo();
                    // 새 게임은 징집부터, 기존 슬롯은 저장된 본부 또는 전야제 방부터 시작
                    string path = training ? "Assets/Scenes/BaekgyurokTraining.unity" :
                        !resume ? "Assets/Scenes/BaekgyurokConscription.unity" :
                        campaign.region == 1 && campaign.stage > 0 ? Playground.TrainingRoute.Festival :
                        Playground.TrainingRoute.Hall;
                    scenes.AddSceneRef(SceneRef.FromIndex(SceneUtility.GetBuildIndexByScenePath(path)), LoadSceneMode.Single);
                    args.Scene = scenes;
                }
                var result = await runner.StartGame(args);
                if (result.Ok && runner && runner.IsRunning)
                {
                    session.connected = true;
                    session.MarkChanged();
                    session.Flush();
                    return ShutdownReason.Ok;
                }
                await session.Close();
                return result.Ok ? ShutdownReason.Error : result.ShutdownReason;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                await session.Close();
                return ShutdownReason.Error;
            }
        }

        void Update()
        {
            if (!connected || leaving) return;
            if (dirty && Time.unscaledTime >= nextSave) Flush();
            var keys = Keyboard.current;
            if (keys == null) { pending = default; return; }
            pending.Direction = (keys.rightArrowKey.isPressed ? 1 : 0) - (keys.leftArrowKey.isPressed ? 1 : 0);
            pending.Hold = keys.spaceKey.isPressed;
            pending.HoldingAttack = keys.aKey.isPressed;
            if (keys.dKey.wasPressedThisFrame) pending.Spell = true;
            if (Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame) pending.PrimaryClick=true;
            pending.SkipLesson = Host && keys.backspaceKey.isPressed;
            if (keys.spaceKey.wasPressedThisFrame) pending.Jump = true;
            if (keys.shiftKey.wasPressedThisFrame) pending.Dash = true;
            if (keys.aKey.wasPressedThisFrame) pending.Attack = true;
            if (keys.sKey.wasPressedThisFrame) pending.Skill = true;
            if (keys.bKey.wasPressedThisFrame) pending.Drop = true;
            if (Host && keys.rKey.wasPressedThisFrame) pending.Reset = true;
            if (Host && keys.mKey.wasPressedThisFrame) pending.ChangeModel = true;
            pending.Climb = (keys.upArrowKey.isPressed ? 1 : 0) - (keys.downArrowKey.isPressed ? 1 : 0);
            if (keys.fKey.wasPressedThisFrame) pending.Talk = true;
            if (keys.escapeKey.wasPressedThisFrame) pending.Cancel = true;
        }

        void SendInput(NetworkRunner source, NetworkInput input)
        {
            input.Set(pending);
            pending.PrimaryClick=false;
            pending.ChangeModel = false;
            pending.Talk = pending.Cancel = false;
            pending.Jump = pending.Dash = pending.Attack = pending.Skill = pending.Spell = pending.Drop = pending.Reset = false;
        }

        async void Disconnected(NetworkRunner source, ShutdownReason reason)
        {
            if (!connected || leaving || !Application.isPlaying) return;
            leaving = true;
            // The host's goodbye and the Photon room closure can arrive in either order.
            var info = source.DisconnectInfo;
            bool hostLeft = !Host && (
                info?.NetDisconnectReason == Fusion.Sockets.NetDisconnectReason.ByRemote ||
                info?.PluginDisconnectReason == Fusion.Protocol.DisconnectReason.ServerHasDisconnected ||
                reason == ShutdownReason.HostMigration || reason == ShutdownReason.GameClosed);
            Notice = hostLeft ? "호스트가 방을 나갔습니다." : "방 연결이 종료되었습니다.";
            Flush();
            if (SaveFailed) Notice = "진행도 저장 실패 · 마지막 저장 시점을 확인하세요.";

            // Let Fusion finish its shutdown callback before loading the menu, even when paused.
            await Awaitable.NextFrameAsync();
            if (!this || !Application.isPlaying || Current != this) return;
            DisposeSession();
            SceneManager.LoadScene("MainMenu");
        }


        // 수동 퇴장 직전 저장 재시도, 실패 시 명시적으로 선택한 경우에만 미저장 퇴장
        public async void Leave(bool discardUnsaved = false)
        {
            if (!connected || leaving) return;
            Flush();
            if (SaveFailed && !discardUnsaved) return;
            if (SaveFailed) Notice = "저장하지 못한 변경 사항은 반영되지 않았습니다.";
            leaving = true;
            await Close();
            SceneManager.LoadScene("MainMenu");
        }

        async Task Close()
        {
            if (runner && !runner.IsShutdown) await runner.Shutdown();
            if (runner) Destroy(runner.gameObject);
            DisposeSession();
        }

        void DisposeSession()
        {
            Current = null;
            Destroy(gameObject);
        }
    }
}
