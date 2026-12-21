using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildIdleLab
    {
        // Screen coordinates, y down. Boot contacts and the rotation track come
        // from the separate DeadRevolver sprites; cloth follows the air phase.
        struct Bounds2D
        {
            public int top, bottom;
            public Vector2 center;
        }

        static Bounds2D Part(string action,string layer,int key)
        {
            var tex=Read(Ref+"Sprites/SpritesSeparated/"+action+"/"+layer+"/"+action+key.ToString("00")+".png");
            var pixels=tex.GetPixels32();
            int lo=84,hi=0,count=0;
            Vector2 sum=Vector2.zero;
            for(int n=0;n<pixels.Length;n++){
                if(pixels[n].a==0)continue;
                int y=83-n/96;
                lo=Min(lo,y); hi=Max(hi,y);
                sum+=new Vector2(n%96,y);count++;
            }
            UnityEngine.Object.DestroyImmediate(tex);
            if(count==0)throw new InvalidOperationException(action+" "+layer);
            return new Bounds2D{top=lo,bottom=hi,center=sum/count};
        }

        partial class RunDrawing
        {
            void AirTop(int drop,int lean,int wind)
            {
                // Use the approved tunic and hands, including the different guard poses.
                for(int y=20;y<=58;y++){
                    int dx=RoundToInt(lean*Clamp01((51-y)/17f));
                    for(int x=28;x<64;x++){
                        if(y>=33 && y<=41 && x<(veteran?39-(y-36)*2:43-(y-36)))continue;
                        if(y>41 && x<(veteran?32:34))continue;
                        int pitch=RoundToInt((x+dx-48)*lean/95f);
                        Copy(x,y,x+dx,y+drop+pitch);
                    }
                }
                int root=44+lean;
                for(int d=0;d<17;d++){
                    float f=d/16f;
                    int y=34+drop+RoundToInt(f*(4-wind*.49f)+f*1.6f*Sin(d*.35f-phase*PI/2));
                    Dot(root-d,y,veteran?2:23);
                    if(d<14)Dot(root-d,y+1,veteran?1:24);
                    if(d>2 && d<15)Dot(root-d,y+2+d/5,veteran?3:23);
                }
            }

            void AirFabric(int drop,int wind,int tuck)
            {
                // The outer panels lift sooner than the heavy embroidered front panel.
                for(int x=10;x<=68;x++){
                    float back=Clamp01((43-x)/(veteran?28f:16f));
                    float front=Clamp01((x-52)/12f);
                    float flutter=Sin(phase*PI/2-(44-x)*.27f);
                    int edge=RoundToInt(back*Max(0,wind)*.16f-front*Max(0,wind)*.23f);
                    int sx=tuck==9 && x<43 ? 43-RoundToInt((43-x)*1.32f) : x+edge;
                    if(sx<15 || sx>60)continue;
                    float tail=Clamp01((43-sx)/(veteran?26f:12f));
                    int offset=RoundToInt(tail*(wind+flutter*2)+front*wind*.45f);
                    int start=sx<34 && veteran?48:53;
                    int end=veteran?(sx<34?74:69):70;
                    for(int y=start;y<=end;y++){
                        if(!veteran && sx>51 && y<58)continue;
                        float weight=veteran?Clamp01((43-sx)/9f):0;
                        int lift=RoundToInt(offset*Lerp(Clamp01((y-50)/18f),1,weight)+tuck*Clamp01((y-54)/14f));
                        int dest=y+drop-lift;
                        Copy(sx,y,x,dest);
                        if(offset<0 && y>50 && y<65)Copy(sx,y,x,dest+1);
                    }
                }
            }

            public Texture2D Air(string stage, int top, int near, int far, float angle)
            {
                bool flip=stage=="DoubleJump";
                bool land=stage=="Land";
                bool fall=stage=="Fall";
                bool apex=stage=="Apex";
                int wave=new[]{0,1,0,-1}[phase%4];
                int drop=land?top-44:flip?3:Clamp(top-44,0,4);
                if(stage=="Rise")drop=2-phase;
                int lean=land?(phase==0?9:3):flip?7:fall?2:apex?4:6;
                int wind=land?(phase==0?10:3):flip?8:fall?18+wave*2:apex?5+phase*4:phase;
                int tuck=land?drop/2:flip?9:apex?5:fall?3:4;
                if(land){
                    DrawLeg(57,69+drop,55,81,60,81,false,83);
                    DrawLeg(44,69+drop,37,81,42,81,true,83);
                }else if(flip){
                    DrawLeg(60,52,52,63,56,66,false,69);
                    DrawLeg(56,57,42,63,43,68,true,70);
                }else if(fall){
                    DrawLeg(54,68,54,77,58,81,false,far);
                    DrawLeg(51,65+wave,41,71+wave,44,75+wave,true,near+wave);
                }else if(apex){
                    DrawLeg(59,60,56,69,61,70,false,far);
                    DrawLeg(44,65,38,71,42,74,true,near);
                }else{
                    DrawLeg(56+phase*2,65-phase*3,53-phase,72,56-phase,75,false,far-phase*2);
                    DrawLeg(43,68-phase,37-phase,77,40-phase,81,true,near-phase);
                }
                AirFabric(drop,wind,tuck);
                AirTop(drop,lean,wind);
                var tex=new Texture2D(96,84,TextureFormat.RGBA32,false);
                if(flip){
                    // Rotate the tucked pose about its centre of mass, without filtering.
                    var dst=new Color32[image.Length];
                    float cs=Cos(angle),sn=Sin(angle);
                    for(int y=0;y<84;y++)
                    for(int x=0;x<96;x++){
                        int sx=48+RoundToInt((x-48)*cs+(y-51)*sn);
                        int sy=49+RoundToInt((y-51)*cs-(x-48)*sn);
                        if(sx>=0 && sx<96 && sy>=0 && sy<84)
                            dst[(83-y)*96+x]=PixelAt(sx,sy);
                    }
                    tex.SetPixels32(dst);
                }else tex.SetPixels32(image);
                tex.Apply();
                return tex;
            }
            Color32 PixelAt(int x,int y)=>image[(83-y)*96+x];
        }

        public static void BuildAir()
        {
            var jump=AssetDatabase.LoadAssetAtPath<AnimationClip>(Ref+"Animations/Jump.anim");
            var binding=AnimationUtility.GetObjectReferenceCurveBindings(jump).Single(b=>b.propertyName=="m_Sprite");
            var spin=AssetDatabase.LoadAssetAtPath<AnimationClip>(Ref+"Animations/FrontFlip.anim");
            var landing=AssetDatabase.LoadAssetAtPath<AnimationClip>(Ref+"Animations/Land.anim");
            foreach(string name in new[]{"Gangrim","Ihyeon"}){
                var tex=Read(Base+"Art/FestivalSturdy/"+name+"_Idle64_01.png");
                var pixels=tex.GetPixels32();
                UnityEngine.Object.DestroyImmediate(tex);
                var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(Out+name+"Idle.controller");
                var sm=ctrl.layers[0].stateMachine;
                foreach(string stage in new[]{"Rise","DoubleJump","Apex","Fall","Land"}){
                    bool roll=stage=="DoubleJump",land=stage=="Land";
                    int count=roll?8:stage=="Fall"?4:stage=="Rise"?3:2;
                    float rate=roll?spin.frameRate*2:land?landing.frameRate:jump.frameRate;
                    var keys=new ObjectReferenceKeyframe[count];
                    for(int k=0;k<count;k++){
                        int frame=land?k+1:roll?k+5:stage=="Rise"?1:stage=="Apex"?2:3;
                        string action=roll?"FrontFlip":land?"Land":"Jump";
                        var head=Part(action,"Head",frame);
                        int near=Part(action,"RightLeg",frame).bottom;
                        int far=Part(action,"LeftLeg",frame).bottom;
                        float angle=0;
                        if(roll){
                            var axis=head.center-Part(action,"Torso",frame).center;
                            angle=Atan2(axis.x,-axis.y)-.4f;
                        }
                        var drawing=new RunDrawing(name,pixels,k,46);
                        var sprite=Save(drawing.Air(stage,head.top,near,far,angle),name+"_"+stage+"_"+(k+1).ToString("00"));
                        keys[k]=new ObjectReferenceKeyframe{time=k/rate,value=sprite};
                    }
                    string path=Out+name+stage+".anim";
                    var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
                    clip.frameRate=rate;
                    AnimationUtility.SetObjectReferenceCurve(clip,binding,keys);
                    var settings=AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime=stage=="Fall";
                    settings.stopTime=count/rate;
                    AnimationUtility.SetAnimationClipSettings(clip,settings);
                    var state=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name==stage);
                    if(!state)state=sm.AddState(stage);
                    state.motion=clip;
                }
                EditorUtility.SetDirty(ctrl);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("AIR CLIPS SAVED");
        }
    }
}
