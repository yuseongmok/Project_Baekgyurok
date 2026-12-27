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
        const string Hall = "Assets/Scenes/BaekgyurokNightHall.unity";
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

        internal static bool EnterVillage(NetworkRunner runner)
        {
            int index = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/BaekgyurokMortalVillage.unity");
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
