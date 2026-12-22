using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        partial class RunDrawing
        {
            // TeamIdle56, top-left coordinates. Solve before rounding to pixels.
            const float Spine=10, ShoulderRadius=6, ArmBone=9, LegBone=12;
            Vector2 belt=new Vector2(48,58);
            Vector2 chin, grip=new Vector2(58,60);
            float leanAngle, headAngle;
            static Vector2 Rotate(Vector2 p,float a)
            {
                float c=Cos(a),s=Sin(a);
                return new Vector2(c*p.x-s*p.y,s*p.x+c*p.y);
            }

            // The elbow/knee lies on the circle equidistant from both ends.
            // The old joint key controls the bend plane, including foreshortening.
            static Vector2 Joint(Vector2 root,Vector2 end,Vector2 hint,float length)
            {
                var axis=end-root;
                var middle=(end+root)*.5f;
                var normal=axis.sqrMagnitude<.001f ? Vector2.right :
                    new Vector2(-axis.y,axis.x).normalized;
                float radius2=length*length-axis.sqrMagnitude*.25f;
                if(radius2<-.001f)throw new System.InvalidOperationException("Unreachable joint target");
                float radius=Sqrt(Max(0,radius2));
                float side=Clamp(Vector2.Dot(hint-middle,normal),-radius,radius);
                var joint=middle+normal*side;
                // Depth is discarded only at rasterization.
                float z2=Max(0,radius2-side*side);
                if(Abs((joint-root).sqrMagnitude+z2-length*length)>.002f ||
                   Abs((joint-end).sqrMagnitude+z2-length*length)>.002f)
                    throw new System.InvalidOperationException("Bone length drift");
                return joint;
            }

            void SetStance(int drop,int lean)
            {
                belt=new Vector2(48,58+drop);
                leanAngle=Atan2(lean,14f);
                chin=belt+Rotate(Vector2.down*Spine,leanAngle);
                headAngle=leanAngle*.32f;
                grip=belt+Rotate(new Vector2(10,2),leanAngle);
            }

            // Both unarmed and sword-carry poses use the same two rigid pieces.
            // Inverse rotation fills the lattice without scaling a row or column.
            void DrawUpper()
            {
                for(int part=0;part<2;part++){
                    bool head=part==1;
                    Vector2 origin=head?chin:belt;
                    float angle=head?headAngle:leanAngle;
                    int cx=RoundToInt(origin.x),cy=RoundToInt(origin.y);
                    for(int y=cy-26;y<=cy+18;y++)
                    for(int x=cx-23;x<=cx+26;x++){
                        var local=Rotate(new Vector2(x,y)-origin,-angle);
                        int u=48+RoundToInt(local.x),v=(head?48:58)+RoundToInt(local.y);
                        if(u<28 || u>65 || v<28 || v>65)continue;
                        if(head){
                            if(v>48 || (v>=41 && u<40) || (v>=48 && u>54))continue;
                        }else{
                            if(v<48 || (v<=51 && u<40) || u<(veteran?36:35))continue;
                            if(!veteran && v<52 && u<43 && Pixel(u,v).g>Pixel(u,v).r+30)continue;
                        }
                        Copy(u,v,x,y);
                    }
                }
            }

            // Keep the foot at the original ground height. Shorten the horizontal
            // stride only when a target outside the limb's reach would stretch it.
            Vector2 SolveLeg(ref int kneeX,ref int kneeY,ref int ankleX,int ankleY)
            {
                var root=belt+new Vector2(ankleX<belt.x?-3:3,2);
                float dy=ankleY-root.y;
                int reach=FloorToInt(Sqrt(Max(0,4*LegBone*LegBone-dy*dy)));
                ankleX=Clamp(ankleX,RoundToInt(root.x)-reach,RoundToInt(root.x)+reach);
                var knee=Joint(root,new Vector2(ankleX,ankleY),new Vector2(kneeX,kneeY),LegBone);
                kneeX=RoundToInt(knee.x);
                kneeY=RoundToInt(knee.y);
                return root;
            }

            static Vector2 Shoulder(int[,] keys,int i,bool main)
            {
                var waist=new Vector2(keys[i,2],keys[i,3]);
                var neck=new Vector2(keys[i,0],keys[i,1]+1);
                var axis=(waist-neck).normalized;
                float yaw=Clamp(keys[i,4]/6f,-1,1);
                if(yaw<0 && keys[i,7]>=90 && keys[i,7]<110)yaw=.85f;
                // Drive clavicles from the authored blade angle, independent
                // of the constrained wrist, so the same shoulder is used twice.
                float lift=Clamp01((keys[i,7]-30)/55f)*(main?.85f:.48f);
                float side=(main?-1:1)*yaw*ShoulderRadius*Cos(lift);
                return neck+axis*(3-ShoulderRadius*Sin(lift))+new Vector2(axis.y,-axis.x)*side;
            }

            static void FitStrike(int[,] keys,int i)
            {
                var waist=new Vector2(keys[i,2],keys[i,3]);
                var direction=new Vector2(keys[i,0],keys[i,1]+1)-waist;
                var neck=waist+direction.normalized*Spine;
                keys[i,0]=RoundToInt(neck.x);
                keys[i,1]=RoundToInt(neck.y)-1;
                // Fit both hands first, so the blade and its wake use the same grip.
                for(int j=5;j<=8;j+=3){
                    var root=Shoulder(keys,i,j==5);
                    var offset=new Vector2(keys[i,j],keys[i,j+1])-root;
                    var end=root+Vector2.ClampMagnitude(offset,2*ArmBone-.72f);
                    keys[i,j]=RoundToInt(end.x);
                    keys[i,j+1]=RoundToInt(end.y);
                }
            }

            void Arm(int[,] keys,int i,bool main)
            {
                int j=main?5:8;
                Vector2 start=Shoulder(keys,i,main),end=new Vector2(keys[i,j],keys[i,j+1]);
                Vector2 hint=(start+end)*.5f+new Vector2(main && end.x>start.x?2:-2,4);
                var elbow=Joint(start,end,hint,ArmBone);
                CutSleeve(RoundToInt(start.x),RoundToInt(start.y),RoundToInt(elbow.x),
                    RoundToInt(elbow.y),keys[i,j],keys[i,j+1]);
            }
        }
    }
}
