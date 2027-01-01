using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Baekgyurok.Playground
{
    // Only the village camera holds a frame. Simulation and network ticks continue.
    internal sealed class VillageSealImpact : ScriptableRenderPass
    {
        readonly Camera view;
        readonly Material ink;
        RTHandle held;
        int phase;
        bool capture;

        internal VillageSealImpact(Camera camera)
        {
            view=camera;
            var shader=Resources.Load<Shader>("VillageSealImpact");
            if(shader && shader.isSupported)ink=CoreUtils.CreateEngineMaterial(shader);
            renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture=true;
        }

        internal void Sample(TrainingPlayground.JointStep step,float age,float endTime)
        {
            int next=step==TrainingPlayground.JointStep.Burn && age>=4.87f?1:
                step==TrainingPlayground.JointStep.Finish && endTime<TrainingPlayground.SealBreakDelay?2:0;
            if(next==phase || !ink)return;
            if(next==0){Stop();return;}
            if(phase==0)RenderPipelineManager.beginCameraRendering+=Enqueue;
            phase=next;
            capture=true;
            ink.SetFloat("_Impact",phase==2?1:0);
        }

        void Enqueue(ScriptableRenderContext context,Camera camera)
        {
            if(camera==view)camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
        }

        public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
        {
            var resources=frame.Get<UniversalResourceData>();
            if(resources.isActiveTargetBackBuffer)return;
            var desc=frame.Get<UniversalCameraData>().cameraTargetDescriptor;
            desc.depthBufferBits=0;
            desc.msaaSamples=1;
            desc.bindMS=false;
            capture|=RenderingUtils.ReAllocateHandleIfNeeded(ref held,desc,FilterMode.Point,
                TextureWrapMode.Clamp,name:"Village seal hold");
            var frozen=graph.ImportTexture(held);
            var scene=resources.activeColorTexture;
            if(capture)
            {
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(scene,frozen,ink,0));
                capture=false;
            }
            graph.AddBlitPass(frozen,scene,Vector2.one,Vector2.zero);
        }

        internal void Stop()
        {
            RenderPipelineManager.beginCameraRendering-=Enqueue;
            phase=0;
            held?.Release();
            held=null;
        }

        internal void Dispose()
        {
            Stop();
            CoreUtils.Destroy(ink);
        }
    }
}