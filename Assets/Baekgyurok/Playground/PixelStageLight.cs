using System.Collections.Generic;
using UnityEngine;

namespace Baekgyurok.Playground
{
    // One transient world light per encounter. Register receivers once, then sample after posing.
    // Designed for upright, unscaled point-sampled sprites with a bottom-centre foot pivot.
    public sealed class PixelStageLight : System.IDisposable
    {
        public enum Surface { Actor, Stone, Timber, Roof, Shadow }
        struct Receiver
        {
            public SpriteRenderer source, overlay;
            public Surface surface;
            public float floor;
        }

        readonly List<Receiver> receivers = new List<Receiver>();
        readonly MaterialPropertyBlock props = new MaterialPropertyBlock();
        readonly Material material;
        static readonly int LightData = Shader.PropertyToID("_StageLight");
        static readonly int Tint = Shader.PropertyToID("_StageTint");
        static readonly int Shape = Shader.PropertyToID("_StageShape");
        static readonly int Bounds = Shader.PropertyToID("_StageBounds");
        static readonly int Passage = Shader.PropertyToID("_PassageDepth");
        static readonly int Portal = Shader.PropertyToID("_PassageImage");

        // Apply only to the travellers selected after this frame's light pass.
        public void CrossPassage(SpriteRenderer actor, Texture portal, float depth)
        {
            if (depth <= 0) return;
            foreach (var receiver in receivers)
            {
                if (receiver.source != actor || receiver.surface != Surface.Actor || !receiver.overlay.enabled) continue;
                receiver.overlay.GetPropertyBlock(props);
                props.SetTexture(Portal, portal);
                props.SetFloat(Passage, depth);
                receiver.overlay.SetPropertyBlock(props);
                props.Clear();
                break;
            }
        }

        public PixelStageLight()
        {
            material = new Material(Resources.Load<Shader>("PixelStageLight"));
        }

        public void Add(SpriteRenderer source, Surface surface, float groundY = 0, int shadowOrder = -2)
        {
            var layer = new GameObject("Light " + surface);
            layer.layer = source.gameObject.layer;
            layer.transform.SetParent(source.transform, false);
            layer.transform.localPosition = Vector3.back * .02f;
            var overlay = layer.AddComponent<SpriteRenderer>();
            overlay.sprite = source.sprite;
            overlay.sharedMaterial = material;
            overlay.sortingLayerID = source.sortingLayerID;
            overlay.sortingOrder = surface == Surface.Shadow ? shadowOrder : source.sortingOrder;
            overlay.enabled = false;
            receivers.Add(new Receiver { source = source, overlay = overlay, surface = surface, floor = groundY });
        }

        public void Sample(Vector2 point, Color tint, float radius, float power)
        {
            props.Clear();
            foreach (var receiver in receivers)
            {
                var src = receiver.source;
                var dst = receiver.overlay;
                if (!dst) continue;
                dst.enabled = power > .001f && src && src.enabled && !src.forceRenderingOff && src.sprite;
                if (!dst.enabled) continue;

                Sprite sprite = src.sprite;
                dst.sprite = sprite;
                if (receiver.surface == Surface.Actor) dst.sortingOrder = src.sortingOrder;
                // The shader mirrors local vertices and edge samples together.
                Vector3 origin = src.transform.position;
                float slope = 0;
                float strength = power * src.color.a;
                if (receiver.surface == Surface.Shadow)
                {
                    float height = receiver.floor - origin.y;
                    slope = Mathf.Clamp((origin.x-point.x) / Mathf.Max(.85f, point.y-receiver.floor), -1.25f, 1.25f);
                    dst.transform.localPosition = new Vector3(-height*slope, height, .02f);
                    strength *= Mathf.Clamp01(1 + height * .6f);
                }
                Rect r = sprite.rect;
                var texture = sprite.texture;
                props.SetVector(Bounds, new Vector4(r.xMin/texture.width, r.yMin/texture.height,
                    r.xMax/texture.width, r.yMax/texture.height));
                props.SetVector(Shape, new Vector4((float)receiver.surface, sprite.pixelsPerUnit, slope, src.flipX ? -1 : 1));
                props.SetVector(LightData, new Vector4(point.x, point.y, 1/Mathf.Max(.01f,radius), strength));
                props.SetColor(Tint, tint);
                dst.SetPropertyBlock(props);
            }
        }

        public void Dispose()
        {
            foreach (var receiver in receivers)
                if (receiver.overlay) Object.Destroy(receiver.overlay.gameObject);
            receivers.Clear();
            Object.Destroy(material);
        }
    }
}
