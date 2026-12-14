using System.Collections;
using NUnit.Framework;
using RobotSurvivor.Prototype;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobotSurvivor.Tests
{
    public sealed class EnemyPursuitTests
    {
        private GameSession session;
        [UnitySetUp] public IEnumerator Load()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("02_VoxelRoguelike");
            session = Object.FindAnyObjectByType<GameSession>();
            float deadline = Time.realtimeSinceStartup + 60;
            while (!session.Ready && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.True(session.Ready, session.LoadingError);
            session.BeginRun(true); session.Weapon.enabled = false; session.DebugInvulnerability();
            for (int i = session.Enemies.Count - 1; i >= 0; i--) session.RemoveLostEnemy(session.Enemies[i]);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (session != null && session.Ready) session.ReturnToMenu();
            Time.timeScale = 1; yield return null;
        }
        private EnemyController Spawn(Vector3 point, EnemyKind kind, float strength = 100, bool stationary = false)
        {
            var enemy = session.RentEnemy(); Assert.NotNull(enemy);
            enemy.Initialize(session, session.World.Current.Terrain.Ground(point.x, point.z) + Vector3.up * .05f, stationary, strength, kind);
            Physics.SyncTransforms(); return enemy;
        }
        private static Vector3 Flat(Vector3 vector) => Vector3.ProjectOnPlane(vector, Vector3.up);

        [UnityTest] public IEnumerator TenStragglersRelocateIntoViewWithoutResettingHealthOrCountingAsKills()
        {
            session.FollowCamera.enabled = false;
            var camera = session.FollowCamera.GetComponent<Camera>();
            camera.transform.position = new Vector3(0, 6, 8);
            camera.transform.LookAt(new Vector3(0, 1.4f, 0));
            var group = new EnemyController[12];
            var versions = new int[group.Length];
            for (int i = 0; i < group.Length; i++)
            {
                group[i] = Spawn(new Vector3(-12 + i * 2, 0, i < 2 ? 80 : 38), EnemyKind.Basic, 1);
                group[i].Health.ApplyDamage(5);
                versions[i] = group[i].Version;
            }
            var nearby = Spawn(new Vector3(4, 0, -4), EnemyKind.Basic);
            Vector3 nearbyStart = nearby.transform.position;
            var spawner = new EnemySpawner(session);
            var randomState = Random.state;
            try
            {
                Random.InitState(315);
                spawner.RelocateStragglers(.75f);
                Assert.AreEqual(0, ValidatePositions());
                spawner.RelocateStragglers(1.75f);
                Assert.AreEqual(2, ValidatePositions());
                session.Campaign.Tick(120);
                spawner.RelocateStragglers(.5f);
                Assert.AreEqual(2, ValidatePositions());
                spawner.RelocateStragglers(.25f);
                Assert.AreEqual(12, ValidatePositions());
            }
            finally { Random.state = randomState; }
            Assert.AreEqual(nearbyStart, nearby.transform.position);
            Assert.AreEqual(13, session.Enemies.Count);
            Assert.AreEqual(0, session.Kills);
            yield return null;

            int ValidatePositions()
            {
                int moved = 0;
                for (int i = 0; i < group.Length; i++)
                {
                    var enemy = group[i];
                    Assert.AreEqual(20, enemy.Health.Current);
                    Assert.AreEqual(versions[i], enemy.Version);
                    float range = Flat(enemy.transform.position - session.Player.transform.position).magnitude;
                    if (range >= 32) continue;
                    moved++;
                    Assert.That(range, Is.InRange(7.5f, 26f));
                    Vector3 view = camera.WorldToViewportPoint(enemy.AimPoint);
                    Assert.Greater(view.z, 0);
                    Assert.That(view.x, Is.InRange(0f, 1f));
                    Assert.That(view.y, Is.InRange(0f, 1f));
                    Assert.False(Physics.Linecast(camera.transform.position, enemy.AimPoint, session.Settings.solidWorld,
                        QueryTriggerInteraction.Ignore));
                    for (int j = 0; j < i; j++)
                        Assert.Greater(Flat(enemy.transform.position - group[j].transform.position).magnitude, .9f);
                }
                return moved;
            }
        }

        [UnityTest] public IEnumerator MinibossHealthBarTracksDamageAndOnlyAppearsInView()
        {
            session.FollowCamera.enabled = false;
            var camera = session.FollowCamera.GetComponent<Camera>();
            var miniboss = Spawn(new Vector3(0, 0, -5), EnemyKind.Miniboss, 1, true);
            var position = miniboss.transform.position;
            camera.transform.position = position + new Vector3(0, 5, -10);
            camera.transform.LookAt(position + Vector3.up * 4.8f);
            var hud = session.GetComponent<PrototypeHUD>();
            var query = typeof(PrototypeHUD).GetMethod("TryGetMinibossHealthBar",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.NotNull(query);

            Assert.IsTrue(TryRead(out float full));
            Assert.AreEqual(1, full);
            float maximum = miniboss.Health.Maximum;
            miniboss.Health.ApplyDamage(maximum * .6f);
            Assert.IsTrue(TryRead(out float damaged));
            Assert.That(damaged, Is.EqualTo(.4f).Within(.001f));

            var rotation = camera.transform.rotation;
            camera.transform.rotation = Quaternion.AngleAxis(180, Vector3.up) * rotation;
            Assert.IsFalse(TryRead(out _));
            camera.transform.rotation = rotation;

            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.layer = 8;
            wall.transform.position = Vector3.Lerp(camera.transform.position, miniboss.AimPoint, .5f);
            wall.transform.localScale = new Vector3(4, 8, 1);
            try
            {
                Physics.SyncTransforms();
                Assert.IsFalse(TryRead(out _));
            }
            finally { Object.Destroy(wall); }
            yield return null;
            miniboss.Health.ApplyDamage(maximum);
            Assert.IsFalse(TryRead(out _));

            bool TryRead(out float fraction)
            {
                var args = new object[] { camera, miniboss, Vector3.zero, 0f };
                bool visible = (bool)query.Invoke(hud, args);
                fraction = (float)args[3];
                return visible;
            }
        }

        [UnityTest] public IEnumerator EveryArchetypePursuesDirectlyAndTheFarEliteHasNoLeash()
        {
            foreach (EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind)))
            {
                if (kind == EnemyKind.Sniper) continue;
                var enemy = Spawn(new Vector3(4, 0, -4), kind);
                Vector3 start = enemy.transform.position;
                Vector3 toward = Flat(session.Player.transform.position - start);
                yield return new WaitForSeconds(.3f);
                Vector3 movement = Flat(enemy.transform.position - start);
                Assert.Greater(movement.magnitude, .1f, "No persigue: " + kind);
                Assert.Greater(Vector3.Dot(movement.normalized, toward.normalized), .99f, "Se desvía: " + kind);
                Assert.Less(Flat(session.Player.transform.position - enemy.transform.position).magnitude, toward.magnitude);
                session.OpenInventory(); Vector3 paused = enemy.transform.position;
                yield return null; yield return null; yield return null;
                Assert.AreEqual(paused, enemy.transform.position);
                session.CloseInventory(); session.RemoveLostEnemy(enemy);
            }
            Vector3? eliteSite = null;
            var terrain = session.World.Current.Terrain;
            var spawner = new EnemySpawner(session);
            int blockers = (int)session.Settings.obstacles | (1 << 14);
            for (int x = -20; x <= 20 && !eliteSite.HasValue; x += 4)
            {
                Vector3 feet = terrain.Ground(x, -50) + Vector3.up * .05f;
                Vector3 toward = Flat(session.Player.transform.position - feet).normalized;
                if (spawner.Fits(feet, .65f, 2) &&
                    !Physics.SphereCast(feet + Vector3.up, .65f, toward, out _, 3, blockers, QueryTriggerInteraction.Ignore))
                    eliteSite = feet;
            }
            Assert.True(eliteSite.HasValue, "La prueba necesita una zona despejada lejos del jugador.");
            var elite = Spawn(eliteSite.Value, EnemyKind.Elite);
            Vector3 far = elite.transform.position;
            Vector3 chase = Flat(session.Player.transform.position - far).normalized;
            yield return new WaitForSeconds(.35f);
            Assert.Greater(Vector3.Dot(Flat(elite.transform.position - far), chase), .1f,
                "El élite debe perseguir desde cualquier distancia.");
        }

        [UnityTest] public IEnumerator KamikazeStopsAndDamagesThePlayerAndExposedEnemiesAfterHalfASecond()
        {
            session.DebugInvulnerability();
            var kamikaze = Spawn(new Vector3(0, 0, -2.75f), EnemyKind.Kamikaze);
            var exposed = Spawn(new Vector3(1.8f, 0, -3), EnemyKind.Basic, 1, true);
            var shielded = Spawn(new Vector3(-3, 0, -3), EnemyKind.Basic, 1, true);
            var outside = Spawn(new Vector3(0, 0, -10), EnemyKind.Basic, 1, true);
            var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.layer = LayerMask.NameToLayer("Obstacle");
            cover.transform.position = new Vector3(-1.5f, 1.8f, -3);
            cover.transform.localScale = new Vector3(.4f, 4, 2);
            Physics.SyncTransforms();
            try
            {
                Assert.Greater(kamikaze.MovementSpeed, exposed.MovementSpeed * 2.5f);
                yield return WaitForKamikazeFuse(kamikaze);
                float armedAt = Time.time;
                var warning = kamikaze.GetComponentInChildren<LineRenderer>();
                Assert.True(warning.enabled);
                Vector3 center = kamikaze.transform.position;
                Assert.That(Flat(warning.GetPosition(0) - center).magnitude, Is.EqualTo(5.2f).Within(.02f));
                float playerBefore = session.PlayerHealth.Current;
                float expectedDamage = kamikaze.AttackDamage * 100 / (100 + session.Stats.Armor);
                while (Time.time < armedAt + .33f)
                {
                    Assert.True(kamikaze.gameObject.activeSelf);
                    Assert.AreEqual(center, kamikaze.transform.position);
                    Assert.AreEqual(playerBefore, session.PlayerHealth.Current);
                    Assert.AreEqual(exposed.Health.Maximum, exposed.Health.Current);
                    yield return null;
                }
                while (kamikaze.gameObject.activeSelf && Time.time < armedAt + .8f) yield return null;
                Assert.False(kamikaze.gameObject.activeSelf);
                Assert.That(Time.time - armedAt, Is.InRange(.47f, .66f));
                Assert.False(warning.enabled);
                Assert.That(session.PlayerHealth.Current, Is.EqualTo(playerBefore - expectedDamage).Within(.01f));
                Assert.False(exposed.gameObject.activeSelf);
                Assert.AreEqual(shielded.Health.Maximum, shielded.Health.Current);
                Assert.AreEqual(outside.Health.Maximum, outside.Health.Current);
                Assert.AreEqual(1, session.Kills);
            }
            finally { Object.Destroy(cover); }
        }

        [UnityTest] public IEnumerator KamikazeStillExplodesIfThePlayerLeavesItsRadius()
        {
            session.DebugInvulnerability();
            var kamikaze = Spawn(new Vector3(0, 0, -2.75f), EnemyKind.Kamikaze);
            yield return WaitForKamikazeFuse(kamikaze);
            Vector3 safe = session.World.Current.Terrain.Ground(0, -13) + Vector3.up * .05f;
            session.Player.Teleport(safe);
            Physics.SyncTransforms();
            float health = session.PlayerHealth.Current;
            yield return new WaitForSeconds(.62f);
            Assert.False(kamikaze.gameObject.activeSelf);
            Assert.AreEqual(health, session.PlayerHealth.Current);
            Assert.AreEqual(0, session.Kills);
        }

        private static IEnumerator WaitForKamikazeFuse(EnemyController enemy)
        {
            float deadline = Time.time + 1.4f;
            while (string.IsNullOrEmpty(enemy.AttackLabel) && Time.time < deadline) yield return null;
            Assert.AreEqual("Detonación inestable", enemy.AttackLabel);
        }

        [UnityTest] public IEnumerator SniperRetreatsWhenThePlayerIsClose()
        {
            var sniper = Spawn(new Vector3(4, 0, -4), EnemyKind.Sniper);
            float before = Flat(session.Player.transform.position - sniper.transform.position).magnitude;
            yield return new WaitForSeconds(.65f);
            float after = Flat(session.Player.transform.position - sniper.transform.position).magnitude;
            Assert.Greater(after, before + .3f);
            Assert.IsEmpty(sniper.AttackLabel);
        }

        [UnityTest] public IEnumerator SniperSearchesLaterallyForAClearShot()
        {
            Vector3 player = session.Player.transform.position;
            Vector3 site = FindSniperLane(player);
            Vector3 toward = Flat(player - site).normalized;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.layer = LayerMask.NameToLayer("Obstacle");
            wall.transform.SetPositionAndRotation((site + player) * .5f + Vector3.up * 2f, Quaternion.LookRotation(toward));
            wall.transform.localScale = new Vector3(2.6f, 6, .6f);
            try
            {
                var sniper = Spawn(site, EnemyKind.Sniper);
                Vector3 start = sniper.transform.position;
                yield return new WaitForSeconds(.9f);
                Vector3 side = Vector3.Cross(Vector3.up, toward);
                Assert.Greater(Mathf.Abs(Vector3.Dot(sniper.transform.position - start, side)), .35f);
            }
            finally { Object.Destroy(wall); }
        }

        [UnityTest] public IEnumerator SniperLaserCancelsBehindCoverAndRequiresAFullNewLock()
        {
            session.DebugInvulnerability();
            Vector3 player = session.Player.transform.position;
            Vector3 sniperSite = FindSniperLane(player);
            var sniper = Spawn(sniperSite, EnemyKind.Sniper);
            var laser = sniper.GetComponentInChildren<LineRenderer>();
            Assert.NotNull(laser);
            float health = session.PlayerHealth.Current;
            yield return WaitForLock(sniper);
            Assert.True(laser.enabled);
            Vector3 floorMark = laser.GetPosition(laser.positionCount - 1);
            Assert.That(floorMark.y, Is.EqualTo(session.World.Current.Terrain.Surface(floorMark.x, floorMark.z) + .075f).Within(.02f));
            Assert.That(Flat(floorMark - player).magnitude, Is.LessThan(.1f));

            yield return new WaitForSeconds(1.25f);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.layer = LayerMask.NameToLayer("Obstacle");
            wall.transform.position = (sniper.transform.position + player) * .5f + Vector3.up * 2f;
            wall.transform.localScale = new Vector3(5, 6, 5);
            try
            {
                Physics.SyncTransforms();
                yield return null;
                Assert.False(laser.enabled);
                Assert.IsEmpty(sniper.AttackLabel);
                yield return new WaitForSeconds(.85f);
                Assert.AreEqual(0, session.ActiveEnemyShots);
                Assert.AreEqual(health, session.PlayerHealth.Current);
                wall.SetActive(false);
                Physics.SyncTransforms();

                yield return WaitForLock(sniper);
                float lockedAt = Time.time;
                yield return new WaitForSeconds(1.65f);
                Assert.True(laser.enabled);
                Assert.AreEqual(0, session.ActiveEnemyShots);
                float deadline = Time.time + 1f;
                while (session.ActiveEnemyShots == 0 && Time.time < deadline) yield return null;
                Assert.AreEqual(1, session.ActiveEnemyShots);
                Assert.That(Time.time - lockedAt, Is.GreaterThanOrEqualTo(1.97f));
                Assert.False(laser.enabled);
                var shot = Object.FindAnyObjectByType<EnemyProjectile>();
                Assert.That(shot.Speed, Is.EqualTo(60f));

                deadline = Time.time + .8f;
                while (session.PlayerHealth.Current == health && Time.time < deadline) yield return null;
                Assert.That(session.PlayerHealth.Current, Is.EqualTo(health - sniper.AttackDamage * 100 / (100 + session.Stats.Armor)).Within(.01f));
                session.FireEnemy(player + Vector3.up * 4, Vector3.up, 1);
                Assert.AreSame(shot, Object.FindAnyObjectByType<EnemyProjectile>());
                Assert.That(shot.Speed, Is.EqualTo(9f));
                Assert.AreSame(session.Art.enemyShot, shot.GetComponent<MeshFilter>().sharedMesh);
            }
            finally { Object.Destroy(wall); }
        }

        private IEnumerator WaitForLock(EnemyController sniper)
        {
            float deadline = Time.time + 2.5f;
            while (string.IsNullOrEmpty(sniper.AttackLabel) && Time.time < deadline) yield return null;
            Assert.AreEqual("Fijación láser", sniper.AttackLabel);
        }

        private Vector3 FindSniperLane(Vector3 player)
        {
            var terrain = session.World.Current.Terrain;
            var spawner = new EnemySpawner(session);
            Vector3 target = player + Vector3.up;
            for (float angle = 0; angle < 360; angle += 10)
            {
                Vector3 sample = player + Quaternion.Euler(0, angle, 0) * Vector3.forward * 26;
                Vector3 point = terrain.Ground(sample.x, sample.z) + Vector3.up * .05f;
                if (!spawner.Fits(point, .42f, 3.1f)) continue;
                Vector3 facing = Flat(target - point).normalized;
                Vector3 cannon = point + Vector3.up * 1.98f + Vector3.Cross(Vector3.up, facing) * .53f + facing * .08f;
                Vector3 line = target - cannon;
                if (!Physics.SphereCast(cannon, .18f, line.normalized, out _, line.magnitude, session.Settings.solidWorld, QueryTriggerInteraction.Ignore))
                    return point;
            }
            Assert.Fail("La fase debe tener un pasillo despejado para la prueba.");
            return Vector3.zero;
        }

        [UnityTest] public IEnumerator WallBlocksDirectChaseWithoutChoosingADetourAndTheEnemyRetargets()
        {
            var enemy = Spawn(new Vector3(0, 0, 13), EnemyKind.Basic);
            yield return new WaitForSeconds(1.8f);
            Assert.Less(Mathf.Abs(enemy.transform.position.x), .05f, "Debe avanzar hacia el jugador sin buscar un lateral de la pared.");
            Assert.Greater(enemy.transform.position.z, 9.5f, "Debe respetar la colisión de la pared.");
            Assert.Less(enemy.transform.position.z, 11, "Debe acercarse a la pared, no quedarse en su origen.");
            Vector3 blocked = enemy.transform.position;
            yield return new WaitForSeconds(.25f);
            Assert.Less(Flat(enemy.transform.position - blocked).magnitude, .03f);
            Assert.Less(enemy.GetComponent<RobotLocomotion>().MovementWeight, .02f);
            session.Player.Teleport(session.World.Current.Terrain.Ground(6, 13) + Vector3.up * .05f);
            Vector3 start = enemy.transform.position;
            Vector3 toward = Flat(session.Player.transform.position - start);
            yield return new WaitForSeconds(.3f);
            Vector3 moved = Flat(enemy.transform.position - start);
            Assert.Greater(moved.magnitude, .1f);
            Assert.Greater(Vector3.Dot(moved.normalized, toward.normalized), .99f, "Debe corregir la dirección al moverse el jugador.");
        }
    }
}
