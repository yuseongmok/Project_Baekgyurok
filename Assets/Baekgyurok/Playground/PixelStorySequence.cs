using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    [RequireComponent(typeof(Camera),typeof(AudioSource))]
    public abstract partial class PixelStorySequence : MonoBehaviour
    {
        [Tooltip("Build Settings scene path. Leave empty to hold the final frame.")]
        [SerializeField] string nextScenePath="";
        public event Action Completed;
        public bool Finished { get; private set; }
        protected const int W=640,H=360;
        protected readonly Color32[] frame=new Color32[W*H];
        protected readonly PixelCinema cinema=new PixelCinema(W,H);
        protected AudioClip detailMix;
        protected AudioSource[] voices;
        protected double startDsp;
        Texture2D screen;
        Sprite display;
        GameObject stage;
        Camera view;
        float elapsed;
        int last;
        StoryGate gate;
        bool scheduled;

        protected abstract float Length { get; }
        protected abstract string StageName { get; }
        protected abstract void PrepareSequence();
        protected abstract void RenderFrame(float seconds);
        protected abstract void ScheduleSound();
        protected virtual void UpdateSound(float seconds) {}

        protected void Start()
        {
            view=GetComponent<Camera>();
            FitCamera();
            screen=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            stage=new GameObject(StageName,typeof(SpriteRenderer));
            stage.transform.SetParent(transform,false);
            stage.transform.localPosition=Vector3.forward*10;
            display=Sprite.Create(screen,new Rect(0,0,W,H),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            stage.GetComponent<SpriteRenderer>().sprite=display;
            PrepareSequence();
            Present(0);
            if (RoomSession.Current) gate = GetComponent<StoryGate>();
            if (gate) gate.Prepared(nextScenePath);
            else { ScheduleSound(); scheduled = true; }
        }

        void Present(float seconds)
        {
            RenderFrame(seconds);
            screen.SetPixels32(frame);
            screen.Apply(false);
        }

        void FitCamera()
        {
            int fit=Min(view.pixelWidth/W,view.pixelHeight/H);
            view.orthographicSize=fit>0?view.pixelHeight/(64f*fit):Max(5.625f,10f/view.aspect);
        }

        protected void Update()
        {
            FitCamera();
            if(Finished)return;
            if (!scheduled)
            {
                if (!gate || !gate.CanPlay) return;
                ScheduleSound();
                scheduled = true;
            }
            elapsed=AudioSettings.outputSampleRate>0
                ? Clamp((float)(AudioSettings.dspTime-startDsp),0,Length)
                : Min(Length,elapsed+Time.unscaledDeltaTime);
            UpdateSound(elapsed);
            int n=FloorToInt(elapsed*24);
            if(elapsed>=Length){
                // Always display the authored black endpoint, even after a dropped frame.
                Present(Length);
                Finished=true;
                if(!string.IsNullOrEmpty(nextScenePath))StartCoroutine(LoadAfterBlack());
                Completed?.Invoke();
            }else if(n!=last){Present(n/24f);last=n;}
        }

        System.Collections.IEnumerator LoadAfterBlack()
        {
            // Keep this camera and its last frame until the replacement is ready.
            yield return null;
            if (gate) { gate.Finish(); yield break; }
            int index=SceneUtility.GetBuildIndexByScenePath(nextScenePath);
            if(index<0){
                Debug.LogError("Story scene missing from build: "+nextScenePath,this);
                yield break;
            }
            if(nextScenePath==TrainingRoute.Yard)
                TrainingRoute.BeginStory();
            SceneManager.LoadSceneAsync(index,LoadSceneMode.Single);
        }

        protected void OnDestroy()
        {
            if(voices!=null)for(int i=0;i<voices.Length;i++)if(voices[i]){
                voices[i].Stop();
                if(i!=0)Destroy(voices[i]);
            }
            if(detailMix)Destroy(detailMix);
            if(display)Destroy(display);
            if(screen)Destroy(screen);
            if(stage)Destroy(stage);
        }

        protected static readonly Color32 Gold=new Color32(255,207,109,255), Red=new Color32(250,60,35,255),
            Jade=new Color32(89,239,221,255), Ink=new Color32(24,13,29,255), Paper=new Color32(255,243,214,255);

        protected static float Ease(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
        protected static float Pulse(float t,float a,float b,float fade)=>Ease(t,a,a+fade)*(1-Ease(t,b-fade,b));
        protected static int R(float x)=>RoundToInt(x);
        protected static int Index(int x,int y)=>(H-1-y)*W+x;
        protected void Dot(int x,int y,Color32 c,float a=1)
        {
            if((uint)x>=W||(uint)y>=H||a<=0)return;
            int k=Index(x,y);
            frame[k]=a>=1?c:Color32.Lerp(frame[k],c,a);
        }
        protected void Box(int x,int y,int w,int h,Color32 c,float a=1)
        {
            for(int j=y;j<y+h;j++) for(int i=x;i<x+w;i++)Dot(i,j,c,a);
        }
        protected void Glow(int x,int y,int w,int h,Color32 c,float a)
        {
            if(a<=0)return;
            for(int j=-h;j<=h;j++)for(int i=-w;i<=w;i++){
                float f=1-i*i/(float)(w*w)-j*j/(float)(h*h);
                if(f>0)Dot(x+i,y+j,c,f*f*a);
            }
        }

    }
}
