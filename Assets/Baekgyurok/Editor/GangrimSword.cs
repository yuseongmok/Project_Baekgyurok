using UnityEngine;
using Baekgyurok.Playground;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        const string SwordFolder=Out+"Hwando/";

        partial class RunDrawing
        {
            void Patch(int x,int y,params string[] rows)
            {
                const string ids="0123456789ABCDEFGHIJKLMNOPQRS";
                foreach(string row in rows){
                    for(int j=0;j<row.Length;j++){
                        int p=ids.IndexOf(row[j]);
                        if(p>=0)Dot(x+j,y,p);
                    }
                    y++;
                }
            }
            // Fill a hand-authored silhouette in body coordinates.
            void Panel(int p,params int[] points)
            {
                int min=84,max=0;
                for(int i=1;i<points.Length;i+=2){min=Min(min,points[i]);max=Max(max,points[i]);}
                for(int y=min;y<=max;y++){
                    int left=96,right=-1;
                    for(int i=0;i<points.Length;i+=2){
                        int j=(i+2)%points.Length;
                        int a=points[i+1],b=points[j+1];
                        if(y<Min(a,b)||y>Max(a,b))continue;
                        int x=RoundToInt(Lerp(points[i],points[j],Mathf.InverseLerp(a,b,y)));
                        left=Min(left,x);right=Max(right,x);
                    }
                    for(int x=left;x<=right;x++)Dot(x,y,p);
                }
            }

            Color32[] FinishSword(int hx,int hy,int angle,bool behind=false,bool smoke=false)
            {
                if(behind)Blade(hx-48,83-hy,angle,smoke);
                for(int n=0;n<image.Length;n++)
                    if(image[n].a!=0){
                        int index=n%96+24+(bottomPadding+n/96)*144;
                        // Composite every opaque body pixel over the far-side weapon.
                        cell[index]=image[n];
                    }
                if(!behind)Blade(hx-48,83-hy,angle);
                if(smoke)return SealGrip();
                Fingers(hx,hy,angle);
                return SealGrip();
            }

            void Fingers(int hx,int hy,int angle)
            {
                // Leave the hilt visible through the gap between thumb and fingers.
                string[] fingers=angle>45?
                    new[]{"..00.",".0IF0","0JH70","0FC70",".070."}:
                    new[]{".000.","0JI70","0HF70",".7C0.","..0.."};
                for(int j=0;j<5;j++)
                for(int i=0;i<5;i++){
                    int p="0123456789ABCDEFGHIJKLMN".IndexOf(fingers[j][i]);
                    if(p>=0)Ink(hx-50+i,85-hy-j,p);
                }
            }

            Color32[] SealGrip()
            {
                // Close pinholes only where the sword meets an opaque body edge.
                // Leave the open strands and particles of the wake untouched.
                for(int y=1;y<83;y++)
                for(int x=1;x<95;x++){
                    int n=x+y*96;
                    int i=x+24+(bottomPadding+y)*144;
                    if(cell[i].a!=0 || cell[i-1].a==0 || cell[i+1].a==0 ||
                       cell[i-144].a==0 || cell[i+144].a==0)continue;
                    if(image[n-1].a!=0 || image[n+1].a!=0 ||
                       image[n-96].a!=0 || image[n+96].a!=0)cell[i]=palette[0];
                }
                return cell;
            }

            void CutSleeve(int s,int t,int e,int v,int h,int y)
            {
                // Two tapered cloth panels with a folded inner elbow and brass cuff.
                void Fold(int x1,int y1,int x2,int y2,int a,int b,int p,int shift){
                    float len=Max(1,Vector2.Distance(new Vector2(x1,y1),new Vector2(x2,y2)));
                    float u=(y1-y2)/len,w=(x2-x1)/len;
                    int X(int r)=>RoundToInt(u*(r+shift));
                    int Y(int r)=>RoundToInt(w*(r+shift));
                    Panel(p,x1+X(a),y1+Y(a),x2+X(b),y2+Y(b),
                        x2+X(-b),y2+Y(-b),x1+X(-a),y1+Y(-a));
                }
                // The two angled panels share a rounded elbow, including on tight folds.
                Stroke(e,v,e,v,3,0);
                Fold(s,t,e,v,4,3,0,0);
                Fold(e,v,h,y,3,2,0,0);
                Stroke(e,v,e,v,2,2);
                Fold(s,t,e,v,3,2,2,0);
                Fold(s,t,e,v,2,1,3,-1);
                Fold(e,v,h,y,2,1,2,0);
                Fold(e,v,h,y,1,0,veteran?4:16,-2);
                if(!veteran){
                    Fold(s,t,e,v,3,2,27,0);
                    Fold(s,t,e,v,2,1,28,-1);
                    Fold(e,v,h,y,2,1,14,0);
                    Fold(e,v,h,y,1,0,20,-1);
                }
                Patch(s-4,t-4,"..34443.",".3444332","23333322","1233222.","012222..");
                if(veteran)Patch(s-4,t-2,"..NNNN.",".NNNCC.","NCC....");
                else Patch(s-3,t-4,"..C..",".C.C.","C.D.C","..C..");
                int cx=(e+2*h)/3,cy=(v+2*y)/3;
                Fold(cx,cy,h,y,2,1,12,0);
                Fold(cx,cy,h,y,1,1,1,0);
                Dot(cx,cy-1,18);
            }

        }
    }
}
