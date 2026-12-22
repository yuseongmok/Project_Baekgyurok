using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        partial class RunDrawing
        {
            // Neck, belt, yaw (-back/+chest), sword hand/angle, free hand,
            // lead knee, lead heel, trailing heel, cloth lift. All in source pixels.
            static readonly int[,] cross={
                {48,36,48,52, 1,58,56,-22,43,53,56,68,55,37,2},
                {46,37,46,53,-3,58,43,51,53,47,59,68,60,32,4},
                {49,38,46,54,-6,61,34,112,56,49,62,69,64,31,6},
                {58,38,50,54,-2,77,41,20,37,53,69,68,67,28,12},
                {61,41,51,55, 5,53,53,-43,70,43,71,69,67,28,17},
                {58,43,51,56, 8,30,55,-153,70,47,70,69,67,28,16},
                {56,42,50,55, 7,29,56,-156,67,48,68,69,66,29,12},
                {54,41,49,55, 6,31,56,-155,64,49,67,68,65,30,8},
                {54,40,49,54, 4,42,55,-147,60,48,65,68,64,31,9},
                {49,36,48,52, 1,57,51,-48,44,53,57,68,56,36,4}
            };
            static readonly int[,] lift={
                {54,41,49,55, 6,31,56,-155,64,49,67,68,65,30,8},
                {52,43,47,57, 8,29,58,-158,66,47,66,71,65,30,6},
                {56,44,49,57, 5,39,60,-154,68,42,68,71,66,29,7},
                {60,39,51,55, 1,72,54,-28,38,49,70,70,67,28,15},
                {55,34,51,53,-6,68,25,76,36,55,67,67,67,28,18},
                {45,32,50,51,-9,23,22,103,62,50,63,65,67,28,15},
                {43,32,49,51,-8,21,23,94,62,51,62,65,66,29,11},
                {43,33,48,51,-6,22,25,94,60,50,61,65,65,30,8},
                {48,34,49,51,-3,56,27,98,43,50,61,66,62,32,8},
                {50,36,48,52, 1,60,49,4,44,52,57,67,56,36,4}
            };
            static readonly int[,] cleave={
                {43,33,48,51,-6,22,25,94,60,50,61,65,65,30,8},
                {43,35,47,53,-4,30,19,157,37,23,60,66,63,31,5},
                {47,32,47,51, 3,41,14,186,49,16,64,62,64,30,7},
                {59,37,51,54, 6,73,32,53,68,36,71,67,70,26,13},
                {66,48,53,60, 2,76,65,-25,72,62,74,70,70,26,20},
                {69,54,51,63,-5,75,77,-7,68,75,72,69,70,26,19},
                {65,51,52,61,-5,71,75,-9,66,72,71,70,69,27,13},
                {53,40,49,54,-1,62,58,-19,48,54,61,68,60,34,7}
            };
            // Air heel columns are the Y positions of the front and rear ankles.
            static readonly int[,] aerial={
                {52,36,48,52, 1,59,52,-22,43,50,60,57,71,73,6},
                {46,38,46,53,-4,57,37,62,53,48,63,54,66,65,8},
                {43,39,45,52,-9,41,25,159,59,46,60,52,64,60,12},
                {56,36,49,52,-1,76,39,11,34,54,65,56,69,57,17},
                {60,39,51,54, 7,55,54,-36,72,41,63,65,75,58,19},
                {53,41,49,55, 9,29,51,-165,69,46,54,69,76,61,18},
                {47,40,46,54, 3,34,55,-146,61,51,52,68,77,66,16},
                {49,39,47,54, 0,58,54,-37,45,50,55,65,79,74,13}
            };

            int cutKey=-1;
            bool effects;
            bool brightEdge=>effects && (cutKey==3 || cutKey==4);
            static SwordShape Project(int k,int angle){
                float depth=k==4 && angle< -30?.63f:k==1?.89f:1;
                return new SwordShape(Hwando.length*depth,Hwando.width*(2-depth),Hwando.curve*depth);
            }
            int swordAngle;
            SwordShape ProjectedBlade=>Project(cutKey,swordAngle);

            void TurnHead(int x,int y,int yaw,int wind)
            {
                // Rotate the 56px idle head rigidly around the chin. Paired
                // shears previously enlarged the hat during deep lunges.
                float angle=Clamp((y-48)*.025f,0f,.32f);
                float cs=Cos(angle),sn=Sin(angle);
                for(int dy=-23;dy<=6;dy++)
                for(int dx=-22;dx<=23;dx++){
                    int u=48+RoundToInt(dx*cs+dy*sn);
                    int v=48+RoundToInt(dy*cs-dx*sn);
                    if(u<30 || u>65 || v<28 || v>48 || (v>=41 && u<40))continue;
                    if(v>=47 && (u<43 || u>54))continue;
                    Copy(u,v,x+dx,y+dy);
                }
                if(yaw<=-5){
                    Panel(veteran?10:1,x-5,y-5,x+1,y-5,x+3,y-2,x,y+1,x-5,y);
                    Stroke(x-5,y-4,x-4,y-1,0,veteran?16:3);
                    if(veteran)Patch(x-3,y-5,"EEGA.","GGEEA","AGGE.","..EA.");
                    Dot(x+3,y-3,12);
                }
                int accent=veteran?21:24;
                for(int j=0;j<13+wind/2;j++){
                    int h=y-2+RoundToInt(j*(6-wind)*.035f+1.6f*Sin(j*.33f+phase));
                    Dot(x-4-j,h,accent);
                    Dot(x-4-j,h+1,veteran?14:23);
                    if(veteran && j<10)Dot(x-4-j,h-1,16);
                }
            }

            void Coat(int x,int y,int hip,int belt,int yaw)
            {
                const int w=7;
                int tilt=Clamp(yaw/3,-2,2);
                Panel(0,x-w,y+4+tilt,x-3,y-2,x+4,y-2,x+w,y+4-tilt,hip+7,belt+2,hip-7,belt+2);
                Panel(2,x-w+1,y+4+tilt,x-3,y,x+3,y,x+w-1,y+4-tilt,hip+6,belt,hip-6,belt);
                Panel(3,x-w+2,y+4,x+1,y,x+4,y+4,hip-3,belt,hip-6,belt);
                int trim=veteran?23:24;
                if(yaw< -3){
                    // A broad uninterrupted back, bound collar and a split centre seam.
                    Stroke(x-6,y+2,x,y+4,1,trim);
                    Stroke(x,y+4,x+6,y+1,1,trim);
                    Stroke(x,y+6,hip-1,belt-1,0,1);
                    Patch(x-2,y+5,"..C..",".C1C.","C010C",".C1C.","..C..");
                }else{
                    int seam=hip+4-yaw/2;
                    Stroke(x-4,y,x+2,y+6,1,1);
                    Stroke(x-4,y,x+2,y+6,0,14);
                    Stroke(x+4,y,seam-3,belt-1,1,1);
                    Stroke(x+4,y,seam-3,belt-1,0,16);
                    Stroke(x-w+1,y+3,x-3,y+1,0,trim);
                    if(veteran)Stroke(x-w+1,y+4,x-3,y+2,0,13);
                }
                Stroke(hip-7,belt-tilt,hip+7,belt+tilt,1,0);
                Stroke(hip-6,belt-tilt,hip+6,belt+tilt,0,veteran?7:24);
                Patch(hip+Clamp(4-yaw,-3,5),belt-1,veteran?"DC":"PO",veteran?"70":"M0");
            }

            public static Color32[] FollowCut(string name,Color32[] body,int move,int k,bool release,bool show)
            {
                var track=move==0?cross:move==1?lift:move==2?cleave:aerial;
                int row=release?k+2:k;
                // Re-anchor the neck and sash separately. The last downward cut
                // still ends above the floor. Tip() reads these same grip keys.
                track=(int[,])track.Clone();
                for(int i=0;i<track.GetLength(0);i++){
                    // The team pose has its chin at 48 and sash at 58.
                    // Bend at the hips without stretching the torso on the lift.
                    track[i,3]=Max(58,track[i,3]+5);
                    int lean=Abs(track[i,0]-track[i,2]);
                    int neck=track[i,3]-11+Min(5,lean*lean/24);
                    track[i,1]=Max(47,Max(neck,track[i,1]+8));
                    track[i,6]+=Clamp(RoundToInt((80-track[i,6])*.16f),0,8);
                    track[i,9]+=5;
                    FitStrike(track,i);
                }
                var pose=new RunDrawing(name,body,k,46+track[row,3]-57);
                pose.effects=show && !release;
                return pose.PoseCut(track,move,k,row);
            }

            // Draw continuous folds from the moving shoulder and sash. Sampling
            // the idle coat in fixed columns left a vertical cut under the arm.
            Vector2 frontCuff,rearCuff;
            void CutFabric(int x,int y,int hip,int belt,int wind,bool air)
            {
                int lift=RoundToInt(wind*1.18f);
                int sway=RoundToInt(2*Sin(phase*PI/4));
                int trim=veteran?13:16;
                int hem=air?Min(76,belt+11-wind/5):Min(78,belt+18-wind/4);
                void SkirtPanel(Vector2 cuff,int side){
                    int edge=RoundToInt(cuff.x)+side*3;
                    int low=Clamp(RoundToInt(cuff.y),belt+5,78);
                    int inner=hip+side;
                    int slit=Clamp(wind/4,0,4);
                    int corner=inner+side*slit;
                    int fold=hem-slit;
                    if(side<0)low-=Min(2,wind/6);
                    int outer=hip+7*side;
                    edge=hip+side*Clamp((edge-hip)*side,9,18);
                    int mid=(edge+outer)/2+side;
                    int knee=(belt+low)/2;
                    Panel(0,hip,belt-2,outer,belt-2,mid,knee,edge,low-1,corner,hem,inner,fold);
                    Panel(2,inner,belt,outer-side,belt,mid-side,knee,edge-side,low-2,corner,hem-1,inner,fold-1);
                    Panel(side>0?3:1,hip+4*side,belt,outer-side,belt,
                        edge-2*side,low-3,edge-5*side,low-2);
                    Stroke(hip+side*2,belt+3,corner,hem-2,0,1);
                    if(!veteran){
                        Stroke(corner,hem-1,edge-side,low-2,1,14);
                        Stroke(inner,fold-1,corner,hem-1,0,16);
                        Stroke(corner,hem-2,edge-side,low-3,0,20);
                    }
                    if(side>0)Patch(edge-6,low-5,".C.","C.C",".C.");
                }
                SkirtPanel(rearCuff,-1);
                SkirtPanel(frontCuff,1);
                int seam=hem-Clamp(wind/4,0,4);
                Stroke(hip,belt,hip,seam-1,1,0);
                Stroke(hip+1,belt,hip+1,seam-1,0,veteran?1:16);
                if(!veteran){
                    Stroke(hip-3,belt,hip-7,hem-5,1,22);
                    Stroke(hip-3,belt,hip-7,hem-5,0,25);
                    Patch(hip+4,belt+1,"7777","CDDC","7777");
                    return;
                }
                // Each strip has a deep shadow, a burgundy face and a broken
                // embroidered edge. All three share the same curve and taper.
                void Fold(int root,int top,int tip,int end,int bow,int breadth)
                {
                    for(int i=tip;i<=root;i++){
                        float t=(float)(root-i)/(root-tip);
                        float mid=Lerp(top,end,t)+bow*4*t*(1-t);
                        float half=breadth*(1-t*t)+.6f*Sin(PI*t);
                        int lo=RoundToInt(mid-half),hi=RoundToInt(mid+half);
                        for(int j=lo;j<=hi;j++){
                            int ink=j==lo || j==hi?0:j<mid-half*.45f?1:j<mid+.4f?22:23;
                            if(hi-lo>=5 && j==hi-1 && t>.38f && t<.82f)ink=trim;
                            Dot(i,j,ink);
                        }
                    }
                }
                int tail=Max(3,hip-28-wind/3);
                int end=belt+12-lift;
                int topEnd=end-6-sway;
                // A continuous lining holds the split panels together at the back.
                int lining=RoundToInt(Lerp(topEnd,y+7,9f/(x-8-tail)))-1;
                Panel(0,x-1,y+5,tail+14,lining,tail+8,end+1+sway,hip-7,belt+8,hip+2,belt);
                Panel(1,x-3,y+5,tail+15,lining+1,tail+10,end+sway,hip-6,belt+4);
                Fold(hip-4,belt+4,tail+9,Min(80,end+9+sway),2,4);
                Fold(hip-5,belt,tail,Min(79,end+1+sway),2,4);
                Fold(x-3,y+7,tail+5,topEnd,-2,3);
                Stroke(hip-4,belt,hip-6,belt+8,1,1);
                Stroke(hip-4,belt+1,hip-6,belt+7,0,13);
                Stroke(hip-3,belt+1,hip-4,hem-4,0,7);
            }

            Color32[] PoseCut(int[,] track,int m,int k,int row)
            {
                int P(int c)=>track[row,c];
                int x=P(0),y=P(1),hip=P(2),belt=P(3),yaw=P(4);
                int hand=P(5),h=P(6),free=P(8),fy=P(9),wind=P(14);
                this.belt=new Vector2(hip,belt);
                cutKey=k;
                swordAngle=P(7);
                if(m==3){
                    DrawLeg(36,62,29,P(13),25,P(13)+4,false,P(13)+6);
                    DrawLeg(P(10),P(11),P(10)-7,P(12),P(10)-1,P(12)+2,true,P(12)+4);
                }else{
                    // Keep the contact keys planted through each cut, but bring
                    // the wide prototype stance in towards the team silhouette.
                    int back=37+RoundToInt((P(13)-37)*.45f);
                    int frontHeel=55+RoundToInt((P(12)-55)*.48f);
                    DrawLeg((hip+back)/2,67+bob,back,80,back+5,81,false,83);
                    DrawLeg(P(10)-(P(12)-frontHeel),P(11),frontHeel,80,frontHeel+6,81,true,83);
                }
                CutFabric(x,y,hip,belt,wind,m==3);
                bool front=yaw>=0;
                void SwordArm()=>Arm(track,row,true);
                void SpareArm(){
                    Arm(track,row,false);
                    Patch(free-2,fy-1,"0F70","0HC0",".00.");
                }
                if(front)SpareArm();else SwordArm();
                Coat(x,y,hip,belt,yaw);
                TurnHead(x,y+1,yaw,wind);
                if(front)SwordArm();else SpareArm();
                CleanBody(image);
                if(drawCut || windStrike){
                    FinishSword(hand,h,swordAngle,!front);
                    return cell;
                }
                if(knife){
                    RenderKnife(new Vector2(hand,h),P(7)*Deg2Rad,k,false);
                    return cell;
                }
                if(charm){
                    RenderCharm(new Vector2(hand,h),P(7)*Deg2Rad,k,false);
                    return cell;
                }
                if(bow){
                    RenderBow(new Vector2(hand,h),new Vector2(free,fy),P(7)*Deg2Rad,k,false);
                    return cell;
                }
                if(spear){
                    RenderSpear(new Vector2(hand,h),new Vector2(free,fy),m,k,false);
                    return cell;
                }
                if(effects && !club)Wake(track,m,k,false);
                FinishSword(hand,h,swordAngle,!front);
                if(effects && !club)Wake(track,m,k,true);
                return cell;
            }

            static Vector2 Tip(int[,] track,int key){
                int angle=track[key,7];
                var shape=Project(key,angle);
                Vector2 axis=new Vector2(Cos(angle*Deg2Rad),Sin(angle*Deg2Rad));
                return new Vector2(track[key,5]-48,83-track[key,6])
                    +axis*(shape.length-1)+new Vector2(-axis.y,axis.x)*shape.curve;
            }

            // Each section joins two actual blade tips. Draw distant sections
            // before the body, then cross the foreground in front of the coat.
            void Wake(int[,] track,int m,int k,bool near)
            {
                if(k<3 || k>6)return;
                bool liftCut=m==1,down=m==2,air=m==3;
                const int trim=HwandoFx.Rim,light=HwandoFx.Glow,fill=HwandoFx.Fill;
                void Ribbon(Vector2 a,Vector2 b,Vector2 c,Vector2 d,
                    float w0,float w1,float bulge,float side,bool foreground,float start=0)
                {
                    if(near!=foreground)return;
                    // Interpolate the normal through tight turns so the inner rim
                    // cannot fold back where the blade changes direction.
                    float angle=Atan2(b.y-a.y,b.x-a.x);
                    float turn=Vector2.SignedAngle(b-a,d-c)*Deg2Rad;
                    for(int i=0;i<=360;i++){
                        float f=i/360f,t=Lerp(start,1,f),u=1-t;
                        Vector2 edge=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;
                        float heading=angle+turn*t;
                        Vector2 tangent=new Vector2(Cos(heading),Sin(heading));
                        Vector2 inward=new Vector2(tangent.y,-tangent.x)*side;
                        // Keep the cutting edge on the original spline. Vary only
                        // the brush pressure on its inside, peaking late in the cut.
                        float pulse=Sin(PI*f);
                        float pressure=down?1.38f:liftCut?1.04f:air?1.18f:1.1f;
                        float crest=Max(Max(w0,w1),bulge*pressure*1.22f);
                        float band=SmoothStep(w0,w1,f)+3*f*(1-f)*
                            Lerp((crest-w0)*.88f,crest-w1,f);
                        bool fading=k==6;
                        if(fading)band*=.74f;
                        void Put(float offset,int color){
                            var p=edge+inward*offset;
                            if(!air && p.y<0)return;
                            Ink(RoundToInt(p.x),RoundToInt(p.y),color);
                        }
                        // Split the ink into tapered strands as the blade recovers.
                        float split=Max(0,Sin(PI*(f-.18f)*1.65f));
                        float tear=Max(0,Sin(PI*(f-.46f)*3.3f));
                        for(float j=0;j<band;j+=.4f){
                            float q=j/band;
                            if(fading && (f<.12f || (f>.26f && f<.34f) ||
                                (f<.56f && q>.32f) || (f>.66f && f<.73f && q<.58f)))continue;
                            if(band>7 && (Abs(q-.72f+.09f*pulse)<.085f*split ||
                                Abs(q-.88f)<.055f*tear))continue;
                            Put(j,fading?(q<.4f?light:fill):
                                j<.65f?light:q<.24f+.15f*pulse*pulse?HwandoFx.Edge:
                                q<.54f?light:q<.78f?fill:trim);
                        }
                        if(band>5 && f>.12f && f<.84f)
                            Put(-1-3*split*split,f<.58f?HwandoFx.Edge:light);
                        if(band>8 && f>.33f && f<.88f)
                            Put(band+1+2*split*split,f<.64f?trim:fill);
                        if(fading && f>.37f && f<.61f)Put(-2*split,light);
                    }
                    // Flecks follow the tangent, drifting outward on successive frames.
                    if(k<4 || (w1>2 && !foreground && !liftCut))return;
                    int count=down?7:air?5:4;
                    for(int n=0;n<count;n++){
                        float t=Lerp(start,1,.12f+.64f*n/count+.06f*(k-4)),u=1-t;
                        Vector2 dir=(u*u*(b-a)+2*u*t*(c-b)+t*t*(d-c)).normalized;
                        Vector2 outward=new Vector2(-dir.y,dir.x)*side;
                        Vector2 pos=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d
                            +outward*(down?3+(n*3)%4+(k-4):5+(n*7+m)%6+2*(k-4));
                        if(air)pos.y-=2*(k-4);
                        int length=(down?7:5)-n%3-2*(k-4);
                        for(int j=0;j<length;j++){
                            Vector2 v=pos+dir*j;
                            if(v.y<(air?-13:1) || v.y>109 || Abs(v.x)>69)continue;
                            int color=n%3==1?trim:k==6?light:HwandoFx.Edge;
                            Ink(RoundToInt(v.x),RoundToInt(v.y),color);
                            if(length>=5 && j>=2 && j<length-1)
                                Ink(RoundToInt(v.x+outward.x),RoundToInt(v.y+outward.y),light);
                        }
                    }
                }
                Vector2 V(float x,float y)=>new Vector2(x,y);
                Vector2 p=Tip(track,2),q=Tip(track,3),r=Tip(track,4),s=Tip(track,5);
                // Opposite handles at each shared tip keep both arcs tangent.
                if(liftCut){
                    // Low crossing in front, rising outside the shoulder, then
                    // receding behind the hat as the back turns to the viewer.
                    if(k<=4){
                        Ribbon(p,V(-4,4),q-V(15,17),q,0,k==3?4:11,k==3?11:8,-1,true);
                        if(k==4)Ribbon(q,q+V(15,17),r+V(25,-10),r,11,1,11,-1,false);
                    }else if(k==5){
                        Ribbon(p,V(-4,4),q-V(15,17),q,0,4,2,-1,true,.59f);
                        Ribbon(q,q+V(15,17),r+V(25,-10),r,4,10,4,-1,false);
                        Ribbon(r,r-V(20,-8),V(-21,95),s,10,1,5,-1,false);
                    }else Ribbon(r,r-V(20,-8),V(-21,95),Tip(track,k),0,1,4,-1,false,.34f);
                }else if(down){
                    // The final slice drops nearly vertically. Its afterimage
                    // collapses towards the floor instead of following a flat ring.
                    if(k==3)Ribbon(p,V(-52,97),q-V(20,-18),q,0,1,13,1,false);
                    if(k==4){
                        Ribbon(p,V(-52,97),q-V(20,-18),q,0,15,3,1,false,.19f);
                        Ribbon(q,q+V(20,-18),V(70,30),r,15,1,10,1,true);
                    }
                    if(k==5)Ribbon(q,q+V(20,-18),V(70,30),s,0,1,14,1,true,.1f);
                    if(k==6)Ribbon(q,q+V(20,-18),V(70,30),Tip(track,k),0,1,6,1,true,.49f);
                }else if(m==0){
                    // First cut: the blade extends to q, then swings down and across
                    // the near side through r to s. Only the old trail recedes.
                    var rear=V(-46,34);
                    var high=V(18,64);
                    var a=q+V(3,-17);
                    var b=r+V(22,8);
                    if(k==3){
                        Ribbon(p,V(26,78),V(58,68),q,0,3,5,1,false);
                    }else if(k==4){
                        Ribbon(rear,V(-40,52),V(-5,64),high,0,4,1,1,false);
                        Ribbon(high,V(42,64),q-V(1.5f,-8.5f),q,4,9,1,1,false);
                        Ribbon(q,a,b,r,9,3,9,1,true);
                    }else if(k==5){
                        Ribbon(rear,V(-40,52),V(-5,64),high,0,3,1,1,false,.24f);
                        Ribbon(high,V(42,64),q-V(2,-11.333f),q,3,4,1,1,false);
                        Ribbon(q,a,b,r,4,11,2,1,true);
                        Ribbon(r,r-V(22,8),V(-29,4),s,11,2,6,1,true);
                    }else{
                        Ribbon(r,r-V(22,8),V(-29,4),Tip(track,k),0,1,5,1,true,.37f);
                    }
                }else{
                    // Far edge of the ellipse disappears under the silhouette.
                    // The returning edge sweeps across the waist to the off side.
                    var a=air?V(-8,78):V(26,86);
                    var b=air?q-V(4,-16):V(59,78);
                    var c=air?q+V(4,-16):V(70,39);
                    var e=air?r+V(23,7):V(53,22);
                    if(k==3)Ribbon(p,a,b,q,0,1,11,1,false);
                    if(k==4){
                        Ribbon(p,a,b,q,0,12,4,1,false);
                        Ribbon(q,c,e,r,12,1,9,1,true);
                    }
                    if(k==5 || k==6){
                        var end=Tip(track,k);
                        if(k==5){
                            // Retain the older arc below the brim as it travels behind the shoulders.
                            var back=air?V(-55,26):V(-50,27);
                            var high=air?V(24,59):V(30,67);
                            Ribbon(back,V(-42,49),high-V(30,0),high,0,7,2,1,false);
                            Ribbon(high,high+V(17,0),q-V(2,-8),q,7,8,2,1,false);
                            Ribbon(q,c,e,r,8,10,4,1,true);
                        }
                        Ribbon(k==5?r:Tip(track,4)+V(-12,7),air?r-V(23,7):V(-5,9),air?V(-35,9):V(-35,8),
                            end,k==5?10:0,1,k==5?7:4,1,true,k==5?0:.24f);
                    }
                }
            }
        }
    }
}
