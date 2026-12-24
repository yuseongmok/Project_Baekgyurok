using Fusion;
using UnityEngine;
using Walker = Baekgyurok.Playground.HeadquartersHall.Walker;

namespace Baekgyurok.Playground
{
    [RequireComponent(typeof(HeadquartersHall), typeof(NetworkObject))]
    public sealed class HallNetwork : NetworkBehaviour
    {
        [Networked] public Walker Gangrim { get; set; }
        [Networked] public Walker Ihyeon { get; set; }
        [Networked] public PlayerRef Guest { get; set; }
        [Networked] public int DestroyedCrates { get; set; }
        HeadquartersHall hall;
        PlayerRef displayedGuest;

        public override void Spawned()
        {
            hall = GetComponent<HeadquartersHall>();
            if (HasStateAuthority)
            {
                Gangrim = HeadquartersHall.Initial(0);
                Ihyeon = HeadquartersHall.Initial(1);
            }
            else Runner.SetIsSimulated(Object, true);
        }

        public override void FixedUpdateNetwork()
        {
            if (HasStateAuthority)
            {
                var other = PlayerRef.None;
                foreach (var player in Runner.ActivePlayers)
                    if (player != Runner.LocalPlayer) other = player;
                if (Guest != other)
                {
                    Guest = other;
                    Ihyeon = HeadquartersHall.Initial(1);
                }
                Runner.TryGetInputForPlayer(Runner.LocalPlayer, out PlayerCommand host);
                Gangrim = Simulate(0, Gangrim, host);
            }
            // Only predict our own slot. The host commits shared crate hits.
            if (Guest != PlayerRef.None && (HasStateAuthority || Guest == Runner.LocalPlayer))
            {
                Runner.TryGetInputForPlayer(Guest, out PlayerCommand guest);
                Ihyeon = Simulate(1, Ihyeon, guest);
            }
        }

        Walker Simulate(int index, Walker state, PlayerCommand input)
        {
            var result = hall.AdvancePlayer(index, state, input, Runner.DeltaTime, DestroyedCrates, out int crates);
            if (HasStateAuthority) DestroyedCrates = crates;
            return result;
        }

        public override void Render()
        {
            hall.ShowSession(Gangrim, Ihyeon, DestroyedCrates, Guest != PlayerRef.None, displayedGuest != Guest);
            displayedGuest = Guest;
        }
    }

    public sealed partial class HeadquartersHall
    {
        internal Walker AdvancePlayer(int i, Walker state, PlayerCommand input, float dt, int crates, out int result)
        {
            walkers[i] = state;
            destroyedCrates = crates;
            if (!HandleTalk(i, input.Attack || input.Talk, input.Cancel, dt))
            {
                int move = Mathf.Clamp(input.Direction, -1, 1);
                walkers[i].climb = Mathf.Clamp(input.Climb, -1, 1);
                if (!HandleStrike(i, input.Attack, input.Dash, move, dt))
                    Step(i, move, input.Jump, input.Hold, input.Dash, dt);
            }
            result = destroyedCrates;
            return walkers[i];
        }

        internal void ShowSession(Walker host, Walker guest, int crates, bool present, bool changed)
        {
            walkers[0] = host;
            walkers[1] = guest;
            destroyedCrates = crates;
            paired = present;
            if (changed)
            {
                visuals[1].trail.Clear();
                trails[1]?.Clear();
                visuals[1].pose = null;
            }
            players[1].gameObject.SetActive(present);
            Present(Time.deltaTime);
        }

        GUIStyle roomStyle;
        void DrawRoom(Rect area)
        {
            var room = RoomSession.Current;
            if (!room) return;
            if (roomStyle == null)
            {
                if (!font) font = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR"},18);
                roomStyle = new GUIStyle(GUI.skin.box){font=font,alignment=TextAnchor.MiddleCenter};
            }
            float s = area.width / 640f;
            roomStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10*s));
            GUI.BeginGroup(new Rect(area.x,Screen.height-area.yMax,area.width,area.height));
            string status = paired ? "2/2" : "참가 대기  1/2";
            GUI.Box(new Rect(6*s,6*s,219*s,21*s), $"방 코드  {room.Code}    ·    {PlayerName(selected)}    ·    {status}", roomStyle);
            if (GUI.Button(new Rect(560*s,6*s,74*s,21*s),"방 나가기",roomStyle)) room.Leave();
            if (paired)
            {
                float other = walkers[1-selected].x;
                float offset = other - view.transform.position.x;
                if (Mathf.Abs(offset) > 10)
                {
                    int distance = Mathf.RoundToInt(Mathf.Abs(other-walkers[selected].x)*32);
                    string label = $"{PlayerName(1-selected)}  {distance}px";
                    GUI.Box(new Rect((offset<0?4:541)*s,168*s,95*s,21*s),
                        offset<0?"◀ "+label:label+" ▶",roomStyle);
                }
            }
            GUI.EndGroup();
        }
    }
}
