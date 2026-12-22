using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        // Separate DeadRevolver layers supply cadence, vertical motion and foot contact.
        // Joint offsets below are retargeted to the 56px team silhouettes.
        partial class RunDrawing
        {
            readonly Color32[] image=new Color32[96*84];
            readonly Color32[] palette, source;
            static Color32[] LoadPalette(string file) =>
                File.ReadLines("Docs/Art/"+file+".gpl").Skip(4).Select(line=>{
                    if(!ColorUtility.TryParseHtmlString("#"+line.Split(' ').Last(),out var c))
                        throw new InvalidDataException(file);
                    return (Color32)c;
                }).ToArray();
            static readonly Color32[] colors=LoadPalette("TeamIdleApplied56");
            static readonly Color32[] gangrimWeapon=LoadPalette("Gangrim");
            static readonly Color32[] ihyeonWeapon=LoadPalette("Ihyeon");
            Color32[] weaponColors => veteran ? gangrimWeapon : ihyeonWeapon;
            readonly bool veteran;
            readonly int phase, bob;

            public RunDrawing(string name,Color32[] pixels,int frame,int headY)
            {
                veteran=name=="Gangrim";
                source=pixels;
                phase=frame;
                bob=headY-46;
                // Map the drawing roles to the team palette. Slots 27/28 are sleeve reds.
                string roles="45678EBIFHKKMONOQSTUVW"+(veteran?"9G9GG":"0123C")+"DJ";
                palette=roles.Select(id=>colors["0123456789ABCDEFGHIJKLMNOPQRSTUVW".IndexOf(id)]).ToArray();
            }
            void Dot(int x,int y,int color)
            {
                if(x>=0 && y>=0 && x<96 && y<84) image[(83-y)*96+x]=palette[color];
            }
            void Stroke(int x,int y,int u,int v,int radius,int color)
            {
                int len=Max(1,Max(Abs(u-x),Abs(v-y)));
                for(int j=0;j<=len;j++){
                    int a=x+RoundToInt((u-x)*j/(float)len),b=y+RoundToInt((v-y)*j/(float)len);
                    for(int i=-radius;i<=radius;i++)
                    for(int t=-radius;t<=radius;t++)
                        if(i*i+t*t<=radius*radius+radius/2)Dot(a+i,b+t,color);
                }
            }
            // knee, ankle, toe. Plant travels 13.33px per key at 5 units/s, 32 PPU.
            static readonly int[,] legs={
                {38,70,28,65,25,70},{48,70,36,75,39,80},
                {57,69,53,74,58,77},{59,69,64,74,70,75},
                {57,70,60,81,66,81},{53,70,47,81,53,81},
                {44,69,34,79,39,81},{35,65,23,60,21,66}};
            void Leg(int k,bool near,int bottom)
            {
                int x=legs[k,0],y=legs[k,1],a=legs[k,2],b=legs[k,3],u=legs[k,4],v=legs[k,5];
                // Recover close to the ground, then reach forward before contact.
                if(k==2 || k==3) bottom=Min(81,bottom+(k==2?3:2));
                int adjust=bottom-2-Max(b,v);
                b+=adjust;v+=adjust;
                DrawLeg(x,y,a,b,u,v,near,bottom);
            }
            void DrawLeg(int x,int y,int a,int b,int u,int v,bool near,int bottom)
            {
                // The boot pivots around the ankle. Keep the original sole and toe.
                // The leading boot of the idle reference includes the gold toe.
                // Gangrim's leading sole is one pixel above his trailing sole.
                const int length=8;
                int bootTop=veteran?77:78;
                float angle=Atan2(v-b,u-a);
                float cs=Cos(angle),sn=Sin(angle);
                int lowest=-10;
                for(int j=-9;j<=9;j++)
                for(int t=-9;t<=9;t++){
                    int sx=RoundToInt(t*cs+j*sn)+2;
                    int sy=RoundToInt(j*cs-t*sn)+3;
                    if(sx>=0 && sx<length && sy>=0 && sy<6 && Pixel(51+sx,bootTop+sy).a!=0)
                        lowest=Max(lowest,j);
                }
                b=bottom-lowest;
                var hip=SolveLeg(ref x,ref y,ref a,b);
                int hx=RoundToInt(hip.x),hy=RoundToInt(hip.y);
                Stroke(hx,hy,x,y,3,0);
                Stroke(hx,hy,x,y,2,near?3:1);
                if(cutKey>=0){
                    // Keep the visible shin as slim as the idle sock. The two
                    // hems follow the solved legs, not the swinging cape.
                    Stroke(x,y,a,b,1,0);
                    Stroke(x+1,y,a+1,b,1,0);
                    Stroke(x,y,a,b,0,near?3:2);
                    Stroke(x+1,y,a+1,b,0,near?2:1);
                    var cuff=Vector2.MoveTowards(new Vector2(a,b),new Vector2(x,y),5);
                    if(near)frontCuff=cuff;else rearCuff=cuff;
                }else{
                    Stroke(x,y,a,b,2,0);
                    Stroke(x,y,a,b,1,near?2:1);
                    Stroke(x,y-1,(a+x)/2,(b+y)/2,1,near?3:2);
                }
                for(int j=-9;j<=9;j++)
                for(int t=-9;t<=9;t++){
                    int sx=RoundToInt(t*cs+j*sn)+2;
                    int sy=RoundToInt(j*cs-t*sn)+3;
                    if(sx>=0 && sx<length && sy>=0 && sy<6){
                        Copy(51+sx,bootTop+sy,a+t,bottom-lowest+j);
                    }
                }
            }

            Color32 Pixel(int x,int y) => source[(83-y)*96+x];
            void Copy(int sx,int sy,int x,int y)
            {
                if(x<0 || x>=96 || y<0 || y>=84)return;
                var c=Pixel(sx,sy);
                if(c.a!=0)image[(83-y)*96+x]=c;
            }

            // Exclude both hands and cuffs from the wind-driven cloth layer.
            // The idle source also contains the lifted fist and the sash hand.
            bool FabricPixel(int x,int y)
            {
                if(x>=(veteran?55:54) && y<=66)return false;
                if(y<64 && x<46 && !veteran)return false;
                if(x<46 && y<(veteran && x<34?53:61))return false;
                return true;
            }

            void Tails()
            {
                // Render back-to-front. The outer hem and hair lag the stride independently.
                float time=phase*PI/4;
                if(veteran){
                    // Shadow fold behind the bent elbow joins the trailing cape to the shoulder.
                    for(int x=23;x<=40;x++){
                        int top=56-(x-23)/3+RoundToInt(Sin(time-2));
                        for(int y=top;y<60;y++)
                            Dot(x,y+3+bob,y==top?2:y<top+3?22:1);
                    }
                }
                for(int x=5;x<=58;x++){
                    float trail=Clamp01((44-x)/34f);
                    int sx=RoundToInt(x+trail*(veteran?6:15));
                    int sway=RoundToInt(trail*2*Sin(time-4*trail));
                    int lift=RoundToInt(trail*(veteran?9:12))+sway;
                    int start=veteran?53:59;
                    for(int y=42;y<78;y++){
                        int sy=RoundToInt(start+(y-start+lift)*(1+trail*.22f));
                        if(sy<start || sy>(veteran?75:74) || sx>44)continue;
                        if(!FabricPixel(sx,sy))continue;
                        if(veteran && sy>72 && sx>33)continue;
                        if(veteran && sy<57 && sx>33)continue;
                        Copy(sx,sy,x,y+3+bob-Clamp((y-61)/2,0,4));
                    }
                }
                // Front split and embroidered edge, raised over the advancing knee.
                for(int x=33;x<=62;x++){
                    int lift=Max(0,x-50)/2;
                    int end=veteran?73:74;
                    int hem=end-lift-3;
                    for(int y=61;y<=hem;y++){
                        int sy=RoundToInt(61+(y-61)*(end-61f)/(hem-61));
                        int sx=x-Max(0,x-50)/3;
                        if(FabricPixel(sx,sy))Copy(sx,sy,x,y+3+bob);
                    }
                }
                // Two narrow strands with delayed tips, matched to the idle ribbon colors.
                int knot=RoundToInt(chin.x)-4,previous=0;
                for(int d=0;d<=23;d++){
                    int y=RoundToInt(chin.y)-2-d/9+RoundToInt(1.4f*Sin(time-d*.25f));
                    Dot(knot-d,y,veteran?21:23);
                    if(d<20)Dot(knot-d,y-1,veteran?16:24);
                    if(veteran && d<17)Dot(knot-d,y+1,10);
                    if(d>2 && d<22){
                        int strand=y+1+d/5;
                        if(d>3)Stroke(knot-d+1,previous,knot-d,strand,0,veteran?10:23);
                        previous=strand;
                    }
                }
            }

            public Texture2D Draw(int[] bottoms,bool carrying=false)
            {
                SetStance(3+bob,10);
                if(carrying) RunSword();
                int far=(phase+4)%8;
                Leg(far,false,bottoms[far]);
                Leg(phase,true,bottoms[phase]);
                Tails();
                DrawUpper();
                var tex=new Texture2D(96,84,TextureFormat.RGBA32,false);
                CleanBody(image);
                tex.SetPixels32(image);
                tex.Apply();
                return tex;
            }
        }

        public static void BuildRuns()
        {
            var src=AssetDatabase.LoadAssetAtPath<AnimationClip>(Ref+"Animations/Run.anim");
            var bind=AnimationUtility.GetObjectReferenceCurveBindings(src).Single(b=>b.propertyName=="m_Sprite");
            var keys=AnimationUtility.GetObjectReferenceCurve(src,bind);
            if(keys.Length!=8 || src.frameRate!=12)throw new Exception("Unexpected Run clip");
            int[] heads=new int[8],bottoms=new int[8];
            for(int k=0;k<8;k++){
                string file="/Run"+(k+1).ToString("00")+".png";
                string path=Ref+"Sprites/SpritesSeparated/Run/";
                var head=Read(path+"Head"+file);
                var leg=Read(path+"RightLeg"+file);
                heads[k]=83-Array.FindLastIndex(head.GetPixels32(),c=>c.a!=0)/96;
                bottoms[k]=83-Array.FindIndex(leg.GetPixels32(),c=>c.a!=0)/96;
                UnityEngine.Object.DestroyImmediate(head);
                UnityEngine.Object.DestroyImmediate(leg);
            }
            foreach(string name in new[]{"Gangrim","Ihyeon"}){
                var tex=Read(Base+"Art/TeamIdle56/"+name+"_Idle56_01.png");
                var pixels=tex.GetPixels32();
                UnityEngine.Object.DestroyImmediate(tex);
                for(int k=0;k<8;k++){
                    var pose=new RunDrawing(name,pixels,k,heads[k]);
                    keys[k].value=Save(pose.Draw(bottoms),name+"_Run_"+(k+1).ToString("00"));
                }
                string path=Out+name+"Run.anim";
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
                clip.frameRate=src.frameRate;
                AnimationUtility.SetObjectReferenceCurve(clip,bind,keys);
                var settings=AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime=true;
                settings.stopTime=src.length;
                AnimationUtility.SetAnimationClipSettings(clip,settings);
                var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(Out+name+"Idle.controller");
                if(!ctrl.parameters.Any(p=>p.name=="Running"))ctrl.AddParameter("Running",AnimatorControllerParameterType.Bool);
                var sm=ctrl.layers[0].stateMachine;
                var idle=sm.defaultState;
                var run=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="Run");
                if(!run){
                    run=sm.AddState("Run");
                    Link(idle,run,AnimatorConditionMode.If);
                    Link(run,idle,AnimatorConditionMode.IfNot);
                }
                run.motion=clip;
                EditorUtility.SetDirty(ctrl);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("RUN CLIPS SAVED");
        }
        static void Link(AnimatorState from,AnimatorState to,AnimatorConditionMode mode)
        {
            var t=from.AddTransition(to);
            t.hasExitTime=false;
            t.duration=0;
            t.AddCondition(mode,0,"Running");
        }
    }
}


