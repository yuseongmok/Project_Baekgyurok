using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Baekgyurok.Data;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// CombatImporter.cs에서 받은 CSV 폴더를 읽어 GameDatabase.cs의 후보 데이터 구성
    /// CombatRows.cs의 단위와 타입에 맞춰 각 셀을 검사
    /// </summary>
    internal sealed class CombatCsv
    {
        // 현재 행의 파싱 상태

        // 파일명과 행 번호
        private string location;

        // 열 이름과 값
        private Dictionary<string, string> cells;


        // CSV 열과 생성자 인수 연결
        internal static GameDatabase Read(string folder)
        {
            return GameDatabase.Create(
                ReadTable<int, TrainingBonus>(folder, row => new TrainingBonus(
                    row.Id("Level"),
                    row.Number("AttackPercent"),
                    row.Number("HealthPercent"),
                    row.Number("Defense"),
                    row.Number("SpeedPercent"),
                    row.Percent("CooldownPoints"),
                    row.Percent("CriticalPoints"))),
                ReadTable<int, PlayerStat>(folder, row => new PlayerStat(
                    row.Id("Id"),
                    row.Positive("MaxHealth"),
                    row.Positive("Attack"),
                    row.Number("Defense"),
                    row.Positive("AttackSpeedPercent"),
                    row.Positive("MoveSpeedPercent"),
                    row.Percent("CriticalChancePercent"),
                    row.Positive("CriticalDamagePercent"),
                    row.Percent("CooldownReductionPercent"))),
                ReadTable<Grade, WeaponGrade>(folder, row => new WeaponGrade(
                    row.Choice<Grade>("Grade"),
                    row.Positive("BasicDamagePercent"),
                    row.Boolean("UltimateUnlocked"))),
                ReadTable<Family, WeaponAttack>(folder, row => new WeaponAttack(
                    row.Choice<Family>("Family"),
                    row.Required("Ground"),
                    row.Coefficients("CoefficientsPercent"),
                    row.Positive("PeriodSeconds"),
                    row.Required("Air"),
                    row.Optional("AirCoefficientPercent"))),
                ReadTable<Element, ElementStatus>(folder, row => new ElementStatus(
                    row.Choice<Element>("Element"),
                    row.Required("Status"),
                    row.Positive("DurationSeconds"),
                    row.Number("DamagePerSecondPercent"),
                    row.Number("CriticalChancePoints"),
                    row.Percent("SlowPercent"),
                    row.Number("DamageTakenPercent"))),
                ReadTable<int, Weapon>(folder, row => new Weapon(
                    row.Id("Id"),
                    row.Required("Name"),
                    row.Choice<Family>("Family"),
                    row.Choice<Element>("Element"),
                    row.Choice<Grade>("InitialGrade"),
                    row.Id("SkillId"),
                    row.Id("UltimateId"),
                    row.Id("PassiveId"))),
                ReadTable<int, Skill>(folder, row => new Skill(
                    row.Id("Id"),
                    row.Required("Name"),
                    row.Choice<Slot>("Slot"),
                    row.Optional("CooldownSeconds"),
                    row.Required("Behavior"))),
                ReadTable<(int, Grade, EffectKind), SkillEffect>(folder, row => new SkillEffect(
                    row.Id("SkillId"),
                    row.Choice<Grade>("Grade"),
                    row.Choice<EffectKind>("Kind"),
                    row.Optional("Value"),
                    row.Count("Count"),
                    row.Optional("DurationSeconds"),
                    row.Optional("IntervalSeconds"),
                    row.Text("Note"))),
                ReadTable<int, UniqueMod>(folder, row => new UniqueMod(
                    row.Id("Id"),
                    row.Id("WeaponId"),
                    row.Required("Name"),
                    row.Required("Description"))),
                ReadTable<Rank, MonsterGrade>(folder, row => new MonsterGrade(
                    row.Choice<Rank>("Rank"),
                    row.Positive("MaxHealth"),
                    row.Positive("Attack"),
                    row.Number("Defense"))),
                ReadTable<int, RegionScale>(folder, row => new RegionScale(
                    row.Id("Region"),
                    row.Positive("HealthPercent"),
                    row.Positive("AttackPercent"))),
                ReadTable<int, Monster>(folder, row => new Monster(
                    row.Id("Id"),
                    row.Required("Name"),
                    row.Id("Region"),
                    row.Choice<Rank>("Rank"),
                    row.Count("RoomLimit"),
                    row.Optional("HealthOverride"),
                    row.Optional("AttackOverride"),
                    row.Optional("DefenseOverride"),
                    row.Optional("PhaseThresholdPercent"))),
                ReadTable<int, MonsterAttack>(folder, row => new MonsterAttack(
                    row.Id("Id"),
                    row.Id("MonsterId"),
                    row.Required("Name"),
                    row.Boolean("Draft"),
                    row.Text("Warning"),
                    row.Required("Behavior"),
                    row.Text("PhaseTwo"),
                    row.Optional("CoefficientPercent"),
                    row.Optional("CooldownSeconds"))),
                ReadTable<int, CombatRule>(folder, row => new CombatRule(
                    row.Id("Id"),
                    row.Percent("BasicStatusPercent"),
                    row.Percent("SkillStatusPercent"),
                    row.Percent("SpellStatusPercent"),
                    row.Percent("UltimateStatusPercent"),
                    row.Percent("BasicChargePercent"),
                    row.Percent("SkillChargePercent"),
                    row.Percent("SpellChargePercent"),
                    row.Percent("NormalKillChargePercent"),
                    row.Percent("EliteKillChargePercent"),
                    row.Percent("ResonanceChargePercent"),
                    row.Percent("UltimateCostPercent"))));
        }


        // UTF-8 표의 헤더와 실제로 소비한 열 비교
        private static CombatTable<TKey, T> ReadTable<TKey, T>(string folder, Func<CombatCsv, T> parse)
            where T : ICombatRow<TKey>
        {
            // 타입과 일치하는 원본 경로
            string file = typeof(T).Name + ".csv";

            // 손실된 한글 및 비정상 인코딩 차단
            string[] lines = File.ReadAllLines(Path.Combine(folder, file), new UTF8Encoding(false, true));
            if (lines.Length < 2)
                throw new FormatException($"{file} 데이터 없음");

            // 열 순서에 의존하지 않는 헤더
            string[] header = Split(lines[0], file);
            if (header.Any(string.IsNullOrEmpty) || header.Distinct().Count() != header.Length)
                throw new FormatException($"{file} 빈 열 또는 중복 열");

            // 모든 행이 정상일 때만 표 생성
            var result = new List<T>();
            for (int i = 1; i < lines.Length; i++)
            {
                // 스프레드시트 끝의 빈 줄 무시
                if (string.IsNullOrWhiteSpace(lines[i]))
                    continue;

                // 오류를 원본 행에 연결
                string source = $"{file}:{i + 1}";

                // 구분자 누락과 초과 확인
                string[] values = Split(lines[i], source);
                if (values.Length != header.Length)
                    throw new FormatException($"{source} 열 수 불일치");

                // 읽은 셀은 제거하여 잘못 추가한 열 검출
                var row = new CombatCsv { location = source, cells = new Dictionary<string, string>() };
                for (int j = 0; j < values.Length; j++)
                    row.cells.Add(header[j], values[j]);

                result.Add(parse(row));
                if (row.cells.Count != 0)
                    throw new FormatException($"{source} 알 수 없는 열 {row.cells.Keys.First()}");
            }

            // 헤더만 존재하는 표 차단
            if (result.Count == 0)
                throw new FormatException($"{file} 데이터 없음");

            return new CombatTable<TKey, T>(result.ToArray());
        }


        // 한 줄 안의 인용 쉼표 및 이중 따옴표 처리
        private static string[] Split(string line, string source)
        {
            // 행의 셀 목록
            var values = new List<string>();

            // 인용된 셀의 복원 버퍼
            var cell = new StringBuilder();

            // 마지막 빈 열까지 포함
            for (int i = 0; i <= line.Length; i++)
            {
                cell.Clear();
                if (i < line.Length && line[i] == '"')
                {
                    // 인용 내부에서 연속한 따옴표 두 개는 문자 하나
                    i++;
                    while (true)
                    {
                        if (i >= line.Length)
                            throw new FormatException($"{source} 닫히지 않은 따옴표");

                        if (line[i++] != '"')
                            cell.Append(line[i - 1]);
                        else if (i < line.Length && line[i] == '"')
                            cell.Append(line[i++]);
                        else
                            break;
                    }
                }
                else
                {
                    // 일반 셀 내부 따옴표는 잘못된 인용으로 처리
                    while (i < line.Length && line[i] != ',' && line[i] != '"')
                        cell.Append(line[i++]);
                }

                // 닫는 따옴표 뒤에는 구분자 또는 행 끝만 허용
                if (i < line.Length && line[i] != ',')
                    throw new FormatException($"{source} 잘못된 인용 형식");

                values.Add(cell.ToString().Trim());
            }

            return values.ToArray();
        }


        // 셀별 형식과 범위 검사

        // 원본 위치를 포함하는 오류 생성
        private FormatException Error(string column) => new FormatException($"{location} {column} 누락 또는 잘못된 값");


        // 선택 문자열 또는 필수 열 존재 확인
        private string Text(string column) => cells.Remove(column, out string value) ? value : throw Error(column);


        // 빈 이름과 설명 차단
        private string Required(string column)
        {
            // 공백 정리 후 남은 값
            string value = Text(column);
            return value.Length > 0 ? value : throw Error(column);
        }


        // 양의 정수 키 검사
        private int Id(string column) =>
            int.TryParse(Text(column), NumberStyles.None, CultureInfo.InvariantCulture, out int id) && id > 0
                ? id : throw Error(column);


        // 참과 거짓 이외의 값 차단
        private bool Boolean(string column) => bool.TryParse(Text(column), out bool value) ? value : throw Error(column);


        // 숫자 형태의 열거형과 잘못된 이름 차단
        private T Choice<T>(string column) where T : struct, Enum
        {
            // 기획서 표기 그대로 비교
            string name = Required(column);
            return Enum.TryParse(name, out T value) && Enum.GetName(typeof(T), value) == name ? value : throw Error(column);
        }


        // 소수점 표기와 유한한 비음수 검사
        private float Parse(string column, string text) =>
            float.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float value)
            && value >= 0 && !float.IsInfinity(value) ? value : throw Error(column);


        // 0을 허용하는 기본 수치
        private float Number(string column) => Parse(column, Text(column));


        // 양의 수치만 허용
        private float Positive(string column)
        {
            // 필수 기본값
            float value = Number(column);
            return value > 0 ? value : throw Error(column);
        }


        // 확률 상한 확인
        private float Percent(string column)
        {
            // 백분율 단위의 값
            float value = Number(column);
            return value <= 100 ? value : throw Error(column);
        }


        // 미정 값이나 해당 없는 수치는 빈칸 보존
        private OptionalNumber Optional(string column)
        {
            // 원본이 비어 있으면 미지정
            string value = Text(column);
            return value == "" ? default : new OptionalNumber(Parse(column, value));
        }


        // 선택적 타수와 등장 상한의 정수 검사
        private OptionalNumber Count(string column)
        {
            // 미정이면 검사 생략
            var count = Optional(column);
            if (count.Value <= 0 || count.Value % 1 > 0)
                throw Error(column);

            return count;
        }


        // 평타 계수를 콤보 순서대로 복원
        private float[] Coefficients(string column) =>
            Required(column).Split('|').Select(value => Parse(column, value)).ToArray();
    }
}
