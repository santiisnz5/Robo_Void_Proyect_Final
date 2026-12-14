using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
namespace RobotSurvivor.Prototype
{
    public enum RunState { Booting, MainMenu, Playing, Paused, ChoosingUpgrade, ChoosingItem, Transitioning, Dead, Victory, ChoosingPillar, Deploying, DeathSequence }
    [RequireComponent(typeof(PrototypeInput))]
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField] private PrototypeSettings settings;
        [SerializeField] private GameCatalog catalog;
        [SerializeField] private StageCatalog stageCatalog;
        [SerializeField] private ThirdPersonMotor playerPrefab;
        [SerializeField] private EnemyController enemyPrefab;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private ExperiencePickup experiencePrefab;
        [SerializeField] private Transform bladePrefab;
        [SerializeField] private Material electricMaterial;
        [SerializeField] private OrbitFollowCamera followCamera;
        [SerializeField] private VoxelArtSet voxelArt;
        public VoxelArtSet Art => voxelArt;
        private SniperVoxelModels sniperArt;
        internal SniperVoxelModels SniperArt => sniperArt ??= new SniperVoxelModels();
        private KamikazeVoxelModels kamikazeArt;
        internal KamikazeVoxelModels KamikazeArt => kamikazeArt ??= new KamikazeVoxelModels();
        private Mesh eliteCrown, minibossSkull;
        internal Mesh EliteCrown => eliteCrown ??= EliteCrownModel.Build();
        internal Mesh MinibossSkull => minibossSkull ??= MinibossSkullModel.Build();
        internal ThirdPersonMotor PlayerModel => playerPrefab;
        internal RobotChassisMeshes ChassisMeshes { get; private set; }
        public RobotChassisId SelectedChassis { get; private set; }
        private (MeshFilter filter, Mesh original)[] chassisParts;
        private TeslaRingRig teslaRings;
        private ThermalOvercharge thermal;
        private RadioactivePulse radioactivePulse;
        public float RadioactivePulseRemaining => radioactivePulse?.Remaining ?? 0;
        private readonly List<EnemyController> enemies = new List<EnemyController>(64);
        private readonly List<ExperiencePickup> pickups = new List<ExperiencePickup>(128);
        private readonly List<UpgradeChoice> options = new List<UpgradeChoice>(3), candidates = new List<UpgradeChoice>(16);
        private FixedPool<EnemyController> enemyPool;
        private FixedPool<Projectile> shotPool;
        private FixedPool<EnemyProjectile> enemyShotPool;
        private FixedPool<ExperiencePickup> experiencePool;
        private readonly Mesh[] experienceMeshes = new Mesh[3];
        private FixedPool<BeamEffect> beamPool;
        private FixedPool<WeaponActor> weaponActorPool;
        private FixedPool<WeaponActor> weaponSparkPool;
        private readonly int[] actorCounts = new int[GameCatalog.WeaponTypeCount];
        private float lifestealWindow, lifestealHealing;
        [Header("Prueba de armas · solo durante Play")]
        [SerializeField] private WeaponId inspectorWeapon = WeaponId.RicochetDisc;
        [SerializeField, Range(1,8)] private int inspectorWeaponLevel = 1;
        [ContextMenu("Armas/Probar arma seleccionada")]
        public void PreviewSelectedWeapon()
        {
            if (!Ready) { Debug.LogWarning("Pulsa Play y espera a que termine la carga.",this); return; }
            BeginRun(true); DebugInvulnerability();
            Stats = CreateRunStats(); PlayerHealth.Initialize(Stats.MaxHealth); Weapon.ResetForRun();
            while (Stats.WeaponLevel(inspectorWeapon) < inspectorWeaponLevel && Stats.CanUpgradeWeapon(inspectorWeapon))
                ApplyChoice(new UpgradeChoice(UpgradeCategory.Weapon,(int)inspectorWeapon));
        }
        public int ActiveActors(WeaponId id) => actorCounts[(int)id];
        private FeedbackEffects effects;
        private PrototypeInput input;
        private EnemySpawner spawner;
        private PerformanceOptions performance;
        private GameAudio audioSystem;
        private ComputerTerminal currentComputer;
        private ScrapPile nearbyScrap;
        private ComputerTerminal[] computers;
        private int[] itemOffers;
        private readonly int[] pillarItemDraw = new int[1];
        private RewardPillar nearbyPillar, currentPillar;
        private float gridTimer, lastDamageTime, nextInteractionCheck, nextBossAttempt, smoothedDelta = .016f, windowPeak, nextPeak;
        private bool sightTest, oldEnemyCollisionIgnore, collisionConfigured, overloadAnnounced, portalAnnounced, runEnded;
        private int nearbyBeacon = -1, stressSpawns;
        private bool nearPortal, hasActiveRun;
        private float nextEliteAttempt, staticReadyAt, shieldReadyAt;
        public EnemyController MarkedElite { get; private set; }
        public int ResultLevel { get; private set; }
        private Coroutine transition;
        private RobotDeathPresentation deathPresentation;
        private PortalGuide portalGuide;
        private float damageFlashUntil, damageFlashStrength;
        private const float DamageFlashDuration = .5f;
        private const float PortalReachSquared = 3.5f * 3.5f;
        private const float PortalEntryDuration = .92f, PortalArrivalDuration = 1.12f;
        public float PortalFadeOpacity { get; private set; }
        public float DeploymentProgress { get; private set; }
        public bool CanContinueDeath { get; private set; }
        public float DamageFlashOpacity => damageFlashStrength *
            Mathf.SmoothStep(0, 1, Mathf.Clamp01((damageFlashUntil - Time.unscaledTime) / DamageFlashDuration));
        internal IReadOnlyList<Vector3> PortalRoute => portalGuide?.Route;
        internal float DeathFadeOpacity { get; private set; }
        internal event System.Action<Vector3, float, bool, bool> CombatDamage;
        internal event System.Action CombatCleared;
        public PrototypeSettings Settings => settings;
        public GameCatalog Catalog => catalog;
        public StageCatalog Stages => stageCatalog;
        public UserPreferences Preferences { get; private set; }
        public CampaignProgress Campaign { get; private set; }
        public ObjectiveTracker Objectives { get; private set; }
        public StageWorld World { get; private set; }
        public EnemyController Boss { get; private set; }
        public bool BossShielded => Campaign != null && Campaign.StageIndex == 3 && World.Current.Final != null && World.Current.Final.ShieldActive;
        public ThirdPersonMotor Player { get; private set; }
        public Damageable PlayerHealth { get; private set; }
        public AutoWeapon Weapon { get; private set; }
        public OrbitFollowCamera FollowCamera => followCamera;
        public ChaseGrid Navigation { get; private set; }
        public TargetSelector Targets { get; private set; }
        public Transform RuntimeRoot { get; private set; }
        public RunStats Stats { get; private set; }
        public ExperienceProgression Progression { get; private set; }
        public IReadOnlyList<EnemyController> Enemies => enemies;
        public IReadOnlyList<UpgradeChoice> Options => options;
        public IReadOnlyList<int> ItemOffers => itemOffers;
        public IReadOnlyList<PillarReward> PillarOffers => currentPillar?.Offers;
        public RunState State { get; private set; }
        public bool DebugOpen { get; private set; }
        public bool InventoryOpen { get; private set; }
        public bool SettingsOpen { get; set; }
        public bool IsPlaying => State == RunState.Playing && !DebugOpen && !InventoryOpen;
        internal bool IsChoosingReward => State is RunState.ChoosingUpgrade or RunState.ChoosingItem or RunState.ChoosingPillar;
        public bool MapOpen => IsPlaying && !SettingsOpen && input != null && input.MapHeld;
        public bool IsSightTest => sightTest;
        public bool QuickMode { get; private set; }
        public bool RunAssisted { get; private set; }
        public bool Invulnerable { get; private set; }
        public bool Lightweight => performance != null && performance.Lightweight;
        public float Elapsed => Campaign == null ? 0 : (float)Campaign.StageSeconds;
        public int Kills { get; private set; }
        public int CompletedObjectives { get; private set; }
        private readonly ChallengeAttempt challengeAttempt = new ChallengeAttempt();
        private readonly List<ChallengeDefinition> newUnlocks = new List<ChallengeDefinition>();
        public IReadOnlyList<ChallengeDefinition> NewUnlocks => newUnlocks;
        internal int EliteExperienceReward => 40 + Campaign.StageIndex * 20;
        public int Revision { get; private set; }
        public float LoadingProgress { get; private set; }
        public string LoadingError { get; private set; }
        public string Notification { get; private set; } = "";
        public float NotificationUntil { get; private set; }
        public string InteractionHint { get; private set; } = "";
        public ComputerTerminal NearbyComputer { get; private set; }
        public float FramesPerSecond => 1 / Mathf.Max(.001f, smoothedDelta);
        public float PeakFrameMs { get; private set; }
        public int ActiveShots => shotPool == null ? 0 : shotPool.ActiveCount;
        public int ActiveEnemyShots => enemyShotPool == null ? 0 : enemyShotPool.ActiveCount;
        public int ActiveExperience => experiencePool == null ? 0 : experiencePool.ActiveCount;
        public int PoolMisses => shotPool == null ? 0 : shotPool.Misses + enemyShotPool.Misses + beamPool.Misses + (weaponActorPool?.Misses ?? 0) + (weaponSparkPool?.Misses ?? 0);
        public bool Ready => LoadingProgress >= 1 && string.IsNullOrEmpty(LoadingError);

        private IEnumerator Start()
        {
            input = GetComponent<PrototypeInput>(); Preferences = new UserPreferences(); SetState(RunState.MainMenu);
            yield return null;
            if (voxelArt == null) voxelArt = Resources.Load<VoxelArtSet>("RobotSurvivorVoxelArt");
            if (voxelArt == null) { FailLoading("Ejecuta Tools / Setup Complete Voxel Roguelike."); yield break; }
            if (settings == null || catalog == null || stageCatalog == null || playerPrefab == null || enemyPrefab == null || projectilePrefab == null || experiencePrefab == null || bladePrefab == null || electricMaterial == null || followCamera == null)
            { FailLoading("Faltan referencias de la escena. Usa Robot Survivor / Verificar proyecto."); yield break; }
            LoadingError = catalog.ValidateCatalog() ?? stageCatalog.ValidateCatalog();
            if (!string.IsNullOrEmpty(LoadingError)) { Debug.LogError(LoadingError, this); yield break; }
            // Disable the earlier arena, retained in the scene for editing and comparison.
            var legacyTerminals = FindObjectsByType<ComputerTerminal>();
            for (int i = 0; i < legacyTerminals.Length; i++) legacyTerminals[i].gameObject.SetActive(false);
            var legacyArena = GameObject.Find("Arena - editable geometry"); if (legacyArena != null) legacyArena.SetActive(false);
            performance = new PerformanceOptions(); performance.SetLightweight(Preferences.Lightweight);
            oldEnemyCollisionIgnore = Physics.GetIgnoreLayerCollision(10, 10); Physics.IgnoreLayerCollision(10, 10, true); collisionConfigured = true;
            RuntimeRoot = new GameObject("Objetos de la partida").transform; RuntimeRoot.SetParent(transform);
            World = new StageWorld(voxelArt, RuntimeRoot);
            for (int i = 0; i < 4; i++) { World.Build(i, stageCatalog.stages[i]); LoadingProgress = (i + 1) * .025f; yield return null; }
            World.Activate(0); Physics.SyncTransforms();
            Navigation = World.Current.Navigation; Targets = new TargetSelector(this, settings.enemyPoolSize); spawner = new EnemySpawner(this);
            Campaign = new CampaignProgress(600); Stats = CreateRunStats(); Progression = new ExperienceProgression();
            Player = Instantiate(playerPrefab, World.Current.Spawn, Quaternion.identity, RuntimeRoot);
            ChassisMeshes = new RobotChassisMeshes(voxelArt);
            var bodyParts = new List<(MeshFilter, Mesh)>();
            foreach (var filter in Player.GetComponentsInChildren<MeshFilter>(true))
                if (ChassisMeshes.IsBody(filter.sharedMesh)) bodyParts.Add((filter, filter.sharedMesh));
            chassisParts = bodyParts.ToArray();
            PlayerHealth = Player.GetComponent<Damageable>(); PlayerHealth.Initialize(Stats.MaxHealth); PlayerHealth.Died += Defeat;
            Player.Initialize(this, settings, input); Weapon = Player.GetComponent<AutoWeapon>(); Weapon.Initialize(this, bladePrefab);
            followCamera.Initialize(Player.transform, input, this, settings.solidWorld);
            enemyPool = new FixedPool<EnemyController>(settings.enemyPoolSize, () => Instantiate(enemyPrefab, RuntimeRoot), growOnDemand: true);
            shotPool = new FixedPool<Projectile>(settings.projectilePoolSize, () => Instantiate(projectilePrefab, RuntimeRoot));
            enemyShotPool = new FixedPool<EnemyProjectile>(settings.enemyProjectilePoolSize, CreateEnemyShot);
            for (int i = 0; i < experienceMeshes.Length; i++)
            {
                var rarity = (ExperienceRarity)i;
                experienceMeshes[i] = VoxelMeshBuilder.Crystal(ExperienceOrb.Color(rarity), $"Cristal de EXP {rarity}");
                experienceMeshes[i].UploadMeshData(true);
            }
            experiencePool = new FixedPool<ExperiencePickup>(settings.experiencePoolSize,
                () => Instantiate(experiencePrefab, RuntimeRoot), growOnDemand: true);
            beamPool = new FixedPool<BeamEffect>(settings.beamPoolSize, CreateBeam);
            weaponActorPool = new FixedPool<WeaponActor>(settings.weaponActorPoolSize,CreateWeaponActor);
            weaponSparkPool = new FixedPool<WeaponActor>(128,CreateWeaponSpark);
            int total = enemyPool.Capacity + shotPool.Capacity + enemyShotPool.Capacity + experiencePool.Capacity + beamPool.Capacity + weaponActorPool.Capacity + weaponSparkPool.Capacity, made = 0;
            while (made < total)
            {
                for (int step = 0; step < settings.warmPerFrame && made < total; step++)
                { if (!enemyPool.WarmOne() && !shotPool.WarmOne() && !enemyShotPool.WarmOne() && !experiencePool.WarmOne() && !beamPool.WarmOne() && !weaponActorPool.WarmOne()) weaponSparkPool.WarmOne(); made++; }
                LoadingProgress = .1f + .85f * made / total; yield return null;
            }
            effects = new FeedbackEffects(RuntimeRoot, electricMaterial);
            audioSystem = gameObject.AddComponent<GameAudio>(); audioSystem.Initialize(Preferences);
            LoadingProgress = 1; SetState(RunState.MainMenu);
        }
        private void FailLoading(string error) { LoadingError = error; Debug.LogError(error, this); }
        private BeamEffect CreateBeam()
        {
            var go = new GameObject("Descarga reutilizable", typeof(LineRenderer), typeof(BeamEffect)); go.transform.SetParent(RuntimeRoot);
            var line = go.GetComponent<LineRenderer>(); line.sharedMaterial = electricMaterial; line.useWorldSpace = true;
            line.startWidth = line.endWidth = .08f; line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false; return go.GetComponent<BeamEffect>();
        }
        private WeaponActor CreateWeaponActor()
        {
            var actor = Art.Place("Unidad táctica reutilizable",Art.nut,RuntimeRoot,Vector3.zero,13).AddComponent<WeaponActor>();
            actor.PrewarmPuddle(Art); return actor;
        }
        private WeaponActor CreateWeaponSpark()
        { return Art.Place("Fragmento voxel reutilizable",Art.nut,RuntimeRoot,Vector3.zero,13).AddComponent<WeaponActor>(); }
        private EnemyProjectile CreateEnemyShot()
        {
            var go = Art.Place("Carga hostil", Art.enemyShot, RuntimeRoot, Vector3.zero, 13);
            go.transform.localScale = Vector3.one * .68f;
            return go.AddComponent<EnemyProjectile>();
        }
        private void Update()
        {
            smoothedDelta = Mathf.Lerp(smoothedDelta, Time.unscaledDeltaTime, .07f); windowPeak = Mathf.Max(windowPeak, Time.unscaledDeltaTime * 1000);
            if (Time.unscaledTime >= nextPeak) { PeakFrameMs = windowPeak; windowPeak = 0; nextPeak = Time.unscaledTime + 1; }
            if (!Ready) return;
            var keyboard = Keyboard.current;
            if (State == RunState.DeathSequence)
            {
                if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                    TryContinueFromDeath();
                return;
            }
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame) TogglePerformance();
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame && Preferences.DebugTools && (State == RunState.Playing || State == RunState.Paused))
            { DebugOpen = !DebugOpen; InventoryOpen = false; ApplyTimeAndCursor(); }
            if (input.InventoryPressed && (State == RunState.Playing || State == RunState.Paused) && !DebugOpen && !SettingsOpen)
            { InventoryOpen = !InventoryOpen; ApplyTimeAndCursor(); }
            if (input.PausePressed)
            {
                if (SettingsOpen) { SettingsOpen = false; Preferences.Save(); }
                else if (State == RunState.ChoosingItem) CancelComputer();
                else if (State == RunState.ChoosingPillar) CancelPillarReward();
                else if (DebugOpen || InventoryOpen) { DebugOpen = InventoryOpen = false; ApplyTimeAndCursor(); }
                else if (State == RunState.Playing) SetState(RunState.Paused);
                else if (State == RunState.Paused) SetState(RunState.Playing);
            }
            if (!IsPlaying) return;
            World.Current.Exploration.Reveal(Player.transform.position);
            TickScrapBoosts();
            Campaign.Tick(Time.deltaTime); CheckMilestones(); effects.Tick(Time.deltaTime); World.Tick(this);
            if (!IsPlaying) return;
            if (Campaign.Overloaded && (Campaign.CanSummonGuardian || Campaign.PortalReady))
                (portalGuide ??= new PortalGuide(RuntimeRoot, electricMaterial)).Tick(World.Current, Player.transform.position);
            else portalGuide?.Hide();
            thermal?.Tick(Time.deltaTime);
            if (!IsPlaying) return;
            radioactivePulse?.Tick(this, Time.deltaTime);
            if (Stats.CobaltRemaining > 0) Stats.TickCobaltEdge(Time.deltaTime);
            PlayerHealth.Heal(Stats.Regeneration * Time.deltaTime);
            gridTimer -= Time.deltaTime;
            if (gridTimer <= 0) { Navigation.Rebuild(Player.transform.position); gridTimer = settings.navigationInterval; }
            if (!sightTest && spawner.TrySpawnMiniboss() is { } miniboss)
            {
                Notify("MINIJEFE · Acércate a la calavera roja", 5);
                ShowEffect(miniboss.transform.position + Vector3.up * .15f, VoxelPalette.EnemyCore, 2.5f);
            }
            if (!Campaign.IsFinalStage)
            {
                EnsureElite();
                if (!sightTest)
                {
                    spawner.TickSwarmWaves();
                    spawner.TickEliteReinforcements();
                    spawner.Tick(Time.deltaTime);
                }
                for (int i = 0; i < 2 && stressSpawns > 0; i++, stressSpawns--) spawner.Tick(10);
                if (StageWorld.InZone(Player.transform.position, World.Current.Layout.Defense, 4)) Objectives.Defense.Add(Time.deltaTime);
                DeliverObjectives();
                if (!IsPlaying) return;
            }
            if (Time.unscaledTime >= nextInteractionCheck) { FindInteraction(); nextInteractionCheck = Time.unscaledTime + .12f; }
            if (input.InteractPressed) Interact();
        }
        public void StartNewRun(bool quick) => StartNewRun(quick, SelectedChassis);

        private void LateUpdate()
        {
            if (SelectedChassis != RobotChassisId.TeslaV) return;
            if (State == RunState.Deploying) teslaRings?.Tick(Time.unscaledDeltaTime);
            else if (IsPlaying) teslaRings?.Tick(Time.deltaTime);
        }

        internal void RelocateStragglersAfterCamera()
        {
            if (IsPlaying && !sightTest && !Campaign.IsFinalStage) spawner.RelocateStragglers(Time.deltaTime);
        }

        private UserPreferences RunUnlocks => QuickMode || sightTest ? null : Preferences;
        private RunStats CreateRunStats() => new RunStats(settings, catalog, SelectedChassis, RunUnlocks);

        public bool CanDeployChassis(RobotChassisId chassis, bool quick) =>
            RobotChassis.Contains(chassis) && (quick || Preferences.IsUnlocked(UnlockCategory.Chassis, (int)chassis));

        public void StartNewRun(bool quick, RobotChassisId chassis, bool animateLanding = false)
        {
            if (!Ready || !CanDeployChassis(chassis, quick)) return;
            if (SelectedChassis != chassis)
            {
                foreach (var part in chassisParts)
                    part.filter.sharedMesh = ChassisMeshes.For(part.filter, part.original, chassis);
                Player.GetComponent<RobotLocomotion>().SetAeroBoots(Art,
                    chassis == RobotChassisId.AeroX ? ChassisMeshes.AeroBoot : null);
                SelectedChassis = chassis;
                bool tesla = chassis == RobotChassisId.TeslaV;
                if (tesla) teslaRings ??= new TeslaRingRig(Art, ChassisMeshes, Player.GetComponent<RobotMounts>().VisualRoot);
                teslaRings?.SetVisible(tesla);
                thermal = chassis == RobotChassisId.Pyros ? new ThermalOvercharge(this) : null;
                radioactivePulse = chassis == RobotChassisId.BioCore ? new RadioactivePulse() : null;
            }
            QuickMode = quick;
            BeginRun(false, animateLanding);
        }
        public void BeginRun(bool lineOfSightTest, bool animateLanding = false)
        {
            if (!Ready) return;
            CancelTransition();
            SaveRun(false);
            newUnlocks.Clear();
            challengeAttempt.Reset();
            SetState(RunState.Booting); ResetTransient();
            sightTest = lineOfSightTest;
            Stats = CreateRunStats(); Progression = new ExperienceProgression(); Campaign = new CampaignProgress(QuickMode ? 60 : 600);
            Kills = CompletedObjectives = 0; RunAssisted = QuickMode || lineOfSightTest; Invulnerable = false; runEnded = false;
            PlayerHealth.Initialize(Stats.MaxHealth);
            hasActiveRun = true;
            if (!RunAssisted) Preferences.RegisterAttempt();
            staticReadyAt = shieldReadyAt = 0;
            lifestealWindow = lifestealHealing = 0;
            World.ResetRun(lineOfSightTest);
            SetupStage();
            if (sightTest)
            {
                spawner.SpawnAt(new Vector3(0, .05f, 7), true); spawner.SpawnAt(new Vector3(0, .05f, -7), true);
                spawner.SpawnAt(new Vector3(7, .05f, 0), true); spawner.SpawnAt(new Vector3(-7, .05f, 0), true); spawner.SpawnAt(new Vector3(0, .05f, 13), true);
                ApplyChoice(new UpgradeChoice(UpgradeCategory.Strength, (int)StrengthId.Projectiles)); ApplyChoice(new UpgradeChoice(UpgradeCategory.Strength, (int)StrengthId.Projectiles));
            }
            if (animateLanding && !lineOfSightTest)
            {
                SetState(RunState.Deploying);
                transition = StartCoroutine(DeployIntoArena());
                return;
            }
            StartCombat();
        }

        private void StartCombat()
        {
            Notify(QuickMode ? "MODO RAPIDO · 60 segundos por fase · Sin records" : "SOBREVIVE · Explora y prepara tu robot", 5);
            SetState(RunState.Playing);
            if (!sightTest) spawner.SpawnOpeningHorde();
        }
        private void SetupStage()
        {
            World.Activate(Campaign.StageIndex, false);
            var arena = World.Current;
            computers = arena.Computers;
            arena.Exploration.Reveal(arena.Spawn);
            Objectives = Campaign.IsFinalStage ? null : new ObjectiveTracker(Campaign.StageIndex, QuickMode,
                arena.Layout.ScrapSites.Length, arena.Layout.Terminals.Length);
            for (int i = 0; i < arena.Beacons.Length; i++)
                if (Objectives.CanActivateBeacon(i)) arena.Beacons[i].SetSignal(true);
            Boss = null; overloadAnnounced = portalAnnounced = false;
            nextBossAttempt = nextEliteAttempt = 0;
            MarkedElite = null;
            Player.Teleport(World.Current.Spawn); Weapon.ResetForRun(); followCamera.Snap();
            Physics.SyncTransforms(); Navigation = World.Current.Navigation; Navigation.Rebuild(Player.transform.position);
            gridTimer = .3f; nextInteractionCheck = 0; spawner.Reset(); lastDamageTime = -100; Revision++;
            CheckMilestones();
        }
        private void ResetTransient()
        {
            portalGuide?.Hide();
            damageFlashUntil = 0;
            Player?.ClearMotionEffects();
            thermal?.Reset();
            radioactivePulse?.Reset();
            Stats?.ClearCobaltEdge();
            CombatCleared?.Invoke();
            enemyPool.Reset(); shotPool.Reset(); enemyShotPool.Reset(); experiencePool.Reset(); beamPool.Reset(); effects?.Reset(); audioSystem?.StopEffects();
            weaponActorPool.Reset(); System.Array.Clear(actorCounts,0,actorCounts.Length);
            weaponSparkPool.Reset();
            MarkedElite = null;
            enemies.Clear(); pickups.Clear(); options.Clear(); currentComputer = NearbyComputer = null; itemOffers = null;
            currentPillar = nearbyPillar = null;
            nearbyScrap = null; nearbyBeacon = -1; nearPortal = false; InteractionHint = ""; DebugOpen = InventoryOpen = false; stressSpawns = 0;
        }
        private void CheckMilestones()
        {
            if (Campaign.Overloaded && !overloadAnnounced)
            {
                overloadAnnounced = true;
                Notify(Campaign.IsFinalStage ? "SOBRECARGA" :
                    Campaign.CanSummonGuardian ? "SOBRECARGA · Las oleadas se intensifican. Activa el portal y enfrenta al guardián" :
                    "SOBRECARGA · Las oleadas se intensifican", 6);
                audioSystem.Play(SoundCue.Overload);
                RefreshMusic();
            }
            if (Campaign.NeedsBoss && Time.unscaledTime >= nextBossAttempt)
            {
                nextBossAttempt = Time.unscaledTime + .5f;
                Vector3 player = Player.transform.position;
                Vector3? site = null;
                float best = float.MaxValue;
                foreach (Vector3 candidate in World.Current.Layout.BossSites)
                {
                    Vector3 feet = candidate + Vector3.up * .05f;
                    float distance = (feet - player).sqrMagnitude;
                    if (distance < 100 || distance >= best || !spawner.Fits(feet, EnemyController.BossClearance,
                        Mathf.Max(EnemyController.BossHeight, EnemyController.BossClearance * 2))) continue;
                    best = distance;
                    site = feet;
                }
                Boss = site.HasValue ? spawner.SpawnAt(site.Value, false, EnemyKind.Boss) : null;
                if (Boss != null)
                {
                    Campaign.MarkBossSpawned(); World.Current.Final?.AttachBoss(Boss);
                    Notify("GUARDIÁN PROTEGIDO · Desactiva los cuatro pilares", 6);
                    RefreshMusic();
                }
            }
            if (Campaign.PortalReady && !portalAnnounced)
            {
                portalAnnounced = true;
                World.SetPortalState(PortalState.Open);
                Notify(Campaign.IsFinalStage ? "PORTAL DISPONIBLE · Acércate y presiona E" :
                    "GUARDIÁN DERROTADO · Portal abierto, acércate y presiona E", 6);
                audioSystem.Play(SoundCue.Portal);
                RefreshMusic();
                ShowEffect(World.Current.Layout.Portal + Vector3.up * .1f, World.Current.Gate.Accent, 3);
            }
        }

        /// <summary>
        /// Activa la puerta de un sector normal: invoca a su guardián junto al portal. Se puede hacer
        /// en cualquier momento de la fase; el portal se abre al derrotarlo.
        /// </summary>
        public bool TrySummonGuardian()
        {
            if (!IsPlaying || !Campaign.CanSummonGuardian) return false;
            Vector3 portal = World.Current.Layout.Portal;
            if ((Player.transform.position - portal).sqrMagnitude >= PortalReachSquared || !ClearInteraction(portal)) return false;
            Vector3? site = GuardianSite(portal);
            if (!site.HasValue)
            {
                Notify("El guardián no tiene espacio · Despeja los alrededores del portal", 3);
                return false;
            }
            var guardian = spawner.SpawnAt(site.Value, false, EnemyKind.Boss);
            if (guardian == null) return false;
            Boss = guardian;
            Campaign.MarkBossSpawned();
            RefreshMusic();
            World.SetPortalState(PortalState.Sealed);
            InteractionHint = "";
            Notify($"GUARDIÁN DEL SECTOR {Campaign.StageIndex + 1} · Derrótalo para abrir el portal", 6);
            audioSystem.Play(SoundCue.Overload);
            ShowEffect(portal + Vector3.up * .1f, VoxelPalette.Overload, 3.2f);
            ShowEffect(site.Value + Vector3.up * .1f, World.Current.Gate.Accent, 3.6f);
            Revision++;
            return true;
        }

        private Vector3? GuardianSite(Vector3 portal)
        {
            Vector3 player = Player.transform.position;
            float height = Mathf.Max(EnemyController.BossHeight, EnemyController.BossClearance * 2);
            for (int ring = 0; ring < 3; ring++)
            {
                float radius = 11 + ring * 4;
                for (int i = 0; i < 8; i++)
                {
                    float angle = (i * 45 + ring * 22.5f) * Mathf.Deg2Rad;
                    Vector3 point = portal + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                    Vector3 feet = World.Current.Terrain.Ground(point.x, point.z) + Vector3.up * .05f;
                    if ((feet - player).sqrMagnitude < 64 || !spawner.Fits(feet, EnemyController.BossClearance, height)) continue;
                    return feet;
                }
            }
            Vector3? fallback = null;
            float best = float.MaxValue;
            foreach (Vector3 candidate in World.Current.Layout.BossSites)
            {
                Vector3 feet = candidate + Vector3.up * .05f;
                float distance = (feet - portal).sqrMagnitude;
                if (distance >= best || (feet - player).sqrMagnitude < 64 || !spawner.Fits(feet, EnemyController.BossClearance, height)) continue;
                best = distance;
                fallback = feet;
            }
            return fallback;
        }
        public bool TryEnterPortal()
        {
            if (!IsPlaying || !Campaign.PortalReady) return false;
            Vector3 portal = World.Current.Layout.Portal;
            if ((Player.transform.position - portal).sqrMagnitude >= PortalReachSquared || !ClearInteraction(portal)) return false;
            InteractionHint = "";
            SetState(RunState.Transitioning);
            audioSystem.Play(SoundCue.Portal);
            transition = StartCoroutine(TravelThroughPortal());
            return true;
        }

        private IEnumerator DeployIntoArena()
        {
            const float descent = 1.16f, recovery = 1.38f, openingYaw = 132f;
            Vector3 feet = Player.transform.position;
            Vector3 focus = feet + Vector3.up * 1.4f;
            float nextExhaustAt = 0;
            Player.PrepareDeployment();

            yield return AnimateUnscaled(descent, (progress, step) =>
            {
                float height = 5.8f * (1 - Mathf.Pow(progress, 1.65f));
                DeploymentProgress = progress * descent / (descent + recovery);
                Player.PoseDeployment(height, step, false);
                followCamera.FrameDeployment(focus + Vector3.up * height, openingYaw, 14, 1.04f);
                if (progress >= nextExhaustAt && progress < 1)
                {
                    Player.ShowDeploymentExhaust();
                    nextExhaustAt = progress + .075f;
                }
            });

            Player.ShowDeploymentImpact(feet);
            effects.Show(feet + Vector3.up * .05f, VoxelPalette.Visor, 3.2f);
            audioSystem.Play(SoundCue.Impact);
            followCamera.Shake(.24f, .25f);

            yield return AnimateUnscaled(recovery, (progress, step) =>
            {
                float turn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.13f, 1, progress));
                DeploymentProgress = (descent + progress * recovery) / (descent + recovery);
                Player.PoseDeployment(0, step, true);
                effects.Tick(step);
                followCamera.FrameDeployment(focus, Mathf.Lerp(openingYaw, 0, turn),
                    Mathf.Lerp(14, OrbitFollowCamera.DefaultPitch, turn), Mathf.Lerp(1.04f, 1, turn));
            });

            Player.Teleport(feet);
            followCamera.Snap();
            DeploymentProgress = 0;
            transition = null;
            StartCombat();
        }

        private IEnumerator TravelThroughPortal()
        {
            Transform departure = World.Current.Portal;
            Quaternion originalRotation = departure.rotation;
            Vector3 start = Player.transform.position;
            Vector3 center = departure.position + Vector3.up * .05f;
            Vector3 direction = Vector3.ProjectOnPlane(center - start, Vector3.up);
            direction = direction.sqrMagnitude > .01f ? direction.normalized : departure.forward;
            Quaternion entryRotation = Quaternion.LookRotation(direction);
            yield return AnimateUnscaled(PortalEntryDuration, (progress, step) =>
            {
                float approach = Mathf.SmoothStep(0, 1, progress);
                float dissolve = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.61f, 1, progress));
                departure.rotation = Quaternion.Slerp(originalRotation, entryRotation, Mathf.SmoothStep(0, 1, progress * 3));
                World.AnimatePortal(false, progress * PortalEntryDuration, Mathf.Lerp(.8f, 1, approach));
                SetPortalTravelPose(start, center, direction, approach, step, Mathf.Lerp(1, .18f, dissolve));
                PortalFadeOpacity = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, progress));
            });

            ObserveChallengeAttempt(false);
            Campaign.EnterPortal();
            if (Campaign.Finished)
            {
                Finish(true);
                yield return AnimateUnscaled(.4f, (progress, _) => PortalFadeOpacity = Mathf.SmoothStep(1, 0, progress));
                transition = null;
                ApplyTimeAndCursor();
                yield break;
            }

            ResetTransient();
            SetupStage();
            var (arrival, heading) = World.OpenArrivalPortal(Player);
            Vector3 spawn = World.Current.Spawn;
            Player.Teleport(arrival);
            Player.MoveThroughPortal(arrival, heading, 1, .18f);
            followCamera.Snap(Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg + 65);
            yield return null;
            yield return AnimateUnscaled(PortalArrivalDuration, (progress, step) =>
            {
                float walk = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.16f, 1, progress));
                float emerge = Mathf.SmoothStep(.18f, 1, Mathf.InverseLerp(.15f, .58f, progress));
                World.AnimatePortal(true, progress * PortalArrivalDuration, Mathf.Lerp(1, .35f, walk));
                SetPortalTravelPose(arrival, spawn, heading, walk, step, emerge);
                PortalFadeOpacity = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0, .42f, progress));
            });
            Transform arrivalPortal = World.Current.ArrivalPortal;
            yield return AnimateUnscaled(.23f, (progress, _) =>
            {
                World.AnimatePortal(true, PortalArrivalDuration + progress * .23f, 1 - progress);
                arrivalPortal.localScale = Vector3.one * Mathf.SmoothStep(1.2f, .04f, progress);
            });
            World.CloseArrivalPortal();
            transition = null;
            Notify(World.Current.Definition.title + " · " + World.Current.Definition.briefing, 6);
            SetState(RunState.Playing);
        }

        private void SetPortalTravelPose(Vector3 from, Vector3 to, Vector3 heading, float progress, float step, float scale)
        {
            Vector3 feet = Vector3.Lerp(from, to, progress);
            feet.y = Mathf.Max(feet.y, World.Current.Terrain.Height(feet.x, feet.z) + .05f);
            Player.MoveThroughPortal(feet, heading, step, scale);
        }

        private static IEnumerator AnimateUnscaled(float duration, System.Action<float, float> apply)
        {
            apply(0, 0);
            for (float elapsed = 0; elapsed < duration;)
            {
                yield return null;
                float step = Mathf.Min(Time.unscaledDeltaTime, duration - elapsed);
                elapsed += step;
                apply(Mathf.Clamp01(elapsed / duration), step);
            }
        }

        private void CancelTransition()
        {
            if (transition != null) StopCoroutine(transition);
            transition = null;
            World?.CloseArrivalPortal();
            PortalFadeOpacity = 0;
            DeploymentProgress = 0;
            ClearDeathPresentation();
        }
        public void ReturnToMenu()
        {
            if (!Ready) return;
            CancelTransition();
            SaveRun(false);
            SetState(RunState.MainMenu); ResetTransient(); World.Activate(0, false); Player.Teleport(World.Current.Spawn);
            Stats = CreateRunStats(); Progression = new ExperienceProgression(); Weapon.ResetForRun();
            followCamera.Snap(); Revision++;
        }
        public EnemyController RentEnemy() => enemyPool.Rent();
        public void RegisterEnemy(EnemyController enemy) { enemies.Add(enemy); }
        private void RemoveEnemy(EnemyController enemy)
        {
            int i = enemies.IndexOf(enemy); if (i < 0) return;
            thermal?.Forget(enemy);
            enemies[i] = enemies[enemies.Count - 1]; enemies.RemoveAt(enemies.Count - 1); enemyPool.Return(enemy);
        }
        public void RemoveLostEnemy(EnemyController enemy)
        {
            if (enemy == Boss && !Campaign.BossDefeated)
            {
                enemy.Recover(World.Current.Layout.BossSites[0] + Vector3.up * .05f);
                return;
            }
            if (enemy == MarkedElite) MarkedElite = null;
            RemoveEnemy(enemy);
        }
        public void EnemyDefeated(EnemyController enemy)
        {
            if (!IsPlaying || !enemies.Contains(enemy)) return;
            Vector3 at = enemy.transform.position + Vector3.up * .3f;
            var rarity = ExperienceOrb.Roll();
            long xp = ExperienceOrb.RewardUnits(rarity, enemy.ExperienceValue);
            bool wasBoss = enemy == Boss;
            CountChallenge(ChallengeMetric.Kills);
            if (enemy.Kind == EnemyKind.Elite) CountChallenge(ChallengeMetric.ElitesDefeated);
            else if (enemy.Kind == EnemyKind.Miniboss) CountChallenge(ChallengeMetric.MinibossesDefeated);
            if (enemy == MarkedElite) { MarkedElite = null; Objectives.Kills.Add(1); }
            RecordBeaconTask(BeaconTask.DefeatEnemies);
            RemoveEnemy(enemy);
            Kills++;
            if (SelectedChassis == RobotChassisId.Azel)
            {
                bool fresh = Stats.CobaltRemaining <= 0 || !Stats.CobaltGuardReady;
                Stats.RenewCobaltEdge();
                if (fresh) ShowEffect(Player.transform.position + Vector3.up * .12f, AzelVoxelModels.Cyan, 1.45f);
            }
            if (wasBoss)
            {
                CountChallenge(ChallengeMetric.GuardiansDefeated);
                Campaign.MarkBossDefeated(); Boss = null; World.Current.Final?.AttachBoss(null); CheckMilestones();
            }
            ShowEffect(at, VoxelPalette.Elite, wasBoss ? 4 : .8f); audioSystem.Play(SoundCue.Impact);
            DropExperience(at, rarity, xp);
        }

        private void RecordBeaconTask(BeaconTask task)
        {
            if (Objectives == null || !Objectives.RecordBeaconTask(task)) return;
            int index = (int)task;
            if (Objectives.CanActivateBeacon(index))
            {
                World.Current.Beacons[index].SetSignal(true);
                Notify($"BALIZA {index + 1} LISTA · Acércate y pulsa E");
            }
            Revision++;
        }

        private void DropExperience(Vector3 at, ExperienceRarity rarity, long xp)
        {
            var pickup = experiencePool.Rent();
            pickup.Initialize(this, rarity, xp, at, pickups.Count);
            pickups.Add(pickup);
        }

        internal Mesh GetExperienceMesh(ExperienceRarity rarity) => experienceMeshes[(int)rarity];

        internal void CollectExperience(ExperiencePickup pickup)
        {
            int i = pickup.ActiveIndex;
            if (i < 0 || i >= pickups.Count || pickups[i] != pickup) return;
            long units = pickup.RewardUnits;
            Color color = ExperienceOrb.Color(pickup.Rarity);
            int last = pickups.Count - 1;
            pickups[i] = pickups[last];
            pickups[i].ActiveIndex = i;
            pickups.RemoveAt(last);
            experiencePool.Return(pickup);
            audioSystem.Play(SoundCue.Pickup);
            ShowEffect(Player.transform.position + Vector3.up * .08f, color, .6f);
            GainExperienceUnits(units);
        }
        public void Fire(Vector3 from, Vector3 direction, float damage, EnemyController homing)
        {
            var projectile = shotPool.Rent(); if (projectile == null) return;
            projectile.Launch(this, from, direction, damage, homing);
            PlayWeaponSound(homing != null ? WeaponId.HomingMissiles : WeaponId.NutGun);
        }
        public void FireWeapon(WeaponId id, Vector3 from, Vector3 direction, float damage, EnemyController target, ProjectileKind kind)
        {
            var projectile = shotPool.Rent(); if (projectile == null) return;
            projectile.LaunchWeapon(this,id,from,direction,damage,target,kind);
            if (kind == ProjectileKind.DroneBolt)
            {
                var (pan, gain) = WeaponAudioPosition(from);
                audioSystem?.PlayDroneBolt(pan, gain);
            }
        }
        public void Deploy(WeaponId id, Vector3 from, Vector3 destination, float damage, WeaponActorMode mode, int ordinal = 0)
        {
            var actor = mode == WeaponActorMode.Spark ? weaponSparkPool.Rent() : weaponActorPool.Rent(); if (actor == null) return;
            if (mode != WeaponActorMode.Spark) actorCounts[(int)id]++;
            actor.Launch(this,id,from,destination,damage,mode,ordinal);
        }
        public void ReturnWeaponActor(WeaponActor actor)
        {
            if (actor.Mode == WeaponActorMode.Spark) { weaponSparkPool.Return(actor); return; }
            actorCounts[(int)actor.Id] = Mathf.Max(0,actorCounts[(int)actor.Id]-1); weaponActorPool.Return(actor);
        }
        public void ShowWeaponImpact(WeaponId id, Vector3 at) => ShowWeaponImpact(id, at, WeaponSounds.ImpactFor(id));

        internal void ShowWeaponImpact(WeaponId id, Vector3 at, WeaponImpact impact)
        {
            var (pan, gain) = WeaponAudioPosition(at);
            audioSystem?.PlayWeaponImpact(impact, pan, gain);
            for (int i = 0; i < 4; i++)
            {
                Vector3 velocity = Quaternion.Euler(0,i*90+30,0)*Vector3.forward*3+Vector3.up*(i%2+1);
                Deploy(id,at,velocity,0,WeaponActorMode.Spark,i);
            }
        }

        internal void PlayWeaponSound(WeaponId id)
        {
            if (IsPlaying) audioSystem?.PlayWeapon(id);
        }

        private (float Pan, float Gain) WeaponAudioPosition(Vector3 position)
        {
            Vector3 offset = position - Player.transform.position;
            float gain = 1 - Mathf.InverseLerp(4, 32, offset.magnitude);
            float pan = Mathf.Clamp(Vector3.Dot(offset, followCamera.transform.right) / 12f, -.7f, .7f);
            return (pan, gain);
        }
        public void ShowWeaponBeam(Vector3 from, Vector3 to, Color color, float width, float duration, bool jagged)
        { var beam = beamPool.Rent(); if (beam != null) beam.Show(this,from,to,color,width,duration,jagged); }
        public void AreaDamage(Vector3 origin, float radius, float damage, Color color)
        {
            ShowEffect(origin,color,radius);
            for (int i = enemies.Count-1; i >= 0 && IsPlaying; i--)
            {
                var enemy = enemies[i];
                if ((enemy.AimPoint-origin).sqrMagnitude <= radius*radius && Targets.Visible(origin,enemy)) DamageEnemy(enemy,damage);
            }
        }
        public void FireEnemy(Vector3 from, Vector3 direction, float damage) => LaunchEnemyShot(from, direction, damage, false);
        internal bool FireSniper(Vector3 from, Vector3 direction, float damage) => LaunchEnemyShot(from, direction, damage, true);
        private bool LaunchEnemyShot(Vector3 from, Vector3 direction, float damage, bool sniper)
        {
            var projectile = enemyShotPool.Rent();
            if (projectile == null) return false;
            projectile.Launch(this, from, direction, damage, sniper);
            return true;
        }
        public void ReturnEnemyShot(EnemyProjectile projectile) { enemyShotPool.Return(projectile); }
        public void ReturnProjectile(Projectile projectile) { shotPool.Return(projectile); }
        public void ShowBeam(Vector3 from, Vector3 to) { var beam = beamPool.Rent(); if (beam != null) beam.Show(this, from, to); }
        public void ReturnBeam(BeamEffect beam) { beamPool.Return(beam); }
        public void ShowEffect(Vector3 at, Color color, float size = 1) { effects?.Show(at, color, size); }
        public void PlaySound(SoundCue cue) { audioSystem?.Play(cue); }
        public void DamageEnemy(EnemyController enemy, float amount, float armorPenetration = 0) =>
            ApplyEnemyDamage(enemy, amount, armorPenetration, true);

        internal void ApplyAbilityDamage(EnemyController enemy, float amount) => ApplyEnemyDamage(enemy, amount, 0, false);

        private void ApplyEnemyDamage(EnemyController enemy, float amount, float armorPenetration, bool weaponHit)
        {
            if (amount <= 0 || !IsPlaying || enemy == null || !enemy.gameObject.activeSelf || enemy.Health.IsDead ||
                enemy.IsEmerging || (enemy == Boss && BossShielded)) return;
            Vector3 hitPosition = enemy.AimPoint + Vector3.up * .55f;
            bool critical = weaponHit && Stats.CriticalChance > 0 && Random.value < Stats.CriticalChance;
            if (critical) amount *= RunStats.CobaltCriticalDamage;
            float armorFactor = 1 - Mathf.Clamp01(armorPenetration);
            if (weaponHit) armorFactor *= 1 - Stats.WeaponArmorPenetration;
            float applied = enemy.Health.ApplyDamage(amount * 100 / (100 + enemy.Armor * armorFactor));
            if (applied <= 0) return;
            CombatDamage?.Invoke(hitPosition, applied, false, critical);
            if (!weaponHit) return;
            if (IsPlaying) thermal?.OnHit(enemy);
            if (Time.time >= lifestealWindow) { lifestealWindow = Time.time+1; lifestealHealing = 0; }
            float healing = Mathf.Min(applied*Mathf.Clamp(Stats.Lifesteal,0,.25f),Mathf.Max(0,Stats.MaxHealth*settings.lifestealHealthPerSecond-lifestealHealing));
            float beforeHealing = PlayerHealth.Current;
            PlayerHealth.Heal(healing); lifestealHealing += PlayerHealth.Current-beforeHealing;
        }
        public void ReceiveDamage(float damage) => ReceiveDamage(damage, false);
        internal void ReceiveProjectileDamage(float damage) => ReceiveDamage(damage, true);
        public void ReceiveGroundDamage(float damage)
        {
            if (SelectedChassis != RobotChassisId.TeslaV) ReceiveDamage(damage);
        }

        private void ReceiveDamage(float damage, bool projectile)
        {
            if (damage <= 0 || !IsPlaying || Invulnerable || PlayerHealth.IsDead) return;
            if (Player.IsDodging)
            {
                if (Time.time - lastDamageTime >= .45f) Player.TryPerfectDodge();
                return;
            }
            if (projectile && Stats.TryBlockProjectile())
            {
                ShowEffect(Player.transform.position + Vector3.up * .9f, AzelVoxelModels.Cyan, 1f);
                return;
            }
            if (Time.time - lastDamageTime < .45f) return;
            lastDamageTime = Time.time;
            audioSystem.Play(SoundCue.Damage);
            Vector3 feet = Player.transform.position;
            ShowEffect(feet + Vector3.up * .08f, VoxelPalette.Overload, 1.2f);
            float mitigated = damage * 100 / (100 + Stats.Armor);
            if (projectile) mitigated *= 1 - Stats.ProjectileProtection;
            if (Stats.ShieldAbsorption > 0 && Time.time >= shieldReadyAt)
            {
                shieldReadyAt = Time.time + RunStats.ShieldInterval;
                mitigated *= 1 - Stats.ShieldAbsorption;
                ShowEffect(feet + Vector3.up * .1f, VoxelPalette.Visor, 2);
            }
            float applied = PlayerHealth.ApplyDamage(mitigated);
            if (applied > 0)
            {
                float intensity = Mathf.InverseLerp(0, .35f, applied / PlayerHealth.Maximum);
                damageFlashUntil = Time.unscaledTime + DamageFlashDuration;
                damageFlashStrength = Mathf.Lerp(.20f, .37f, intensity);
                followCamera.Shake(.3f, Mathf.Lerp(.26f, .58f, intensity));
            }
            int absorptionXp = 0;
            if (applied > 0 && IsPlaying)
            {
                CombatDamage?.Invoke(feet + Vector3.up * 2.1f, applied, true, false);
                thermal?.Activate();
                if (radioactivePulse != null) absorptionXp = Stats.ConvertAbsorbedDamage(damage - mitigated);
            }
            Revision++;
            if (IsPlaying && Stats.StaticDamage > 0 && Time.time >= staticReadyAt)
            {
                staticReadyAt = Time.time + RunStats.StaticInterval;
                Vector3 origin = feet + Vector3.up;
                ShowEffect(feet + Vector3.up * .1f, VoxelPalette.Coil, RunStats.StaticRadius);
                for (int i = enemies.Count - 1; i >= 0 && IsPlaying; i--)
                {
                    var enemy = enemies[i];
                    if ((enemy.AimPoint - origin).sqrMagnitude > RunStats.StaticRadius * RunStats.StaticRadius || !Targets.Visible(origin, enemy)) continue;
                    ShowBeam(origin, enemy.AimPoint);
                    DamageEnemy(enemy, Stats.StaticDamage);
                }
            }
            if (absorptionXp > 0) GainExperience(absorptionXp);
        }
        public void Explode(Vector3 origin, float damage, EnemyController directHit, float radius = 3.5f, Color? color = null)
        {
            ShowEffect(origin + Vector3.down * .1f, color ?? (Color)VoxelPalette.Missile, radius);
            for (int i = enemies.Count - 1; i >= 0 && IsPlaying; i--)
            {
                var enemy = enemies[i];
                if (enemy == directHit || (enemy.AimPoint - origin).sqrMagnitude > radius * radius || !Targets.Visible(origin, enemy)) continue;
                DamageEnemy(enemy, damage * .7f);
            }
            if (directHit != null) DamageEnemy(directHit, damage);
        }

        internal void DetonateKamikaze(EnemyController source)
        {
            Vector3 origin = source.AimPoint;
            Vector3 feet = source.transform.position;
            float damage = source.AttackDamage;
            float radius = EnemyController.KamikazeBlastRadius;
            float squaredRadius = radius * radius;
            RemoveEnemy(source);

            feet.y = World.Current.Terrain.Surface(feet.x, feet.z) + .1f;
            ShowEffect(feet, KamikazeVoxelModels.Crimson, radius);
            ShowEffect(origin, VoxelPalette.EnemyCore, radius * .42f);
            ShowWeaponImpact(WeaponId.MagneticMineLayer, origin);

            // Removing a casualty swaps in an entry already visited by this reverse traversal.
            for (int i = enemies.Count - 1; i >= 0 && IsPlaying; i--)
            {
                var other = enemies[i];
                if ((other.AimPoint - origin).sqrMagnitude <= squaredRadius && Targets.Visible(origin, other))
                    ApplyAbilityDamage(other, damage * 1.5f);
            }

            Vector3 playerCenter = Player.transform.position + Vector3.up;
            if (IsPlaying && (playerCenter - origin).sqrMagnitude <= squaredRadius &&
                !Physics.Linecast(origin, playerCenter, settings.solidWorld, QueryTriggerInteraction.Ignore))
                ReceiveDamage(damage);
        }

        private void EnsureElite()
        {
            if (sightTest || MarkedElite != null || Objectives.Kills.Complete || Time.time < nextEliteAttempt) return;
            nextEliteAttempt = Time.time + 1;
            Vector3 site = World.Current.Layout.Elite + Vector3.up * .05f;
            if (!spawner.Fits(site, .65f, 2)) return;
            MarkedElite = spawner.SpawnAt(site, false, EnemyKind.Elite);
            if (MarkedElite != null) Revision++;
        }

        public void GainExperience(int amount) => GainExperienceUnits((long)amount * ExperienceProgression.UnitsPerPoint);

        private void GainExperienceUnits(long units)
        {
            if (State != RunState.Playing && State != RunState.ChoosingUpgrade) return;
            Progression.AddUnits(units * Stats.ExperienceMultiplier); Revision++;
            if (Progression.PendingChoices > 0)
            {
                DebugOpen = InventoryOpen = false;
                bool firstChoice = State != RunState.ChoosingUpgrade;
                if (firstChoice) GenerateOptions();
                SetState(RunState.ChoosingUpgrade);
                if (firstChoice) audioSystem.Play(SoundCue.Level);
            }
        }
        private void GenerateOptions()
        {
            Stats.Candidates(candidates); options.Clear();
            while (options.Count < 3)
            {
                int chosen = Random.Range(0, candidates.Count);
                options.Add(candidates[chosen]);
                candidates.RemoveAt(chosen);
            }
        }
        private bool ApplyChoice(UpgradeChoice choice)
        {
            float previousHealth = Stats.MaxHealth; if (!Stats.Apply(choice)) return false;
            if (Stats.MaxHealth > previousHealth) PlayerHealth.IncreaseMaximum(Stats.MaxHealth - previousHealth);
            if (choice.Category == UpgradeCategory.Repair) PlayerHealth.Heal(30);
            Weapon.SyncMounts(); Revision++; return true;
        }
        public void Choose(int index)
        {
            if (State != RunState.ChoosingUpgrade || index < 0 || index >= options.Count || Progression.PendingChoices == 0) return;
            if (!ApplyChoice(options[index])) return;
            Progression.ConsumeChoice(); options.Clear(); Revision++;
            if (Progression.PendingChoices > 0) GenerateOptions(); else { ShowEffect(Player.transform.position + Vector3.up * .08f, Color.cyan, 2); SetState(RunState.Playing); }
        }
        private bool ClearInteraction(Vector3 point, Component target = null)
        {
            if (!Physics.Linecast(Weapon.Muzzle, point + Vector3.up * 1.1f, out var hit, settings.solidWorld, QueryTriggerInteraction.Ignore)) return true;
            return target != null && hit.collider.transform.IsChildOf(target.transform);
        }
        private void FindInteraction()
        {
            NearbyComputer = null; nearbyScrap = null; nearbyPillar = null; nearbyBeacon = -1; nearPortal = false; InteractionHint = ""; float best = 9;
            for (int i = 0; i < computers.Length; i++)
            {
                var terminal = computers[i]; float distance = (terminal.transform.position - Player.transform.position).sqrMagnitude;
                if (!terminal.isActiveAndEnabled || terminal.Used || distance >= best || !ClearInteraction(terminal.transform.position, terminal)) continue;
                best = distance; NearbyComputer = terminal; InteractionHint = "E · Abrir computadora";
            }
            foreach (var pile in World.Current.ScrapPiles)
            {
                if (!pile.isActiveAndEnabled || pile.Searched) continue;
                Vector3 point = pile.transform.position;
                float distance = (point - Player.transform.position).sqrMagnitude;
                if (distance >= best || !ClearInteraction(point)) continue;
                best = distance; NearbyComputer = null; nearbyBeacon = -1; nearbyScrap = pile;
                InteractionHint = "E · Revisar chatarra";
            }
            foreach (var pillar in World.Current.RewardPillars) ConsiderPillar(pillar, ref best);
            if (World.Current.Final != null)
                foreach (var shield in World.Current.Final.Pillars) ConsiderPillar(shield.Reward, ref best);
            var beacons = World.Current.Beacons;
            Vector3 player = Player.transform.position;
            for (int i = 0; i < beacons.Length; i++)
            {
                var beacon = beacons[i];
                float distance = (beacon.Position - player).sqrMagnitude;
                if (!Objectives.CanActivateBeacon(i) || (InteractionHint.Length > 0 && distance >= best) ||
                    !beacon.CanReach(player) || !ClearInteraction(beacon.Position, beacon)) continue;
                best = distance; NearbyComputer = null; nearbyScrap = null; nearbyPillar = null;
                nearbyBeacon = i; InteractionHint = "E · Activar baliza " + (i + 1);
            }
            float portalDistance = (World.Current.Layout.Portal - Player.transform.position).sqrMagnitude;
            if (portalDistance < PortalReachSquared && portalDistance < best + 3.25f && ClearInteraction(World.Current.Layout.Portal))
            {
                NearbyComputer = null; nearbyScrap = null; nearbyPillar = null; nearbyBeacon = -1; nearPortal = true;
                InteractionHint = Campaign.PortalReady ? "E · Entrar al portal" :
                    Campaign.CanSummonGuardian ? "E · Activar portal y enfrentar al guardián" :
                    Campaign.IsFinalStage ? "Portal bloqueado · Derrota al guardián" : "Portal sellado · Derrota al guardián";
            }
            if (InteractionHint.Length > 0) return;
            foreach (var pillar in World.Current.RewardPillars)
            {
                if (!pillar.Available || pillar.Ready || !pillar.Contains(Player.transform.position)) continue;
                int remaining = Mathf.CeilToInt(RewardPillar.ChannelSeconds - pillar.Progress);
                InteractionHint = $"Pilar · Permanece en el área {remaining} s";
                return;
            }
            for (int i = 0; i < beacons.Length; i++)
            {
                if (Objectives.IsActivated(i) || !beacons[i].CanReach(player)) continue;
                InteractionHint = Objectives.CanActivateBeacon(i) ? $"Baliza {i + 1} · Despeja el acceso para activarla" :
                    $"Baliza {i + 1} · {ObjectiveTracker.BeaconInstruction(i)} {Objectives.BeaconProgressAt(i)}/{Objectives.BeaconGoalAt(i)}";
                return;
            }
        }

        private void ConsiderPillar(RewardPillar pillar, ref float best)
        {
            Vector3 point = pillar.transform.position;
            float distance = (point - Player.transform.position).sqrMagnitude;
            if ((InteractionHint.Length > 0 && distance >= best) ||
                !pillar.CanReach(Player.transform.position) || !ClearInteraction(point, pillar)) return;
            best = distance;
            NearbyComputer = null;
            nearbyScrap = null;
            nearbyBeacon = -1;
            nearbyPillar = pillar;
            InteractionHint = "E · Elegir recompensa del pilar";
        }

        private void Interact()
        {
            FindInteraction();
            if (nearPortal)
            {
                if (Campaign.CanSummonGuardian) TrySummonGuardian();
                else TryEnterPortal();
                return;
            }
            if (nearbyPillar != null) { TryOpenRewardPillar(nearbyPillar); return; }
            if (nearbyScrap != null) { TrySearchScrap(nearbyScrap); return; }
            if (nearbyBeacon >= 0) { TryActivateBeacon(nearbyBeacon); return; }
            if (NearbyComputer != null) TryOpenComputer(NearbyComputer);
        }

        public bool TryActivateBeacon(int index)
        {
            if (!IsPlaying || Objectives == null || !Objectives.CanActivateBeacon(index)) return false;
            var beacon = World.Current.Beacons[index];
            if (!beacon.CanReach(Player.transform.position) || !ClearInteraction(beacon.Position, beacon) ||
                !Objectives.Activate(index)) return false;

            CountChallenge(ChallengeMetric.BeaconsActivated);
            beacon.SetSignal(false, active: true);
            audioSystem.Play(SoundCue.Computer);
            ShowEffect(beacon.Position + Vector3.up * .25f, VoxelPalette.Uncommon, 3);
            Notify($"Baliza activada · {Objectives.Devices.Progress:0}/{ObjectiveTracker.BeaconCount}");
            DeliverObjectives();
            Revision++;
            if (IsPlaying) FindInteraction();
            return true;
        }

        public bool TrySearchScrap(ScrapPile pile)
        {
            if (!IsPlaying || pile == null || pile.Searched || !pile.isActiveAndEnabled ||
                System.Array.IndexOf(World.Current.ScrapPiles, pile) < 0) return false;
            Vector3 point = pile.transform.position;
            if ((point - Player.transform.position).sqrMagnitude > 9 || !ClearInteraction(point)) return false;

            pile.Open();
            CountChallenge(ChallengeMetric.ScrapSearched);
            audioSystem.Play(SoundCue.Computer);
            ShowEffect(point + Vector3.up * .12f, ScrapPile.MarkerColor, 1.4f);
            if (pile.Reward == ScrapReward.Experience)
            {
                SpawnScrapExperience(point);
                Notify("CHATARRA · Cristales de experiencia");
            }
            else Notify("CHATARRA · Acércate al potenciador");
            RecordBeaconTask(BeaconTask.SearchScrap);
            Revision++;
            if (IsPlaying) FindInteraction();
            return true;
        }

        private void SpawnScrapExperience(Vector3 center)
        {
            var terrain = World.Current.Terrain;
            for (int i = 0; i < 4; i++)
            {
                var rarity = i < 2 ? ExperienceRarity.Green : i == 2 ? ExperienceRarity.Blue : ExperienceRarity.Red;
                Vector3 point = center + Quaternion.Euler(0, 45 + 90 * i, 0) * Vector3.forward * 1.15f;
                point.y = terrain.Surface(point.x, point.z) + .4f;
                DropExperience(point, rarity, ExperienceOrb.RewardUnits(rarity, settings.enemyExperience));
            }
        }

        internal void CollectScrapPower(ScrapReward reward)
        {
            switch (reward)
            {
                case ScrapReward.Attributes:
                    float oldMaximum = Stats.MaxHealth;
                    Stats.BoostAttributes();
                    PlayerHealth.IncreaseMaximum(Stats.MaxHealth - oldMaximum);
                    Notify("ATRIBUTOS +50% · 20 s");
                    break;
                case ScrapReward.Magnet:
                    foreach (var orb in pickups) orb.AttractFromAnywhere();
                    Notify($"IMÁN · {pickups.Count} orbes atraídas");
                    break;
                case ScrapReward.DoubleExperience:
                    Stats.BoostExperience();
                    Notify("EXPERIENCIA ×2 · 20 s");
                    break;
                default:
                    return;
            }
            audioSystem.Play(SoundCue.Pickup);
            ShowEffect(Player.transform.position + Vector3.up * .12f, ScrapVoxelModels.Color(reward), 2);
            Revision++;
        }

        private void TickScrapBoosts()
        {
            bool attributes = Stats.AttributeBoostRemaining > 0;
            bool experience = Stats.ExperienceBoostRemaining > 0;
            if (!attributes && !experience) return;
            Stats.TickScrapBoosts(Time.deltaTime);
            bool attributesExpired = attributes && Stats.AttributeBoostRemaining <= 0;
            if (attributesExpired) PlayerHealth.ClampMaximum(Stats.MaxHealth);
            if (attributesExpired || (experience && Stats.ExperienceBoostRemaining <= 0)) Revision++;
        }

        private void DeliverObjectives()
        {
            if (Objectives.Kills.Claim()) { CompletedObjectives++; Notify($"ÉLITE ELIMINADO · +{EliteExperienceReward * Stats.ExperienceMultiplier} EXP"); audioSystem.Play(SoundCue.Objective); GainExperience(EliteExperienceReward); Revision++; }
            if (Objectives.Devices.Claim())
            {
                CompletedObjectives++;
                Stats.AddObjectiveDamage(.1f);
                Notify("TRES BALIZAS · +10% de ataque durante el intento");
                audioSystem.Play(SoundCue.Objective); Revision++;
            }
            if (Objectives.Defense.Claim())
            {
                CountChallenge(ChallengeMetric.GeneratorsDefended);
                float previousHealth = Stats.MaxHealth;
                CompletedObjectives++; Stats.AddObjectiveHealth(20);
                PlayerHealth.IncreaseMaximum(Stats.MaxHealth - previousHealth);
                Notify("GENERADOR DEFENDIDO · +20 de salud maxima");
                audioSystem.Play(SoundCue.Objective); Revision++;
            }
        }
        public void TryOpenComputer(ComputerTerminal terminal)
        {
            if (!IsPlaying || terminal == null || !terminal.isActiveAndEnabled || terminal.Used ||
                (terminal.transform.position - Player.transform.position).sqrMagnitude > 9 || !ClearInteraction(terminal.transform.position, terminal)) return;
            var offers = terminal.Offers(catalog, RunUnlocks);
            if (offers[0] < 0) { Notify("COMPUTADORA · Sin ítems disponibles"); return; }
            currentComputer = terminal; itemOffers = offers; DebugOpen = false; audioSystem.Play(SoundCue.Computer); SetState(RunState.ChoosingItem);
        }
        public void ChooseItem(int index)
        {
            if (State != RunState.ChoosingItem || currentComputer == null || currentComputer.Used || itemOffers == null || index < 0 || index >= itemOffers.Length) return;
            int item = itemOffers[index];
            if (!CanGrantItem(item)) return;
            GrantItem(item);
            CountChallenge(ChallengeMetric.ComputersUsed);
            RecordBeaconTask(BeaconTask.CollectTerminalItem);
            ShowEffect(currentComputer.transform.position + Vector3.up * .08f, GameCatalog.RarityColor(catalog.items[item].rarity), 1.6f);
            currentComputer.MarkUsed(); currentComputer = NearbyComputer = null; itemOffers = null; Revision++; SetState(RunState.Playing);
        }
        public void CancelComputer() { if (State != RunState.ChoosingItem) return; currentComputer = null; itemOffers = null; SetState(RunState.Playing); }

        private bool CanGrantItem(int index) => (uint)index < catalog.items.Length &&
            (RunUnlocks == null || RunUnlocks.IsUnlocked(UnlockCategory.Item, (int)catalog.items[index].effect));

        private void GrantItem(int index)
        {
            float previousHealth = Stats.MaxHealth;
            Stats.AddItem(index);
            if (Stats.MaxHealth > previousHealth) PlayerHealth.IncreaseMaximum(Stats.MaxHealth - previousHealth);
        }

        public bool TryOpenRewardPillar(RewardPillar pillar)
        {
            if (!IsPlaying || pillar == null || !pillar.transform.IsChildOf(World.Current.Root.transform) ||
                !pillar.CanReach(Player.transform.position) || !ClearInteraction(pillar.transform.position, pillar)) return false;

            pillar.Offers ??= GeneratePillarOffers();
            var upgrade = pillar.Offers[0].Upgrade;
            if ((upgrade.Category == UpgradeCategory.Weapon && !Stats.CanUpgradeWeapon((WeaponId)upgrade.Index)) ||
                (upgrade.Category == UpgradeCategory.Strength && !Stats.CanUpgradeStrength((StrengthId)upgrade.Index)))
                pillar.Offers[0] = new PillarReward(new UpgradeChoice(UpgradeCategory.ExtraPower));
            currentPillar = pillar;
            audioSystem.Play(SoundCue.Computer);
            SetState(RunState.ChoosingPillar);
            return true;
        }

        private PillarReward[] GeneratePillarOffers()
        {
            Stats.Candidates(candidates);
            candidates.RemoveAll(candidate => candidate.Category is not (UpgradeCategory.Weapon or UpgradeCategory.Strength));
            var upgrade = candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : new UpgradeChoice(UpgradeCategory.ExtraPower);
            ItemOfferGenerator.Fill(catalog, pillarItemDraw, RunUnlocks);
            int item = pillarItemDraw[0];
            return new[]
            {
                new PillarReward(upgrade),
                item >= 0 ? new PillarReward(PillarRewardKind.Item, item) : new PillarReward(new UpgradeChoice(UpgradeCategory.Reinforcement)),
                Random.value < .5f ? new PillarReward(PillarRewardKind.Repair) :
                    new PillarReward(PillarRewardKind.Experience, 20 + Campaign.StageIndex * 12)
            };
        }

        public bool ChoosePillarReward(int index)
        {
            if (State != RunState.ChoosingPillar || currentPillar == null || !currentPillar.Ready ||
                (uint)index >= currentPillar.Offers.Length) return false;
            var reward = currentPillar.Offers[index];
            switch (reward.Kind)
            {
                case PillarRewardKind.Upgrade:
                    if (!ApplyChoice(reward.Upgrade)) return false;
                    break;
                case PillarRewardKind.Item:
                    if (!CanGrantItem(reward.Amount)) return false;
                    GrantItem(reward.Amount);
                    break;
                case PillarRewardKind.Repair:
                    PlayerHealth.Heal(PlayerHealth.Maximum * RewardPillar.RepairFraction);
                    break;
            }

            Vector3 point = currentPillar.transform.position;
            currentPillar.Claim();
            currentPillar = null;
            nearbyPillar = null;
            InteractionHint = "";
            SetState(RunState.Playing);
            audioSystem.Play(SoundCue.Objective);
            ShowEffect(point + Vector3.up * .15f, RewardPillar.Accent, 2.4f);
            Notify("RECOMPENSA DEL PILAR OBTENIDA");
            if (reward.Kind == PillarRewardKind.Experience) GainExperience(reward.Amount);
            return true;
        }

        public void CancelPillarReward()
        {
            if (State != RunState.ChoosingPillar) return;
            currentPillar = null;
            SetState(RunState.Playing);
        }

        public void Resume() { if (State != RunState.Paused) return; DebugOpen = InventoryOpen = false; SetState(RunState.Playing); }
        public void CloseDebug() { DebugOpen = false; ApplyTimeAndCursor(); }
        public void OpenInventory() { InventoryOpen = true; ApplyTimeAndCursor(); }
        public void CloseInventory() { InventoryOpen = false; ApplyTimeAndCursor(); }
        public void TogglePerformance()
        {
            if (performance == null) return;
            Preferences.Configure(Preferences.Master, Preferences.Music, Preferences.Effects, Preferences.Sensitivity, !Lightweight, Preferences.ShowMetrics, Preferences.DebugTools); ApplyPreferences(); Preferences.Save();
        }
        public void ApplyPreferences() { performance?.SetLightweight(Preferences.Lightweight); audioSystem?.RefreshVolumes(); }
        public void Notify(string message, float duration = 3) { Notification = message; NotificationUntil = Time.unscaledTime + duration; }
        private void MarkAssisted() { RunAssisted = true; Revision++; }
        public void DebugAddProjectiles() { MarkAssisted(); ApplyChoice(new UpgradeChoice(UpgradeCategory.Strength, (int)StrengthId.Projectiles)); }
        public void DebugFullArsenal() { MarkAssisted(); for (int i = 1; i < 4; i++) if (Stats.WeaponLevel((WeaponId)i) == 0) ApplyChoice(new UpgradeChoice(UpgradeCategory.Weapon, i)); }
        public void DebugItem(int index) { MarkAssisted(); float before = Stats.MaxHealth; Stats.AddItem(index); if (Stats.MaxHealth > before) PlayerHealth.IncreaseMaximum(Stats.MaxHealth - before); }
        public void DebugStress() { MarkAssisted(); stressSpawns = 25; }
        public void DebugExperience() { MarkAssisted(); GainExperience(100); }
        public void DebugTimer() { MarkAssisted(); Campaign.Tick(System.Math.Max(0, Campaign.Duration - Campaign.StageSeconds) + .01); CheckMilestones(); }
        public void DebugInvulnerability() { MarkAssisted(); Invulnerable = !Invulnerable; }
        public void DebugDefeatBoss()
        {
            MarkAssisted();
            if (Boss != null) { RemoveEnemy(Boss); Boss = null; }
            else if (Campaign.CanSummonGuardian) Campaign.MarkBossSpawned();
            if (Campaign.MarkBossDefeated()) CheckMilestones();
        }
        public void DebugTeleportPortal()
        {
            MarkAssisted();
            var portal = World.Current.Layout.Portal;
            Player.Teleport(World.Current.Terrain.Ground(portal.x, portal.z - 2) + Vector3.up * .05f);
        }
        public void Defeat() { if (State == RunState.Playing) Finish(false); }
        private void Finish(bool won)
        {
            if (runEnded) return; runEnded = true; DebugOpen = InventoryOpen = false;
            SaveRun(won);
            ResultLevel = Progression.Level;
            SetState(won ? RunState.Victory : RunState.DeathSequence);
            if (!won)
            {
                ResetTransient();
                Stats = CreateRunStats();
                Progression = new ExperienceProgression();
                transition = StartCoroutine(PlayDeathSequence());
            }
            audioSystem.Play(won ? SoundCue.Victory : SoundCue.Defeat);
            Revision++;
        }

        private IEnumerator PlayDeathSequence()
        {
            yield return AnimateUnscaled(.26f, (progress, _) => DeathFadeOpacity = Mathf.SmoothStep(0, 1, progress));
            deathPresentation = new RobotDeathPresentation(Player, followCamera);
            yield return AnimateUnscaled(1.5f, (progress, _) =>
            {
                deathPresentation.Pose(progress);
                DeathFadeOpacity = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .20f, progress));
            });
            CanContinueDeath = true;
            transition = null;
            ApplyTimeAndCursor();
            Revision++;
        }

        public bool TryContinueFromDeath()
        {
            if (State != RunState.DeathSequence || !CanContinueDeath) return false;
            ClearDeathPresentation();
            Weapon.ResetForRun();
            SetState(RunState.Dead);
            return true;
        }

        private void ClearDeathPresentation()
        {
            deathPresentation?.Dispose();
            deathPresentation = null;
            CanContinueDeath = false;
            DeathFadeOpacity = 0;
        }

        private void SaveRun(bool won)
        {
            if (!hasActiveRun) return;
            hasActiveRun = false;
            if (RunAssisted) return;
            ObserveChallengeAttempt(won);
            Preferences.Journal.Record(challengeAttempt, newUnlocks);
            Preferences.Record(Campaign.StageIndex + 1, Kills, (float)Campaign.TotalSeconds, won);
        }

        private void CountChallenge(ChallengeMetric metric)
        {
            if (!RunAssisted) challengeAttempt.Count(Campaign.StageIndex + 1, metric);
        }

        private void ObserveChallengeAttempt(bool won)
        {
            if (!RunAssisted)
                challengeAttempt.Observe(Campaign.StageIndex + 1, Mathf.FloorToInt(World.Current.Exploration.Fraction * 100),
                    Progression.Level, won);
        }

        private void OnApplicationQuit() => SaveRun(false);

        private void SetState(RunState state) { State = state; if (state != RunState.MainMenu && state != RunState.Paused) SettingsOpen = false; ApplyTimeAndCursor(); Revision++; }
        private void ApplyTimeAndCursor()
        {
            if (!IsPlaying) portalGuide?.Hide();
            bool cinematic = State is RunState.Transitioning or RunState.Deploying ||
                (State == RunState.DeathSequence && !CanContinueDeath);
            performance?.SetFrameBudget(IsPlaying || cinematic || PortalFadeOpacity > 0);
            Time.timeScale = IsPlaying ? 1 : 0;
            Cursor.lockState = IsPlaying ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !IsPlaying && State != RunState.Deploying && (State != RunState.DeathSequence || CanContinueDeath);
            RefreshMusic();
        }

        private void RefreshMusic()
        {
            if (audioSystem == null || State is RunState.Booting or RunState.Transitioning) return;
            MusicCue cue = State == RunState.MainMenu ? MusicCue.Hangar :
                Campaign != null && (Campaign.Overloaded || Campaign.BossActive) ? MusicCue.Overload : MusicCue.Combat;
            bool choosingReward = IsChoosingReward;
            bool paused = choosingReward || State == RunState.Paused || DebugOpen || InventoryOpen;
            audioSystem.SetMusic(cue, paused, choosingReward);
        }
        private void OnApplicationFocus(bool focused)
        { if (!focused && State == RunState.Playing) { DebugOpen = InventoryOpen = false; SetState(RunState.Paused); } }
        private void OnDestroy()
        {
            ClearDeathPresentation();
            if (PlayerHealth != null) PlayerHealth.Died -= Defeat;
            ChassisMeshes?.Dispose();
            sniperArt?.Dispose();
            kamikazeArt?.Dispose();
            if (eliteCrown != null) Destroy(eliteCrown);
            if (minibossSkull != null) Destroy(minibossSkull);
            foreach (var mesh in experienceMeshes) if (mesh != null) Destroy(mesh);
            performance?.Dispose(); World?.Dispose(); effects?.Dispose();
            if (collisionConfigured) Physics.IgnoreLayerCollision(10, 10, oldEnemyCollisionIgnore);
            Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
    }
}
