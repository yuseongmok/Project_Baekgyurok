using UnityEngine;

namespace Baekgyurok.Data
{
    /// <summary>
    /// CombatImporter.cs가 연결한 SO 원본을 CombatRegistration.cs와 PixelWindTrail.cs 등에 제공
    /// </summary>
    public sealed class CombatAssets : ScriptableObject
    {
        // 빌드에 포함할 원본 참조

        // CSV에서 생성한 전투 정의
        [field: SerializeField, HideInInspector] public GameDatabase Database { get; private set; }

        // 풍압격 원본 시트
        [field: SerializeField, HideInInspector] public TextAsset Wind { get; private set; }


        // 에디터와 플레이어에서 동일한 참조 경로 사용
        public static CombatAssets Load()
        {
            // 원본 데이터 복제 없이 참조만 조회
            var assets = Resources.Load<CombatAssets>("CombatAssets");
            if (!assets || !assets.Database || !assets.Wind)
                throw new System.InvalidOperationException("전투 자산 연결 누락. Baekgyurok → Data → Import CSV 실행 필요");

            return assets;
        }


#if UNITY_EDITOR
        // CSV 갱신 시 원본 참조가 바뀐 경우에만 재연결
        public void Bind(GameDatabase database, TextAsset wind)
        {
            Database = database;
            Wind = wind;
        }
#endif
    }
}
