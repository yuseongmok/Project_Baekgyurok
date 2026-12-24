using UnityEngine;
using static UnityEngine.Mathf;
namespace Baekgyurok.Playground
{
    public sealed partial class ConscriptionOpening
    {
        [SerializeField] Texture2D quarters=null, quartersLines=null;
        [SerializeField] bool startInQuarters=false;
        // Only recorded material. Keep the long ambience out of the short PCM edit.
        static readonly (float start,float end,float gain,float attack,float release)[] roomTracks={
            (0,RoomLength,1,0,.15f),
            (0,RoomLength,.115f,1.12f,1.18f),
            (1.08f,3.24f,.4f,.04f,.39f),
            (28.58f,34.09f,.19f,.96f,.89f)
        };
        void RoomSound(float t)
        {
            for(int i=0;i<roomTracks.Length;i++){
                var voice=voices[i];
                if(!voice)continue;
                var cue=roomTracks[i];
                float gain=cue.gain*(cue.attack>0?Ease(t,cue.start,cue.start+cue.attack):1)
                    *(1-Ease(t,cue.end-cue.release,cue.end));
                if(i==1){
                    float hush=Max(Pulse(t,17.85f,19.85f,.62f),Pulse(t,24.83f,26.81f,.52f));
                    gain*=1-.49f*hush-.22f*Pulse(t,28.37f,34.35f,.71f);
                }
                voice.volume=gain;
                if(i>=2)voice.panStereo=Bearing(Walker(0,t),t)*(i==2?.44f:.13f);
            }
        }
        void ScheduleQuarters()
        {
            var mix=new float[2*detailRate*RoomLength];
            MixRecording(typing,false,mix);
            MixRecording(footsteps,true,mix);
            detailMix=AudioClip.Create("전입신고",mix.Length/2,2,detailRate,false);
            detailMix.SetData(mix,0);
            var audio=GetComponent<AudioSource>();
            var clips=new[]{detailMix,courtAmbience,teleport,heartbeat};
            voices=new AudioSource[clips.Length];
            for(int i=0;i<clips.Length;i++){
                var clip=clips[i];
                if(!clip||!clip.LoadAudioData())continue;
                var voice=voices[i]=i==0?audio:gameObject.AddComponent<AudioSource>();
                voice.outputAudioMixerGroup=audio.outputAudioMixerGroup;
                voice.playOnAwake=false;voice.loop=false;voice.spatialBlend=0;
                voice.clip=clip;voice.panStereo=0;
            }
            RoomSound(0);
            startDsp=AudioSettings.dspTime+.2;
            for(int i=0;i<voices.Length;i++)if(voices[i]){
                voices[i].PlayScheduled(startDsp+roomTracks[i].start);
                voices[i].SetScheduledEndTime(startDsp+roomTracks[i].end);
            }
        }
        const int RoomLength=45;
        bool inQuarters;
        Color32[] roomSheet;
        static readonly (float start,float end,int id,int x)[] roomCues={
            (.65f,2.55f,0,320),(3.18f,5.42f,1,0),(5.76f,7.47f,2,407),
            (7.82f,8.98f,3,0),(14.65f,17.96f,4,407),(19.54f,21.6f,5,493),
            (22.08f,25.14f,6,407),(26.32f,27.92f,7,493),(28.76f,32.42f,8,493),
            (33.31f,35.92f,9,0),(36.63f,39.69f,10,493),(40.22f,43.16f,11,493)
        };
        void PrepareRoom(Color32[] sheet,Color32[] text)
        {
            inQuarters=true;roomSheet=sheet;lettering=text;
            System.Array.Copy(sheet,sheet.Length-W*H,backdrop,0,W*H);
            for(int i=0;i<W;i++){shade[i]=0;fromLeft[i]=.35f;fromRight[i]=.3f;}
            PrepareDialogue();
            PrepareSalute();
            PrepareDeparture();
            PrepareWalks();
            PrepareEscortTurn();
        }
        // Contact frame (24 Hz) and cumulative travel in native pixels.
        // The last two contacts shorten the stride without sliding the planted foot.
        static readonly (int frame,int px)[][] march={
            new (int,int)[]{(219,0),(225,8),(230,18),(235,29),(240,41),(245,53),(250,65),
                (255,77),(260,89),(265,101),(270,113),(275,125),(280,137),(285,149),
                (290,161),(295,173),(300,185),(305,197),(311,208),(318,218),(325,225)},
            new (int,int)[]{(212,0),(220,11),(226,25),(232,40),(238,55),(244,70),
                (250,85),(256,100),(262,115),(268,130),(274,145),(280,160),(286,175),
                (292,190),(299,204),(307,216),(315,225)},
            new (int,int)[]{(226,0),(234,10),(240,23),(246,36),(252,49),(258,62),
                (264,75),(270,88),(276,101),(282,114),(288,127),(294,140),(300,153),
                (306,166),(312,179),(318,192),(324,205),(330,217),(336,225)}
        };
        static int Travel(int who,float t,out int beat,out float phase){
            var path=march[who];
            float f=t*24;
            beat=0;
            while(beat<path.Length-2&&f>=path[beat+1].frame)beat++;
            phase=InverseLerp(path[beat].frame,path[beat+1].frame,f);
            float p=phase;
            if(beat==0)p*=.5f+.5f*p;
            if(beat==path.Length-2)p*=1.5f-.5f*p;
            return R(Lerp(path[beat].px,path[beat+1].px,p));
        }
        static int Walker(int who,float t)=>(who==0?135:who==1?193:82)+Travel(who,t,out _,out _);
        static int BootOffset(int who,int beat,float phase,int travel,bool left){
            var path=march[who];
            int Contact(int n){
                if(n<0)return -6;
                if(n==0)return 6;
                if(n==path.Length-2)return path[n+1].px-6;
                if(n==path.Length-1)return path[n].px+6;
                return (path[n].px+path[n+1].px)/2;
            }
            int planted=Contact(beat);
            int landing=R(Lerp(Contact(beat-1),Contact(beat+1),Ease(phase,0,1)));
            return (left==(beat%2==0)?landing:planted)-travel-(left?-6:6);
        }
        static int Speaker(int x,float t)=>x==493?ChiefX:Walker(x==407?1:0,t);
        void RoomCamera(float t){
            // Cut in the gaps between bubbles. Keep the lead on screen during the reveal.
            if(t<2.85f)cinema.Focus(320,180,1);
            else if(t<18.38f)cinema.Focus(PixelCinema.Pan(t,8.91f,14.31f,164,431),222,2);
            else if(t<28.36f)cinema.Focus(484,230,3);
            else cinema.Focus(449-20*Pulse(t,32.47f,36.58f,.78f),225,2);
        }
        void RoomListener(){
            for(int i=0;i<=AudioFrames;i++){
                RoomCamera(i/24f);
                zoom[i]=cinema.Scale;centreX[i]=cinema.Left+W/(2f*cinema.Scale);
            }
        }
        // Top-down coordinates in the 84-row actor strip below the room.
        Color32 RoomPixel(int x,int y)=>roomSheet[roomSheet.Length-(425+y)*W+x];

