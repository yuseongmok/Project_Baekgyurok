using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Baekgyurok.Playground
{
    public sealed class CourtBriefing : MonoBehaviour
    {
        [SerializeField] Camera lens;
        [SerializeField] SpriteRenderer commander;
        [SerializeField] Texture2D commanderSheet;
        [SerializeField] AudioSource hall, paper, keys;
        [SerializeField] CanvasGroup dialogue;
        [SerializeField] RectTransform portrait;
        [SerializeField] Text speech, prompt;

        static readonly string[] Report =
        {
            "전 사자는 들으라.\n오늘 밤, 이승과 저승을 가르던 경계가 무너졌다.",
            "그 틈으로 지옥에 갇혀 있던 요괴들이 빠져나갔다.\n놈들은 이미 이승에 발을 들였다.",
            "강림과 이현이 귀문 앞에서 막아 낸 흑귀도\n그중 하나다.",
            "지금 이 순간에도 산 자들이 위험하다.\n각 조는 즉시 이승으로 출동하라.",
            "백성을 지키고, 탈주한 요괴들을 제압해\n지옥으로 송환하라!"
        };

        const float CloseShot=1.8f, Unroll=2.55f, ReportStart=4.25f;
        readonly Sprite[] poses=new Sprite[20];
        float clock, nextLetter, release=-1;
        int page, letters;
        Vector3 widePosition;
        float wideSize;
        Vector2 portraitHome;
        Font face;

        void Awake()
        {
            widePosition=lens.transform.position;
            wideSize=lens.orthographicSize;
            portraitHome=portrait.anchoredPosition;
            for(int i=0;i<poses.Length;i++)
                poses[i]=Sprite.Create(commanderSheet,new Rect(i%5*96,(3-i/5)*96+8,96,56),
                    new Vector2(32f/96,.5f),32,0,SpriteMeshType.FullRect);
            face=Font.CreateDynamicFontFromOSFont(new[]{"Batang","바탕","Malgun Gothic","AppleMyungjo","Noto Serif CJK KR"},32);
            foreach(var label in dialogue.GetComponentsInChildren<Text>(true))label.font=face;
            dialogue.alpha=0;
            nextLetter=ReportStart+.28f;
            hall.volume=0;
            hall.Play();
        }

        void Update()
        {
            var k=Keyboard.current;
            bool advance=(k!=null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                || (Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame)
                || (Gamepad.current!=null && Gamepad.current.buttonSouth.wasPressedThisFrame);
            Tick(Time.deltaTime,advance);
        }

        void Tick(float delta,bool advance)
        {
            float previous=clock;
            clock+=delta;
            hall.volume=.105f*Mathf.SmoothStep(0,1,clock);
            if(previous<Unroll && clock>=Unroll)paper.Play();
            if(previous<CloseShot && clock>=CloseShot)
            {
                lens.orthographicSize=wideSize*.5f;
                lens.transform.position=widePosition+new Vector3(81,-41,0)/32;
            }
            if(release>=0)
            {
                float age=clock-release;
                dialogue.alpha=1-Mathf.SmoothStep(0,1,age/.25f);
                commander.sprite=poses[14+Mathf.Clamp((int)((age-.34f)*8),0,5)];
                if(age>=1.35f)
                {
                    commander.sprite=poses[0];
                    lens.transform.position=widePosition;
                    lens.orthographicSize=wideSize;
                    dialogue.gameObject.SetActive(false);
                    enabled=false;
                }
                return;
            }
            if(clock<Unroll)commander.sprite=poses[Mathf.Min(3,(int)(clock*1.5f))];
            else if(clock<ReportStart)commander.sprite=poses[Mathf.Min(12,4+(int)((clock-Unroll)*8))];
            else
            {
                commander.sprite=poses[12+((int)((clock-ReportStart)*1.5f)%2)];
                dialogue.alpha=Mathf.SmoothStep(0,1,(clock-ReportStart)/.28f);
                portrait.anchoredPosition=portraitHome+Vector2.left*(32*(1-dialogue.alpha));
                if(dialogue.alpha<1)return;
                Read(advance);
            }
        }

        void Read(bool advance)
        {
            string line=Report[page];
            if(advance && letters==line.Length)
            {
                if(page==Report.Length-1)
                {
                    release=clock;
                    return;
                }
                line=Report[++page];
                letters=0;
                nextLetter=clock;
            }
            else if(advance)letters=line.Length;
            else if(clock<nextLetter || letters==line.Length)return;

            bool sound=false;
            while(letters<line.Length && clock>=nextLetter)
            {
                char ch=line[letters++];
                sound|=char.IsLetterOrDigit(ch) && letters%2==1;
                nextLetter+=ch switch { '.' or '!' => .26f, ',' => .14f, ' ' => .018f, '\n' => .12f, _ => .058f };
            }
            if(sound){keys.time=.044f;keys.Play();}
            speech.text=line.Substring(0,letters);
            string action=letters<line.Length?"전체 보기":page==Report.Length-1?"닫기":"다음";
            prompt.text=$"{page+1} / {Report.Length}      Space  ·  {action}";
        }

        void OnDestroy()
        {
            foreach(var sprite in poses)if(sprite)Destroy(sprite);
            if(face)Destroy(face);
        }
    }
}
