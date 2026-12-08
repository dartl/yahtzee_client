using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Yahtzee.Core
{
    /// <summary>
    /// Studio lighting for Classic Clean (soft shadows, bright ambient, no neon Bloom).
    /// Kept type name for existing call sites (UIManager).
    /// </summary>
    public static class NeonVisualBootstrap
    {
        private const string VolumeName = "YahtzeeGlobalVolume";
        private const string FillLightName = "YahtzeeFillLight";
        private const string RimLightName = "YahtzeeRimLight";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            Ensure();
        }

        public static void Ensure()
        {
            var board = BoardSkinConfig.Active;
            ConfigureCamera(board);
            ConfigureKeyLight(board);
            EnsureFillLights(board);
            ConfigurePostProcessing(board);
            NeutralizeSceneVolumes();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(board.ambientLight, Color.white, 0.15f);
            RenderSettings.ambientEquatorColor = board.ambientLight;
            RenderSettings.ambientGroundColor = Color.Lerp(board.ambientLight, board.wallColor, 0.35f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
        }

        private static void ConfigureCamera(BoardSkinConfig board)
        {
            var camera = Camera.main;
            if (camera == null)
                return;

            camera.backgroundColor = board.cameraBackground;
            camera.clearFlags = CameraClearFlags.SolidColor;
            var data = camera.GetComponent<UniversalAdditionalCameraData>();
            if (data != null)
                data.renderPostProcessing = true;
        }

        /// <summary>
        /// Scene "Global Volume" ships with vignette/bloom that muddy the white page behind UI.
        /// Keep tray post-FX light; never darken the Figma #FFFFFF surround.
        /// </summary>
        private static void NeutralizeSceneVolumes()
        {
            var volumes = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < volumes.Length; i++)
            {
                var volume = volumes[i];
                if (volume == null || volume.profile == null)
                    continue;

                if (volume.profile.TryGet(out Vignette vignette))
                {
                    vignette.active = false;
                    vignette.intensity.Override(0f);
                }

                if (volume.profile.TryGet(out Bloom bloom))
                {
                    bloom.active = false;
                    bloom.intensity.Override(0f);
                }

                if (volume.profile.TryGet(out ColorAdjustments color))
                {
                    color.postExposure.Override(0f);
                    color.contrast.Override(0f);
                    color.colorFilter.Override(Color.white);
                }

                if (volume.profile.TryGet(out Tonemapping tonemap))
                {
                    tonemap.mode.Override(TonemappingMode.None);
                }
            }
        }

        private static void ConfigureKeyLight(BoardSkinConfig board)
        {
            Light light = null;
            var go = GameObject.Find("Directional Light");
            if (go != null)
                light = go.GetComponent<Light>();

            if (light == null)
            {
                var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (var i = 0; i < lights.Length; i++)
                {
                    if (lights[i] != null && lights[i].type == LightType.Directional)
                    {
                        light = lights[i];
                        break;
                    }
                }
            }

            if (light == null)
            {
                go = new GameObject("Directional Light");
                light = go.AddComponent<Light>();
                light.type = LightType.Directional;
            }

            light.type = LightType.Directional;
            light.color = board.keyLightColor;
            light.intensity = Mathf.Max(0.95f, board.keyLightIntensity);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.62f;
            light.shadowBias = 0.04f;
            light.shadowNormalBias = 0.35f;
            light.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
        }

        private static void EnsureFillLights(BoardSkinConfig board)
        {
            EnsurePoint(FillLightName, new Vector3(0.9f, 2.8f, -1.1f), board.fillLightColor, Mathf.Max(0.28f, board.fillLightIntensity), 12f);
            // Soft bounce from the opposite side — fills wood without killing key shadows.
            EnsurePoint(RimLightName, new Vector3(-1.5f, 2.2f, 1.1f), new Color(0.82f, 0.86f, 0.94f, 1f), 0.18f, 10f);
        }

        private static void EnsurePoint(string name, Vector3 pos, Color color, float intensity, float range)
        {
            var existing = GameObject.Find(name);
            GameObject go;
            if (existing == null)
            {
                go = new GameObject(name);
                go.AddComponent<Light>();
            }
            else
            {
                go = existing;
            }

            go.transform.position = pos;
            var light = go.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private static void ConfigurePostProcessing(BoardSkinConfig board)
        {
            var volumeGo = GameObject.Find(VolumeName);
            Volume volume;
            if (volumeGo == null)
            {
                volumeGo = new GameObject(VolumeName);
                volume = volumeGo.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 10f;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "YahtzeeCleanProfile";
                volume.profile = profile;
            }
            else
            {
                volume = volumeGo.GetComponent<Volume>();
                if (volume != null)
                    volume.priority = 10f;
            }

            if (volume == null || volume.profile == null)
                return;

            if (!volume.profile.TryGet(out Bloom bloom))
                bloom = volume.profile.Add<Bloom>(true);
            bloom.active = board.enableBloom;
            bloom.threshold.Override(1.2f);
            bloom.intensity.Override(board.enableBloom ? 0.15f : 0f);

            if (!volume.profile.TryGet(out Vignette vignette))
                vignette = volume.profile.Add<Vignette>(true);
            vignette.active = false;
            vignette.intensity.Override(0f);

            if (!volume.profile.TryGet(out Tonemapping tonemap))
                tonemap = volume.profile.Add<Tonemapping>(true);
            tonemap.active = true;
            tonemap.mode.Override(TonemappingMode.None);
        }
    }
}