        // His shoulder rests against the west edge of the right pillar.
        const int ChiefX=545;
        static readonly (float until,int cell)[] chiefAct={
            (18.67f,0),(18.86f,1),(19.08f,2),(19.21f,3),(21.16f,4),
            (21.29f,3),(25.49f,4),
            // Wait for the assignment to sink in, then look back at the escort.
            (25.64f,3),(27.13f,5),(27.32f,4),(27.5f,6),(27.7f,7),
            (27.94f,8),(30.65f,9),(30.94f,8),(33.31f,7),(33.49f,6),
            (35.78f,4),(35.97f,6),(39.26f,7),(39.44f,6),(40.79f,4),
            (41.02f,8),(42.14f,9),(42.38f,8),(43.29f,7)
        };
        // The head leads the turn. The back of the coat crosses the shoulders
        // before the trailing hem settles on the other side.
        readonly Color32[][] departurePoses=new Color32[11][];
        readonly bool[][] departureBoots=new bool[11][];
        readonly Color32[][] releasePoses=new Color32[4][];
        void PrepareDeparture(){
            // Back view, from the high collar down to the split and worn braid.
            string[] back={
                ".........01112221110",
                ".......012333323332210",
                ".....0123443322233443210",
                "....012433222111222334320",
                "...01233211110001111223320",
                "...01667766621112266677610",
                "...06789887766666778898610",
                "...0167666788888887667610",
                "...0112211166777761112210",
                "...0122110123322210112210",
                "...0122100124322210012210",
                "...01211012332112210112210",
                "..012210012321012210112210",
                "..012110123210012321011220",
                "..0121001232100123210012210",
                ".01221012321001123221011210",
                ".012101232110011122210012210",
                ".012101321100121012321011210",
                "01221013211012210123210012210",
                "01210132110123210112221011210",
                "01210132101232110012321001210",
                "06101321012321100011232101160",
                "07867321123211006101233216780",
                ".0689876732110068610126789860",
                "..06768898761067886016887660",
                "..06116678760066167667661160",
                "...610116661061..0166100160",
                "...60..0610060....060...06",
                "........60..6......6",
                "........6"};
            string[] hair={
                "01233443333210","02345533454320","12343432343421",
                "01232322232310",".012211112210.","..0110000110..","...02344320..."};
            int[] silver={0x21182e,0x6f5070,0x997299,0xbb96ac,0xe0c4cb,0xfff9ee};
            int[] cloth={0x100c19,0x3a081d,0x2d203a,0x392941,0x503853,0x450e21,0x76102a,0xb32238,0xd98a4a,0xf6b67f};
            int[] sweep={0,14,12,10,7,4,0,-5,-10,-14,0};
            int[] tail={0,15,13,10,6,1,-4,-8,-12,-15,0};
            for(int k=0;k<departurePoses.Length;k++){
                var cell=departurePoses[k]=new Color32[64*56];
                var boots=departureBoots[k]=new bool[cell.Length];
                int dir=k<5?-1:1,angle=Abs(k-5);
                bool baseLayer=true;
                void Put(int x,int y,Color32 c){
                    if(c.a==0)return;
                    int i=(y-28)*64+32+x;
                    cell[i]=c;
                    boots[i]=baseLayer&&y>=77;
                }
                for(int v=28;v<=83;v++)for(int u=22;u<64;u++){
                    if(v>=77){
                        if(u<39)continue;
                        // Pivot each boot while it is unweighted.
                        int x=u-48;
                        if(k>=3&&k<=6){
                            if(x<0){Put(x,v,RoomPixel(u,v));Put(-x,v,RoomPixel(u,v));}
                            continue;
                        }
                    }else if(angle<5){
                        if(v>40&&v<=49)continue;
                        if(v>=50&&u<39)continue;
                        if(v>=50&&v<=66&&angle<3&&u>55)continue;
                    }
                    Put(dir*(u-48),v,RoomPixel(u,v));
                }
                if(angle==5)continue;
                baseLayer=false;
                for(int j=0;j<back.Length;j++){
                    float fall=Ease(j,0,26);
                    int drift=R(sweep[k]*fall-dir*angle*.68f*(1-fall));
                    // Compress the far fold on the three-quarter poses.
                    float width=1-angle*.075f;
                    for(int u=0;u<back[j].Length;u++){
                        char p=back[j][u];if(p=='.')continue;
                        int x=R((u-14)*width)+drift;
                        int lift=R(fall*angle*.8f*Clamp01((14-dir*(u-14))/24f));
                        Put(x,49+j-lift,GateInk(cloth[p-'0']));
                    }
                }
                for(int j=0;j<hair.Length;j++)for(int u=0;u<14;u++){
                    char p=hair[j][u];if(p=='.')continue;
                    int x=u-7;
                    if(angle>=3&&dir*x>=(angle==4?1:4))
                        Put(x,41+j,RoomPixel(48+dir*x,41+j));
                    else Put(x,41+j,GateInk(silver[p-'0']));
                }
                for(int x=-6;x<=5;x++){
                    Put(x,48,GateInk(cloth[Abs(x)>4?0:3]));
                    Put(x,49,GateInk(cloth[Abs(x)>3?2:0]));
                }
                int len=Max(11,Abs(tail[k])+2);
                for(int j=0;j<len;j++){
                    float f=j/(float)(len-1);
                    int x=R(tail[k]*f-dir*angle*.65f*(1-f)+1.6f*Sin(PI*f));
                    int y=48+R((11-angle*1.25f)*f);
                    string row=j==0?"01110":f<.62f?"02341":f<.85f?"1341":"12";
                    for(int i=0;i<row.Length;i++)Put(x+i-2,y,GateInk(silver[row[i]-'0']));
                }
            }
            PrepareRelease();
        }
        void PrepareRelease(){
            // Offset from upright at the collar. Keep the soles and coat hem planted.
            int[] offset={3,2,1,0};
            for(int k=0;k<releasePoses.Length;k++){
                var pose=releasePoses[k]=new Color32[64*56];
                for(int y=0;y<56;y++)for(int x=-29;x<=30;x++){
                    int dx=R(offset[k]*(1-Ease(y,32,46)));
                    pose[y*64+32+x]=departurePoses[0][y*64+32+x-dx];
                }
            }
            // Each row starts at the outside of the far cuff. Recut both sleeves
            // with the belt visible between them as the near elbow opens.
            const string keys="1a29ghj3456ldqop";
            int[] ink={0x100c19,0x21182e,0x191326,0x2d203a,0x392941,0x503853,
                0x875044,0xb56643,0xd37a60,0xffd58e,0xf6b67f,0x3a081d,0x5a302d,0x420d16,0xd98a4a,0x843b32};
            void Cut(int k,int y,int x,params string[] rows){
                var pose=releasePoses[k];
                foreach(string row in rows){
                    int i=y++*64+32+x;
                    foreach(char p in row)pose[i++]=p=='.'?default:GateInk(ink[keys.IndexOf(p)]);
                }
            }
            Cut(0,27,-7,
                "..1a9g11122a1agg9",
                "..1a9a111111a9hg9",
                ".129641aa211a9hg9",
                ".1aj556112229ghh9",
                ".1g1133gggh99ggg9",
                ".1ag92a9999ga2aaa",
                "..1a9922111111221",
                "..11d3j1221ddll1a");
            Cut(0,35,-9,".....",".....",".....",".....");
            Cut(1,28,-8,
                "...1gaa1111111a9hg9",
                "..19ga14l6q3a9hg9",
                "..1g9j64111119ghh9",
                ".1gg93556agghgghg9",
                ".1g9a1j33ggghgg99a",
                ".12911d3j122999a11",
                ".1111dop22111111",
                "..j3");
            Cut(1,36,-9,"..461","..3j1","..11");
            Cut(2,29,-9,
                "....19214l6l3ja11a9",
                "...212111111111gg9g",
                "..ghg11j632l1a9ghga",
                "..2922l111d451ggg9a",
                "..a11d3j123556999a1",
                "..211d3d221j331111",
                "..j3a",
                "..56j",
                "..4j1");
            Cut(3,31,-9,
                "ghg11j632l1a9gg9",
                "2922l111d451gg9a",
                "a11d3j1226556a11",
                "211d3d221l3411");
        }
        void Depart(float t){
            int tick=R(t*24)-1040;
            int k=tick<2?0:tick<4?1:tick<5?2:tick<7?3:tick<8?4:
                tick<10?5:tick<11?6:tick<13?7:tick<14?8:tick<16?9:10;
            var pose=tick<0?releasePoses[(tick+8)/2]:departurePoses[k];
            int step=R(4*Ease(t,43.33f,43.85f));
            int root=ChiefX-step;
            // World-space boot edges. Turn the first toe in before shifting
            // weight; the second heel closes the stance on its landing.
            int leftEdge=-10-R(Ease(t,43.47f,43.58f))-R(2*Ease(t,43.68f,43.91f));
            int rightEdge=9-R(Ease(t,43.47f,43.58f))-R(2*Ease(t,43.58f,43.83f));
            FloorShade(root);
            Glow(root+3,Ground-35,34,45,GateInk(0xff8343),.13f);
            for(int v=0;v<56;v++)for(int u=1;u<63;u++){
                int i=v*64+u;
                var c=pose[i];if(c.a==0)continue;
                int x=root+u-32,y=Ground-55+v;
                if(tick>=0&&departureBoots[k][i]){
                    bool left=u<32;
                    float start=left?43.29f:43.55f;
                    float weight=Ease(v,48,52);
                    int edge=left?leftEdge:rightEdge;
                    int source=left?(k<3?-10:-9):(k<7?9:10);
                    x+=R((step+edge-source)*weight);
                    y-=R(2*weight*Pulse(t,start,start+.29f,.14f));
                }
                Dot(x,y,ClothLight(c,x,pose[i-1].a==0,pose[i+1].a==0,v));
            }
        }
        void Gangrim(float t)
        {
            if(R(t*24)>=1032){Depart(t);return;}
            int cell=0;
            foreach(var key in chiefAct)if(t<key.until){cell=key.cell;break;}
            float reveal=Ease(t,18.67f,19.32f);
            // Exhale into the collar, then recover to the native hat height.
            float laugh=Pulse(t,27.29f,27.76f,.2f)+Pulse(t,35.78f,36.18f,.17f);
            float dip=Pulse(t,36.26f,36.79f,.24f);
            FloorShade(ChiefX);
            Glow(ChiefX+3,Ground-35,34,45,GateInk(0xff8343),.13f*reveal);
            for(int v=8;v<64;v++)for(int u=0;u<64;u++){
                int src=roomSheet.Length-(361+v)*W+cell*64+u;
                var c=roomSheet[src];if(c.a==0)continue;
                int dx=32-u,dy=v-63;
                // Compress at the collar only. Never skip a row of hair or cloth.
                if(v<31&&u>=23)dy+=R(dip+laugh);
                c=ClothLight(c,ChiefX+dx,u==63||roomSheet[src+1].a==0,u==0||roomSheet[src-1].a==0,v-8);
                c=Color32.Lerp(c,Ink,(1-reveal)*(v<30?.72f:.44f));
                Dot(ChiefX+dx,Ground+dy,c);
            }
        }

