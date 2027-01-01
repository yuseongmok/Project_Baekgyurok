using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    // Stateless shot curves. Sample from scene time so a replay or late snapshot
    // has the same framing without inheriting the previous rendered frame.
    internal static class PixelCameraMotion
    {
        static float Ramp(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));

        public static float Punch(float age,float attack,float hold,float release)
            =>Ramp(age,0,attack)*(1-Ramp(age,attack+hold,attack+hold+release));

        // A delayed follow, a small overshoot, then a settled endpoint.
        public static float Follow(float phase,float lag,float overshoot)
        {
            float u=InverseLerp(lag,1,phase);
            return Ramp(u,0,.81f)+overshoot*Ramp(u,.51f,.81f)*(1-Ramp(u,.81f,1));
        }

        public static Vector2 Recoil(float age,float duration,Vector2 impulse)
        {
            if(age<0 || age>=duration)return Vector2.zero;
            float u=age/duration;
            return impulse*(Cos(2*PI*u)*(1-u)*(1-u));
        }

        // Frame a 640 x 360 stage at 32 pixels per world unit. Snap only once,
        // after combining the tracking curve and the screen-space impulse.
        // Return the tracking centre before recoil for scenery-bound captions.
        public static Vector2 Frame(Camera lens,Vector2 center,float zoom,Vector2 kickPixels,float maxZoom,bool dolly=false)
        {
            int density=Max(1,RoundToInt(lens.pixelRect.height/360f));
            int pixels=Clamp(RoundToInt(zoom*density),density,FloorToInt(maxZoom*density));
            // During a dolly vary the view continuously, retaining screen-pixel alignment.
            float scale=dolly?Clamp(zoom,1,maxZoom):pixels/(float)density;
            float border=1-1/scale;
            float unit=32*scale*density;
            float Axis(float position,float impulse,float extent)
            {
                float edge=Floor(extent*border*unit);
                return Clamp(Round(position*unit+impulse*density),-edge,edge)/unit;
            }
            lens.orthographicSize=5.625f/scale;
            lens.transform.position=new Vector3(Axis(center.x,kickPixels.x,10),
                Axis(center.y,kickPixels.y,5.625f),-10);
            return new Vector2(Axis(center.x,0,10),Axis(center.y,0,5.625f));
        }
    }
}
