using System;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Baekgyurok
{
    public struct PlayerCommand : INetworkInput
    {
        public int Direction, Climb;
        public NetworkBool Talk, Cancel;
        public NetworkBool Jump, Hold, Dash, Attack, Drop, Reset, Skill;
    }

    public sealed class RoomSession : MonoBehaviour
    {
        public static RoomSession Current { get; private set; }
        public static string Notice;
        public string Code { get; private set; }
        public bool Host { get; private set; }
        const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        NetworkRunner runner;
        bool connected, leaving;
        PlayerCommand pending;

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

        public static async Task<ShutdownReason> Connect(bool host, string code)
        {
            var root = new GameObject("Room session");
            DontDestroyOnLoad(root);
            var session = root.AddComponent<RoomSession>();
            Current = session;
            session.Host = host;
            session.Code = code;
            try
            {
                var peer = new GameObject("Fusion peer");
                DontDestroyOnLoad(peer);
                var events = peer.AddComponent<NetworkEvents>();
                events.OnInput ??= new NetworkEvents.InputEvent();
                events.OnShutdown ??= new NetworkEvents.ShutdownEvent();
                events.OnInput.AddListener(session.SendInput);
                events.OnShutdown.AddListener(session.Disconnected);
                var runner = session.runner = peer.AddComponent<NetworkRunner>();
                runner.ProvideInput = true;
                var settings = PhotonAppSettings.Global.AppSettings.GetCopy();
                // Photon room names are scoped to a region. Both peers must use the same one.
                settings.FixedRegion = "asia";
                var args = new StartGameArgs
                {
                    GameMode = host ? GameMode.Host : GameMode.Client,
                    SessionName = code,
                    PlayerCount = 2,
                    IsVisible = false,
                    EnableClientSessionCreation = false,
                    CustomPhotonAppSettings = settings,
                    SceneManager = peer.AddComponent<NetworkSceneManagerDefault>()
                };
                if (host)
                {
                    var scenes = new NetworkSceneInfo();
                    scenes.AddSceneRef(SceneRef.FromIndex(SceneUtility.GetBuildIndexByScenePath(
                        "Assets/Scenes/BaekgyurokNightHall.unity")), LoadSceneMode.Single);
                    args.Scene = scenes;
                }
                var result = await runner.StartGame(args);
                if (result.Ok && runner && runner.IsRunning)
                {
                    session.connected = true;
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
            var keys = Keyboard.current;
            if (keys == null) { pending = default; return; }
            pending.Direction = (keys.rightArrowKey.isPressed ? 1 : 0) - (keys.leftArrowKey.isPressed ? 1 : 0);
            pending.Hold = keys.spaceKey.isPressed;
            if (keys.spaceKey.wasPressedThisFrame) pending.Jump = true;
            if (keys.shiftKey.wasPressedThisFrame) pending.Dash = true;
            if (keys.aKey.wasPressedThisFrame) pending.Attack = true;
            if (keys.sKey.wasPressedThisFrame) pending.Skill = true;
            if (keys.bKey.wasPressedThisFrame) pending.Drop = true;
            if (Host && keys.rKey.wasPressedThisFrame) pending.Reset = true;
            pending.Climb = (keys.upArrowKey.isPressed ? 1 : 0) - (keys.downArrowKey.isPressed ? 1 : 0);
            if (keys.fKey.wasPressedThisFrame) pending.Talk = true;
            if (keys.escapeKey.wasPressedThisFrame) pending.Cancel = true;
        }

        void SendInput(NetworkRunner source, NetworkInput input)
        {
            input.Set(pending);
            pending.Talk = pending.Cancel = false;
            pending.Jump = pending.Dash = pending.Attack = pending.Skill = pending.Drop = pending.Reset = false;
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

            // Let Fusion finish its shutdown callback before loading the menu, even when paused.
            await Awaitable.NextFrameAsync();
            if (!this || !Application.isPlaying || Current != this) return;
            DisposeSession();
            SceneManager.LoadScene("MainMenu");
        }

        public async void Leave()
        {
            if (!connected || leaving) return;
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
