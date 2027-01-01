using Baekgyurok.Data;
using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    // GDD-013 사자탈의 일곱 공격과 공격 사이의 상태
    internal enum LionAct { Chase, Charge, Bite, Guard, Leap, Roar, Fireworks, Devour, Hold, Change, Stunned, Rest }


    /// <summary>
    /// FestivalGates.cs의 방 스냅샷에 한 번만 담아 FestivalView.cs와 YokaiView.cs에 전달할 보스 상태
    /// </summary>
    internal struct SajatalState : INetworkStruct
    {
        // GDD-013 사자탈 및 협동 위기 테스트값
        internal const int Id = 4013;
        internal const float Shield = 200, GuardSeconds = 5, Release = 120, HoldSeconds = 4, DropInterval = .8f;
        // 보호막 유지 중 본체 피해 비율은 전투 테스트값
        internal const float GuardDamageScale = .25f, ResonanceMultiplier = 2;
        internal const float RoarRange = 5, BiteReach = 3, LeapRange = 5, GrabRange = 2.5f;
        internal const float BarrelDelay = .8f, BarrelRadius = 2.5f;
        internal const float JumpTime = .85f, WaveTime = .55f;
        internal const float DropTime = .45f;
        // 현재 공격과 장단
        internal LionAct act;
        internal NetworkBool second;
        // 대상 슬롯, 동작 시간, 고정된 시작점과 목표점, 보호막 또는 구조에 남은 피해량
        internal int target;
        internal float age, start, goal, remaining;
        // 폭죽과 화약통의 낙하 지점
        internal float box, barrel;

        // 호스트와 양쪽 화면에서 동일하게 사용하는 예고 시간
        internal float Warning => act switch
        {
            LionAct.Charge => second ? .48f : .75f,
            LionAct.Bite => second ? .26f : .55f,
            LionAct.Roar => .95f,
            LionAct.Leap => .55f,
            LionAct.Devour => 1.1f,
            LionAct.Fireworks => .7f,
            _ => 0
        };
        internal float JumpProgress => Mathf.Clamp01((age - Warning) / JumpTime);
        internal float Wave => Mathf.Clamp01((age - Warning - JumpTime) / WaveTime) * LeapRange;
        internal bool Captive(int slot) => act == LionAct.Hold && target == slot;
    }


    /// <summary>
    /// YokaiActor.cs의 체력과 피격, FestivalYokai.cs의 호스트 틱에 연결한 전야제 사자탈 전투
    /// </summary>
    public sealed partial class YokaiActor
    {
        // 두 장단의 공격 순서, 접근 거리와 선후딜은 플레이 테스트용
        private static readonly LionAct[] FirstBeat =
            { LionAct.Charge, LionAct.Bite, LionAct.Guard, LionAct.Leap, LionAct.Roar };
        private static readonly LionAct[] SecondBeat =
            { LionAct.Fireworks, LionAct.Devour, LionAct.Charge, LionAct.Bite, LionAct.Guard, LionAct.Leap, LionAct.Roar };
        internal SajatalState lion;
        // 동일 타격의 중복 명중 방지와 연속 공격의 남은 횟수
        private int affected, repeats, pulses;
        private float phaseHealth;
        internal float HealthRatio => combat.Health / combat.MaxHealth;


        // 판정 중 접근 대상과 시전 중 고정 대상을 분리
        private void BeginLion(LionAct next)
        {
            lion.act = next;
            lion.age = 0;
            lion.start = x;
            lion.goal = players[lion.target].X;
            affected = pulses = 0;
            act = YokaiAct.Idle;
            clock = 0;
            if (next == LionAct.Charge) lion.goal = facing * ArenaLimit;
            if (next == LionAct.Guard) lion.remaining = SajatalState.Shield;
            if (next == LionAct.Hold) lion.remaining = SajatalState.Release;
            if (next == LionAct.Fireworks)
            {
                lion.box = players[lion.target].X;
                lion.barrel = players[1 - lion.target].X;
            }
        }


        // 평타, 발도, 요술, 공명에서 발생한 실제 피해로 보호막과 포식 판정
        private void LionDamage(float before, bool resonance, int attacker)
        {
            // 전환 중 무적과 1회성 페이즈 변경
            if (lion.act == LionAct.Change)
            {
                combat.Health = before;
                return;
            }

            float damage = before - combat.Health;
            if (lion.act == LionAct.Guard)
            {
                // 보호막만 공명 두 배, 본체에는 감소한 피해만 반영
                combat.Health = before - damage * SajatalState.GuardDamageScale;
                lion.remaining = Mathf.Max(0, lion.remaining - damage * (resonance ? SajatalState.ResonanceMultiplier : 1));
                if (lion.remaining == 0) BeginLion(LionAct.Stunned);
            }
            else if (lion.act == LionAct.Hold && attacker == 1 - lion.target)
            {
                lion.remaining = Mathf.Max(0, lion.remaining - damage);
                if (lion.remaining == 0) BeginLion(LionAct.Rest);
            }

            if (!lion.second && combat.Health <= phaseHealth)
            {
                combat.Health = Mathf.Max(combat.Health, phaseHealth);
                lion.second = true;
                nextMove = 0;
                BeginLion(LionAct.Change);
            }
        }


        // 보호막을 깨지 못한 경우와 포효, 돌진, 물기 및 착지 파동의 범위 판정
        private void LionHit(float center, float radius, float height, bool fear = false)
        {
            for (int i = 0; i < players.Length; i++)
            {
                // 회피한 뒤 같은 파동에 다시 맞지 않도록 타격당 한 번만 시도
                var player = players[i];
                if ((affected & (1 << i)) != 0 || player.Down || player.Y > height ||
                    Mathf.Abs(player.X - center) > radius) continue;
                affected |= 1 << i;
                player.TakeHit(combat.Attack, 100, player.X < x ? -1 : 1, fear);
            }
        }


        // 연타는 매번 현재 목표 방향을 갱신, 2페이즈 돌진은 반대편 벽까지 왕복
        private void RepeatLion()
        {
            if (--repeats <= 0)
            {
                BeginLion(LionAct.Rest);
                return;
            }
            facing = lion.act == LionAct.Charge ? -facing : players[lion.target].X < x ? -1 : 1;
            BeginLion(lion.act);
        }


        // GDD-013 대시 회피가 가능한 두 종류의 낙하 폭발물, 보스 자신도 각각 한 번 피격
        private void Detonate(float position, bool barrel)
        {
            // 폭죽은 연속 섬광 중 대상별 최초 접촉만 유효
            float radius = barrel ? SajatalState.BarrelRadius : FestivalFireworks.Radius;
            for (int i = 0; i < players.Length; i++)
            {
                var player = players[i];
                int bit = 1 << (i + (barrel ? 3 : 0));
                float dx = player.X - position;
                if (player.Down || (affected & bit) != 0 || dx * dx + player.Y * player.Y > radius * radius) continue;
                affected |= bit;
                player.ReceiveDamage(barrel ? 20 : 10, (dx < 0 ? -1 : 1) * (barrel ? 2 : 1));
            }

            int bossBit = barrel ? 32 : 4;
            if ((affected & bossBit) == 0 && Mathf.Abs(x - position) <= radius)
            {
                affected |= bossBit;
                Blast(barrel ? 150 : 80, x < position ? -1 : 1);
            }
        }


        // 위험 지점 고정 후 폭죽과 화약통을 차례로 투하
        private void DropExplosives(float time)
        {
            float elapsed = time - SajatalState.DropTime;
            float barrel = elapsed - SajatalState.DropInterval - SajatalState.BarrelDelay;
            if (barrel >= 0 && (affected & 64) == 0)
            {
                affected |= 64;
                Detonate(lion.barrel, true);
            }
            while (!Defeated && pulses < FestivalFireworks.Bursts && elapsed >= FestivalFireworks.BurstTime(pulses))
            {
                pulses++;
                Detonate(lion.box, false);
            }
            if (!Defeated && elapsed >= FestivalFireworks.End) BeginLion(LionAct.Rest);
        }


        // 구조 가능한 두 사람이 있을 때만 포식 시작
        private void PursueLion(float dt)
        {
            // 가까운 생존자를 향해 추격
            if (players[0].Down && players[1].Down) return;
            lion.target = players[0].Down || (!players[1].Down &&
                Mathf.Abs(players[1].X - x) < Mathf.Abs(players[0].X - x)) ? 1 : 0;
            float delta = players[lion.target].X - x;
            facing = delta < 0 ? -1 : 1;
            var beat = lion.second ? SecondBeat : FirstBeat;
            var next = beat[nextMove];
            if (next == LionAct.Devour && players[1 - lion.target].Down)
            {
                nextMove = (nextMove + 1) % beat.Length;
                next = beat[nextMove];
            }

            // 1페이즈는 장단에 따른 속도 변화, 2페이즈는 빠르게 추격
            float range = next switch
            {
                LionAct.Bite or LionAct.Devour => 2,
                LionAct.Guard or LionAct.Roar => 4,
                _ => FestivalMotion.Limit * 2
            };
            if (Mathf.Abs(delta) > range)
            {
                act = YokaiAct.Chase;
                Move(facing * profile.chaseSpeed * (lion.second ? 1.8f : 1 + .35f * Mathf.Sin(now * 7)) * dt);
                return;
            }
            nextMove = (nextMove + 1) % beat.Length;
            repeats = !lion.second ? 1 : next == LionAct.Bite ? 3 : 2;
            BeginLion(next);
        }


        // 호스트 전용 장단 진행, 전환의 사자후는 무피해
        private void StepLion(float dt)
        {
            combat.Advance(dt);
            if (combat.SuppressedSeconds > 0 && lion.act != LionAct.Change)
            {
                if (lion.act != LionAct.Stunned) BeginLion(LionAct.Stunned);
                // 제압 타이머와 보호막 파괴 기절 시간을 중복 적용하지 않음
                lion.age = 3 - combat.SuppressedSeconds;
                return;
            }

            clock += dt;
            lion.age += dt;
            float time = lion.age - lion.Warning;
            if (time < 0) return;
            switch (lion.act)
            {
                case LionAct.Chase:
                    PursueLion(dt);
                    break;
                case LionAct.Change:
                    if (time >= 1.5f) BeginLion(LionAct.Chase);
                    break;
                case LionAct.Rest:
                case LionAct.Stunned:
                    if (time >= (lion.act == LionAct.Stunned ? 3 : lion.second ? .52f : .85f))
                        BeginLion(LionAct.Chase);
                    break;
                case LionAct.Charge:
                    float last = x;
                    x = Mathf.MoveTowards(x, lion.goal, (lion.second ? 29 : 23) * dt);
                    LionHit((x + last) * .5f, 1.35f + Mathf.Abs(x - last) * .5f, 1.75f);
                    if (x == lion.goal) RepeatLion();
                    break;
                case LionAct.Bite:
                    LionHit(x + facing * 1.35f, SajatalState.BiteReach * .5f, 1.9f);
                    if (time >= .16f) RepeatLion();
                    break;
                case LionAct.Guard:
                    if (time < SajatalState.GuardSeconds) break;
                    LionHit(x, 8, 3);
                    BeginLion(LionAct.Rest);
                    break;
                case LionAct.Leap:
                    x = Mathf.Lerp(lion.start, lion.goal, lion.JumpProgress);
                    if (time < SajatalState.JumpTime) break;
                    LionHit(x + lion.Wave, .65f, .85f);
                    LionHit(x - lion.Wave, .65f, .85f);
                    if (time >= SajatalState.JumpTime + SajatalState.WaveTime) RepeatLion();
                    break;
                case LionAct.Roar:
                    LionHit(x, SajatalState.RoarRange, 4, true);
                    if (time < .25f) break;
                    repeats = 1;
                    BeginLion(lion.second ? LionAct.Charge : LionAct.Rest);
                    break;
                case LionAct.Fireworks:
                    DropExplosives(time);
                    break;
                case LionAct.Devour:
                    var victim = players[lion.target];
                    bool catches = !victim.Down && !players[1 - lion.target].Down && !victim.Evading &&
                        victim.Y < 2 && Mathf.Abs(victim.X - x) <= SajatalState.GrabRange;
                    BeginLion(catches ? LionAct.Hold : LionAct.Rest);
                    break;
                case LionAct.Hold:
                    var caught = players[lion.target];
                    if (caught.Down || players[1 - lion.target].Down) BeginLion(LionAct.Rest);
                    else if (time >= SajatalState.HoldSeconds)
                    {
                        caught.TakeHit(combat.Attack, 100, facing * 4, false);
                        BeginLion(LionAct.Rest);
                    }
                    else if (time >= pulses + 1)
                    {
                        pulses++;
                        caught.TakeHit(combat.Attack, 25, 0, false);
                    }
                    break;
            }
        }
    }
}
