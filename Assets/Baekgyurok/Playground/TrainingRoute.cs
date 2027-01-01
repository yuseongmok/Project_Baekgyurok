using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Baekgyurok.Playground
{
    // Only the local player or the scene authority initiates a trip. Clients
    // follow Fusion's loaded scene and receive the spawn state from the host.
    internal static class TrainingRoute
    {
        internal const string Yard = "Assets/Scenes/BaekgyurokNightYard.unity";
        internal const string Hall = "Assets/Scenes/BaekgyurokNightHall.unity";
        internal const string Festival = "Assets/Scenes/BaekgyurokFestival.unity";
        internal enum Arrival { Direct, Story, Practice, Returning }
        static Arrival next;
        static int crates, slot;
        static RoomSession owner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            next = Arrival.Direct;
            crates = slot = 0;
            owner = null;
        }

        internal static void BeginStory()
        {
            Reset();
            next = Arrival.Story;
            slot = 1;
        }

        internal static Arrival Arrive(bool atHall, out int selected, out int broken)
        {
            if (!ReferenceEquals(owner, RoomSession.Current)) Reset();
            var arrival = next;
            next = Arrival.Direct;
            if (atHall != (arrival == Arrival.Returning)) arrival = Arrival.Direct;
            selected = arrival == Arrival.Direct ? 0 : slot;
            broken = arrival == Arrival.Returning ? crates : 0;
            if (atHall || arrival == Arrival.Direct) Reset();
            return arrival;
        }

        const string Village = "Assets/Scenes/BaekgyurokMortalVillage.unity";
        internal static int VillageIndex => SceneUtility.GetBuildIndexByScenePath(Village);
        internal const string MissingVillage = "현세 마을 씬이 빌드 목록에 없습니다. 최신 빌드로 업데이트해 주세요.";

        internal static bool EnterVillage(NetworkRunner runner)
            => EnterStoryScene(runner,VillageIndex,Village,MissingVillage,"현세 마을");

        internal static bool EnterCourt(NetworkRunner runner)
        {
            const string path="Assets/Scenes/BaekgyurokYamaCourt.unity";
            return EnterStoryScene(runner,SceneUtility.GetBuildIndexByScenePath(path),path,
                "염라대왕 대좌 씬이 빌드 목록에 없습니다.","염라대왕 대좌");
        }

        static bool EnterStoryScene(NetworkRunner runner,int index,string path,string missing,string name)
        {
            if (index < 0)
            {
                Debug.LogError(missing + " " + path);
                if (RoomSession.Current) RoomSession.Current.EndPrologue(missing);
                return true;
            }
            if (!runner) return SceneManager.LoadSceneAsync(index) != null;
            if (!runner.IsSceneAuthority || runner.SceneManager.IsBusy) return false;
            var load = runner.LoadScene(SceneRef.FromIndex(index), LoadSceneMode.Single);
            load.AddOnCompleted(op =>
            {
                if (op.Error == null) return;
                Debug.LogException(op.Error);
                if (runner && RoomSession.Current)
                    RoomSession.Current.EndPrologue(name+" 로딩에 실패했습니다. 두 플레이어의 빌드를 확인해 주세요.");
            });
            return true;
        }

        // 출격 종료 후 연무장 복귀 표시 없이 본부 씬으로 이동
        internal static bool ReturnFromFestival(NetworkRunner runner) =>
            EnterStoryScene(runner, SceneUtility.GetBuildIndexByScenePath(Hall), Hall,
                "저승 본부 씬이 빌드 목록에 없습니다.", "저승 본부");


        internal static bool EnterFestival(NetworkRunner runner)
        {
            if (RoomSession.Current && (!runner || !runner.IsRunning)) return false;
            int index = SceneUtility.GetBuildIndexByScenePath(Festival);
            if (index < 0) return false;
            if (!runner) return SceneManager.LoadSceneAsync(index) != null;
            if (!runner.IsSceneAuthority || runner.SceneManager.IsBusy) return false;
            var load = runner.LoadScene(SceneRef.FromIndex(index), LoadSceneMode.Single);
            return !load.IsDone || load.Error == null;
        }

        internal static bool Travel(bool toHall, int selected, NetworkRunner runner, int broken = 0)
        {
            if (next != Arrival.Direct) return false;
            if (RoomSession.Current && (!runner || !runner.IsRunning || !runner.IsSceneAuthority ||
                runner.SceneManager.IsBusy)) return false;
            string path = toHall ? Hall : Yard;
            int index = SceneUtility.GetBuildIndexByScenePath(path);
            if (index < 0)
            {
                Debug.LogError("Missing scene in build settings: " + path);
                return false;
            }
            owner = RoomSession.Current;
            slot = selected;
            if (!toHall) crates = broken;
            next = toHall ? Arrival.Returning : Arrival.Practice;
            try
            {
                if (runner)
                {
                    var op = runner.LoadScene(SceneRef.FromIndex(index), LoadSceneMode.Single);
                    if (op.IsDone && op.Error != null) throw op.Error;
                }
                else if (SceneManager.LoadSceneAsync(index, LoadSceneMode.Single) == null)
                    throw new System.InvalidOperationException(path);
                return true;
            }
            catch (System.Exception error)
            {
                next = Arrival.Direct;
                Debug.LogException(error);
                return false;
            }
        }
    }
}
