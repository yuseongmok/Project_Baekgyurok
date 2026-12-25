using System;
using System.IO;
using UnityEngine;

namespace Baekgyurok
{
    /// <summary>
    /// RoomMenu.cs와 RoomSession.cs가 이용하는 개인 프로필 및 CampaignSave.cs의 로컬 JSON 저장소
    /// </summary>
    internal sealed class SaveFiles
    {
        // 호스트 진행도 슬롯 수
        internal const int SlotCount = 3;

        // 프로필과 슬롯의 공통 상위 경로
        readonly string root;

        // 마지막으로 기록에 성공한 영구 성장
        internal PlayerProfile Profile { get; private set; }

        // 백업을 읽은 직후에는 손상된 원본을 백업으로 승격하지 않음
        readonly bool[] restoring = new bool[SlotCount];
        internal bool ProfileRecovered { get; private set; }

        // 프로필 파일 경로
        string ProfilePath => Path.Combine(root, "Profile.json");


        // 개인 프로필이 없는 첫 실행에만 ID 발급
        internal SaveFiles(string directory)
        {
            // 손상된 프로필을 새 계정으로 덮어쓰지 않도록 검사
            root = directory;
            Profile = Read<PlayerProfile>(ProfilePath, profile => profile.Valid(), out bool recovered);
            if (Profile == null)
                StoreProfile(PlayerProfile.New());
            else if (recovered)
            {
                // 정상 백업을 보존한 채 개인 파일 복구
                Write(ProfilePath, Profile, true);
                ProfileRecovered = true;
            }
        }


        // 개인 성장 변경을 디스크에 반영한 후 현재 프로필 교체
        internal void StoreProfile(PlayerProfile next)
        {
            // 잘못된 계정 전환 및 수치 차단
            if (!next.Valid() || Profile != null && Profile.Id != next.Id)
                throw new InvalidDataException("개인 기록을 확인하세요.");

            // 실패 시 메모리에서도 이전 잔액과 보상 기록 유지
            Write(ProfilePath, next);
            Profile = next;
        }


        // 메뉴와 세션이 사용하는 슬롯 경로 제한
        static string SlotPath(string directory, int slot)
        {
            // 표시 번호와 파일 번호를 1부터 통일
            if (slot < 1 || slot > SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(directory, "Campaigns", $"Slot_{slot:00}.json");
        }


        // 홈 화면에서 새 프로필을 만들지 않고 슬롯 원본과 복구용 백업 확인
        internal static bool HasSlots(string directory)
        {
            // 개인 프로필이나 쓰다 남은 임시 파일은 진행도에서 제외
            for (int number = 1; number <= SlotCount; number++)
            {
                // 원본이 없어도 백업으로 복구 가능
                string path = SlotPath(directory, number);
                if (File.Exists(path) || File.Exists(path + ".bak")) return true;
            }
            return false;
        }


        // 확인한 슬롯만 삭제하고 다른 슬롯과 개인 프로필 보존
        internal void DeleteSlot(int slot)
        {
            // 정리 실패 시 기존 진행도를 유지할 수 있도록 원본을 마지막에 삭제
            string path = SlotPath(root, slot);
            File.Delete(path + ".tmp");
            File.Delete(path + ".bak");
            File.Delete(path);
            restoring[slot - 1] = false;
        }


        // 빈 슬롯은 null, 복구 가능한 슬롯은 백업 여부와 함께 반환
        internal CampaignSave Load(int slot, out bool recovered)
        {
            // 현재 프로필이 생성한 진행도만 사용
            var save = Read<CampaignSave>(SlotPath(root, slot), data => data.Valid(Profile.Id), out recovered);
            restoring[slot - 1] = recovered;
            return save;
        }


        // 호스트의 진행도를 해당 슬롯에 기록
        internal void Save(int slot, CampaignSave campaign)
        {
            // 손상된 상태로 이전 정상본을 교체하지 않도록 검사
            campaign.utcTicks = DateTime.UtcNow.Ticks;
            if (!campaign.Valid(Profile.Id)) throw new InvalidDataException("진행 기록을 확인하세요.");
            Write(SlotPath(root, slot), campaign, restoring[slot - 1]);
            restoring[slot - 1] = false;
        }


        // 본 파일이 손상됐으면 직전 정상본 확인
        static T Read<T>(string path, Predicate<T> valid, out bool recovered) where T : class
        {
            // 빈 슬롯과 손상된 슬롯 구분
            recovered = false;
            bool exists = File.Exists(path);
            if (!exists && !File.Exists(path + ".bak")) return null;

            // 파일 접근 오류는 상위 UI에서 보고하고 역직렬화 오류만 복구 대상으로 처리
            foreach (var candidate in new[] { path, path + ".bak" })
            {
                if (!File.Exists(candidate)) continue;
                string json = File.ReadAllText(candidate);
                try
                {
                    // 지원하지 않는 버전을 구버전 백업으로 교체하지 않도록 제한
                    var header = JsonUtility.FromJson<Header>(json);
                    if (header != null && header.version > 1)
                        throw new InvalidDataException("더 최신 버전의 저장 파일입니다.");

                    // 내용과 소유자가 유효한 경우에만 사용
                    var data = JsonUtility.FromJson<T>(json);
                    if (data == null || !valid(data)) continue;
                    recovered = candidate != path;
                    return data;
                }
                catch (ArgumentException)
                {
                    // JSON 구문 오류가 발생한 파일은 건너뛰고 백업 검사
                    continue;
                }
            }
            throw new InvalidDataException($"저장 파일 확인 필요 · {Path.GetFileName(path)}");
        }


        // 동일 디렉터리 임시 파일을 완성한 다음 원본 교체
        static void Write(string path, object data, bool preserveBackup = false)
        {
            // 임시 파일을 먼저 생성해 쓰기 실패 시 원본 유지
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));

            // 기존 파일이 있으면 직전 버전 보관
            if (File.Exists(path)) File.Replace(temp, path, preserveBackup ? null : path + ".bak");
            else File.Move(temp, path);
        }


        /// <summary>SaveFiles.cs의 버전 판별용 공통 필드</summary>
        [Serializable]
        sealed class Header
        {
            // JSON 버전
            public int version = 0;
        }
    }
}
