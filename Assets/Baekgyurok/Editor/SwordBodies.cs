using UnityEngine;
using Baekgyurok.Playground;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        partial class RunDrawing
        {
            // Author one equipment-specific body before posing the torso, cloth and feet.
            // The near hand stays on the sash. The far arm ends at the sword socket.
            public static Color32[] SwordBase(string name,Color32[] pixels,bool carry)
            {
                var body=new RunDrawing(name,pixels,0,46);
                for(int y=0;y<84;y++)
                for(int x=0;x<96;x++){
                    if(y>=48 && y<=66 && x>=55)continue;
                    body.Copy(x,y,x,y);
                }
                if(carry){
                    // Join the rounded far shoulder to the collar at x=51.
                    // The elbow tucks into the sash, then turns out to the grip.
                    body.Patch(53,49,
                        "33......","3430....","23330...","123330..",
                        "012230..","012220..","001220..");
                    body.Patch(53,54,body.veteran
                        ? new[]{"11230..","012230.","012220.",".01220.",".07DC0.","..0110."}
                        : new[]{"11RRR0.","11SSS0.","10GGG0.",".0AGE0.",".07DC0.","..0110."});
                }
                return body.image;
            }

            // The far hand, guard and blade sit behind the entire running silhouette.
            // Keep the tip in atlas space even when it passes the body canvas.
            void RunSword()
            {
                int y=RoundToInt(belt.y)+3, x=43;
                int angle=new[]{-164,-166,-168,-166}[phase%4];
                grip=new Vector2(x,y);
                CutSleeve(53,y-10,46,y-7,x,y);
                Blade(x-48,83-y,angle);
                Fingers(x,y,angle);
                for(int n=0;n<image.Length;n++){
                    var c=cell[n%96+24+(bottomPadding+n/96)*144];
                    if(c.a!=0)image[n]=c;
                }
            }

            public static void BakeMovement(Texture2D atlas,string name,Color32[] pixels,bool club=false,bool spear=false,bool bow=false,bool charm=false,bool knife=false)
            {
                var body=knife?KnifeBody(name,pixels):charm?CharmBody(name,pixels):bow?BowBody(name,pixels):spear?SpearBody(name,pixels,55):SwordBase(name,pixels,true);
                var runningBody=SwordBase(name,pixels,false);
                var sprint=knife||charm||bow?body:spear?SpearBody(name,pixels,51):null;
                var dashBody=spear?SpearBody(name,pixels,49):null;
                int[] bottoms=new int[8];
                for(int k=0;k<8;k++)bottoms[k]=Part("Run","RightLeg",k+1).bottom;
                int slot=40;
                foreach(var action in HwandoTraining.Actions)
                for(int k=0;k<action.count;k++){
                    string state=action.name;
                    int angle;
                    bool smoke=false;
                    float spin=0;
                    Texture2D frame;
                    var pose=new RunDrawing(name,body,k,46);
                    if(state=="Idle"){
                        int shoulder=Top("Torso",k)-52;
                        frame=IdleBody(name,body,k,shoulder,true);
                        pose.grip.y+=shoulder;

                        angle=new[]{-22,-22,-23,-24,-23,-22,-21}[k];
                    }else if(state=="Run"){
                        int head=Part("Run","Head",k+1).top;
                        pose=new RunDrawing(name,spear||bow||charm||knife?sprint:runningBody,k,head);
                        pose.club=club;
                        pose.bottomPadding=HwandoTraining.BottomPadding(slot);
                        frame=pose.Draw(bottoms,!spear&&!bow&&!charm&&!knife);
                        Object.DestroyImmediate(frame);
                        if(knife)pose.CarryKnife(0,false);
                        else if(charm)pose.CarryCharm(0,false);
                        else if(bow)pose.CarryBow(0,false);
                        else if(spear)pose.CarrySpear(51,0,false);
                        else for(int n=0;n<pose.image.Length;n++)
                            pose.cell[n%96+24+(pose.bottomPadding+n/96)*144]=pose.image[n];
                        atlas.SetPixels32(slot%8*144,slot/8*128,144,128,pose.SealGrip());
                        slot++;
                        continue;
                    }else if(state=="Dash"){
                        int index=new[]{2,3,4,5,4,6}[k];
                        var head=Part("Dash","Head",index);
                        int drop=head.top-Part("Dash","Head",1).top;
                        int reach=RoundToInt(head.center.x-47);
                        pose=new RunDrawing(name,spear?dashBody:body,k,46+drop);
                        frame=pose.DashPose(drop,reach,Part("Dash","RightLeg",index).bottom,
                            Part("Dash","LeftLeg",index).bottom);

                        // Lift the trailing edge enough to clear the floor during the low dash.
                        angle=new[]{179,169,166,166,169,178}[k];
                        smoke=k>=1 && k<=4;
                    }else{
                        bool roll=state=="DoubleJump",land=state=="Land";
                        string clip=roll?"FrontFlip":land?"Land":"Jump";
                        int f=roll?k+5:land?k+1:state=="Rise"?1:state=="Apex"?2:3;
                        var head=Part(clip,"Head",f);
                        if(roll){
                            var axis=head.center-Part(clip,"Torso",f).center;
                            spin=Atan2(axis.x,-axis.y)-.4f;
                        }
                        frame=pose.Air(state,head.top,Part(clip,"RightLeg",f).bottom,
                            Part(clip,"LeftLeg",f).bottom,spin);
                        if(roll){
                            var pivot=new Vector2(48,55);
                            pose.grip=pivot+Rotate(pose.grip-pivot,spin);
                            angle=RoundToInt(-24-spin*Rad2Deg);
                        }else if(land)angle=k==0?-12:-20;
                        else if(state=="Rise")angle=-35+5*k;
                        else angle=state=="Apex"?-16+10*k:new[]{3,7,9,5}[k];
                    }
                    pose.club=club;
                    int x=RoundToInt(pose.grip.x),y=RoundToInt(pose.grip.y);
                    if(state=="Dash" && k==1 && !club && !spear && !bow && !knife && !charm)y--;
                    // Read the posed body, including the somersault transform and dash shading.
                    frame.GetPixels32().CopyTo(pose.image,0);
                    Object.DestroyImmediate(frame);
                    pose.bottomPadding=HwandoTraining.BottomPadding(slot);
                    if(spear || bow || charm || knife){
                        if(state=="Idle")pose.belt.y+=y-60;
                        if(knife)pose.CarryKnife(spin,smoke,state=="Dash");
                        else if(charm)pose.CarryCharm(spin,smoke);
                        else if(bow)pose.CarryBow(spin,smoke);
                        else pose.CarrySpear(state=="Dash"?49:55,spin,smoke);
                        atlas.SetPixels32(slot%8*144,slot/8*128,144,128,pose.SealGrip());
                    }else atlas.SetPixels32(slot%8*144,slot/8*128,144,128,pose.FinishSword(x,y,angle,true,smoke));
                    slot++;
                }
            }
        }
    }
}
