using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildIdleLab
    {
        // Separate DeadRevolver layers supply cadence, vertical motion and foot contact.
        // Joint offsets below are retargeted to the longer legs and sleeves of the 64px cast.
        partial class RunDrawing
        {
            readonly Color32[] image=new Color32[96*84];
            readonly Color32[] palette, source;
            readonly bool veteran;
            readonly int phase, bob;

            public RunDrawing(string name,Color32[] pixels,int frame,int headY)
            {
                veteran=name=="Gangrim";
                source=pixels;
                phase=frame;
                bob=headY-46;
                palette=File.ReadLines("Docs/Art/"+name+".gpl").Skip(4).Select(line=>{
                    ColorUtility.TryParseHtmlString("#"+line.Split(' ').Last(),out var c);
                    return (Color32)c;
                }).ToArray();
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
                {61,61,55,74,60,77},{61,61,66,74,72,75},
                {58,66,60,81,66,81},{53,70,47,81,53,81},
                {44,69,34,79,39,81},{35,65,23,60,21,66}};
            void Leg(int k,bool near,int bottom)
            {
                int x=legs[k,0],y=legs[k,1],a=legs[k,2],b=legs[k,3],u=legs[k,4],v=legs[k,5];
                int adjust=bottom-2-Max(b,v);
                b+=adjust;v+=adjust;
                DrawLeg(x,y,a,b,u,v,near,bottom);
            }
            void DrawLeg(int x,int y,int a,int b,int u,int v,bool near,int bottom)
            {
                Stroke(47,55+bob,x,y,4,0);
                Stroke(47,54+bob,x,y-1,3,near?3:1);
                Stroke(x,y,a,b,3,0);
                Stroke(x,y,a,b,2,near?2:1);
                Stroke(x,y-1,(a+x)/2,(b+y)/2,2,near?3:2);
                // The boot pivots around the ankle. Keep the original sole and toe.
                int x0=veteran?54:53;
                int length=veteran?9:8;
                float angle=Atan2(v-b,u-a);
                float cs=Cos(angle),sn=Sin(angle);
                int lowest=-10;
                for(int j=-9;j<=9;j++)
                for(int t=-9;t<=9;t++){
                    int sx=RoundToInt(t*cs+j*sn)+2;
                    int sy=RoundToInt(j*cs-t*sn)+3;
                    if(sx>=0 && sx<length && sy>=0 && sy<6 && Pixel(x0+sx,78+sy).a>0)
                        lowest=Max(lowest,j);
                }
                for(int j=-9;j<=9;j++)
                for(int t=-9;t<=9;t++){
                    int sx=RoundToInt(t*cs+j*sn)+2;
                    int sy=RoundToInt(j*cs-t*sn)+3;
                    if(sx>=0 && sx<length && sy>=0 && sy<6)
                        Copy(x0+sx,78+sy,a+t,bottom-lowest+j);
                }
            }

            Color32 Pixel(int x,int y) => source[(83-y)*96+x];
            void Copy(int sx,int sy,int x,int y)
            {
                if(x<0 || x>=96 || y<0 || y>=84)return;
                var c=Pixel(sx,sy);
                if(c.a!=0)image[(83-y)*96+x]=c;
            }

            // Two integer shears around the belt keep the source pixels on-grid.
            // Limit the head offset so the crown stays aligned with the neck.
            const int HeadOffset = 12;
            static int Pitch(int x) => Clamp(RoundToInt((x-48)*.18f),-2,4);
            void UpperBody()
            {
                for(int sy=20;sy<=59;sy++){
                    int shift=Clamp(RoundToInt((51-sy)*.7f),0,HeadOffset);
                    for(int sx=28;sx<64;sx++){
                        if(sy>=33 && sy<=41 && sx<(veteran?39-(sy-36)*2:43-(sy-36)))continue;
                        if(sy>41 && sx<(veteran?32:34))continue;
                        int x=sx+shift;
                        Copy(sx,sy,x,sy+3+bob+Pitch(x));
                    }
                }
            }

            void Tails()
            {
                // Render back-to-front. The outer hem and hair lag the stride independently.
                float time=phase*PI/4;
                if(veteran){
                    // Shadow fold behind the bent elbow joins the trailing cape to the shoulder.
                    for(int x=23;x<=40;x++){
                        int top=49-(x-23)/2+RoundToInt(Sin(time-2));
                        for(int y=top;y<55;y++)
                            Dot(x,y+3+bob,y==top?2:y<top+3?22:1);
                    }
                }
                for(int x=5;x<=58;x++){
                    float trail=Clamp01((44-x)/34f);
                    int sx=RoundToInt(x+trail*(veteran?8:18));
                    int sway=RoundToInt(trail*2*Sin(time-4*trail));
                    int lift=RoundToInt(trail*(veteran?9:12))+sway;
                    int start=veteran?48:53;
                    for(int y=37;y<78;y++){
                        int sy=RoundToInt(start+(y-start+lift)*(1+trail*.22f));
                        if(sy<start || sy>(veteran?74:70) || sx>44)continue;
                        if(veteran && sy>70 && sx>33)continue;
                        if(veteran && sy<53 && sx>33)continue;
                        Copy(sx,sy,x,y+3+bob-Clamp((y-57)/2,0,4));
                    }
                }
                // Front split and embroidered edge, raised over the advancing knee.
                for(int x=33;x<=62;x++){
                    int lift=Max(0,x-50)/2;
                    int end=veteran?69:70;
                    int hem=end-lift-3;
                    for(int y=57;y<=hem;y++){
                        int sy=RoundToInt(57+(y-57)*(end-57f)/(hem-57));
                        int sx=x-Max(0,x-50)/3;
                        Copy(sx,sy,x,y+3+bob);
                    }
                }
                // Two narrow strands with delayed tips, matched to the idle ribbon colors.
                int knot=44+HeadOffset;
                for(int d=0;d<=23;d++){
                    int y=37+bob+Pitch(knot)-d/9+RoundToInt(1.4f*Sin(time-d*.25f));
                    Dot(knot-d,y,veteran?2:23);
                    if(d<20)Dot(knot-d,y-1,veteran?3:24);
                    if(d>2 && d<22)Dot(knot-d,y+1+d/5,veteran?2:23);
                }
            }

            public Texture2D Draw(int[] bottoms)
            {
                int far=(phase+4)%8;
                Leg(far,false,bottoms[far]);
                Leg(phase,true,bottoms[phase]);
                Tails();
                UpperBody();
                var tex=new Texture2D(96,84,TextureFormat.RGBA32,false);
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
                var tex=Read(Base+"Art/FestivalSturdy/"+name+"_Idle64_01.png");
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


