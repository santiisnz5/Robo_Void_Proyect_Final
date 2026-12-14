using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>Shared articulated geometry. Pool reuse restores the complete appearance and gait.</summary>
    [RequireComponent(typeof(RobotLocomotion))]
    public sealed class EnemyVisual : MonoBehaviour
    {
        [SerializeField] private Transform rig;
        [SerializeField] private MeshFilter torso, leftForearm, rightForearm;
        [SerializeField] private Transform[] hips, shoulders;
        private RobotLocomotion locomotion;
        private BossTankVisual tank;
        private GunnerDroneVisual drone;
        private static readonly Vector3 CrownRest = Vector3.up * 2.95f;
        private static readonly Vector3 SkullRest = Vector3.up * 3.02f;
        private Transform crown, skull, skullCamera;
        private MeshRenderer[] swarmBody;
        private MaterialPropertyBlock swarmColor;
        private bool swarmPainted;
        private static readonly int PaletteOverride = Shader.PropertyToID("_PaletteOverride");
        private float markerClock;
        private EnemyKind kind;
        private float walkSpeed, groundContact;
        private Transform emergenceRoot;
        private Vector3 emergenceRest;
        internal SniperVisual Sniper { get; private set; }
        internal KamikazeVisual Kamikaze { get; private set; }
        public bool IsSniper { get; private set; }
        public bool IsKamikaze { get; private set; }
        public bool IsTank => tank != null && tank.gameObject.activeSelf;
        public bool IsDrone => drone != null && drone.gameObject.activeSelf;
        public Vector3 DroneAimPoint => IsDrone ? drone.AimPoint : transform.position + Vector3.up;
        public Vector3 ProjectileOrigin => IsDrone ? drone.FirePoint : transform.position + Vector3.up;
        internal Vector3? MinibossHealthAnchor => skull != null && skull.gameObject.activeInHierarchy
            ? skull.position + Vector3.up * (.61f * skull.lossyScale.y)
            : null;

        public void Configure(Transform visualRoot, MeshFilter body, MeshFilter leftHand, MeshFilter rightHand,
            Transform[] hipJoints, Transform[] shoulderJoints)
        {
            rig = visualRoot;
            torso = body;
            leftForearm = leftHand;
            rightForearm = rightHand;
            hips = hipJoints;
            shoulders = shoulderJoints;
        }

        private void Awake() => locomotion = GetComponent<RobotLocomotion>();

        public void Initialize(GameSession owner, EnemyKind kind, float movementSpeed)
        {
            SetEmergenceDepth(0);
            this.kind = kind;
            walkSpeed = movementSpeed / transform.localScale.x;
            groundContact = 0;
            VoxelArtSet art = owner.Art;
            bool isBoss = kind == EnemyKind.Boss;
            bool isMiniboss = kind == EnemyKind.Miniboss;
            bool isGunner = kind == EnemyKind.Gunner;
            IsSniper = kind == EnemyKind.Sniper;
            IsKamikaze = kind == EnemyKind.Kamikaze;
            rig.gameObject.SetActive(!isBoss && !isGunner && !IsSniper && !IsKamikaze);
            bool isElite = kind == EnemyKind.Elite;
            if (isElite && crown == null)
                crown = art.Place("Corona flotante", owner.EliteCrown, rig, CrownRest, rig.gameObject.layer).transform;
            if (crown != null) crown.gameObject.SetActive(isElite);
            if (isMiniboss && skull == null)
            {
                skull = art.Place("Calavera roja flotante", owner.MinibossSkull, rig, SkullRest, rig.gameObject.layer).transform;
                skullCamera = owner.FollowCamera.transform;
            }
            if (skull != null) skull.gameObject.SetActive(isMiniboss);
            ResetMarkers();
            if (isBoss && tank == null)
            {
                var root = new GameObject("Guardián colosal · tanque") { layer = 10 };
                root.transform.SetParent(transform, false);
                tank = root.AddComponent<BossTankVisual>();
                tank.Build(art);
            }
            if (tank != null) { tank.gameObject.SetActive(isBoss); tank.ResetPose(); }
            if (isBoss)
            {
                var campaign = owner.Campaign;
                tank.SetTint(campaign.IsFinalStage ? Color.white :
                    Color.Lerp(Color.white, GuardianPortal.StageAccent(campaign.StageIndex), .5f));
            }
            if (isGunner && drone == null)
            {
                var root = new GameObject("Artillero · dron flotante") { layer = 10 };
                root.transform.SetParent(transform, false);
                drone = root.AddComponent<GunnerDroneVisual>();
                drone.Build(art);
            }
            if (drone != null) { drone.gameObject.SetActive(isGunner); drone.ResetPose(); }
            if (IsSniper) Sniper ??= new SniperVisual(transform, art, owner.SniperArt);
            Sniper?.SetVisible(IsSniper);
            if (IsKamikaze) Kamikaze ??= new KamikazeVisual(transform, art, owner.KamikazeArt);
            Kamikaze?.SetVisible(IsKamikaze);
            if (IsSniper || IsKamikaze) return;
            torso.sharedMesh = art.enemies[(int)(isMiniboss ? EnemyKind.Tank : kind)];
            leftForearm.sharedMesh = kind == EnemyKind.Boss ? art.enemyGunForearm : art.enemyLeftForearm;
            rightForearm.sharedMesh = kind == EnemyKind.Gunner || kind == EnemyKind.Boss ? art.enemyGunForearm : art.enemyRightForearm;
            bool heavy = kind is EnemyKind.Tank or EnemyKind.Boss or EnemyKind.Miniboss;
            float shoulderWidth = heavy ? .72f : kind == EnemyKind.Runner || kind == EnemyKind.Swarm ? .56f : .61f;
            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? -1 : 1;
                shoulders[side].localPosition = new Vector3(sign * shoulderWidth, .8125f, 0);
                shoulders[side].localScale = new Vector3(heavy ? 1.1f : .8f, 1, 1);
                hips[side].localPosition = new Vector3(sign * (heavy ? .29f : .25f), .9375f, 0);
            }
            locomotion.ResetPose();
        }

        internal void SetSwarmAppearance(SwarmWave wave, float movementSpeed)
        {
            walkSpeed = movementSpeed / transform.localScale.x;
            bool paint = SectorEncounters.IsFinalSwarm(wave);
            if (!paint && !swarmPainted) return;
            if (paint)
            {
                swarmBody ??= rig.GetComponentsInChildren<MeshRenderer>();
                swarmColor ??= new MaterialPropertyBlock();
                swarmColor.SetColor(PaletteOverride, SectorEncounters.ColorFor(wave));
            }
            foreach (var part in swarmBody) part.SetPropertyBlock(paint ? swarmColor : null);
            swarmPainted = paint;
        }

        public void Tick(Vector3 displacement, float dt, bool charging, bool grounded, Vector3 target)
        {
            Vector3 travel = displacement / transform.localScale.x;
            // Short terrain steps can break controller contact for a frame or two.
            groundContact = grounded ? .10f : Mathf.Max(0, groundContact - dt);
            if (IsTank) tank.Tick(travel, target, dt);
            else if (IsDrone) drone.Tick(travel, dt);
            else if (IsSniper) Sniper.Animate(travel, dt, walkSpeed, groundContact > 0);
            else if (IsKamikaze) Kamikaze.Roll(travel, dt);
            else
            {
                float scale = rig.localScale.x;
                locomotion.TickEnemy(travel / scale, dt, kind, walkSpeed / scale, charging, groundContact > 0);
            }
            if (crown != null && crown.gameObject.activeSelf)
            {
                markerClock = Mathf.Repeat(markerClock + dt, 4f);
                crown.localPosition = CrownRest + Vector3.up * (.11f * Mathf.Sin(markerClock * Mathf.PI));
                crown.localRotation = Quaternion.Euler(0, markerClock * 90f, 0);
            }
            else if (skull != null && skull.gameObject.activeSelf)
            {
                markerClock = Mathf.Repeat(markerClock + dt, 2f);
                skull.localPosition = SkullRest + Vector3.up * (.10f * Mathf.Sin(markerClock * Mathf.PI));
                Vector3 facing = skullCamera.position - skull.position;
                facing.y = 0;
                if (facing.sqrMagnitude > .001f) skull.rotation = Quaternion.LookRotation(facing);
            }
        }

        public Vector3 CannonMuzzle(int side) => IsTank ? tank.Muzzle(side) : transform.position + Vector3.up;
        public void FireCannons() { if (IsTank) tank.Fire(); }
        public void FireProjectile() { if (IsDrone) drone.Fire(); }

        public void ResetPose()
        {
            SetEmergenceDepth(0);
            groundContact = 0;
            locomotion.ResetPose();
            if (tank != null) tank.ResetPose();
            if (drone != null) drone.ResetPose();
            Sniper?.Reset();
            Kamikaze?.Reset();
            ResetMarkers();
        }

        internal void BeginEmergence(float depth)
        {
            emergenceRoot = IsTank ? tank.transform : IsDrone ? drone.transform :
                IsSniper ? Sniper.Root : IsKamikaze ? Kamikaze.Root : rig;
            emergenceRest = emergenceRoot.localPosition;
            SetEmergenceDepth(depth);
        }

        internal void SetEmergenceDepth(float depth)
        {
            if (emergenceRoot == null) return;
            emergenceRoot.localPosition = emergenceRest - Vector3.up * depth;
            if (depth <= 0) emergenceRoot = null;
        }

        private void ResetMarkers()
        {
            markerClock = 0;
            if (crown != null) crown.SetLocalPositionAndRotation(CrownRest, Quaternion.identity);
            if (skull != null) skull.SetLocalPositionAndRotation(SkullRest, Quaternion.identity);
        }
    }
}

