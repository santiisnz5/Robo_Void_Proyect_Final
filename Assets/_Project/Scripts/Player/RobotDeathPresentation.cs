using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RobotSurvivor.Prototype
{
    internal sealed class RobotDeathPresentation : IDisposable
    {
        private const int DisplayLayer = 29;
        private const int DisplayMask = 1 << DisplayLayer;
        private static readonly int Emission = Shader.PropertyToID("_EmissionStrength");

        private readonly OrbitFollowCamera followCamera;
        private readonly Camera camera;
        private readonly UniversalAdditionalCameraData cameraData;
        private readonly CameraClearFlags clearFlags;
        private readonly Color background;
        private readonly int cullingMask;
        private readonly bool postProcessing, occlusion, followEnabled;
        private readonly Vector3 cameraPosition;
        private readonly Quaternion cameraRotation;

        private readonly Transform robot;
        private readonly RobotLocomotion locomotion;
        private readonly Vector3 robotPosition, origin;
        private readonly Quaternion robotRotation, heading, localHeading;
        private readonly (MeshRenderer Renderer, int Layer, MaterialPropertyBlock Properties, float Emission)[] parts;
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        private readonly GameObject lighting;

        internal RobotDeathPresentation(ThirdPersonMotor player, OrbitFollowCamera follow)
        {
            followCamera = follow;
            camera = follow.GetComponent<Camera>();
            cameraData = camera.GetUniversalAdditionalCameraData();
            clearFlags = camera.clearFlags;
            background = camera.backgroundColor;
            cullingMask = camera.cullingMask;
            occlusion = camera.useOcclusionCulling;
            postProcessing = cameraData.renderPostProcessing;
            followEnabled = follow.enabled;
            cameraPosition = camera.transform.position;
            cameraRotation = camera.transform.rotation;

            robot = player.GetComponent<RobotMounts>().VisualRoot;
            locomotion = player.GetComponent<RobotLocomotion>();
            robotPosition = robot.localPosition;
            robotRotation = robot.localRotation;
            origin = player.transform.position;
            Vector3 forward = Vector3.ProjectOnPlane(robot.forward, Vector3.up);
            heading = Quaternion.LookRotation(forward.sqrMagnitude > .01f ? forward : Vector3.forward);
            localHeading = Quaternion.Inverse(player.transform.rotation) * heading;

            robot.gameObject.SetActive(true);
            locomotion.ResetPose();
            var renderers = robot.GetComponentsInChildren<MeshRenderer>();
            parts = new (MeshRenderer, int, MaterialPropertyBlock, float)[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                var material = renderer.sharedMaterial;
                var original = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(original);
                float emission = 0;
                if (material != null && material.HasProperty(Emission))
                    emission = original.HasFloat(Emission) ? original.GetFloat(Emission) : material.GetFloat(Emission);
                parts[i] = (renderer, renderer.gameObject.layer, original, emission);
                renderer.gameObject.layer = DisplayLayer;
            }

            follow.enabled = false;
            camera.cullingMask = DisplayMask;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.useOcclusionCulling = false;
            cameraData.renderPostProcessing = false;

            lighting = new GameObject("Iluminación de derrota");
            lighting.transform.SetPositionAndRotation(origin, heading);
            AddLight("Luz frontal", new Vector3(2.4f, 3.5f, 3.4f), new Color32(233, 244, 255, 255), 4.5f);
            AddLight("Luz de contorno", new Vector3(-2.7f, 2.5f, -.9f), new Color32(122, 173, 255, 255), 3.2f);
        }

        private void AddLight(string name, Vector3 position, Color color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(lighting.transform, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = 8;
            light.cullingMask = DisplayMask;
            light.shadows = LightShadows.None;
        }

        internal void Pose(float progress)
        {
            float buckle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.10f, .48f, progress));
            float collapse = Mathf.Pow(Mathf.InverseLerp(.38f, .90f, progress), 1.8f);
            float recoil = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0, .27f, progress));
            float settle = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.90f, 1, progress));
            robot.localPosition = Vector3.Lerp(robotPosition, localHeading * new Vector3(-.65f, .42f, .1f), collapse)
                + Vector3.up * (.055f * settle - .16f * buckle * (1 - collapse));
            robot.localRotation = localHeading * Quaternion.Euler(-10 * recoil + 15 * buckle - 9 * collapse,
                0, -5 * recoil + 8 * buckle - 97 * collapse - 3 * settle);
            locomotion.PoseDefeat(buckle, collapse);

            float signal = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, .92f, progress));
            if (progress > .25f && progress < .85f)
                signal *= .35f + .65f * Mathf.Abs(Mathf.Sin(progress * 38));
            foreach (var part in parts)
            {
                if (part.Emission <= 0) continue;
                part.Renderer.GetPropertyBlock(properties);
                properties.SetFloat(Emission, part.Emission * signal);
                part.Renderer.SetPropertyBlock(properties);
            }

            float framing = Mathf.SmoothStep(0, 1, progress);
            Vector3 focus = origin + heading * new Vector3(.25f * collapse, Mathf.Lerp(1.23f, .8f, collapse), 0);
            float distance = Mathf.Lerp(4.7f, 3.9f, framing) * Mathf.Max(1, 1.25f / camera.aspect);
            Vector3 offset = heading * Quaternion.Euler(-19, Mathf.Lerp(28, -10, framing), 0) * Vector3.forward * distance;
            camera.transform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
        }

        public void Dispose()
        {
            if (lighting != null)
            {
                lighting.SetActive(false);
                UnityEngine.Object.Destroy(lighting);
            }
            foreach (var part in parts)
            {
                if (part.Renderer == null) continue;
                part.Renderer.gameObject.layer = part.Layer;
                part.Renderer.SetPropertyBlock(part.Properties);
            }
            if (robot != null)
            {
                robot.SetLocalPositionAndRotation(robotPosition, robotRotation);
                if (locomotion != null) locomotion.ResetPose();
            }
            if (camera != null)
            {
                camera.cullingMask = cullingMask;
                camera.clearFlags = clearFlags;
                camera.backgroundColor = background;
                camera.useOcclusionCulling = occlusion;
                if (cameraData != null) cameraData.renderPostProcessing = postProcessing;
                camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            }
            if (followCamera != null) followCamera.enabled = followEnabled;
        }
    }
}