        // The hat shades the eyes throughout the turn. The head moves first,
        // followed by the lapel and the near shoulder; boots stay on their marks.
        readonly Color32[][] escortTurn=new Color32[9][];
        void PrepareEscortTurn(){
            const string keys="0123456789abcdefghik";
            int[] inks={0x2d203a,0x503853,0x6f5070,0x392941,0x100c19,0x191326,
                0x21182e,0x997299,0x875044,0xd37a60,0xb56643,0xf6b67f,
                0xffd58e,0xe0c4cb,0xd98a4a,0x550d22,0x76102a,0x961531,0xf2e2de,0x886d80};
            PrepareTableReactions(keys,inks);
            string[][] faces={
                new[]{"44560544545654","45855566555584","48a588888885a4","49b8aaaaaa8b94",
                      ".44a99bb99444.","..449bccb944..","...44abbb44..."},
                new[]{"44560544545654","45955556885884","4ba5588aaaa884","49b58aaa99a984",
                      ".444a99bbbb94.","..3449bccbb43.","...344abb944.."},
                new[]{"45605455485654","459a5588aa8aa4",".4ba588aaa9944",".49b58aa99bb94",
                      "..444a99bbbb94","..33449bccbb43","....344abbb44."}};
            string[] chest={
                "......4506d55d0644",".....46030d6d063364","...43113066dd4063364",
                "..4121113056d55031364",".48eee33306d546033064",
                "43888330006d566030364","4fffffff66dd65666fff4",
                "4ghhggff46i555654fgg4","4ghggfff4d75556544ff4",
                "4ffdidd54765556544dd4"};
            for(int k=0;k<9;k++){
                var cell=escortTurn[k]=new Color32[40*56];
                int head=Clamp(3-k,-3,3),sign=head<0?-1:1;
                int shoulder=k<2?0:k<4?1:2;
                void InkRow(int x,int y,int direction,string row){
                    foreach(char p in row){
                        if(p!='.')cell[(y-28)*40+20+x]=GateInk(inks[keys.IndexOf(p)]);
                        x+=direction;
                    }
                }
                for(int v=28;v<=83;v++)for(int u=-18;u<=18;u++){
                    int i=(v-28)*40+20+u;
                    if(v<=40){
                        int offset=Abs(head)==3?0:1;
                        cell[i]=RoomPixel(216+sign*u+offset,v);
                    }else if(v<=47){
                        if(Abs(head)==3&&!(v==47&&sign*u>7))cell[i]=RoomPixel(216+sign*u,v);
                    }else{
                        int shift=R(shoulder*(1-Ease(v,48,62)));
                        cell[i]=RoomPixel(216+u+shift,v);
                    }
                }
                if(Abs(head)<3)
                    for(int j=0;j<7;j++)InkRow(-6*sign,41+j,sign,faces[Abs(head)][j]);
                if(k==2){
                    for(int j=0;j<6;j++){
                        int y=48+j;
                        int start=-8-shoulder;
                        InkRow(start,y,1,chest[j]);
                    }
                    InkRow(-3,48,1,"50d55d06");
                }
                // Rotate the lapel across the sternum. Bring the far cuff into
                // view, keeping the hand on the belt and the hips facing forward.
                if(k>=3&&k<=5){
                    string[] front={
                        "......4506d55d0644","....446030d6d063064",
                        "...43113066dd40631134","..4121113056d550311124",
                        ".48eee33306d546033eee84",".4388833006d56600338884",
                        "4ffffff666dd65666ffffff4","4ghhggf456i555654fgghhg4",
                        "4ghggff44d75556544ffggh4","4ffdidd54765556545ddidff4",
                        "4diidd7044444444407ddiid4",".47d00306488e88460300d74",
                        "..46003608eb46554630064","...4556048e456306406554",
                        "....48b465845503346b84","....448456584560334844",
                        ".....4445605564560044","......45555676644565"};
                    for(int j=0;j<front.Length;j++){
                        int y=48+j;
                        System.Array.Clear(cell,(y-28)*40,40);
                        int inset=j<4?0:j<10?1:2;
                        int x=-12;
                        foreach(char c in front[j]){
                            if(c!='.'){
                                int u=x+(k==3&&x>4?-inset:k==5&&x< -4?inset:0);
                                cell[(y-28)*40+20+u]=GateInk(inks[keys.IndexOf(c)]);
                            }
                            x++;
                        }
                        if(j==1)InkRow(-3+(4-k),49,1,"30d6d06");
                    }
                }
                if(k>=6){
                    string[] torso={
                        ".....4506d556d064",
                        "....46306d56d603164",
                        "...4633056dd60311134",
                        "..46330355d6503111214",
                        ".4033064dd566033eee84",
                        ".4603065d5566003388834",
                        ".4fff656dd55666fffffff4",
                        ".4ggf4555i66554ffgghhg4",
                        ".4ff445557d65544fffgggh4",
                        ".4dd4455567d55445ddidff4",
                        ".40dd04444444456307ddid4",
                        ".4630044888e84600313074",
                        ".4630645564be803111304",
                        "..4506460354e840006554",
                        "..4dd433055485665444",
                        "..4b843306548565644",
                        "..48443006546556044",
                        "...44..5654466765554"};
                    for(int j=0;j<torso.Length;j++){
                        int y=48+j;
                        System.Array.Clear(cell,(y-28)*40,40);
                        int shift=k==6?0:-1;
                        InkRow(-12+R(shift*(1-Ease(j,9,17))),y,1,torso[j]);
                    }
                }
            }
        }

