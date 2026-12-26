using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Baekgyurok.Data
{
    /// <summary>
    /// CombatRows.cs의 원본 행을 키로 조회하고 CSV 순서로 열거하는 표
    /// CombatCsv.cs에서 생성할 때 중복 키 검사
    /// </summary>
    [Serializable]
    public sealed class CombatTable<TKey, T> : IReadOnlyCollection<T>, ISerializationCallbackReceiver where T : ICombatRow<TKey>
    {
        // 직렬화 원본과 조회용 캐시

        // CSV 순서의 원본
        [SerializeField] private T[] rows;

        // 역직렬화 후 첫 조회 시 복원할 색인
        [NonSerialized] private Dictionary<TKey, T> index;

        private Dictionary<TKey, T> Index => index ??= BuildIndex();

        public int Count => rows.Length;

        public T this[TKey key] => Index[key];


        // 가져오기 중에 키 중복을 먼저 감지
        public CombatTable(T[] source)
        {
            rows = (T[])source.Clone();
            index = BuildIndex();
        }


        // 각 콘텐츠 키와 원본 행 연결
        private Dictionary<TKey, T> BuildIndex()
        {
            // 한 표 안에서만 고유한 키 관리
            var result = new Dictionary<TKey, T>(rows.Length);

            // 중복 시 이전 값을 덮어쓰지 않고 가져오기 중단
            foreach (var row in rows)
                if (!result.TryAdd(row.Key, row))
                    throw new FormatException($"{typeof(T).Name}.csv 중복 키 {row.Key}");

            return result;
        }


        // 선택적 참조의 존재 여부와 행 조회
        public bool TryGet(TKey key, out T row) => Index.TryGetValue(key, out row);


        // 원본 배열을 노출하지 않고 순서대로 열거
        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)rows).GetEnumerator();


        // 비제네릭 열거 지원
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();


        // 원본은 배열만 저장하므로 변환 불필요
        void ISerializationCallbackReceiver.OnBeforeSerialize() { }


        // 에디터 재가져오기 후 이전 색인 참조 방지
        void ISerializationCallbackReceiver.OnAfterDeserialize() => index = null;
    }

    /// <summary>
    /// CombatCsv.cs가 구성한 표들을 하나의 직렬화 단위로 보관
    /// CombatImporter.cs에서 검증 완료 후 SO 폴더에 저장
    /// </summary>
    public sealed class GameDatabase : ScriptableObject
    {
        // 전투 정의 표

        // GDD-012 사자 수련의 단계별 누적값
        [field: SerializeField, HideInInspector] public CombatTable<int, TrainingBonus> TrainingBonusTable { get; private set; }

        // GDD-006 플레이어 기본 능력치
        [field: SerializeField, HideInInspector] public CombatTable<int, PlayerStat> PlayerStatTable { get; private set; }

        // GDD-007 등급별 성능 및 궁극기 해금
        [field: SerializeField, HideInInspector] public CombatTable<Grade, WeaponGrade> WeaponGradeTable { get; private set; }

        // GDD-007 계열별 기본 공격 및 공중 공격
        [field: SerializeField, HideInInspector] public CombatTable<Family, WeaponAttack> WeaponAttackTable { get; private set; }

        // GDD-006 속성 및 상태이상
        [field: SerializeField, HideInInspector] public CombatTable<Element, ElementStatus> ElementStatusTable { get; private set; }

        // GDD-007 무기 정의
        [field: SerializeField, HideInInspector] public CombatTable<int, Weapon> WeaponTable { get; private set; }

        // GDD-007 무기 고유 기술
        [field: SerializeField, HideInInspector] public CombatTable<int, Skill> SkillTable { get; private set; }

        // GDD-007 등급별 기술 효과
        [field: SerializeField, HideInInspector] public CombatTable<(int, Grade, EffectKind), SkillEffect> SkillEffectTable { get; private set; }

        // GDD-007 고유 개조 참조
        [field: SerializeField, HideInInspector] public CombatTable<int, UniqueMod> UniqueModTable { get; private set; }

        // GDD-006 요괴 등급별 기본 능력치
        [field: SerializeField, HideInInspector] public CombatTable<Rank, MonsterGrade> MonsterGradeTable { get; private set; }

        // GDD-006 지역별 난이도 상승
        [field: SerializeField, HideInInspector] public CombatTable<int, RegionScale> RegionScaleTable { get; private set; }

        // GDD-013 전야제 요괴 및 GDD-002 지역 보스
        [field: SerializeField, HideInInspector] public CombatTable<int, Monster> MonsterTable { get; private set; }

        // GDD-013 전투 패턴 및 GDD-002 임시 패턴
        [field: SerializeField, HideInInspector] public CombatTable<int, MonsterAttack> MonsterAttackTable { get; private set; }

        // GDD-006·008 기본 확률과 궁극기 충전 초기값
        [field: SerializeField, HideInInspector] public CombatTable<int, CombatRule> CombatRuleTable { get; private set; }


#if UNITY_EDITOR
        // 새 임시 에셋에 CSV 원본 전체를 한 번에 연결
        public static GameDatabase Create(
            CombatTable<int, TrainingBonus> trainingBonus,
            CombatTable<int, PlayerStat> playerStat,
            CombatTable<Grade, WeaponGrade> weaponGrade,
            CombatTable<Family, WeaponAttack> weaponAttack,
            CombatTable<Element, ElementStatus> elementStatus,
            CombatTable<int, Weapon> weapon,
            CombatTable<int, Skill> skill,
            CombatTable<(int, Grade, EffectKind), SkillEffect> skillEffect,
            CombatTable<int, UniqueMod> uniqueMod,
            CombatTable<Rank, MonsterGrade> monsterGrade,
            CombatTable<int, RegionScale> regionScale,
            CombatTable<int, Monster> monster,
            CombatTable<int, MonsterAttack> monsterAttack,
            CombatTable<int, CombatRule> combatRule)
        {
            // 기존 자산과 분리된 후보
            var data = CreateInstance<GameDatabase>();

            // 각 표의 색인과 직렬화 원본 공유
            data.TrainingBonusTable = trainingBonus;
            data.PlayerStatTable = playerStat;
            data.WeaponGradeTable = weaponGrade;
            data.WeaponAttackTable = weaponAttack;
            data.ElementStatusTable = elementStatus;
            data.WeaponTable = weapon;
            data.SkillTable = skill;
            data.SkillEffectTable = skillEffect;
            data.UniqueModTable = uniqueMod;
            data.MonsterGradeTable = monsterGrade;
            data.RegionScaleTable = regionScale;
            data.MonsterTable = monster;
            data.MonsterAttackTable = monsterAttack;
            data.CombatRuleTable = combatRule;
            return data;
        }
#endif
    }
}
