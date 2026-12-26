using System;
using System.IO;
using Baekgyurok.Data;
using UnityEditor;
using UnityEngine;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// CombatCsv.cs에서 읽은 GameDatabase.cs 후보를 CombatValidator.cs로 검증한 후 저장
    /// </summary>
    public static class CombatImporter
    {
        // 데이터 전용 경로

        // 편집 원본
        internal const string Folder = "Assets/Baekgyurok/Data/CSV";

        // CSV 갱신 대상 원본
        internal const string AssetPath = "Assets/Baekgyurok/SO/GameDatabase.asset";

        // BuildWindStrike.cs와 공유하는 원본 경로
        internal const string WindPath = "Assets/Baekgyurok/SO/BaekgyurokWind.bytes";

        // 빌드용 원본 참조
        private const string LinkPath = "Assets/Baekgyurok/Resources/CombatAssets.asset";


        // 편집 중인 다른 씬이나 자산을 저장하지 않고 정의만 갱신
        [MenuItem("Baekgyurok/Data/Import CSV")]
        public static void Import()
        {
            // 검증이 끝나기 전에 기존 DB를 변경하지 않음
            var candidate = ReadValidated(Folder);
            try
            {
                // 저장 전에 시트와 참조 자산의 유효성 확인
                var wind = AssetDatabase.LoadAssetAtPath<TextAsset>(WindPath);
                if (!wind) throw new FileNotFoundException(WindPath);

                // 다른 형식의 기존 파일 덮어쓰기 방지
                var links = AssetDatabase.LoadAssetAtPath<CombatAssets>(LinkPath);
                if (!links && File.Exists(LinkPath)) throw new IOException(LinkPath);

                // 기존 참조는 같은 GUID로 보존
                var target = AssetDatabase.LoadAssetAtPath<GameDatabase>(AssetPath);
                if (target == null)
                {
                    // 기존 파일의 역직렬화 실패를 새 파일로 덮어쓰지 않도록 차단
                    if (File.Exists(AssetPath))
                        throw new IOException($"읽을 수 없는 기존 자산 {AssetPath}");

                    AssetDatabase.CreateAsset(candidate, AssetPath);
                    target = candidate;
                }
                else if (target.name != candidate.name || JsonUtility.ToJson(target) != JsonUtility.ToJson(candidate))
                {
                    // 전체 표를 한 번에 교체
                    EditorUtility.CopySerialized(candidate, target);
                    EditorUtility.SetDirty(target);
                }

                // 데이터 자산만 저장하고 실제 참조 확인
                AssetDatabase.SaveAssetIfDirty(target);
                if (!AssetDatabase.Contains(target) || !File.Exists(AssetPath))
                    throw new IOException($"데이터 저장 실패 {AssetPath}");

                // 런타임에서는 경로 대신 직렬화된 원본 참조 사용
                if (!links)
                {
                    if (!AssetDatabase.IsValidFolder("Assets/Baekgyurok/Resources"))
                        AssetDatabase.CreateFolder("Assets/Baekgyurok", "Resources");

                    links = ScriptableObject.CreateInstance<CombatAssets>();
                    links.Bind(target, wind);
                    AssetDatabase.CreateAsset(links, LinkPath);
                }
                else if (links.Database != target || links.Wind != wind)
                {
                    links.Bind(target, wind);
                    EditorUtility.SetDirty(links);
                }

                AssetDatabase.SaveAssetIfDirty(links);
                Verify();
            }
            finally
            {
                // 최초 생성 시에는 자산으로 등록된 후보 유지
                if (!AssetDatabase.Contains(candidate))
                    UnityEngine.Object.DestroyImmediate(candidate);
            }
        }


        // 저장된 결과와 현재 CSV의 모든 직렬화 필드 비교
        [MenuItem("Baekgyurok/Data/Verify CSV and Asset")]
        public static void Verify()
        {
            // 원본 검증을 먼저 실행
            var source = ReadValidated(Folder);
            try
            {
                // 플레이어에서 사용하는 것과 같은 리소스 경로 검사
                var links = CombatAssets.Load();
                if (AssetDatabase.GetAssetPath(links) != LinkPath || AssetDatabase.GetAssetPath(links.Wind) != WindPath)
                    throw new InvalidDataException("전투 자산 경로 불일치");

                // SO 폴더의 실제 에셋과 원본 표 대조
                var saved = links.Database;
                if (saved == null || saved.name != source.name || AssetDatabase.GetAssetPath(saved) != AssetPath ||
                    JsonUtility.ToJson(saved) != JsonUtility.ToJson(source))
                    throw new InvalidDataException("GameDatabase 자산과 CSV 불일치. Import CSV 실행 필요");

                // 저장된 색인에서도 동일한 참조 관계 확인
                CombatValidator.Validate(saved);
                Debug.Log($"GameDatabase 검증 완료 | 무기 {saved.WeaponTable.Count}, 기술 {saved.SkillTable.Count}, " +
                    $"효과 {saved.SkillEffectTable.Count}, 요괴 {saved.MonsterTable.Count}, 패턴 {saved.MonsterAttackTable.Count}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
            }
        }


        // 검증에 실패한 임시 객체 정리
        internal static GameDatabase ReadValidated(string folder)
        {
            // 메모리에만 존재하는 후보
            var data = CombatCsv.Read(folder);
            try
            {
                // CopySerialized가 기존 자산 이름까지 빈 문자열로 바꾸지 않도록 파일명 유지
                data.name = Path.GetFileNameWithoutExtension(AssetPath);
                CombatValidator.Validate(data);
                return data;
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(data);
                throw;
            }
        }
    }
}
