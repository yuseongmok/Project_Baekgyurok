using System;
using Baekgyurok.Combat;
using Baekgyurok.Data;
using UnityEditor;
using UnityEngine;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// FighterState.cs와 MonsterState.cs의 스냅샷 복원, 수치 경계 및 중복 소비 검사
    /// </summary>
    public static class CombatRuntimeChecks
    {
        // 실제 에셋에서 읽은 수치로 개인별 상태 전이 검사
        [MenuItem("Baekgyurok/Data/Check Combat Runtime")]
        public static void Run()
        {
            // 원본과 자산 일치 확인
            CombatImporter.Verify();

            // 테스트 동안 원본 데이터는 수정하지 않음
            var data = CombatAssets.Load().Database;

            // 같은 무기 두 개를 서로 다른 인스턴스로 장착
            var first = FighterState.Create(data, default, 1, 100);

            // 두 번째 플레이어의 체력과 충전은 독립
            var second = FighterState.Create(data, new TrainingLevels { Vitality = 3 }, 2);
            first.Equip(data, 1, 1001, Grade.희귀);
            second.Equip(data, 2, 1001, Grade.희귀);
            Require(first.InstanceId != second.InstanceId && second.MaxHealth > first.MaxHealth, "개인 상태 분리");
            Require(!first.TrySpendUltimate(data) && first.Gauge == 100, "잠금 중 게이지 보존");
            first.Unequip();
            first.Equip(data, 3, 1003, Grade.보물);
            Require(first.TrySpendUltimate(data) && !first.TrySpendUltimate(data) && first.Gauge == 0, "전량 단일 소비");

            // 피해, 치명타, 상태이상 판정 재현
            var target = MonsterState.Create(data, 4009);

            // 타격 전 네트워크 스냅샷 복사
            var before = first;

            // 타격 전 대상 상태
            var original = target;

            // 동일한 상태에서 여러 번 판정해도 피해와 게이지가 같아야 함
            float damage = target.ReceiveHit(data, ref first, Element.냉기, 100, 2, 100);
            Require(original.ReceiveHit(data, ref before, Element.냉기, 100, 2, 100) == damage &&
                original.Health == target.Health && first.Gauge == 2 && second.Gauge == 0, "재시뮬레이션");
            Require(Mathf.Approximately(target.Freeze, 1.4f), "정예 제어 저항");
            target.Advance(1);
            target.ApplyStatus(data, Element.냉기);
            target.ApplyStatus(data, Element.화염);
            Require(Mathf.Approximately(target.Freeze, 1.4f) && target.Burn > 0, "동일 상태 갱신 및 다른 상태 병행");
            target.ReceiveHit(data, ref first, Element.검기, 100000, 2, 100);
            Require(target.Defeated && target.ReceiveHit(data, ref first, Element.검기, 100, 2, 100) == 0 &&
                first.Gauge == 4, "사망 대상 재타격 차단");

            // 제압 중 중복 누적과 종료 경계 검사
            var boss = MonsterState.Create(data, 4013);
            for (int i = 0; i < 5; i++) boss.ApplyStatus(data, Element.전기);
            boss.Advance(2);
            boss.ApplyStatus(data, Element.냉기);
            Require(boss.Suppression == 100 && boss.SuppressedSeconds == 1 && boss.Stun == 0, "보스 제압 잠금");
            boss.Advance(1);
            Require(boss.Suppression == 0 && boss.SuppressedSeconds == 0, "제압 종료");

            // 보호막 초과 피해와 전투불능
            first.ShieldFraction = 0.1f;
            first.ShieldSeconds = 5;
            first.TakeDamage(15);
            Require(first.Health == 95 && first.ShieldSeconds == 0, "보호막 잔량");
            first.TakeDamage(100);
            Require(first.Down && first.Health == 0 && first.ResolveHit(100, 0, 2) == 0, "전투불능");
            Debug.Log("전투 런타임 검증 통과");
        }


        // 실패한 전이의 이름을 Console에 기록
        private static void Require(bool valid, string label)
        {
            if (!valid) throw new InvalidOperationException(label);
        }
    }
}
