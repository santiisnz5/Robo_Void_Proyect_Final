using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobotSurvivor.Prototype
{
    internal sealed class RobotSelectionPreview : System.IDisposable
    {
        // Keep the display isolated from the arena and off the main camera.
        private const int DisplayLayer = 30;
        private readonly GameObject root;
        private readonly Transform model;
        private readonly RobotLocomotion locomotion;
        private readonly Camera camera;
        private readonly Mesh pedestal;
        private readonly MeshFilter primaryMount;
        private readonly VoxelArtSet art;
        private readonly RobotChassisMeshes meshes;
        private readonly PrototypeSettings settings;
        private readonly List<(MeshFilter filter, Mesh original)> parts = new List<(MeshFilter, Mesh)>();
        private TeslaRingRig teslaRings;
        private RobotChassisId? renderedChassis;
        private float previousFrame, evasionStarted = -10f;
        private bool walking;
        public RenderTexture Texture { get; }
        public bool Walking => walking;

        public RobotSelectionPreview(GameSession session)
        {
            art = session.Art;
            meshes = session.ChassisMeshes;
            settings = session.Settings;
            root = new GameObject("Expositor de chasis");
            root.transform.position = new Vector3(0, -500, 0);
            model = new GameObject("Modelo de exposición") { layer = DisplayLayer }.transform;
            model.SetParent(root.transform, false);

            model.gameObject.SetActive(false);
            var prefabMounts = session.PlayerModel.GetComponent<RobotMounts>();
            var original = prefabMounts.VisualRoot;
            var copies = new Dictionary<Transform, Transform> { { original, model } };
            CopyParts(original, model, copies);
            primaryMount = copies[prefabMounts.PrimaryMount].GetComponent<MeshFilter>();
            locomotion = model.gameObject.AddComponent<RobotLocomotion>();
            session.PlayerModel.GetComponent<RobotLocomotion>().CopyRigTo(locomotion, part => copies[part]);
            model.gameObject.SetActive(true);

            var plinth = new VoxelMeshBuilder(42, 4, 36);
            plinth.Box(0, 0, 1, 42, 2, 34, VoxelPalette.Floor);
            plinth.Box(1, 2, 0, 40, 1, 36, VoxelPalette.Wall);
            plinth.Box(2, 3, 1, 38, 1, 34, VoxelPalette.Grid);
            plinth.Box(3, 2, 35, 36, 1, 1, VoxelPalette.Visor, true);
            pedestal = plinth.Build("Base de calibración", new Vector3(21, 4, 18) * VoxelMeshBuilder.Unit);
            session.Art.Place("Base de calibración", pedestal, root.transform, Vector3.zero, DisplayLayer);

            var rig = new GameObject("Cámara de selección");
            rig.transform.SetParent(root.transform, false);
            rig.transform.localPosition = new Vector3(0, 2.55f, 6);
            rig.transform.LookAt(root.transform.position + Vector3.up * 1.08f);
            camera = rig.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(15, 24, 39, 255);
            camera.cullingMask = 1 << DisplayLayer;
            camera.orthographic = true;
            camera.orthographicSize = 1.62f;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 14;
            camera.allowMSAA = false;
            camera.allowHDR = false;

            AddLight("Luz frontal", new Vector3(-2, 3.6f, 3.4f), new Color32(220, 240, 255, 255), 2.4f);
            AddLight("Luz de contorno", new Vector3(2, 3, -.9f), new Color32(119, 170, 255, 255), 1.5f);
            Texture = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32) { name = "Vista 3D de chasis" };
            Texture.Create();
        }

        private void CopyParts(Transform source, Transform parent, Dictionary<Transform, Transform> copies)
        {
            foreach (Transform part in source)
            {
                if (!part.gameObject.activeSelf) continue;
                GameObject copy;
                if (part.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null &&
                    part.TryGetComponent<MeshRenderer>(out var renderer) && renderer.enabled)
                {
                    copy = art.Place(part.name, filter.sharedMesh, parent, part.localPosition, DisplayLayer);
                    copy.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                    if (meshes.IsBody(filter.sharedMesh)) parts.Add((copy.GetComponent<MeshFilter>(), filter.sharedMesh));
                }
                else
                {
                    copy = new GameObject(part.name) { layer = DisplayLayer };
                    copy.transform.SetParent(parent, false);
                    copy.transform.localPosition = part.localPosition;
                }
                copy.transform.localRotation = part.localRotation;
                copy.transform.localScale = part.localScale;
                copies.Add(part, copy.transform);
                CopyParts(part, copy.transform, copies);
            }
        }

        public void ToggleWalk()
        {
            walking = !walking;
            evasionStarted = -10f;
        }

        public void PlayEvasion(float time) => evasionStarted = time;

        private void AddLight(string title, Vector3 position, Color tint, float intensity)
        {
            var lamp = new GameObject(title).AddComponent<Light>();
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = position;
            lamp.type = LightType.Point;
            lamp.color = tint;
            lamp.intensity = intensity;
            lamp.range = 7;
            lamp.cullingMask = 1 << DisplayLayer;
            lamp.shadows = LightShadows.None;
        }

        public void Render(RobotChassisId id, float yaw, float unscaledTime)
        {
            bool tesla = id == RobotChassisId.TeslaV;
            if (renderedChassis != id)
            {
                foreach (var part in parts) part.filter.sharedMesh = meshes.For(part.filter, part.original, id);
                primaryMount.sharedMesh = art.weaponMounts[(int)RobotChassis.Get(id).StartingWeapon];
                if (tesla) teslaRings ??= new TeslaRingRig(art, meshes, model);
                teslaRings?.SetVisible(tesla);
                bool aero = id == RobotChassisId.AeroX;
                locomotion.SetAeroBoots(art, aero ? meshes.AeroBoot : null);
                bool tall = aero || id == RobotChassisId.Azel;
                camera.orthographicSize = tesla ? 2f : tall ? 1.92f : 1.62f;
                camera.transform.LookAt(root.transform.position + Vector3.up * (tesla ? 1.23f : tall ? 1.31f : 1.08f));
                renderedChassis = id;
                previousFrame = unscaledTime;
                evasionStarted = -10f;
                walking = false;
                locomotion.ResetPose();
            }
            float dt = Mathf.Min(.08f, unscaledTime - previousFrame);
            if (tesla) teslaRings.Tick(dt);
            previousFrame = unscaledTime;
            AnimateModel(id, yaw, unscaledTime, dt);
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = Texture });
        }

        private void AnimateModel(RobotChassisId id, float yaw, float time, float dt)
        {
            float duration = id switch
            {
                RobotChassisId.TeslaV => .72f,
                RobotChassisId.BioCore => 1f,
                RobotChassisId.Azel => .36f,
                _ => .45f
            };
            float progress = Mathf.Clamp01((time - evasionStarted) / duration);
            bool evading = progress < 1;
            bool jumping = evading && id == RobotChassisId.TeslaV;
            float arc = 4 * progress * (1 - progress);
            float height = id == RobotChassisId.TeslaV ? .125f + Mathf.Sin(time * 5) * .035f :
                id == RobotChassisId.AeroX ? .07f : 0;
            float slide = 0;
            if (jumping) height += arc * .48f;
            if (evading && (id == RobotChassisId.Azel || id == RobotChassisId.Pyros)) slide = arc * .42f;
            if (id == RobotChassisId.AeroX && evading) slide = progress < .3f ? -.26f * arc : .48f * (1 - progress);
            model.localPosition = new Vector3(slide, height, 0);
            model.localRotation = Quaternion.Euler(0, yaw, 0);
            model.localScale = id == RobotChassisId.AeroX && evading && progress > .21f && progress < .39f ?
                Vector3.one * .001f : Vector3.one;
            float previewSpeed = RobotChassis.Get(id).BaseSpeed(settings);
            locomotion.Tick(walking && !evading ? Vector3.forward * (previewSpeed * dt) : Vector3.zero, dt, evading, !jumping,
                jumping, jumping ? 1 - 2 * progress : 0, id, progress);
        }

        public void Dispose()
        {
            if (root != null)
            {
                root.SetActive(false);
                Object.Destroy(root);
            }
            Object.Destroy(pedestal);
            Texture.Release();
            Object.Destroy(Texture);
        }
    }
}
