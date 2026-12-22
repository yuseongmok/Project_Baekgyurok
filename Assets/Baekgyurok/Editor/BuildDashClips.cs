using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Baekgyurok.Playground;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        partial class RunDrawing
        {
            public Texture2D DashPose(int headDrop,int reach,int foot,int footFar)
            {
                bool blur=phase>=1 && phase<=4;
                int drop=RoundToInt(headDrop*1.16f);
                int lean=Clamp(reach+headDrop/2,4,21);
                SetStance(drop,lean);
                if(blur){
                    DrawLeg(58,70,50,77,55,80,false,footFar);
                    DrawLeg(37,72,25,81,30,81,true,foot);
                }else{
                    DrawLeg(57,70,54,81,60,81,false,footFar);
                    DrawLeg(42,70,35,81,40,81,true,foot);
                }
                AirFabric(drop,blur?14:5,blur?6:4);
                AirTop(blur?12:6);
                if(blur){
                    // Sweep the trailing edge into ink; the hat remains legible.
                    int strength=phase==1 || phase==4 ? 1 : 2;
                    for(int y=0;y<84;y++){
                        int start=96;
                        for(int x=0;x<96;x++){
                            var c=PixelAt(x,y);
                            if(c.a==0)continue;
                            start=Min(start,x);
                            int light=c.r+c.g+c.b;
                            bool trim=veteran ? c.r>c.b+36 : c.g>c.r+35;
                            int ink=light>425?4:light>200?2:0;
                            if(strength==2 || x<50)
                                Dot(x,y,trim && light>235?(veteran?23:24):ink);
                        }
                        if(start==96 || y<51 || y>78)continue;
                        int length=(y*17+phase*7)%11;
                        if((y+phase)%5==0)length+=12;
                        for(int step=1;step<=length*strength/2;step++)
                            if(start-step>1)Dot(start-step,y,step==length?3:0);
                    }
                    int end=RoundToInt(chin.x)+3;
                    int eye=RoundToInt(chin.y)-3;
                    // Pick out the leading rim against dark festival stalls.
                    for(int y=28+drop-3;y<=eye+6;y++){
                        for(int x=90;x>=end-10;x--){
                            if(PixelAt(x,y).a==0)continue;
                            Dot(x,y,y<eye?11:6);
                            if(y<eye && PixelAt(x-1,y).a!=0)Dot(x-1,y,5);
                            break;
                        }
                    }
                    for(int x=0;x<12;x++)
                        Dot(end-x,eye,x<2?21:x<5?(veteran?18:26):veteran?23:24);
                }
                var t=new Texture2D(96,84,TextureFormat.RGBA32,false);
                CleanBody(image);
                t.SetPixels32(image);
                t.Apply();
                return t;
            }
        }

        // A wisp expands into hooked lobes, then breaks into separate drifting flecks.
        // The same seeded cells persist through every frame to avoid random flicker.
        static Texture2D SmokeFrame(int frame)
        {
            var t=new Texture2D(96,84,TextureFormat.RGBA32,false);
            var pixels=new Color32[96*84];
            float age=frame/10f;
            var rand=new System.Random(427);
            for(int k=0;k<36;k++){
                float U() => (float)rand.NextDouble();
                float u=U(),v=U(),a=U()*2*PI;
                float progress=Clamp01((age-.10f*u)*1.16f);
                float spread=.48f+.78f*Sin(progress*PI*.72f);
                float radius=(3+U()*6)*(1.1f-progress)*(.66f+.42f*Sin(progress*PI));
                float curl=a+progress*4;
                float cx=49+(u-.5f)*42*spread-progress*13+Cos(curl)*progress*7;
                float cy=24+(v-.5f)*32*spread+progress*(10+u*14)+Sin(curl)*progress*5;
                float rx=radius*(1.8f-progress),ry=radius*.85f;
                if(ry<.7f)continue;
                for(int y=Max(0,FloorToInt(cy-ry));y<=Min(83,CeilToInt(cy+ry));y++)
                for(int x=Max(0,FloorToInt(cx-rx));x<=Min(95,CeilToInt(cx+rx));x++){
                    float dx=(x-cx)/rx,dy=(y-cy)/ry;
                    if(dx*dx+dy*dy>1)continue;
                    if(progress>.38f && Pow(dx-.39f,2)+Pow(dy+.24f,2)<progress*.55f)continue;
                    int tone=dy>.72f?2:k%4==0?1:0;
                    pixels[y*96+x]=tone==0?new Color32(12,9,21,245):
                        tone==1?new Color32(25,18,39,235):new Color32(58,45,73,207);
                }
            }
            for(int strand=0;strand<5;strand++){
                float swirl=age*4+strand*2;
                for(int i=0;i<46;i++){
                    float f=i/45f;
                    int x=RoundToInt(63-i-age*10+f*6*Sin(swirl+f*5));
                    int y=RoundToInt(14+strand*5+age*16+f*(4+age*15)+
                        (2+6*f)*Sin(swirl+f*6));
                    int thickness=RoundToInt((1-f)*3*(1-age));
                    if(age>.35f && Sin(f*13+swirl)<age-.55f)continue;
                    for(int p=-thickness;p<=thickness;p++)
                        pixels[(y+p)*96+x]=new Color32(16,11,26,223);
                }
            }
            t.SetPixels32(pixels);
            t.Apply();
            return t;
        }

        static Sprite Dust(int key)
        {
            var tex=Read(Ref+"Sprites/FX/DashDust/DashDust"+key.ToString("00")+".png");
            var pixels=tex.GetPixels32();
            for(int n=0;n<pixels.Length;n++){
                var c=pixels[n];
                if(c.a==0)continue;
                pixels[n]=c.g>130?new Color32(32,23,46,c.a):new Color32(12,9,21,c.a);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Save(tex,"ShadeDust_"+key.ToString("00"));
        }

        public static void BuildDash()
        {
            var src=AssetDatabase.LoadAssetAtPath<AnimationClip>(Ref+"Animations/Dash.anim");
            var bind=AnimationUtility.GetObjectReferenceCurveBindings(src).Single(b=>b.propertyName=="m_Sprite");
            int[] poses={2,3,4,5,4,6};
            foreach(string name in new[]{"Gangrim","Ihyeon"}){
                var tex=Read(Base+"Art/TeamIdle56/"+name+"_Idle56_01.png");
                var pixels=tex.GetPixels32();
                UnityEngine.Object.DestroyImmediate(tex);
                var keys=new ObjectReferenceKeyframe[poses.Length];
                float rate=keys.Length/TrainingPlayground.DashTime;
                int standingTop=Part("Dash","Head",1).top;
                for(int k=0;k<keys.Length;k++){
                    int f=poses[k];
                    var head=Part("Dash","Head",f);
                    var legs=Part("Dash","RightLeg",f);
                    var far=Part("Dash","LeftLeg",f);
                    int drop=head.top-standingTop;
                    var drawing=new RunDrawing(name,pixels,k,46+drop);
                    var frame=drawing.DashPose(drop,RoundToInt(head.center.x-47),legs.bottom,far.bottom);
                    keys[k]=new ObjectReferenceKeyframe{time=k/rate,value=Save(frame,name+"_Dash_"+(k+1).ToString("00"))};
                }
                string path=Out+name+"Dash.anim";
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
                clip.frameRate=rate;
                AnimationUtility.SetObjectReferenceCurve(clip,bind,keys);
                var settings=AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime=false;
                settings.stopTime=TrainingPlayground.DashTime;
                AnimationUtility.SetAnimationClipSettings(clip,settings);
                var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(Out+name+"Idle.controller");
                var sm=ctrl.layers[0].stateMachine;
                var state=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="Dash");
                if(!state)state=sm.AddState("Dash");
                state.motion=clip;
                EditorUtility.SetDirty(ctrl);
            }
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var rig=UnityEngine.Object.FindFirstObjectByType<TrainingPlayground>();
            rig.dashSmoke=Enumerable.Range(0,11).Select(k=>Save(SmokeFrame(k),"ShadeSmoke_"+(k+1).ToString("00"))).ToArray();
            rig.dashDust=Enumerable.Range(1,7).Select(Dust).ToArray();
            EditorUtility.SetDirty(rig);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Dash scene save failed");
            Debug.Log("DASH CLIPS SAVED");
        }
    }
}
