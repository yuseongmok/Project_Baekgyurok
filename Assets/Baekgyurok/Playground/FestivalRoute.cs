using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// FestivalBattle.cs에서 확정한 전야제 방 진행과 두 귀문의 목적지
    /// FestivalNetwork.cs가 두 화면과 CampaignSave.cs의 호스트 슬롯에 같은 상태 전달
    /// </summary>
    [System.Serializable]
    internal struct FestivalRoute : INetworkStruct
    {
        // 방 번호와 무관하게 고정된 방 ID, 0은 목적지 없음
        internal const int EquipmentCount = 4, SpellCount = 4, CoinCount = 4;
        internal const int NormalCount = EquipmentCount + SpellCount + CoinCount;
        internal const int Puppet = NormalCount + 1, Lion = Puppet + 1, Shop1 = Lion + 1, Shop2 = Shop1 + 1;

        // GDD-013 방 구성 개정, 상점2를 제외한 고정 순서
        internal const int ShopStage = 6, PuppetStage = 7, LastStage = NormalCount + 3;
        private const int StopPercent = 30;

        // 상점2를 제외한 진행 번호와 실제 체류 중인 방 ID
        public int number, current;

        // 클리어한 방의 비트 집합과 확정된 귀문 목적지
        public int cleared, left, right;

        // 경유 중에는 left에 이미 선택한 다음 전투방 유지
        internal bool Shop => current == Shop1 || current == Shop2;
        internal bool Two => right != 0;
        internal bool Complete => Shop || (cleared & Bit(current)) != 0;
        internal bool Won => current == Lion && Complete;


        // 첫 출격은 전투방에서 추첨하고 기존 2·3번 방 저장은 원래 사용하던 씬 편성 그대로 복원
        internal static FestivalRoute Start(int stage = 1)
        {
            // 이전 버전의 1~3번 전투 편성은 같은 순서로 보존
            var route = new FestivalRoute { number = stage };
            for (int id = 1; id < stage; id++) route.cleared |= Bit(id);
            route.current = stage > 1 ? stage : route.Draw(0);
            return route;
        }


        // 마지막 증원까지 처치한 뒤 딱 한 번 소비하고, 미선택 방은 다음 추첨에 유지
        internal FestivalRoute Clear()
        {
            if (Complete) return this;
            cleared |= Bit(current);
            if (number == LastStage) return this;

            // 같은 종류라도 서로 다른 방이면 두 귀문에 함께 등장 가능
            left = FixedRoom(number + 1);
            if (left == 0)
            {
                left = Draw(0);
                right = Draw(left);
            }
            return this;
        }


        // 두 사자의 이동 승인 이후 호스트가 경유 여부를 결정, 상점2에서 나올 때는 재추첨 금지
        internal FestivalRoute Move(int destination)
        {
            if (destination <= 0 || destination != left && destination != right)
                throw new System.InvalidOperationException("열리지 않은 전야제 귀문");

            // 7→8부터 14→15까지 각 이동마다 별도로 판정
            if (current != Shop2 && number >= PuppetStage && number < LastStage && Random.Range(0, 100) < StopPercent)
            {
                current = Shop2;
                left = destination;
                right = 0;
                return this;
            }

            // 상점1은 진행에 포함하고 입장부터 꼭두각시 귀문 하나만 개방
            number++;
            current = destination;
            left = right = 0;
            if (current == Shop1)
            {
                cleared |= Bit(Shop1);
                left = Puppet;
            }
            return this;
        }


        // 전체 15개 방 중 일반방 추첨을 사용하지 않는 세 곳
        internal static int FixedRoom(int stage) => stage switch
        {
            ShopStage => Shop1,
            PuppetStage => Puppet,
            LastStage => Lion,
            _ => 0
        };


#if UNITY_EDITOR
        // FestivalRoomTest.cs에서 새로 만든 진행의 일반 방만 지정한 맵으로 교체
        internal FestivalRoute WithTestMap(int id)
        {
            if (id < 1 || id > NormalCount || Complete || FixedRoom(number) != 0)
                throw new System.InvalidOperationException("일반 방 입장 시에만 테스트 맵을 지정할 수 있습니다.");

            // 앞에서 이미 소비된 맵은 이번에 추첨된 맵과 맞바꿔 완료 수와 남은 후보 유지
            if (!Available(id)) cleared = (cleared & ~Bit(id)) | Bit(current);
            current = id;
            return this;
        }


#endif
        // CampaignSave.cs에서 저장과 로드 양쪽에 적용하는 방 진행 검사
        internal bool Valid(int stage)
        {
            // 귀문 분기 도입 전의 슬롯에는 진행 번호만 존재
            if (current == 0)
                return stage >= 1 && stage <= 3 && number == 0 && cleared == 0 && left == 0 && right == 0;

            // 방 ID 범위와 상점 위치 검사
            if (stage != number || number < 1 || number > LastStage || current < 1 || current > Shop2 ||
                (cleared & ~(Bit(Shop2) - 2)) != 0) return false;
            if (current == Shop2)
            {
                if (number < PuppetStage || number >= LastStage) return false;
            }
            else if (FixedRoom(number) != (current > NormalCount ? current : 0)) return false;

            // 진행 수와 고정방의 완료 시점은 항상 일치, 상점2는 소비하지 않음
            int finished = Complete ? number : number - 1;
            if (((cleared & Bit(Shop1)) != 0) != (finished >= ShopStage) ||
                ((cleared & Bit(Puppet)) != 0) != (finished >= PuppetStage) ||
                ((cleared & Bit(Lion)) != 0) != (finished == LastStage)) return false;
            int count = 0;
            for (int id = 1; id <= Shop1; id++)
                if ((cleared & Bit(id)) != 0) count++;
            if (count != finished) return false;

            // 13번 클리어 후 일반방이 하나뿐이며, 경유 중에도 예약된 목적지는 한 곳
            if (!Complete || Won) return left == 0 && right == 0;
            int fixedRoom = FixedRoom(number + 1);
            if (fixedRoom != 0) return left == fixedRoom && right == 0;
            if (!Available(left)) return false;
            if (current == Shop2 || number == LastStage - 2) return right == 0;
            return Available(right) && right != left;
        }


        // 아직 소비하지 않은 전투방만 귀문 목적지로 허용
        private bool Available(int id) => id >= 1 && id <= NormalCount && (cleared & Bit(id)) == 0;


        // 방마다 독립된 소비 여부를 한 비트로 표현
        private static int Bit(int id) => 1 << id;


        // 전투방 종류별 고정 ID 범위
        private static int Group(int id) => id <= EquipmentCount ? 1 : id <= EquipmentCount + SpellCount ? 2 : 3;


        // 동일 종류의 서로 다른 방도 구분할 수 있는 두루마리와 귀문 공용 글자
        internal static string Name(int id)
        {
            if (id == Shop1) return "상점 1";
            if (id == Shop2) return "상점 2";
            if (id == Puppet) return "꼭두각시";
            if (id == Lion) return "광란의 사자탈";
            if (id == 0) return "";
            return Group(id) switch
            {
                1 => $"무기·요기 {id}",
                2 => $"요술 {id - EquipmentCount}",
                _ => $"엽전 {id - EquipmentCount - SpellCount}"
            };
        }


        // 후보만 된 방은 소모하지 않고 선택에서 제외할 ID만 일시적으로 걸러냄
        private int Draw(int excluded)
        {
            // 작은 고정 목록을 한 번 순회하며 유효한 각 방에 같은 선택 확률 부여
            int picked = 0, count = 0;
            for (int id = 1; id <= NormalCount; id++)
            {
                if (!Available(id) || id == excluded) continue;
                if (Random.Range(0, ++count) == 0) picked = id;
            }
            return picked;
        }
    }
}
