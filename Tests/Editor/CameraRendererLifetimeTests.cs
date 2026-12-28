using NUnit.Framework;
using UnityEngine.Rendering.Universal;

namespace UnityEngine.Rendering.Tests
{
    class CameraRendererLifetimeTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void BaseCameraUsesCurrentRendererAfterBeginCameraRendering(bool nestedRequest)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Requires a graphics device.");
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null)
                Assert.Ignore("Requires an active URP asset.");

            var outer = CreateCamera("Outer", Color.green);
            var inner = CreateCamera("Inner", Color.red);
            var outerTarget = RenderTexture.GetTemporary(64, 64, 24, RenderTextureFormat.ARGB32);
            var innerTarget = RenderTexture.GetTemporary(64, 64, 24, RenderTextureFormat.ARGB32);
            var probe = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            ScriptableRenderer before = null, after = null;
            int callbacks = 0;

            void RebuildRenderer(ScriptableRenderContext context, Camera camera)
            {
                if (camera != outer || callbacks++ != 0)
                    return;

                // Only invalidate the in-memory renderer. No settings or renderer features change.
                before = pipeline.GetRenderer(-1);
                pipeline.scriptableRendererData.SetDirty();
                if (nestedRequest)
                    RenderPipeline.SubmitRenderRequest(inner, new UniversalRenderPipeline.SingleCameraRequest { destination = innerTarget });
                after = pipeline.GetRenderer(-1);
            }

            try
            {
                RenderTexture.active = outerTarget;
                GL.Clear(true, true, Color.black);
                RenderTexture.active = previous;
                RenderPipelineManager.beginCameraRendering += RebuildRenderer;
                RenderPipeline.SubmitRenderRequest(outer, new RenderPipeline.StandardRequest { destination = outerTarget });
                Assert.AreEqual(1, callbacks);
                Assert.NotNull(before);
                Assert.NotNull(after);
                Assert.AreNotSame(before, after);
                Assert.AreSame(after, pipeline.GetRenderer(-1));

                RenderTexture.active = outerTarget;
                probe.ReadPixels(new Rect(32, 32, 1, 1), 0, 0);
                var pixel = probe.GetPixel(0, 0);
                Assert.Greater(pixel.g, pixel.r + 0.2f, "The outer camera did not render into its target.");
                if (nestedRequest)
                {
                    RenderTexture.active = innerTarget;
                    probe.ReadPixels(new Rect(32, 32, 1, 1), 0, 0);
                    pixel = probe.GetPixel(0, 0);
                    Assert.Greater(pixel.r, pixel.g + 0.2f, "The nested camera did not keep its own output.");
                }
            }
            finally
            {
                RenderPipelineManager.beginCameraRendering -= RebuildRenderer;
                RenderTexture.active = previous;
                Object.DestroyImmediate(probe);
                Object.DestroyImmediate(inner.gameObject);
                Object.DestroyImmediate(outer.gameObject);
                RenderTexture.ReleaseTemporary(innerTarget);
                RenderTexture.ReleaseTemporary(outerTarget);
            }
        }

        static Camera CreateCamera(string name, Color color)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
            var camera = go.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = color;
            camera.cullingMask = 0;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            return camera;
        }
    }
}
