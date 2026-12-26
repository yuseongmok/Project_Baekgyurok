using UnityEngine;


namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        // Each exchange is NPC / player / NPC. Keep the speakers tied to the
        // character index even when Tab swaps the keyboard layouts.
        sealed class Contact
        {
            public readonly string title, name, role;
            public readonly string[][] lines;
            public Contact(string title, string[] gangrim, string[] ihyeon)
            {
                this.title = title;
                int split = title.IndexOf('·');
                name = title.Substring(0, split).Trim();
                role = title.Substring(split+1).Trim().Replace("  /  ", " · ");
                lines = new[] { gangrim, ihyeon };
            }
        }

        static readonly Contact[] Contacts = {
            new Contact("무철  ·  교위  /  훈련교관",
                new[] { "강림! 자네, 또 마지막 한 수를 생략했군.", "이겼으면 됐지, 뭘 더 합니까?", "뒤를 봐야지! 신참이 따라붙었는지!" },
                new[] { "이현! 목검 잡은 손에 힘 빼!", "예! 그런데 힘을 빼면 놓칠 것 같습니다!", "그럼 주워! 여기서 백 번 놓쳐 봐야 실전에서 한 번을 안 놓친다." }),
            new Contact("철산  ·  대장장이",
                new[] { "칼 줘 봐. …또 등으로 받았군.", "날이 상하면 영감이 잔소리하잖소.", "등도 내가 벼렸다. 다음엔 좀 피해." },
                new[] { "주먹 펴 봐. …물집 잡혔네.", "제가 아직 검을 제대로 못 잡아서요.", "자루가 네 손에 크다. 깎아 줄 테니 잠깐 있어." }),
            new Contact("서겸  ·  도위  /  명부관리관",
                new[] { "강림 사자. 어제 보고서에 한 줄이 비었습니다.", "허, 빈칸 하나도 못 지나치십니까?", "귀환 인원란입니다. 두 분이 돌아오셨다는 기록은 남겨야지요." },
                new[] { "정급 사자 이현. 본인 이름 옆에 수결을 남기십시오.", "여기 선임님 것까지 제가 해 둬도 됩니까?", "안 됩니다. 본인이 직접 돌아와서 쓰는 게 원칙입니다." }),
            new Contact("태겸  ·  총위  /  사령관",
                new[] { "강림. 복무가 이레 남았지.", "사령관님도 세고 계셨습니까?", "네가 데려간 신참이 혼자 돌아오는 일은 없어야 한다. 명령이다." },
                new[] { "이현. 이 지도에서 가장 먼저 익혀야 할 길이 어디지?", "목표까지 가장 빨리 갈 수 있는 길입니다!", "돌아오는 길이다. 누군가를 구했다면 데리고 나와야 할 것 아닌가." }),
            new Contact("덕수  ·  교위  /  행정보급관",
                new[] { "강림, 이거 받아. 자네 몫까지 두 꾸러미야.", "하나면 되는데요. 짐만 늘겠네.", "자네가 제 몫까지 신참한테 줄 걸 내가 몰라? 얼른 챙겨." },
                new[] { "이현아, 보급품 수령할 때 뭘 먼저 하랬지?", "수량 확인하고 장부에 서명합니다!", "그래. 그러니 그 꾸러미 좀 열어 봐. 엿 한 봉지는 장부에 적지 말고." }),
            new Contact("연화  ·  도위  /  군의관",
                new[] { "강림 사자님, 왼팔 좀 들어 보세요.", "이 정도는 자고 일어나면 멀쩡합니다.", "그 말씀, 어제도 하셨어요. 앉으세요. 이번엔 제가 확인할게요." },
                new[] { "이현 씨. 숨부터 고르세요. 무슨 일이죠?", "선임님이 자꾸 왼팔을 감추십니다. 괜찮다고만 하셔서…", "잘 봤어요. 제가 모셔 올게요. 이현 씨도 그동안 여기서 좀 쉬어요." }),
            new Contact("경비병  ·  훈련장 경계",
                new[] { "교관님이 선임 시범을 찾으십니다.", "난 못 봤다고 해 주게.", "이미 이쪽을 보고 계십니다." },
                new[] { "훈련 중엔 저 붉은 띠 뒤로 서십시오.", "목검이 여기까지 날아옵니까?", "어제는 제 투구가 날아갔습니다." }),
            new Contact("경비병  ·  귀문 좌측 경계",
                new[] { "귀문 앞 이상 없습니다.", "자네, 한숨도 못 잔 얼굴인데.", "교대까지 반 시진입니다. 그때까진 눈 뜨고 있겠습니다." },
                new[] { "귀문은 저 계단 위에 있습니다.", "지금 바로 올라가도 됩니까?", "동료와 보폭을 맞추십시오. 계단 위에선 발밑이 잘 안 보입니다." }),
            new Contact("경비병  ·  귀문 우측 경계",
                new[] { "오늘따라 귀문 너머가 조용합니다.", "그래서 더 신경 쓰이지?", "예. 작은 소리라도 들리면 바로 보고하겠습니다." },
                new[] { "방금 누가 부르는 소리 들으셨습니까?", "예. 제 이름을 부른 것 같았는데요.", "귀문 너머에서 들리는 소리엔 대답하지 마십시오." }),
            new Contact("경비병  ·  본부 외곽 경계",
                new[] { "순찰 나오셨습니까?", "그냥 좀 걷고 싶어서. 여기선 멀리까지 보이잖나.", "그럼 잠시 같이 보시죠. 저 너머 불빛이 참 좋습니다." },
                new[] { "여기서부터는 외곽 경계 구역입니다.", "길을 잘못 들었나 봅니다. 의무실이 어디죠?", "왼쪽으로 가시면 약 달이는 냄새가 날 겁니다." })
        };

        SpriteRenderer ContactActor(int id)
        {
            switch (id)
            {
                case 0: return drill;
                case 1: return smith;
                case 2: return registry;
                case 3: return commander;
                case 4: return supply;
                case 5: return medic;
                default: return guards[id - 6];
            }
        }

        float ContactX(int id) => id < 6 ? ContactActor(id).transform.position.x : ContactActor(id).bounds.center.x;

        int Nearby(int player)
        {
            var p = walkers[player];
            if (p.stairs > 0 || p.y > 0 || p.dash > 0 || p.strike >= 0) return -1;
            int nearest = -1;
            float range = 44.01f;
            for (int id = 0; id < Contacts.Length; id++)
            {
                var actor = ContactActor(id);
                if (!actor || !actor.enabled) continue;
                float distance = Mathf.Abs(p.x - ContactX(id)) * 32;
                if (distance >= range) continue;
                nearest = id;
                range = distance;
            }
            return nearest;
        }

        void EndTalk(int i)
        {
            walkers[i].contact = -1;
            walkers[i].page = 0;
        }

        bool HandleTalk(int i, bool pressed, bool cancel, float dt)
        {
            int id = walkers[i].contact;
            if (id < 0)
            {
                if (cancel || !pressed || (id = Nearby(i)) < 0) return false;
                walkers[i].contact = id;
                walkers[i].page = 0;
                BeginSpeech(i);
            }
            else if (cancel || !ContactActor(id))
            {
                EndTalk(i);
                return true;
            }
            else
            {
                bool revealing = PortraitMode && Reveal(i,pressed,dt);
                if (pressed && !revealing)
                {
                    if (++walkers[i].page >= Contacts[id].lines[i].Length)
                    {
                        EndTalk(i);
                        return true;
                    }
                    BeginSpeech(i);
                }
            }
            ref var p = ref walkers[i];
            p.climb = 0;
            p.dir = ContactX(id) < p.x ? -1 : 1;
            Step(i, 0, false, false, false, dt);
            return true;
        }

        GUIStyle talkStyle;
        static readonly Color GoldInk = new Color(1,.81f,.46f);
        static readonly Color BlueInk = new Color(.41f,.91f,1);
        static readonly Color Paper = new Color(1,.95f,.85f);
        static readonly Color Shadow = new Color(.075f,.045f,.10f,.96f);

        static void FillTalk(Rect rect, Color color)
        {
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = saved;
        }

        void TalkLabel(Rect rect, string text, float size, Color color, TextAnchor align)
        {
            talkStyle.fontSize = Mathf.RoundToInt(size);
            talkStyle.normal.textColor = color;
            talkStyle.alignment = align;
            GUI.Label(rect, text, talkStyle);
        }

        string TalkKey(int i) => online ? "A" : i == selected ? "F" : "Enter";
        static string PlayerName(int i) => i == 0 ? "강림" : "이현";

        void DrawConversations(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = area.width / 640f;
            int a = walkers[0].contact, b = walkers[1].contact;
            bool showGangrim = !online || selected == 0, showIhyeon = !online || selected == 1;
            if (!showGangrim) a = -1;
            if (!showIhyeon) b = -1;
            int first = showGangrim && a < 0 ? Nearby(0) : -1, second = showIhyeon && b < 0 ? Nearby(1) : -1;
            if (first < 0 && second < 0 && a < 0 && b < 0) return;
            if (talkStyle == null)
            {
                if (!font) font = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR"},18);
                talkStyle = new GUIStyle(GUIStyle.none){font=font, wordWrap=true, clipping=TextClipping.Clip};
            }
            GUI.BeginGroup(new Rect(area.x,Screen.height-area.yMax,area.width,area.height));
            if (ShowingPortraits)
            {
                for (int i=0;i<2;i++)
                    if ((i==0?a:b)>=0) DrawPortraitTalk(i,area,a>=0 && b>=0);
                GUI.EndGroup();
                return;
            }
            if (showSigns)
            {
                Rect last = default;
                for (int i=0; i<2; i++)
                {
                    int id = i==0 ? first : second;
                    if (id<0 || (i==1 && first==second)) continue;
                    bool shared = first==second;
                    var actor = ContactActor(id);
                    float x = (ContactX(id)-view.transform.position.x)*32+320;
                    float y = 180-actor.transform.position.y*32-109;
                    float width = 144;
                    bool yard=id==0 && (CanTrain() || (online && selected==1));
                    Rect tag = new Rect(Mathf.Clamp(x-width/2,3,637-width)*s,(y-(yard?14:0))*s,width*s,(yard?44:30)*s);
                    if (tag.Overlaps(last)) tag.y=last.yMin-32*s;
                    last=tag;
                    FillTalk(tag, Shadow);
                    FillTalk(new Rect(tag.x,tag.y,tag.width,s),GoldInk);
                    TalkLabel(new Rect(tag.x,tag.y+2*s,tag.width,14*s),Contacts[id].title,9*s,Paper,TextAnchor.MiddleCenter);
                    if(yard)TalkLabel(new Rect(tag.x,tag.y+28*s,tag.width,14*s),
                        online && selected==1?"방장이 훈련장 입장 가능":online?"[E] 함께 훈련장 입장":"[E] 훈련장 입장",
                        9*s,GoldInk,TextAnchor.MiddleCenter);
                    for (int j=0;j<2;j++)
                    {
                        if (!shared && j!=i) continue;
                        float w = shared ? tag.width/2 : tag.width;
                        TalkLabel(new Rect(tag.x+(shared?j*w:0),tag.y+15*s,w,13*s),
                            PlayerName(j)+" ["+TalkKey(j)+"] 대화",8*s,j==0?GoldInk:BlueInk,TextAnchor.MiddleCenter);
                    }
                }
            }
            bool dual = a>=0 && b>=0;
            for (int i=0;i<2;i++)
            {
                int id=i==0?a:b;
                if (id<0) continue;
                int page=walkers[i].page;
                var npc=Contacts[id];
                string[] lines=npc.lines[i];
                Color accent=i==0?GoldInk:BlueInk;
                float width=dual?304:398;
                float left=dual?12+312*i:121;
                Rect box=new Rect(left*s,12*s,width*s,84*s);
                FillTalk(box,Shadow);
                FillTalk(new Rect(box.x,box.y,box.width,s),accent);
                TalkLabel(new Rect(box.x+10*s,17*s,(width-20)*s,14*s),npc.title+"    /    "+PlayerName(i),10*s,accent,TextAnchor.MiddleLeft);
                string speaker=page==1?PlayerName(i):npc.name;
                TalkLabel(new Rect(box.x+10*s,32*s,(width-20)*s,40*s),speaker+"   “"+lines[page]+"”",12*s,Paper,TextAnchor.MiddleLeft);
                string next=page+1==lines.Length?"종료":"다음";
                TalkLabel(new Rect(box.x+10*s,76*s,(width-20)*s,14*s),
                    (page+1)+" / "+lines.Length+"      ["+TalkKey(i)+"] "+next+"     [Esc] 닫기",9*s,accent,TextAnchor.MiddleRight);
            }
            GUI.EndGroup();
        }
    }
}

