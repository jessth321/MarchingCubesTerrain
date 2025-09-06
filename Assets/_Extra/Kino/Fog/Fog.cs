//
// KinoFog - Deferred fog effect
//
// Copyright (C) 2015 Keijiro Takahashi
//
// Permission is hereby granted, free of charge, to any person obtaining a copy of
// this software and associated documentation files (the "Software"), to deal in
// the Software without restriction, including without limitation the rights to
// use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of
// the Software, and to permit persons to whom the Software is furnished to do so,
// subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS
// FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR
// COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER
// IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN
// CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
//
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kino
{
    [ExecuteInEditMode]
    [RequireComponent(typeof(Camera))]
    [AddComponentMenu("Kino Image Effects/Fog (URP)")]
    public class Fog : MonoBehaviour
    {
        #region Public Properties

        [SerializeField, Range(0, 10)] float _startDistance = 1;
        public float startDistance
        {
            get => _startDistance;
            set => _startDistance = Mathf.Max(0, value);
        }

        [SerializeField] bool _useRadialDistance = false;
        public bool useRadialDistance
        {
            get => _useRadialDistance;
            set => _useRadialDistance = value;
        }

        [SerializeField] bool _fadeToSkybox = false;
        public bool fadeToSkybox
        {
            get => _fadeToSkybox;
            set => _fadeToSkybox = value;
        }

        #endregion

        #region Private Properties

        [SerializeField] Shader _shader;
        Material _material;

        class FogRenderPass : ScriptableRenderPass
        {
            ProfilingSampler _profilingSampler = new ProfilingSampler("Fog Effect");
            Material _material;
            Fog _fogComponent;

            public FogRenderPass(Material material, Fog component)
            {
                _material = material;
                _fogComponent = component;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            }

            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
            {
                ConfigureTarget(renderingData.cameraData.renderer.cameraColorTarget);
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                var camera = renderingData.cameraData.camera;
                if (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView)
                    return;

                if (_material == null)
                    return;

                CommandBuffer cmd = CommandBufferPool.Get();
                using (new ProfilingScope(cmd, _profilingSampler))
                {
                    _fogComponent.UpdateMaterialProperties(camera);

                    // Get the camera target from the rendering data
                    var cameraTarget = renderingData.cameraData.renderer.cameraColorTarget;

                    // Blit with fog material
                    cmd.Blit(cameraTarget, cameraTarget, _material, 0);
                }

                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
        }

        FogRenderPass _fogPass;

        #endregion

        #region MonoBehaviour Functions

        void OnEnable()
        {
            if (_shader == null)
            {
                Debug.LogError("Fog shader is not assigned");
                return;
            }

            _material = new Material(_shader);
            _material.hideFlags = HideFlags.HideAndDontSave;

            _fogPass = new FogRenderPass(_material, this);

            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;

            if (_material != null)
            {
                CoreUtils.Destroy(_material);
                _material = null;
            }

            _fogPass = null;
        }

        void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera != GetComponent<Camera>()) return;

            // Enqueue the pass - target will be set in OnCameraSetup
            var renderer = camera.GetUniversalAdditionalCameraData().scriptableRenderer;
            renderer.EnqueuePass(_fogPass);
        }

        public void UpdateMaterialProperties(Camera cam)
        {
            if (_material == null) return;

            _material.SetFloat("_DistanceOffset", Mathf.Max(_startDistance, 0));

            // Fog mode setup
            switch (RenderSettings.fogMode)
            {
                case FogMode.Linear:
                    float start = RenderSettings.fogStartDistance;
                    float end = RenderSettings.fogEndDistance;
                    float invDiff = 1.0f / Mathf.Max(end - start, 1.0e-6f);
                    _material.SetFloat("_LinearGrad", -invDiff);
                    _material.SetFloat("_LinearOffs", end * invDiff);
                    _material.DisableKeyword("FOG_EXP");
                    _material.DisableKeyword("FOG_EXP2");
                    break;

                case FogMode.Exponential:
                    _material.SetFloat("_Density", 1.4426950408f * RenderSettings.fogDensity);
                    _material.EnableKeyword("FOG_EXP");
                    _material.DisableKeyword("FOG_EXP2");
                    break;

                case FogMode.ExponentialSquared:
                    _material.SetFloat("_Density", 1.2011224087f * RenderSettings.fogDensity);
                    _material.DisableKeyword("FOG_EXP");
                    _material.EnableKeyword("FOG_EXP2");
                    break;
            }

            // Radial distance
            CoreUtils.SetKeyword(_material, "RADIAL_DIST", _useRadialDistance);

            // Skybox fade
            if (_fadeToSkybox)
            {
                _material.EnableKeyword("USE_SKYBOX");
                var skybox = RenderSettings.skybox;
                _material.SetTexture("_SkyCubemap", skybox.GetTexture("_Tex"));
                _material.SetColor("_SkyTint", skybox.GetColor("_Tint"));
                _material.SetFloat("_SkyExposure", skybox.GetFloat("_Exposure"));
                _material.SetFloat("_SkyRotation", skybox.GetFloat("_Rotation"));
            }
            else
            {
                _material.DisableKeyword("USE_SKYBOX");
                _material.SetColor("_FogColor", RenderSettings.fogColor);
            }

            // Frustum corners
            CalculateFrustumCorners(cam);
        }

        void CalculateFrustumCorners(Camera cam)
        {
            Transform camtr = cam.transform;
            float camNear = cam.nearClipPlane;
            float camFar = cam.farClipPlane;

            float tanHalfFov = Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2);
            Vector3 toRight = camtr.right * camNear * tanHalfFov * cam.aspect;
            Vector3 toTop = camtr.up * camNear * tanHalfFov;

            Vector3 v_tl = camtr.forward * camNear - toRight + toTop;
            Vector3 v_tr = camtr.forward * camNear + toRight + toTop;
            Vector3 v_br = camtr.forward * camNear + toRight - toTop;
            Vector3 v_bl = camtr.forward * camNear - toRight - toTop;

            float v_s = v_tl.magnitude * camFar / camNear;

            _material.SetVector("_FrustumCorners1", new Vector4(v_bl.x, v_bl.y, v_bl.z, v_s));
            _material.SetVector("_FrustumCorners2", new Vector4(v_br.x, v_br.y, v_br.z, v_s));
            _material.SetVector("_FrustumCorners3", new Vector4(v_tr.x, v_tr.y, v_tr.z, v_s));
            _material.SetVector("_FrustumCorners4", new Vector4(v_tl.x, v_tl.y, v_tl.z, v_s));
        }

        #endregion
    }
}