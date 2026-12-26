using System;
using System.Security.Cryptography;
using System.Text;
using Baekgyurok.Data;
using UnityEngine;

namespace Baekgyurok.Combat
{
    /// <summary>
    /// RoomSession.cs의 연결 토큰에 PlayerProfile.cs의 개인 ID 및 수련과 GameDatabase.cs의 버전 기록
    /// </summary>
    internal static class CombatRegistration
    {
        // 프로필 ID 16바이트, 수련 6바이트, SHA-256 32바이트

        // 수련 시작 위치
        private const int LevelStart = 16;

        // 데이터 지문 시작 위치
        private const int HashStart = LevelStart + 6;

        // 연결 토큰 전체 크기
        private const int Size = HashStart + 32;


        // 로컬 저장 파일에서 수련 레벨만 전송하고 최종 능력치는 호스트에서 계산
        internal static byte[] Create(PlayerProfile profile)
        {
            // 연결 시 한 번만 생성하는 등록 정보
            var token = new byte[Size];
            Guid.ParseExact(profile.Id, "N").ToByteArray().CopyTo(token, 0);
            for (int i = 0; i < 6; i++)
                token[LevelStart + i] = checked((byte)profile.Level((PlayerProfile.Training)i));

            // 런타임 상태와 분리된 정의 표의 버전 대조
            var data = CombatAssets.Load().Database;
            if (!data) throw new InvalidOperationException("GameDatabase 누락");

            // 전송하는 값은 원본 표의 해시만 포함
            using var hash = SHA256.Create();
            hash.ComputeHash(Encoding.UTF8.GetBytes(JsonUtility.ToJson(data))).CopyTo(token, HashStart);
            return token;
        }


        // 크기와 수련 범위, 데이터 일치 여부 확인
        internal static bool Compatible(byte[] host, byte[] guest)
        {
            if (host?.Length != Size || guest?.Length != Size)
                return false;

            for (int i = LevelStart; i < HashStart; i++)
                if (guest[i] > 3) return false;

            return host.AsSpan(HashStart).SequenceEqual(guest.AsSpan(HashStart));
        }


        // 기존 캠페인의 프로필 키 복원
        internal static string Id(byte[] token) =>
            token?.Length == Size ? new Guid(token.AsSpan(0, LevelStart)).ToString("N") : null;


        // 참가가 승인된 플레이어의 수련 순서 복원
        internal static TrainingLevels Levels(byte[] token) => new TrainingLevels
        {
            MartialArts = token[LevelStart], Vitality = token[LevelStart + 1], Protection = token[LevelStart + 2],
            Agility = token[LevelStart + 3], Spirit = token[LevelStart + 4], Focus = token[LevelStart + 5]
        };
    }
}
