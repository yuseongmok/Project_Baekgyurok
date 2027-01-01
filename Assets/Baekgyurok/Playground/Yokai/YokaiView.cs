using Baekgyurok.Combat;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// YokaiActor.cs가 확정한 위치와 행동을 프레임, 예고, 파편과 체력바로 표시
    /// 전용 Animator가 있는 경우 MangjabyeongPose.cs가 해당 프레임 선택
    /// </summary>
    internal sealed class YokaiView
    {
        // 반응 시간과 픽셀 좌표

        // 기존 피격과 사망 동작을 공통 기본 시간으로 사용 (초)
        internal static readonly float HitSeconds = MangjabyeongMotion.Seconds(MangjabyeongMotion.HitTicks);
        private static readonly float DeathSeconds = MangjabyeongMotion.Seconds(MangjabyeongMotion.DeathTicks);

        // 표시 자원

        // 원본과 몸체
        private readonly YokaiProfile profile;
        private readonly SpriteRenderer body;
        private readonly Animator animator;

        // 판정과 동일한 시각의 예고선과 양방향 효과
        private readonly Sprite pixel;
        private readonly SpriteRenderer front, back;

        // 기존 명중 효과와 체력 표시
        private readonly HitFeedback feedback;
        private readonly MonsterHealthBar healthBar;


        // 개체 활성화 시 한 번만 생성
        internal YokaiView(YokaiActor actor, YokaiProfile source, bool useSword)
        {
            profile = source;
            body = actor.GetComponent<SpriteRenderer>();
            body.sprite = source.body;
            animator = actor.GetComponent<Animator>();
            animator.runtimeAnimatorController = useSword ? source.swordController : null;
            animator.enabled = animator.runtimeAnimatorController != null;

            // 몸의 도약이나 여백 보정이 체력바와 투사체에 전달되지 않도록 같은 부모에 배치
            var parent = actor.transform.parent;
            feedback = new HitFeedback(parent, 2);
            healthBar = new MonsterHealthBar(parent);
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 32);
            front = Marker(parent);
            back = Marker(parent);
        }


        // 예고와 판정에 재사용할 도트
        private SpriteRenderer Marker(Transform parent)
        {
            var mark = new GameObject("Yokai attack").AddComponent<SpriteRenderer>();
            mark.transform.SetParent(parent, false);
            mark.sprite = pixel;
            mark.sortingOrder = 6;
            return mark;
        }


        // 교체 또는 비활성화 시 표시 자원과 원래 방향 복원
        internal void Dispose(int facing)
        {
            feedback.Dispose();
            healthBar.Dispose();
            if (front) Object.Destroy(front.gameObject);
            if (back) Object.Destroy(back.gameObject);
            Object.Destroy(pixel);
            body.enabled = true;
            body.color = Color.white;
            body.flipX = facing < 0;
            animator.speed = 1;
        }


        // 런타임의 판정 상태를 변경하지 않고 한 프레임 표시
        internal void Show(Vector3 feet, int facing, YokaiAct act, YokaiAttack attack, MangjabyeongPose sword,
            float clock, float now, MonsterState combat, HitCue hurt, HitCue dealt, float dt, bool boosted)
        {
            // 기본 자세와 명중 섬광
            Color tint = boosted ? new Color(1, .82f, .55f) : Color.white;
            body.flipX = facing < 0;
            body.enabled = !combat.Defeated || clock < DeathSeconds;
            front.enabled = back.enabled = false;

            // 상태별 몸 위치 보정
            Vector3 position = feet;
            if (sword != null) sword.Play(animator, act, attack.Move, clock);
            else
            {
                position.y -= profile.bottomPadding / profile.body.pixelsPerUnit;
                Pose(act, attack, clock, facing, ref position, ref tint);
                if (attack.Move != null) Telegraph(feet, facing, clock, attack);
            }

            // 32 PPU 격자에 맞춘 최종 표시
            position.x = Mathf.Round(position.x * 32) / 32;
            position.y = Mathf.Round(position.y * 32) / 32;
            body.transform.position = position;
            float flash = hurt.Flash > 0 ? Mathf.Clamp01(1 - (now - hurt.time) / hurt.Flash) : 0;
            body.color = tint * new Color(1 + flash * .96f, 1 - flash * .17f, 1 - flash * .09f);
            feedback.Render(0, hurt, now);
            feedback.Render(1, dealt, now);
            healthBar.Show(feet, combat.Health, combat.MaxHealth, dt);
        }


        // 사자탈은 체력 전환 후의 원화와 호스트가 확정한 도약 및 경고 표시 사용
        internal void ShowLion(SajatalState state)
        {
            if (state.second) body.sprite = profile.secondPhase;
            if (state.act == LionAct.Leap)
                body.transform.position += Vector3.up * (Mathf.Round(96 * Mathf.Sin(state.JumpProgress * Mathf.PI)) / 32);
            if (state.act == LionAct.Guard) body.color *= new Color(1, .42f, .39f);
            else if (state.act == LionAct.Stunned) body.color *= new Color(.56f, .81f, 1);
            else if (state.act == LionAct.Change) body.color *= new Color(1, 1, 1, .55f + .4f * Mathf.Cos(state.age * 26));
            else if (state.age < state.Warning)
                body.color *= Color.Lerp(Color.white, new Color(1, .45f, .3f), state.age / state.Warning);
        }


        // 전용 시트가 없는 동작만 기본 그림에 픽셀 단위 이동과 점멸 적용
        private void Pose(YokaiAct act, YokaiAttack attack, float time, int facing, ref Vector3 p, ref Color tint)
        {
            // 반복과 단발 프레임은 공통 행동 시각에서 계산
            Sprite[] frames = profile.idle;
            int index = Mathf.FloorToInt(time * profile.idleRate);
            float hover = profile.hover;
            switch (act)
            {
                case YokaiAct.Walk:
                case YokaiAct.Chase:
                    bool chase = act == YokaiAct.Chase;
                    frames = chase && profile.chase?.Length > 0 ? profile.chase : profile.walk;
                    index = Mathf.FloorToInt(time * (chase ? profile.chaseRate : profile.walkRate));
                    if (frames == null || frames.Length == 0)
                        p.y += Mathf.Abs(Mathf.Sin(time * (chase ? 15 : 9))) * (chase ? 4 : 2) / 32;
                    break;
                case YokaiAct.Hit:
                    frames = profile.hit;
                    index = Once(frames, time / HitSeconds);
                    break;
                case YokaiAct.Death:
                    frames = profile.death;
                    index = Once(frames, time / DeathSeconds);
                    hover *= 1 - Mathf.Clamp01(time * 3);
                    if (frames == null || frames.Length == 0)
                    {
                        tint.a = 1 - Mathf.Clamp01(time / DeathSeconds);
                        p.y -= (1 - tint.a) * .25f;
                    }
                    break;
                case YokaiAct.Attack:
                case YokaiAct.Skill:
                    var move = attack.Move;
                    frames = move.frames;
                    index = Once(frames, time / move.Duration);
                    float progress = Mathf.Clamp01(time / Mathf.Max(.01f, move.windup));
                    p.y += move.jump * Mathf.Sin(progress * Mathf.PI);
                    hover *= progress < 1 ? 1 - progress * progress : Mathf.Clamp01(1 - (move.Duration - time) / Mathf.Max(.01f, move.recovery));
                    if (progress < 1)
                    {
                        p.x -= facing * progress * .125f;
                        tint = Color.Lerp(tint, move.skill ? new Color(1, .48f, .22f) : new Color(1, .7f, .62f), progress);
                    }
                    else if (attack.Active) p.x += facing * .125f;
                    break;
                default:
                    if (frames == null || frames.Length == 0) p.y += Mathf.Sin(time * 5) / 32;
                    break;
            }

            p.y += hover;
            body.sprite = frames != null && frames.Length > 0 ? frames[index % frames.Length] : profile.body;
        }


        // 단발 동작은 마지막 장에서 정지
        private static int Once(Sprite[] frames, float progress)
        {
            return Mathf.FloorToInt(Mathf.Clamp(progress, 0, .999f) * (frames?.Length ?? 0));
        }


        // 선딜 동안 바닥 예고, 유효 시간에는 실제 공격 위치를 따라가는 효과
        private void Telegraph(Vector3 feet, int facing, float time, YokaiAttack attack)
        {
            var move = attack.Move;
            bool warning = time < move.windup;
            if (warning && profile.hideRangeWarning) return;

            // 전용 효과는 판정 종료 후에도 잔상이 끝날 때까지 같은 행동 시각으로 재생
            if (!warning && move.effectFrames is { Length: > 0 })
            {
                // 원본 이펙트 한 장의 표시 시간은 40ms
                int frame = Mathf.FloorToInt((time - move.windup) * 25f);
                if (frame >= move.effectFrames.Length) return;

                front.sprite = move.effectFrames[frame];
                front.flipX = facing < 0;
                front.color = Color.white;
                front.transform.localScale = Vector3.one;
                front.transform.position = new Vector3(Mathf.Round(feet.x * 32) / 32,
                    Mathf.Round(feet.y * 32) / 32, feet.z);
                front.enabled = true;
                return;
            }

            if (!warning && !attack.Active) return;

            // 전용 효과와 공유하는 렌더러를 예고선으로 복원
            front.sprite = pixel;
            front.flipX = false;

            // 양방향 파동과 단일 범위 구분
            bool wave = move.delivery == Delivery.Wave;
            bool centered = move.bilateral || move.delivery is Delivery.Blast or Delivery.Rally or Delivery.Drop;
            float x = attack.Center, width = attack.Radius * 2;
            float height = wave ? .42f : .12f;
            float y = wave ? .21f : move.height * .48f;
            Color color = move.delivery == Delivery.Rally ? new Color(.47f, 1, .68f) :
                move.skill ? new Color(1, .54f, .13f) : new Color(1, .87f, .62f);

            if (warning)
            {
                width = (move.reach + move.advance) * (centered ? 2 : 1);
                if (move.delivery != Delivery.Drop) x = feet.x + (centered ? 0 : facing * width * .5f);
                height = .0625f;
                y = .0625f;
                color.a = .35f + .55f * time / move.windup;
            }
            else if (move.delivery is Delivery.Bolt or Delivery.Homing) height = .38f;
            else if (centered && !wave)
            {
                height = move.height;
                color.a = .35f;
            }

            front.enabled = true;
            front.color = color;
            front.transform.position = new Vector3(x, feet.y + y, feet.z);
            front.transform.localScale = new Vector3(width * 32, height * 32, 1);
            if (!warning && wave && move.bilateral)
            {
                back.enabled = true;
                back.color = color;
                back.transform.position = new Vector3(2 * feet.x - x, feet.y + y, feet.z);
                back.transform.localScale = front.transform.localScale;
            }
        }
    }
}
