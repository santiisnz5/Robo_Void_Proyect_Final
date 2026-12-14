using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class EnemySpawner
    {
        private const double OpeningSeconds = 90;
        private const int OpeningEnemyCount = 3;
        private const double PopulationStepSeconds = 120;
        private static readonly int[,] RegularEnemyLimits =
        {
            { 9, 14, 22, 26, 30, 35 },
            { 14, 19, 25, 29, 33, 38 },
            { 18, 23, 28, 33, 37, 42 }
        };
        public const double MinibossInterval = 180;
        private const int MaxSnipers = 3;
        private const int MaxKamikazes = 4;
        private const int RelocationBatchSize = 10;
        private const float RelocationDistance = 45f;
        private const int MinEliteGroupSize = 2;
        private static readonly (float Opening, float MinInterval, float MaxInterval, int MaxGroup, int Limit)[] EliteWaves =
        {
            (125f, 56f, 68f, 2, 4),
            (55f, 44f, 56f, 3, 5),
            (45f, 34f, 46f, 3, 6)
        };
        private readonly GameSession session;
        private readonly Camera camera;
        private readonly (Vector3 feet, float radius)[] relocationSites = new (Vector3, float)[RelocationBatchSize];
        private float elapsed, relocationElapsed;
        private double nextMinibossAt = MinibossInterval, nextMinibossAttempt;
        private double nextEliteAt = EliteWaves[0].Opening;
        private double nextSwarmSpawn;
        private SwarmWave activeWave;
        private int pendingElites;

        public EnemySpawner(GameSession owner)
        {
            session = owner;
            camera = owner.FollowCamera.GetComponent<Camera>();
        }

        private static float HordeRamp(double runSeconds) => Mathf.InverseLerp(60, 120, (float)runSeconds);

        public static int RegularEnemyLimit(int stageIndex, double seconds)
        {
            if (stageIndex < 0 || stageIndex >= RegularEnemyLimits.GetLength(0)) return 0;
            double step = System.Math.Max(0, seconds) / PopulationStepSeconds;
            return RegularEnemyLimits[stageIndex, (int)System.Math.Min(step, RegularEnemyLimits.GetLength(1) - 1)];
        }

        internal void SpawnOpeningHorde()
        {
            Vector3 player = session.Player.transform.position;
            for (int i = 0; i < OpeningEnemyCount; i++)
                SpawnRegular(EnemyKind.Basic, player, 0);
        }

        public void Reset()
        {
            elapsed = relocationElapsed = 0;
            nextMinibossAt = MinibossInterval;
            nextMinibossAttempt = 0;
            nextEliteAt = session.Campaign.IsFinalStage ? double.PositiveInfinity : EliteWaves[session.Campaign.StageIndex].Opening;
            pendingElites = 0;
            activeWave = SwarmWave.None;
            nextSwarmSpawn = 0;
        }

        internal void TickEliteReinforcements()
        {
            var campaign = session.Campaign;
            if (campaign.BossDefeated) return;
            double seconds = campaign.StageSeconds;
            if (seconds < nextEliteAt) return;
            var wave = EliteWaves[campaign.StageIndex];
            if (pendingElites == 0)
            {
                int living = 0;
                foreach (var enemy in session.Enemies)
                    if (enemy.Kind == EnemyKind.Elite && enemy != session.MarkedElite) living++;
                int slots = wave.Limit - living;
                if (slots < MinEliteGroupSize)
                {
                    nextEliteAt = seconds + 3;
                    return;
                }
                pendingElites = Random.Range(MinEliteGroupSize, Mathf.Min(wave.MaxGroup, slots) + 1);
            }

            nextEliteAt = seconds + .55;
            if (!TryFindSite(EnemyKind.Elite, session.Player.transform.position, out var site) ||
                SpawnAt(site, false, EnemyKind.Elite) == null) return;
            if (--pendingElites == 0) nextEliteAt = seconds + Random.Range(wave.MinInterval, wave.MaxInterval);
        }

        internal EnemyController TrySpawnMiniboss()
        {
            var campaign = session.Campaign;
            double seconds = campaign.StageSeconds;
            if (nextMinibossAt > 2 * MinibossInterval || (campaign.IsFinalStage && !campaign.BossActive)) return null;
            if (seconds < nextMinibossAt || seconds < nextMinibossAttempt) return null;
            nextMinibossAttempt = seconds + 1;
            Vector3 player = session.Player.transform.position;
            if (!TryFindSite(EnemyKind.Miniboss, player, out var site) &&
                !TryFindSite(EnemyKind.Miniboss, player, out site, extraDistance: 14)) return null;

            float health = SectorEncounters.MinibossStats(campaign.StageIndex, nextMinibossAt > MinibossInterval).Health;
            var miniboss = SpawnAt(site, false, EnemyKind.Miniboss, maximumHealth: health);
            if (miniboss != null) nextMinibossAt += MinibossInterval;
            return miniboss;
        }

        internal void TickSwarmWaves()
        {
            var campaign = session.Campaign;
            double seconds = campaign.StageSeconds;
            var (wave, population) = SectorEncounters.At(seconds, campaign.StageIndex);
            if (wave != activeWave)
            {
                activeWave = wave;
                nextSwarmSpawn = seconds;
                if (wave != SwarmWave.None) session.Notify(SectorEncounters.Label(wave), 4);
                if (SectorEncounters.IsFinalSwarm(wave))
                    foreach (var enemy in session.Enemies)
                        if (SectorEncounters.IsFinalSwarm(enemy.Wave)) enemy.ChangeSwarmTier(wave);
            }
            if (wave == SwarmWave.None || seconds < nextSwarmSpawn) return;

            const double rushInterval = 2;
            bool burst = wave == SwarmWave.Rush;
            if (burst)
            {
                double start = SectorEncounters.RushStart;
                nextSwarmSpawn = start + (System.Math.Floor((seconds - start) / rushInterval) + 1) * rushInterval;
            }
            else nextSwarmSpawn = System.Math.Floor(seconds) + 1;
            var (regularKind, specialistKind, specialistCount) = burst
                ? SectorEncounters.RushRoster(campaign.StageIndex) : (EnemyKind.Swarm, EnemyKind.Swarm, 0);
            int living = 0, specialists = 0;
            foreach (var enemy in session.Enemies)
            {
                if (enemy.Wave != wave) continue;
                living++;
                if (enemy.Kind == specialistKind) specialists++;
            }
            int slots = population - living;
            if (slots <= 0) return;
            Vector3 player = session.Player.transform.position;
            int count = burst ? slots : Mathf.Min(slots, SectorEncounters.FinalBatchSize);
            for (int i = 0; i < count; i++)
            {
                EnemyKind kind = specialists < specialistCount ? specialistKind : regularKind;
                if (TryFindSite(kind, player, out var site, 1) && SpawnAt(site, false, kind, wave) != null &&
                    kind == specialistKind) specialists++;
            }
        }

        public void RelocateStragglers(float dt)
        {
            relocationElapsed += dt;
            float pressure = HordeRamp(session.Campaign.TotalSeconds);
            if (relocationElapsed < Mathf.Lerp(2.5f, .75f, pressure) || camera == null) return;
            relocationElapsed = 0;
            int batchSize = Mathf.RoundToInt(Mathf.Lerp(2, RelocationBatchSize, pressure));
            float relocationDistance = Mathf.Lerp(RelocationDistance, 32f, pressure);
            Vector3 player = session.Player.transform.position;
            int moved = 0, remainingSamples = 180;
            foreach (var enemy in session.Enemies)
            {
                if (moved >= batchSize || remainingSamples <= 0) break;
                if (!enemy.CanRelocate || enemy == session.MarkedElite ||
                    (enemy.transform.position - player).sqrMagnitude <= relocationDistance * relocationDistance) continue;
                var (radius, height) = SpawnClearance(enemy.Kind);
                if (!TryFindVisibleSite(enemy.Kind, player, radius, height, moved, ref remainingSamples, out var site)) continue;
                relocationSites[moved++] = (site, radius);
                enemy.Recover(site);
                enemy.BeginEmergence(VoxelPalette.PortalVortex);
            }
        }

        private bool TryFindVisibleSite(EnemyKind kind, Vector3 player, float radius, float height, int moved,
            ref int remainingSamples, out Vector3 site)
        {
            var terrain = session.World.Current.Terrain;
            float limitXZ = terrain.Extent - 5;
            bool longRange = kind is EnemyKind.Sniper or EnemyKind.Miniboss;
            float minRange = longRange ? 16 : 7.5f, maxRange = longRange ? 34 : 26;
            Vector3 cameraOrigin = camera.transform.position;
            int attempts = Mathf.Min(24, remainingSamples);
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                remainingSamples--;
                Ray ray = camera.ViewportPointToRay(new Vector3(Random.Range(.07f, .93f), Random.Range(.26f, .90f)));
                if (!Physics.Raycast(ray, out var ground, 56, 1 << 9, QueryTriggerInteraction.Ignore)) continue;
                Vector3 at = ground.point + Vector3.up * .05f;
                if (Mathf.Abs(at.x) > limitXZ || Mathf.Abs(at.z) > limitXZ) continue;
                Vector3 delta = at - player;
                float range = delta.x * delta.x + delta.z * delta.z;
                if (range < minRange * minRange || range > maxRange * maxRange) continue;

                Vector3 body = at + Vector3.up * (height * .53f);
                Vector3 view = camera.WorldToViewportPoint(body);
                if (view.z <= camera.nearClipPlane || view.x < .04f || view.x > .96f || view.y < .04f || view.y > .96f ||
                    !session.Navigation.Reachable(at) || OverlapsRelocation(at, radius, moved) ||
                    (kind == EnemyKind.Miniboss && terrain.Relief(at, radius) > 1.3f) ||
                    !Fits(at, radius, height) ||
                    Physics.Linecast(cameraOrigin, body, session.Settings.solidWorld, QueryTriggerInteraction.Ignore)) continue;
                site = at;
                return true;
            }
            site = default;
            return false;
        }

        private bool OverlapsRelocation(Vector3 at, float radius, int moved)
        {
            for (int i = 0; i < moved; i++)
            {
                var other = relocationSites[i];
                Vector3 delta = at - other.feet;
                float separation = radius + other.radius + .4f;
                if (delta.x * delta.x + delta.z * delta.z < separation * separation) return true;
            }
            return false;
        }

        public void Tick(float dt)
        {
            var campaign = session.Campaign;
            double runSeconds = campaign.TotalSeconds;
            elapsed += dt;
            if (elapsed < session.Settings.spawnInterval) return;
            // A long frame must not release several enemies at once.
            elapsed = 0;
            int limit = RegularEnemyLimit(campaign.StageIndex, campaign.StageSeconds);
            if (limit == 0) return;
            int regular = 0;
            foreach (var enemy in session.Enemies)
            {
                if (enemy.Wave != SwarmWave.None || enemy.Kind is EnemyKind.Elite or EnemyKind.Miniboss or EnemyKind.Boss) continue;
                if (++regular >= limit) return;
            }
            SpawnRegular(SelectKind(runSeconds), session.Player.transform.position, HordeRamp(runSeconds));
        }

        private void SpawnRegular(EnemyKind kind, Vector3 player, float pressure)
        {
            if (TryFindSite(kind, player, out var site, pressure) || TryFindSite(kind, player, out site, pressure, 14))
                SpawnAt(site, false, kind);
        }

        private static (float radius, float height) SpawnClearance(EnemyKind kind) => kind switch
        {
            EnemyKind.Sniper => (SniperTactics.Radius, SniperTactics.Height),
            EnemyKind.Kamikaze => (EnemyController.KamikazeRadius, EnemyController.KamikazeHeight),
            EnemyKind.Gunner => (.55f, 2.5f),
            EnemyKind.Tank => (.75f, 2f),
            EnemyKind.Miniboss => (EnemyController.MinibossClearance, EnemyController.MinibossHeight),
            _ => (.55f, 2f)
        };

        private bool TryFindSite(EnemyKind kind, Vector3 player, out Vector3 site, float pressure = 0, float extraDistance = 0)
        {
            var terrain = session.World.Current.Terrain;
            float limitXZ = terrain.Extent - 5;
            bool sniper = kind == EnemyKind.Sniper;
            bool miniboss = kind == EnemyKind.Miniboss;
            bool longRange = sniper || miniboss;
            var (radius, height) = SpawnClearance(kind);
            float minRange = (longRange ? 21f : Mathf.Lerp(11f, 8.5f, pressure)) + extraDistance;
            float maxRange = (longRange ? 34f : Mathf.Lerp(19f, 16f, pressure)) + extraDistance;
            float minSeparation = (longRange ? 16f : Mathf.Lerp(10f, 8f, pressure)) + extraDistance;
            Vector3? fallback = null;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(minRange, maxRange);
                float x = Mathf.Clamp(player.x + ring.x, -limitXZ, limitXZ);
                float z = Mathf.Clamp(player.z + ring.y, -limitXZ, limitXZ);
                if ((new Vector2(x - player.x, z - player.z)).sqrMagnitude < minSeparation * minSeparation) continue;
                Vector3 at = terrain.Ground(x, z) + Vector3.up * .05f;
                if (!session.Navigation.Reachable(at) || (miniboss && terrain.Relief(at, radius) > 1.3f) ||
                    !Fits(at, radius, height)) continue;
                float eyeHeight = sniper ? 1.98f : miniboss ? EnemyController.MinibossScale : 1f;
                if (Physics.Linecast(at + Vector3.up * eyeHeight, player + Vector3.up, session.Settings.solidWorld, QueryTriggerInteraction.Ignore))
                {
                    fallback ??= at;
                    continue;
                }
                site = at;
                return true;
            }
            site = fallback.GetValueOrDefault();
            return fallback.HasValue;
        }

        private EnemyKind SelectKind(double runSeconds)
        {
            return Random.value switch
            {
                < .085f when runSeconds >= 240 && BelowLimit(EnemyKind.Sniper, MaxSnipers) => EnemyKind.Sniper,
                >= .085f and < .20f when runSeconds >= 300 => EnemyKind.Swarm,
                >= .20f and < .34f when runSeconds >= 120 => EnemyKind.Gunner,
                >= .34f and < .53f when runSeconds >= OpeningSeconds => EnemyKind.Tank,
                >= .53f and < .74f when runSeconds >= 30 => EnemyKind.Runner,
                >= .74f and < .86f when runSeconds >= 165 && BelowLimit(EnemyKind.Kamikaze, MaxKamikazes) => EnemyKind.Kamikaze,
                _ => EnemyKind.Basic
            };
        }

        private bool BelowLimit(EnemyKind kind, int limit)
        {
            int count = 0;
            for (int i = 0; i < session.Enemies.Count; i++)
                if (session.Enemies[i].Kind == kind && ++count >= limit) return false;
            return true;
        }

        public bool Fits(Vector3 feet, float radius, float height)
        {
            return !Physics.CheckCapsule(feet + Vector3.up * radius, feet + Vector3.up * (height - radius),
                radius, session.Settings.obstacles | (1 << 10) | (1 << 11) | (1 << 14), QueryTriggerInteraction.Ignore);
        }

        public EnemyController SpawnAt(Vector3 position, bool stationary, EnemyKind kind = EnemyKind.Basic,
            SwarmWave wave = SwarmWave.None, float? maximumHealth = null)
        {
            if (session.Campaign.IsFinalStage && kind is not (EnemyKind.Boss or EnemyKind.Miniboss)) return null;
            var enemy = session.RentEnemy();
            if (enemy == null) return null;
            enemy.Initialize(session, position, stationary, stationary ? 20 : 1, kind, wave, maximumHealth);
            if (!stationary) enemy.BeginEmergence(SectorEncounters.ColorFor(wave));
            return enemy;
        }
    }
}

