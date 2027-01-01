using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// FestivalView.cs의 두 개인 카메라에 동료의 설치 요술, 보스 경고와 구조 진행을 표시
    /// 판정 시간과 대상은 FestivalMotion.cs와 Sajatal.cs에서 수신
    /// </summary>
    public sealed partial class FestivalView
    {
        // 현세 마을에서 사용 중인 6×6 시트와 한 화면에 필요한 최대 레이어
        private enum Sheet { Wind, Stone, Volt, Blade, Ring, Flare }
        private readonly Sprite[,] spellFrames = new Sprite[6, 36];
        private readonly SpriteRenderer[] effects = new SpriteRenderer[18];
        private int used;
        private FestivalMotion gangrim, ihyeon;
        private static readonly Color Gold = new Color(1, .84f, .56f);
        private static readonly Color Warning = new Color(1, .28f, .14f, .85f);
        private static readonly Color Ink = new Color(.08f, .03f, .11f, .93f);


        // 처음 필요한 시트만 분할하고 표시기는 다음 시전에서 재사용
        private void Layer(Sheet sheet, float t, float x, float y, float size, float alpha, float angle = 0)
        {
            int row = (int)sheet;
            if (!spellFrames[row, 0])
            {
                var tex = Resources.Load<Texture2D>("Spell" + sheet);
                int w = tex.width / 6, h = tex.height / 6;
                for (int i = 0; i < 36; i++)
                    spellFrames[row, i] = Sprite.Create(tex, new Rect(i % 6 * w, (5 - i / 6) * h, w, h),
                        Vector2.one * .5f, 32, 0, SpriteMeshType.FullRect);
            }

            if (!effects[used])
            {
                var part = new GameObject("Festival spell").AddComponent<SpriteRenderer>();
                part.transform.SetParent(transform, false);
                effects[used] = part;
            }
            var fx = effects[used++];
            fx.enabled = true;
            fx.sprite = spellFrames[row, Mathf.FloorToInt(Mathf.Repeat(t * 30, 36))];
            fx.sortingOrder = sheet == Sheet.Wind ? -1 : 5;
            fx.color = new Color(1, 1, 1, Mathf.Clamp01(alpha));
            fx.transform.SetPositionAndRotation(new Vector3(Mathf.Round(x * 32), Mathf.Round(y * 32) - 109, 0) / 32,
                Quaternion.Euler(0, 0, angle));
            // 회오리는 현세 마을의 바닥 기준 높이를 유지하고 가로만 공명 영역에 맞춤
            fx.transform.localScale = new Vector3(sheet == Sheet.Wind ? 1.2f : size, size, 1);
        }


        // 진행 중인 설치와 종료 시 사방 또는 여섯 방향으로 방출하는 검기
        private void ShowCast(SpellCast cast)
        {
            if (cast.serial == 0) return;
            float age = cast.age;
            if (!cast.ended)
            {
                if (cast.id == SpellId.Thunderstone)
                {
                    Layer(Sheet.Volt, age, cast.x, 1, 1.4f, .7f);
                    Layer(Sheet.Stone, age * .7f, cast.x, 1, 1.55f, 1);
                    return;
                }
                Layer(Sheet.Wind, age, cast.x, 1.78f, .8f, 1);
                if (cast.reaction == ResonanceId.BladeVortex)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float turn = i * Mathf.PI * 2 / 3 + age * 9;
                        Layer(Sheet.Blade, .4f, cast.x + Mathf.Cos(turn), 1.5f + Mathf.Sin(turn) * .6f,
                            .85f, .9f, 90 + turn * Mathf.Rad2Deg);
                    }
                }
                return;
            }

            if (age >= .53f || cast.reaction == ResonanceId.None) return;
            int count = SpellSystem.Reaction(cast.reaction).rays;
            for (int i = 0; i < count; i++)
            {
                Vector2 delta = SpellSystem.Ray(i, count) * (SpellSystem.RayLength * Mathf.Clamp01(age / .34f));
                Layer(Sheet.Blade, .33f + age, cast.x + delta.x, 1.2f + delta.y, 1.4f, (.53f - age) * 6, i * 360f / count);
            }
        }


        // 1페이즈 보호막과 2페이즈 폭발 연출
        private void ShowEffects(FestivalMotion first, FestivalMotion second)
        {
            gangrim = first;
            ihyeon = second;
            used = 0;
            if (paired)
            {
                ShowCast(first.spell);
                ShowCast(second.spell);
                var lion = battle.Lion;
                if (lion.act == LionAct.Guard) Layer(Sheet.Ring, lion.age, battle.Boss.MarketX, 2, 2.2f, 1);
                if (lion.act == LionAct.Fireworks)
                {
                    float time = lion.age - lion.Warning - SajatalState.DropTime;
                    Flash(lion.box, time - FestivalFireworks.Delay);
                    Flash(lion.barrel, time - SajatalState.DropInterval - SajatalState.BarrelDelay);
                }
            }
            for (int i = used; i < effects.Length && effects[i]; i++) effects[i].enabled = false;
        }


        // 폭발 직후의 점멸
        private void Flash(float x, float time)
        {
            if (time >= 0 && time < .5f) Layer(Sheet.Flare, time * 2, x, 1, 2, 1 - time * 2);
        }


        // 개인 시야에서 발밑의 월드 좌표를 640×360 기준 안내 위치로 변환
        private float ScreenX(float x) => 320 + (x - lens.transform.position.x) * 32;


        // 판정 반경과 동일한 바닥 경고선
        private void Danger(float x, float radius)
        {
            float left = ScreenX(x - radius);
            Fill(left, 285, radius * 64, 4, Warning);
            Fill(left, 281, 2, 8, Gold);
            Fill(left + radius * 64 - 2, 281, 2, 8, Gold);
        }


        // 낙하 시간과 폭발물 종류를 함께 표시
        private void Bomb(float x, float time, bool barrel)
        {
            if (time < 0 || time > SajatalState.DropTime + (barrel ? SajatalState.BarrelDelay : FestivalFireworks.End)) return;
            Danger(x, barrel ? SajatalState.BarrelRadius : FestivalFireworks.Radius);
            float y = 266 - 210 * Mathf.Clamp01(1 - time / SajatalState.DropTime);
            Fill(ScreenX(x) - 9, y, 18, 18, Ink);
            Fill(ScreenX(x) - 7, y + 2, 14, 14, Mathf.Sin(time * 35) > 0 ? Warning : Gold);
            Fill(ScreenX(x) - 8, y + 6, 16, barrel ? 6 : 2, Ink);
        }


        // 사자탈의 현재 행동과 실제 회피할 위치 표시
        private string Telegraph(YokaiActor boss)
        {
            var lion = battle.Lion;
            float x = boss.MarketX;
            switch (lion.act)
            {
                case LionAct.Charge:
                    Danger((x + lion.goal) * .5f, Mathf.Abs(x - lion.goal) * .5f);
                    return "돌진";
                case LionAct.Bite:
                    Danger(x + boss.MarketFacing * 1.35f, SajatalState.BiteReach * .5f);
                    return "짧은 물기";
                case LionAct.Guard:
                    Danger(x, 8);
                    Fill(220, 42, 200, 4, Ink);
                    Fill(220, 42, 200 * lion.remaining / SajatalState.Shield, 4, Warning);
                    return "수호의 탈   ·   공명으로 보호막 파괴";
                case LionAct.Leap:
                    if (lion.JumpProgress < 1) Danger(lion.goal, 1);
                    else
                    {
                        Danger(x - lion.Wave, .65f);
                        Danger(x + lion.Wave, .65f);
                    }
                    return "사자뜀";
                case LionAct.Roar:
                    Danger(x, SajatalState.RoarRange);
                    return "사자후";
                case LionAct.Change: return "두 번째 장단";
                case LionAct.Stunned: return "기절";
                case LionAct.Fireworks:
                    Bomb(lion.box, lion.age - lion.Warning, false);
                    Bomb(lion.barrel, lion.age - lion.Warning - SajatalState.DropInterval, true);
                    return "불꽃놀이";
                case LionAct.Devour:
                    Danger(x, SajatalState.GrabRange);
                    return lion.target == 0 ? "포식   ·   강림 지목" : "포식   ·   이현 지목";
                case LionAct.Hold:
                    Fill(220, 42, 200, 4, Ink);
                    Fill(220, 42, 200 * lion.remaining / SajatalState.Release, 4, Warning);
                    return "포식   ·   사자탈을 공격해 동료 구조";
                default: return "";
            }
        }


        // 두 화면 공통 보스 체력과 동료 구조 안내
        private void BattleHints()
        {
            var boss = battle.Boss;
            if (boss && boss.isActiveAndEnabled && !boss.Defeated)
            {
                Fill(168, 6, 304, 35, Ink);
                Fill(170, 29, 300, 9, new Color(.25f, .09f, .18f));
                Fill(170, 29, 300 * boss.HealthRatio, 9, new Color(.81f, .15f, .32f));
                Text(17, 13, battle.Route.current == FestivalRoute.Puppet ? "꼭두각시" :
                    battle.Lion.second ? "광란의 사자탈   ·   2장단" : "광란의 사자탈   ·   1장단", Gold);
                if (battle.Route.current == FestivalRoute.Lion)
                {
                    string action = Telegraph(boss);
                    if (action.Length > 0)
                    {
                        Fill(185, 49, 270, 22, Ink);
                        Text(60, 12, action, Gold);
                    }
                }
            }

            if (gangrim.combat.fighter.Down || ihyeon.combat.fighter.Down)
            {
                Fill(175, 254, 290, 26, Ink);
                Text(265, 12, !online && (gangrim.combat.fighter.Down ? 1 : 0) != selected ?
                    "동료 곁에서  [P]  3초 유지   ·   구조" : "동료 곁에서  [A]  3초 유지   ·   구조", Gold);
                Fill(175, 277, 290 * (gangrim.rescue + ihyeon.rescue) / FestivalMotion.RescueSeconds, 3, Color.cyan);
            }
            else if (battle.Route.left != 0)
            {
                Fill(197, 319, 246, 22, Ink);
                Text(330, 11, selected == 0 ? "같은 귀문에 모여  [F]  이동" :
                    online ? "같은 귀문에 모여 강림의 이동 대기" : "[Tab] 강림으로 전환 후 [F] 이동", Gold);
            }
        }
    }
}
