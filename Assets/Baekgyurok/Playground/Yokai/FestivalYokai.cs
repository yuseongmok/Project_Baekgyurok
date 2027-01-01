using Baekgyurok.Data;
using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// YokaiActor.cs에서 확정한 야시장 요괴 한 마리의 표시 상태
    /// FestivalNetwork.cs가 배열 순서대로 전달하며 미등장 개체의 방향은 0
    /// </summary>
    internal struct FestivalEnemy : INetworkStruct
    {
        // 바닥 위치, 체력, 행동과 명중 시각
        internal float x, health, clock, now;
        // 판정 프레임의 실제 공격 중심과 반경
        internal float center, radius;
        internal int facing, move, pose;
        internal YokaiAct act;
        internal float poseTime;
        internal NetworkBool drawn;
        internal HitCue hurt, dealt;
    }


    /// <summary>
    /// FestivalBattle.cs가 기존 YokaiActor.cs의 전투를 틱 단위로 진행
    /// 게스트는 YokaiView.cs와 MangjabyeongPose.cs에서 호스트의 결과만 표시
    /// </summary>
    public sealed partial class YokaiActor
    {
        // 야시장과 기존 단독 전투 테스트의 이동 경계 분리
        private bool market;
        private float ArenaLimit => market ? FestivalMotion.Limit : TrainingPlayground.Limit;
        internal float MarketX => x;
        internal int MarketFacing => facing;
        // 비두귀처럼 공중을 배회하는 요괴의 표시 높이
        internal float MarketHeight => transform.position.y - origin.y;


        // 호스트와 로컬 미리보기에서만 각 사자의 환도 명중 및 기존 AI 진행
        internal void MarketTick(float dt)
        {
            now += dt;
            if (!Defeated) ReceiveStrikes();
            Step(dt);
        }


        // 플레이어 두 명의 명중 기록 다음 비트부터 각 상자의 점화 판정
        internal bool LightsFuse(int index, float crateX) =>
            !Defeated && attack.Active && attack.Contact(players.Length + index, x, crateX, 0);


        // GDD-013 일반 요괴의 폭발 피해와 처치 통지
        internal void Blast(float amount, int direction)
        {
            if (Defeated) return;
            combat.Health = Mathf.Max(0, combat.Health - amount);
            hurt.Record(now, new Vector2(x, origin.y + 1), direction, Element.화염,
                Defeated ? HitWeight.Finish : HitWeight.Heavy);
            if (Defeated) Die();
        }


        // AI 내부 탐색 상태를 제외한 표시 데이터만 전달
        internal FestivalEnemy Capture()
        {
            return new FestivalEnemy
            {
                x = x, health = combat.Health, facing = facing, act = act, clock = clock, now = now,
                move = attack.Move == null ? -1 : System.Array.IndexOf(profile.moves, attack.Move),
                center = attack.Center, radius = attack.Radius,
                pose = sword?.Pose ?? 0, poseTime = sword?.Seconds ?? 0, drawn = sword?.Drawn ?? false,
                hurt = hurt, dealt = dealt
            };
        }


        // 게스트에서만 표시 상태 복원, 타격 판정은 실행하지 않음
        internal void Display(FestivalEnemy frame, bool remote)
        {
            if (remote)
            {
                x = frame.x;
                facing = frame.facing;
                combat.Health = frame.health;
                act = frame.act;
                clock = frame.clock;
                now = frame.now;
                hurt = frame.hurt;
                dealt = frame.dealt;
                sword?.Restore(frame.pose, frame.poseTime, frame.drawn);
                if (frame.move < 0) attack.Cancel();
                else attack.RestoreView(profile.moves[frame.move], frame.center, frame.radius);
            }
            Present(Time.deltaTime);
        }
    }
}