        void EscortActor(int slot,float t)
        {
            bool lead=slot==1;
            int x=Walker(slot,t),dir=lead&&t<8.6f?-1:1;
            int headDir=lead&&t<8.48f?-1:1;
            int feetDir=lead&&t<8.71f?-1:1;
            float pivot=lead?Pulse(t,8.39f,8.77f,.18f):0;
            float bow=lead?Pulse(t,14.02f,16.28f,.42f)+Pulse(t,21.96f,23.52f,.33f):
                           .48f*Pulse(t,14.22f,15.96f,.49f);
            // Release the salute only after the assignment has been reported.
            int cell=!lead?120:t<13.41f?216:t<13.58f?264:t<25.28f?168:t<25.49f?264:216;
            FloorShade(x);
            if(DrawWalk(slot,x,t))return;
            float glance=lead?Pulse(t,31.84f,34.57f,.65f):0;
            // The shoulders follow the gaze on both the look and the return.
            int gaze=R(6*glance);
            int turn=lead?R(8*Pulse(t,31.94f,34.69f,.68f)):0;
            if(lead&&t>=8.31f&&t<8.81f){
                gaze=R(6*(1-Ease(t,8.31f,8.73f)));
                turn=R(8*(1-Ease(t,8.39f,8.81f)));
            }
            float nod=lead?Pulse(t,25.15f,25.89f,.27f)+Pulse(t,34.08f,34.92f,.31f)
                          :Pulse(t,4.91f,5.86f,.36f)+Pulse(t,32.91f,34.29f,.46f);
            float acknowledge=lead?Pulse(t,42.92f,44.21f,.36f):Pulse(t,43.26f,44.52f,.43f);
            float listen=lead?Pulse(t,5.42f,7.82f,.41f):
                              Pulse(t,2.47f,5.25f,.64f)+Pulse(t,28.92f,32.72f,.75f);
            float breath=.64f*Sin(t*(lead?2.07f:1.83f)+slot*1.9f);
            float dip=2*bow+pivot+2*nod+2*acknowledge+4*glance*(1-glance);
            float lean=2*bow-pivot+listen+acknowledge;
            for(int v=28;v<=83;v++)for(int u=-19;u<=19;u++){
                int i=(v-28)*40+20+u;
                int key=v<=47?gaze:v<66?turn:0;
                Color32 c=key>0?escortTurn[key][i]:RoomPixel(cell+u,v);
                if(c.a==0)continue;
                float upper=1-Ease(v,48,64);
                int dx=R(upper*lean);
                int dy=R(upper*(dip+Max(0,breath)));
                int facing=key>0?1:v<48?headDir:v>=75?feetDir:dir;
                int px=x+facing*u+dir*dx;
                bool left=key>0?escortTurn[key][i-1].a==0:RoomPixel(cell+u-facing,v).a==0;
                bool right=key>0?escortTurn[key][i+1].a==0:RoomPixel(cell+u+facing,v).a==0;
                c=ClothLight(c,px,left,right,v-28);
                Dot(px,Ground+v-83+dy,c);
            }
        }

        static readonly int[] hooks={106,213,358,525};
        readonly float[] roomLights=new float[4],roomOrigins=new float[4];

