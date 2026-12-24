using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        [Header("Night hall dialogue • F2 toggles preview during play")]
        [SerializeField] bool useC3Dialogue;
        [SerializeField] Texture2D c3TaegyeomGangrim, c3YeonhwaIhyeon;
        [SerializeField] Texture2D c3MucheolCheolsan, c3SeogyeomDeoksu;
        [SerializeField] Texture2D c3GateSentries, c3OuterSentries, c3Panel;

        // Each pair has two square, inward-facing portraits. Flip the right-hand
        // half when its character takes the NPC position on the left.
        Texture2D PortraitPair(int id, out bool second)
        {
            second = id == 1 || id == 4 || id == 8 || id == 9;
            switch (id)
            {
                case 0: case 1: return c3MucheolCheolsan;
                case 2: case 4: return c3SeogyeomDeoksu;
                case 3: return c3TaegyeomGangrim;
                case 5: return c3YeonhwaIhyeon;
                case 7: case 8: return c3GateSentries;
                default: return c3OuterSentries;
            }
        }

        bool PortraitMode => useC3Dialogue && c3Panel && c3TaegyeomGangrim
            && c3YeonhwaIhyeon && c3MucheolCheolsan && c3SeogyeomDeoksu
            && c3GateSentries && c3OuterSentries;

        bool ShowingPortraits => PortraitMode && (online ? walkers[selected].contact >= 0 : walkers[0].contact >= 0 || walkers[1].contact >= 0);

        sealed class Speech
        {
            public float started;
            public int count;
            public string line, visible;

            public void Display(string value, int letters)
            {
                if (line != value || count > letters) started = Time.unscaledTime;
                if (line != value || count != letters) visible = value.Substring(0, letters);
                line = value;
                count = letters;
            }
        }

        // Keep the reveal cursor in tick state so a replayed press cannot skip a page.
        bool Reveal(int i, bool skip, float dt)
        {
            ref var p = ref walkers[i];
            string line = Contacts[p.contact].lines[i][p.page];
            if (p.letters == line.Length) return false;
            if (skip) p.letters = line.Length;
            p.nextLetter -= dt;
            while (p.letters < line.Length && p.nextLetter <= 0)
            {
                char ch = line[p.letters++];
                p.nextLetter += ch == '.' || ch == '?' || ch == '!' || ch == '…' ? .26f
                    : ch == ',' ? .14f : ch == ' ' ? .018f : .047f;
            }
            return true;
        }

        readonly Speech[] speech = { new Speech(), new Speech() };
        Font c3Font;
        GUIStyle c3Text;
        static readonly Color C3Gold = new Color(1,.84f,.6f);
        static readonly Color C3White = new Color(1,.95f,.85f);

        void BeginSpeech(int i)
        {
            walkers[i].letters = 0;
            walkers[i].nextLetter = .14f;
        }

        void TogglePortraits()
        {
            useC3Dialogue = !useC3Dialogue;
            for (int i=0;i<2;i++)
                if (walkers[i].contact>=0) Reveal(i,true,0);
        }

        static void Art(Rect rect, Texture2D texture, Rect uv, Color color)
        {
            var saved=GUI.color;
            GUI.color=color;
            GUI.DrawTextureWithTexCoords(rect,texture,uv,true);
            GUI.color=saved;
        }

        static void ActorArt(Texture2D sheet, bool second, bool right, float focus, float entrance, float scale)
        {
            float size=Mathf.Lerp(516,600,focus);
            float x=right ? 1326-size : -42;
            x+=(right?1:-1)*32*(1-entrance);
            float y=Mathf.Lerp(115,54,focus);
            var uv = second && !right ? new Rect(1,0,-.5f,1) : new Rect(second ? .5f:0,0,.5f,1);
            Art(new Rect(x*scale,y*scale,size*scale,size*scale),sheet,uv,
                Color.Lerp(new Color(.60f,.52f,.68f),Color.white,focus));
        }

        void DrawPortraitTalk(int i, Rect area, bool dual)
        {
            int id=walkers[i].contact, page=walkers[i].page;
            var current=speech[i];
            bool reply=page==1;
            float age=Time.unscaledTime-current.started;
            float blend=Mathf.SmoothStep(0,1,age/.18f);
            float focus=page==0?1:reply?1-blend:blend;
            float s=area.width/(dual?2560f:1280f);
            GUI.BeginGroup(new Rect(dual?i*1280*s:0,0,1280*s,720*s));
            FillTalk(new Rect(0,0,1280*s,720*s),new Color(.06f,.035f,.1f,dual ? .77f:.42f));
            var pair=PortraitPair(id,out bool second);
            ActorArt(pair,second,false,focus,page==0?blend:1,s);
            ActorArt(i==0?c3TaegyeomGangrim:c3YeonhwaIhyeon,true,true,1-focus,page==0?blend:1,s);
            Art(new Rect(0,0,1280*s,720*s),c3Panel,reply?new Rect(1,0,-1,1):new Rect(0,0,1,1),Color.white);

            var contact=Contacts[id];
            string name=reply?PlayerName(i):contact.name;
            string rank=reply?(i==0?"갑급  ·  저승사자":"정급  ·  저승사자"):contact.role;
            float x=reply?899:117;
            TalkLabel(new Rect(x*s,464*s,103*s,54*s),name,(dual?32:29)*s,C3White,TextAnchor.MiddleCenter);
            FillTalk(new Rect((x+106)*s,481*s,s,22*s),C3Gold);
            TalkLabel(new Rect((x+111)*s,465*s,159*s,54*s),rank,(dual?21:18)*s,C3Gold,TextAnchor.MiddleCenter);

            if (c3Text==null)
            {
                c3Font=Font.CreateDynamicFontFromOSFont(new[]{"Batang","바탕","Malgun Gothic","AppleMyungjo","Noto Serif CJK KR"},32);
                c3Text=new GUIStyle(GUIStyle.none){font=c3Font?c3Font:font,alignment=TextAnchor.UpperLeft,
                    wordWrap=true,clipping=TextClipping.Clip,fontStyle=FontStyle.Bold};
                c3Text.normal.textColor=C3White;
            }
            c3Text.fontSize=Mathf.Max(1,Mathf.RoundToInt((dual?38:32)*s));
            GUI.Label(new Rect(87*s,529*s,1106*s,104*s),current.visible,c3Text);
            for(int k=0;k<3;k++)
            {
                float size=(k==page?10:6)*s;
                var center=new Vector2((110+k*21)*s,653*s);
                var matrix=GUI.matrix;
                GUIUtility.RotateAroundPivot(45,center);
                FillTalk(new Rect(center.x-size/2,center.y-size/2,size,size),k==page?C3Gold:new Color(.47f,.26f,.26f));
                GUI.matrix=matrix;
            }
            string action=current.count<current.line.Length?"펼치기":page==2?"종료":"다음";
            TalkLabel(new Rect(200*s,630*s,386*s,46*s),dual?PlayerName(i):"Esc  닫기",
                (dual?30:19)*s,dual?(i==0?GoldInk:BlueInk):C3Gold,TextAnchor.MiddleLeft);
            TalkLabel(new Rect(815*s,630*s,349*s,46*s),"["+TalkKey(i)+"]  "+action,
                (dual?32:22)*s,C3Gold,TextAnchor.MiddleRight);
            FillTalk(new Rect(1184*s,636*s,18*s,32*s),new Color(.65f,.14f,.18f));
            TalkLabel(new Rect(1180*s,635*s,26*s,31*s),"◇",16*s,C3Gold,TextAnchor.MiddleCenter);
            GUI.EndGroup();
        }
    }
}