        void MoonDrift(float t)
        {
            // Sample the clean lunar bands and scroll only their dark markings.
            for(int y=74;y<=160;y++){
                int dy=y-117,span=FloorToInt(Sqrt(44*44-dy*dy));
                int speed=R(t*(y<97?1.1f:y<123?1.55f:2.1f));
                Color32 baseTone=default;
                for(int dx=-span;dx<=span;dx++){
                    var p=backdrop[Index(431+dx,y)];
                    if(p.r>baseTone.r&&p.g<110)baseTone=p;
                }
                if(baseTone.r<150)continue;
                for(int dx=-span;dx<=span;dx++){
                    int source=dx-speed;
                    if(source< -74)source+=119;
                    var p=Abs(source)<=span?backdrop[Index(431+source,y)]:baseTone;
                    float taper=Clamp01((span-Abs(source))*.09f);
                    frame[Index(431+dx,y)]=p.r<baseTone.r-16?Color32.Lerp(baseTone,p,taper):baseTone;
                }
            }
            for(int i=0;i<6;i++){
                int x=315+R(Repeat(37*i+t*(1.7f+i%3),230)),y=141+i*6;
                for(int u=-39;u<=39;u++){
                    float a=.17f*(1-Abs(u)/40f)*Clamp01((x+u-349)/23f)*Clamp01((510-x-u)/23f);
                    if(a<=0)continue;
                    int h=1+(Abs(u+7)<19?1:0)+(Abs(u+12)<9?1:0);
                    Box(x+u,y-h,1,h,GateInk(0x391129),a);
                }
            }
        }

        void Pendant(int i,float t)
        {
            int hook=hooks[i];
            float angle=2.7f*Sin(1.36f*t-i*.76f)+1.15f*Sin(2.14f*t+i);
            int x=hook+R(angle);
            for(int y=58;y<92;y++)Box(hook+R(angle*(y-57)/34),y,2,1,GateInk(0x271423));
            Box(x-2,88,6,3,GateInk(0x99513a));
            for(int v=0;v<43;v++){
                int shift=v<30?0:R(Sin(t*2.14f+i-.8f)*(v-29)*.13f);
                for(int u=0;u<18;u++){
                    var p=RoomPixel(512+u,v);
                    if(p.a>0)Dot(x-9+u+shift,92+v,p,p.a/255f);
                }
            }
            float power=.94f+.08f*Sin(t*3+hook)+.045f*Sin(t*5+i);
            roomLights[i]=power;roomOrigins[i]=hook+angle;
            Glow(x,107,72,90,GateInk(0xff6e29),.26f*power);
            Glow(x,107,21,31,Gold,.32f*power);
            Glow(x,Ground-6,65,14,GateInk(0xff803c),.078f*power);
        }

        readonly int[] roomFalloff=new int[W];
        float arrivalSpill;
        // Evaluate in world space, before the actors, transfer particles and lettering.
        void RoomExposure(float t,int hero)
        {
            int lead=Walker(1,t);
            arrivalSpill=Pulse(t,1.06f,3.28f,.62f);
            float question=Pulse(t,2.48f,5.92f,.62f);
            float call=Pulse(t,5.28f,8.02f,.52f);
            float reply=Pulse(t,7.47f,9.32f,.43f);
            float report=Max(Pulse(t,13.63f,18.79f,.86f),Pulse(t,21.47f,25.68f,.62f));
            float reveal=Pulse(t,17.81f,21.99f,.86f);
            float surprise=Pulse(t,24.88f,28.89f,.71f);
            float joke=Pulse(t,27.94f,33.14f,.77f);
            float saluteLight=Pulse(t,32.17f,36.76f,.76f);
            float answer=Pulse(t,35.93f,44.49f,.88f);
            saluteLight=Max(saluteLight,Pulse(t,43.65f,45,.53f));
            float junior=Max(Max(arrivalSpill,question),Max(reply,Max(saluteLight,.62f*joke)));
            float senior=Max(call,report);
            float chief=Max(Max(reveal,surprise),Max(joke,answer));
            // Hold the room level across pauses while the key changes speakers.
            float hold=Max(Pulse(t,1.06f,9.32f,.62f),Pulse(t,13.63f,44.49f,.86f));
            float emphasis=Max(hold,Max(Max(junior,senior),chief));
            float contrast=.17f*emphasis+.13f*Max(arrivalSpill,Max(reveal,surprise));
            for(int x=0;x<W;x++){
                float h=junior*(1-Ease(Abs(x-hero),18,71));
                float s=senior*(1-Ease(Abs(x-lead),16,65));
                float g=chief*(1-Ease(Abs(x-ChiefX),29,93));
                float key=Max(h,Max(s,g));
                shade[x]=.19f*Max(0,emphasis-key);
                roomFalloff[x]=R(256*(contrast+.075f*emphasis-.16f*key));
                float l=.05f,r=.05f;
                for(int i=0;i<5;i++){
                    float d=x-(i==4?431:roomOrigins[i]);
                    float a=(i==4?.22f:.48f*roomLights[i])/(1+d*d*.00024f);
                    float side=Clamp01(.5f+d/80);
                    l+=a*side;r+=a*(1-side);
                }
                float fill=1-.29f*(emphasis-key);
                fromLeft[x]=l*fill+.28f*g*Ease(t,18.67f,19.32f)+.12f*h;
                fromRight[x]=r*fill+.19f*s+.08f*h;
            }
            if(emphasis<=0)return;
            int high=R(256*(contrast+.08f*emphasis));
            int right=cinema.Left+(W-1)/cinema.Scale;
            int bottom=cinema.Top+(H-1)/cinema.Scale;
            for(int y=cinema.Top;y<=bottom;y++){
                int row=Index(0,y);
                int depth=R(256*Ease(y,145,268));
                for(int x=cinema.Left;x<=right;x++){
                    int a=high+(((roomFalloff[x]-high)*depth)>>8);
                    var c=frame[row+x];
                    c.r=(byte)(c.r+(((Night.r-c.r)*a+128)>>8));
                    c.g=(byte)(c.g+(((Night.g-c.g)*a+128)>>8));
                    c.b=(byte)(c.b+(((Night.b-c.b)*a+128)>>8));
                    frame[row+x]=c;
                }
            }
            if(arrivalSpill>0){
                Glow(hero,Ground-24,91,74,Jade,.16f*arrivalSpill);
                Glow(hero,Ground,72,10,Jade,.34f*arrivalSpill);
            }
            if(chief>0)Glow(ChiefX-12,Ground-42,50,62,GateInk(0xff944d),
                .09f*chief*Ease(t,18.67f,19.32f));
            if(saluteLight>0)Glow(hero-4,Ground-13,46,25,Gold,.09f*saluteLight);
        }

        void FloorShade(int x,float opacity=1,int lift=0)
        {
            float d=fromLeft[x]-fromRight[x];
            Glow(x+R(d*16),Ground+1,25,4,Ink,.47f*opacity);
            Glow(x,Ground,17,3,Ink,.83f*opacity/(1+lift*.23f));
        }

        Color32 ClothLight(Color32 c,int x,bool left,bool right,int v)
        {
            float rim=Max(left?fromLeft[x]:0,right?fromRight[x]:0);
            float a=.041f*(fromLeft[x]+fromRight[x])+rim*.56f;
            c=StageTint(Warm(c,a*(v<18?.55f:v>46?.54f:1)),x);
            if(arrivalSpill>0&&(x<135?right:left))
                c=Color32.Lerp(c,Jade,.37f*arrivalSpill*(1-Ease(Abs(x-135),32,87)));
            return c;
        }
        static int Cushion(int player)=>player==0?114:182;
        // Unlit, seated full cells. The thinking hand replaces the lap and sleeve
        // together, so no second hand is left behind on the knee.
        readonly Color32[][] tableReactions=new Color32[10][];
        void PrepareTableReactions(string keys,int[] inks){
            string[][] arms={
                new[]{"4563100654d665544554","45603300655455456554",
                    ".4560000066554558be4","..4566000330657bbe4",
                    "..4455566600657884","..45604444555555454"},
                new[]{"4563100654d665548b4","456033006554557bbe4",
                    ".4560000066557d884","..4566000330676544",
                    "..445556660065544","..45604444555555454"},
                new[]{"4563100654d66554454","4560330065544555654",
                    ".45600000665455554","..456600033065544",
                    "..445556660065544","..45604444555555454"}};
            for(int p=0;p<2;p++)for(int k=0;k<5;k++){
                var cell=tableReactions[p*5+k]=new Color32[48*56];
                int origin=p==0?19:28,dir=p==0?1:-1;
                for(int y=0;y<56;y++)for(int x=0;x<48;x++){
                    int u=(x-origin)*dir;
                    int dy=k==4&&y<=22?1:k==2&&y<22?-1:0;
                    int dx=(k==3||k==4)&&y<=22?-1:0;
                    int src=x+dx*dir;
                    if(src>=0&&src<48&&y+dy>=0)
                        cell[y*48+x]=roomSheet[(111-p*56-y-dy)*W+src];
                    if(k<3&&y>=31&&y<=36&&u>=-9&&u<=12)
                        cell[y*48+x]=default;
                }
                void Row(int u,int y,string row){
                    foreach(char c in row){
                        if(c!='.')cell[y*48+origin+dir*u]=GateInk(inks[keys.IndexOf(c)]);
                        u++;
                    }
                }
                if(k<3){
                    for(int j=0;j<6;j++)Row(-9,31+j,arms[k][j]);
                    if(k==2){
                        Row(4,24,"48b94");Row(4,25,"4bbe4");Row(4,26,"47884");
                        Row(3,27,"47dd74");Row(3,28,"456034");Row(2,29,"4560034");
                        Row(2,30,"4560364");Row(1,31,"4560064");Row(0,32,"456064");
                    }else if(k==1){
                        Row(6,28,"48b4");Row(6,29,"4bbe4");Row(5,30,"47d84");
                        Row(5,31,"45604");Row(4,32,"456064");
                    }
                }else{
                    Row(-1,22,"43d4abb84");
                    Row(-2,23,"433d3aa834");
                    if(k==4){Row(-2,21,"3344abbba4");Row(-1,22,"43d4aaa84");}
                }
            }
        }
        // Frame 4 grips the near piece and 9 sets it down. Reverse only the
        // carry on the next turn so the piece remains where it was played.
        static readonly (int tick,int pose)[][] tableKeys={
            new (int,int)[]{(0,0),(5,1),(12,2),(17,3),(21,4),(26,5),(29,6),(32,7),(36,8),(39,9),(45,11),(49,2),(54,1),(59,0),(77,10),(97,1),(115,0),(127,12),(145,0)},
            new (int,int)[]{(0,0),(9,1),(14,10),(20,2),(24,3),(27,4),(30,5),(32,6),(34,7),(36,8),(38,9),(43,11),(46,3),(49,10),(59,1),(72,0),(94,1),(114,10),(133,1),(148,0)}
        };
        void Janggi(int player,float t){
            int clock=R(t*24)+178-player*89, tick=clock%178;
            bool reverse=(clock/178)%2==0;
            int pose=0;
            foreach(var key in tableKeys[player]){
                if(tick<key.tick)break;
                pose=key.pose;
            }
            int file=tick<=(player==0?21:27)?0:6,lift=0;
            if(pose>=4&&pose<=9){
                if(reverse)pose=13-pose;
                file=Clamp((pose-5)*2,0,6);
                if(pose!=4&&pose!=9)lift=player==0?3:1;
            }else{
                if(reverse)file=6-file;
                if(reverse&&pose==3&&tick<27)pose=11;
            }
            int seat=Cushion(player),px=seat+(player==0?1:-1)*(16+file);
            int py=248-lift;
            var tint=GateInk(0x251327);
            Box(px-2,py,5,2,GateInk(0x271526));
            Box(px-2,py,5,1,Color32.Lerp(GateInk(player==0?0x58736a:0xa94637),tint,.25f));
            Box(px-1,py-1,3,1,Color32.Lerp(GateInk(player==0?0xb4c5a1:0xf6bc85),tint,.25f));
            Glow(seat,266,17,4,Ink,.85f);
            // Opponent touches the board around ticks 110–134. Stagger the
            // reactions and swap who studies the board on alternate turns.
            bool think=(player==0)==reverse;
            int reaction=-1;
            if(think){
                int age=tick-(player==0?77:84);
                if(age>=0&&age<58)
                    reaction=age<5||age>=53?0:age<10||age>=48?1:2;
            }else{
                int age=tick-(player==0?107:101);
                if(age>=0&&age<44)reaction=age<5||age>=39?3:4;
            }
            for(int y=0;y<56;y++)for(int x=0;x<48;x++){
                var c=reaction<0?roomSheet[(111-player*56-y)*W+48*pose+x]:
                    tableReactions[player*5+reaction][y*48+x];
                if(c.a>0)Dot(seat+x-(player==0?19:28),211+y,Color32.Lerp(c,tint,.25f));
            }
        }

        void RoomDetails(float t)
        {
            MoonDrift(t);
            Janggi(0,t);
            Janggi(1,t);
            for(int i=0;i<4;i++){
                Pendant(i,t);
                if(i<2){
                    int seat=Cushion(i);
                    Glow(seat,267,22,3,Ink,.79f);
                    Glow(seat+R((roomOrigins[i]-seat)*.32f),225,19,29,GateInk(0xff9349),.112f*roomLights[i]);
                }
                int x=hooks[i];
                for(int j=0;j<7;j++){
                    float a=Repeat(j*.37f+t*.06f,1);
                    Dot(x+R(Sin(j*3+t*.42f)*61),R(242-135*a),Gold,.38f*Sin(PI*a));
                }
            }
        }

        // Full poses on a fixed 64px cell. Feet, hem and knot stay planted.
        readonly Color32[][] salute=new Color32[5][];
        void PrepareSalute()
        {
            string[] coat={
                "............01gh0g10",
                ".........01jghg20hg10",
                "........0jbhg02hc0hg10",
                ".......0jhbg0jhc0gbhg0",
                "......0jhb10jhc0gh1bg0",
                "......0ghg0jhc0ghg1hg0",
                "......0ghg0hc0ghbg1hg0",
                "......0ghg0c0ghbg01hg0",
                "......0gbg00ghbg101gg0",
                "......0gbg0lnopml01gg0",
                "......0ggg0opponm01gj0",
                "......0gjg0","......0jj10","......0110",
                ".......0a0",".......070"};
            const string codes="0127abcghjlmnop";
            int[] palette={0x100c19,0x6f5070,0x191326,0xd37a60,0xf6b67f,0xf2e2de,0xfff9ee,
                0xbb96ac,0xe0c4cb,0x997299,0x073640,0x08555e,0x08767b,0x09a499,0x50ddbd};
            for(int k=0;k<salute.Length;k++){
                var cell=salute[k]=new Color32[4096];
                int shift=k*2,down=Max(0,k-1);
                for(int v=40;v<64;v++)for(int u=0;u<64;u++)
                    cell[v*64+u]=Texel(1,u,v);
                for(int j=0;j<coat.Length;j++){
                    int offset=R(shift*Clamp01((10-j)/11f));
                    for(int i=0;i<coat[j].Length;i++){
                        char p=coat[j][i];if(p=='.')continue;
                        cell[(29+j)*64+16+i+offset]=GateInk(palette[codes.IndexOf(p)]);
                    }
                }
                for(int v=8;v<=28;v++)for(int u=0;u<56;u++){
                    var c=Texel(k>=2?(int)Feeling.Fear:(int)Feeling.Look,u,v);
                    if(c.a!=0)cell[(v+down)*64+u+shift]=c;
                }
            }
        }
        void Salute(int x,float t){
            float bow=Max(Pulse(t,33.62f,35.78f,.36f),Ease(t,43.96f,44.28f));
            var cell=salute[R(4*bow)];
            for(int v=8;v<64;v++)for(int u=1;u<63;u++){
                int i=v*64+u;var c=cell[i];if(c.a==0)continue;
                int px=x+u-32;
                Dot(px,Ground+v-64,ClothLight(c,px,cell[i-1].a==0,cell[i+1].a==0,v-8));
            }
        }

        // Bake a complete, unlit cell per presentation frame. The same contact
        // chart drives the footfall audio. Grounding is applied before lighting.
        const int WalkWidth=48, WalkHeight=56;
        readonly Color32[][] walkStrip=new Color32[3][];
        static int LastWalk(int who)=>who==0?330:who==1?321:341;
        // The hands lead the first step. Foot contacts still start on frame 219.
        static int FirstWalk(int who)=>who==0?209:march[who][0].frame;
        Color32[][] RecruitSleeves(){
            const string keys="01aebcghj";
            int[] ink={0x100c19,0x6f5070,0xf6b67f,0xffd58e,0xf2e2de,0xfff9ee,0xbb96ac,0xe0c4cb,0x997299};
            // Replace the entire shoulder-to-hip block, including the empty
            // space around each cuff. The standing sash stays under both arms.
            Color32[] Cell(int pose,int top,bool handOffBelt,params string[] rows){
                var cell=new Color32[64*64];
                for(int y=8;y<64;y++)for(int x=0;x<64;x++)
                    cell[y*64+x]=Texel(pose,x,y);
                for(int j=0;j<rows.Length;j++){
                    int y=top+j;
                    System.Array.Clear(cell,y*64,64);
                    if(y>=38)for(int x=25;x<=39;x++)
                        cell[y*64+x]=Texel(handOffBelt&&x<30?1:0,x,y);
                    for(int x=0;x<rows[j].Length;x++){
                        char p=rows[j][x];
                        if(p!='.')cell[y*64+16+x]=GateInk(ink[keys.IndexOf(p)]);
                    }
                }
                // During the lift the hand is already drawn in the sleeve rows.
                // Use the clasped robe below them, not the idle hand at the belt.
                if(handOffBelt)
                    for(int y=System.Math.Max(41,top+rows.Length);y<=43;y++)
                        for(int x=22;x<30;x++)cell[y*64+x]=Texel(1,x,y);
                return cell;
            }
            var loose=(int)Feeling.Loosen;
            var low=Cell(loose,34,true,
                ".....0gbbhgj01hbg1ghhhg0",
                "....0gbbhg11jgcbg1hghbbg0",
                "....0hbhg1jjjcbhghb10ghg0",
                "....0hbhhbg10jgggggj00110",
                "....0gbcbg10.........0gj0",
                "....0hbbbg10.........0ae0",
                "....0gbbhg0..........0a0",
                ".....01jjg0",
                "......010ae0",
                ".........0a0");
            var hang=Cell(loose,34,true,
                "......0gbbhgj01hbg1ghhg0",
                ".....0gbbhg1jgcbg1hghbh0",
                ".....0hbhg10jcbhghb1hbh0",
                "....0hbhhg10jgggggj1hhg0",
                "....0hbbbg10........0jj0",
                "....0hbbbh10.........0ae0",
                "....0gbbhg0..........0a0",
                ".....0jgg10",
                "......00ae0",
                ".......0aa0");
            return new[]{
                Cell(loose,31,false,
                    "........0jhbbhg1gcbjg0..0ae0",
                    ".......0jhcbbhg1hbg1hg0.0ea0",
                    "......0jhbbbbg1jhc1hgh00110",
                    ".....0gbbhgj01hbg1gj0ghbbbg0",
                    "....0gbbhg11jgcbg1hg10hccbh0",
                    "....0hbhg1jjjcbhghbb10ghhhg0",
                    "....0ghccbhg0jgggggj0.0jgj0",
                    ".....0hcccbh10.........010"),
                Cell(loose,33,false,
                    "......0jhbbbbg1jhc1hgh0",
                    ".....0gbbhgj01hbg1ghhhg00ae0",
                    "....0gbbhg11jgcbg1hghbbg0aa0",
                    "....0hbhg1jjjcbhghb10hccbg0",
                    "....0ghccbhg0jgggggj0ghhhg0",
                    ".....0hcccbh10.......0jgj0",
                    ".....0gbhhgj0.........010"),
                Cell(loose,29,false),low,hang,
                Cell(loose,34,true,
                    ".....0gbbhgj01hbg1ghhhg0",
                    "....0gbbhg11jgcbg1hghbbg0",
                    "....0hbhg1jjjcbhghb10hbh0",
                    "....0ghbhg10jgggggj00gj0",
                    "....0hccbbhg0......0ae0",
                    ".....0hbbbcbae0....0a0",
                    ".....01ggghhaa0",
                    "......011110"),
                Cell(loose,33,true,
                    "......0jhbbbbg1jhc1hgh0",
                    ".....0gbbhgj01hbg1ghhhg0",
                    "....0gbbhg11jgcbg100ae0g0",
                    "....0hbhg10jhb0ae0hhaa0g0",
                    "....0ghg0ghccbaae0bbbh10",
                    ".....01jhbbbhg00.0hgj0",
                    ".....01ggghgj0....010",
                    "......011110"),
                Cell(loose,33,true,
                    "......0jhbbbbg1jhc1hg0",
                    ".....0gbbhgj010ae00ae0g0",
                    "....0gbbhg10jhaae0haa0bg0",
                    "....0hbhg0jhbbbg0jhbbbh0",
                    "....0ghg0gbcbhg00ghbhg0",
                    ".....01jhbhgj0...01jj0",
                    ".....01ggj10",
                    "......000")
            };
        }
        void PrepareWalks(){
            var sleeves=RecruitSleeves();
            for(int who=0;who<3;who++){
                int start=FirstWalk(who);
                var strip=walkStrip[who]=new Color32[(LastWalk(who)-start+1)*WalkWidth*WalkHeight];
                for(int f=start;f<=LastWalk(who);f++)
                    BakeWalk(strip,(f-start)*WalkWidth*WalkHeight,who,f,sleeves);
            }
        }

        void BakeWalk(Color32[] strip,int first,int who,int f,Color32[][] sleeves){
            bool rookie=who==0,lead=who==1;
            int cell=lead?216:120;
            int key=!rookie?-1:f<219?(f-209)/2:f<321?-1:f<323?4:f<325?3:f<327?5:f<329?6:7;
            Color32 Source(int u,int v)=>key>=0?sleeves[key][64*v+32+u]:
                rookie?Texel((int)Feeling.Relax,32+u,v):RoomPixel(cell+u,v+20);
            void Put(int u,int v,Color32 c){
                if(c.a!=0)strip[first+(v-8)*WalkWidth+24+u]=c;
            }
            int distance=Travel(who,f/24f,out int beat,out float phase);
            float pass=Max(0,Sin(PI*phase));
            int end=march[who][march[who].Length-1].frame;
            float weight=Pulse(f,march[who][0].frame,end,6);
            float settle=Pulse(f,end-2,end+5,3);
            float side=(beat%2==0?1:-1)*Cos(PI*phase)*weight;
            int dip=R((1-pass)*(lead?.61f:rookie?.86f:.74f)*weight+.8f*settle);
            // Planted sole stays in world space. Compress the passing shin
            // between the underside of the hem and the raised boot.
            for(int leg=0;leg<2;leg++){
                bool left=leg==0,passing=left==(beat%2==0);
                int offset=BootOffset(who,beat,phase,distance,left);
                int lift=passing?R((lead?3:2)*pass):0;
                int knee=passing?R((rookie?2:1)*pass):0;
                for(int y=55;y<=63-lift;y++){
                    int src=y+R(lift*Ease(y,55,60-lift));
                    int shin=offset+Clamp(knee-offset,-3,3);
                    int dx=R(Lerp(shin,offset,Ease(y,55,60-lift)));
                    for(int u=left?-11:2;u<=(left?-3:12);u++)
                        Put(u+dx,y,Source(u,src));
                }
            }
            // One rigid vertical translation for the entire coat, including
            // the sash. Horizontal follow-through cannot skip a raster row.
            for(int v=8;v<=55;v++){
                float upper=1-Ease(v,30,41);
                int lean=R(((rookie?2:lead?1:.65f)*weight+settle)*upper);
                int hem=R((lead?1.4f:1)*side*Ease(v,43,54));
                int shoulder=R(side*(rookie?1.15f:.9f)*Pulse(v,27,42,6));
                for(int u=-18;u<=18;u++){
                    var c=Source(u,v);
                    if(rookie&&key<0&&v>=38&&v<=42&&u>=3&&u<=6){
                        // Keep the silk under the far sleeve continuous into the hip.
                        c=Texel(1,32+u,v);
                        if(c.a==0&&u<=5)c=GateInk(u==5?0x6f5070:0xbb96ac);
                    }
                    if(c.a==0)continue;
                    Put(u+lean+shoulder-hem,v+dip,c);
                }
            }
        }

        bool DrawWalk(int who,int x,float t){
            int f=R(t*24);
            int start=FirstWalk(who);
            if(f<start||f>LastWalk(who))return false;
            var strip=walkStrip[who];
            int first=(f-start)*WalkHeight*WalkWidth;
            for(int y=0;y<WalkHeight;y++)for(int u=1;u<WalkWidth-1;u++){
                int i=first+y*WalkWidth+u;
                var c=strip[i];if(c.a==0)continue;
                int px=x+u-24;
                Dot(px,Ground-55+y-(who==0?1:0),ClothLight(c,px,strip[i-1].a==0,strip[i+1].a==0,y));
            }
            return true;
        }

        void RenderRoom(float t)
        {
            System.Array.Copy(backdrop,frame,frame.Length);
            RoomDetails(t);
            int hero=Walker(0,t);
            RoomCamera(t);
            RoomExposure(t,hero);
            EscortActor(1,t);Gangrim(t);EscortActor(2,t);
            float arrival=Ease(t,1.26f,2.39f);
            float beam=Pulse(t,1.14f,2.94f,.48f);
            if(beam>0){
                Glow(hero,Ground-28,27,85,Jade,.62f*beam);
                Ring(hero,Ground,R(25*beam),Jade,beam,true);
                for(int k=0;k<14;k++)Box(hero+R(17*Sin(k*5)),Ground-R(Repeat(k*.39f+t,1)*85),1,7,Jade,beam*.64f);
            }
            if(arrival>0){
                int pose=t<2.4f?23:t<2.8f?28:t<3.38f?19:t<5.66f?34:t<7.72f?19:t<8.14f?25:
                    t<13.79f?0:t<14.02f?31:t<18.37f?1:t<25.86f?19:t<28.8f?34:t<29.02f?31:
                    t<30.75f?19:t<32.51f?29:t<32.82f?30:19;
                int hop=R(16*(1-arrival)+3*Pulse(t,7.71f,7.99f,.14f)+2*Pulse(t,32.88f,33.15f,.13f));
                FloorShade(hero,arrival,hop);
                if(t>=33.15f)Salute(hero,t);
                else if(!DrawWalk(0,hero,t))Actor(pose,hero,Ground-hop,t,arrival,H,flash:beam*.52f);
            }
            cinema.Compose(frame);
            foreach(var cue in roomCues)if(t>=cue.start&&t<cue.end){
                Bubble(cue.id,cue.id==0?320:cinema.ScreenX(Speaker(cue.x,t)),cue.id==0?60:cinema.ScreenY(Ground-65),t);
                break;
            }
            Box(0,0,W,H,GateInk(0),1-Ease(t,0,1.12f)+Ease(t,44.35f,RoomLength));
        }
    }
}
