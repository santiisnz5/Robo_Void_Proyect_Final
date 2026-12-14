using System.Collections;
using NUnit.Framework;
using RobotSurvivor.Prototype;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobotSurvivor.Tests
{
    public sealed class BossTankTests
    {
        private GameSession session;

        [UnityTest] public IEnumerator FinalTankHealthBarDamageDeathAndPoolReuseStayConsistent()
        {
            yield return SceneManager.LoadSceneAsync("02_VoxelRoguelike");
            session = Object.FindAnyObjectByType<GameSession>();
            float deadline = Time.realtimeSinceStartup + 60;
            while (!session.Ready && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.True(session.Ready, session.LoadingError);
            var hud = session.GetComponent<PrototypeHUD>();
            Assert.False(hud.BossHealthVisible);
            session.StartNewRun(true); session.DebugInvulnerability(); session.Weapon.enabled = false;
            (float Health, float Damage, float Speed)[] guardianStats =
            {
                (35900, 27.60f, 1.80f), (45000, 30.91f, 1.94f),
                (55000, 34.22f, 2.09f), (110000, 37.54f, 2.23f)
            };
            for (int phase = 0; phase < 3; phase++)
            {
                VerifyRegularStats(phase);
                session.DebugTeleportPortal();
                Physics.SyncTransforms();
                Assert.True(session.TrySummonGuardian());
                VerifyGuardianStats(session.Boss, guardianStats[phase]);
                if (phase > 0) yield return VerifySectorAttacks(phase);
                session.DebugTeleportPortal();
                Physics.SyncTransforms();
                session.DebugDefeatBoss();
                Assert.True(session.TryEnterPortal());
                while (session.State == RunState.Transitioning) yield return null;
                session.Weapon.enabled = false;
                Assert.AreEqual(phase == 2,hud.BossHealthVisible);
            }
            deadline = Time.realtimeSinceStartup + 8;
            while (session.Boss == null && Time.realtimeSinceStartup < deadline) yield return null;
            var boss = session.Boss;
            Assert.NotNull(boss, "El tanque debe poder aparecer en una ubicación despejada de la fase final.");
            VerifyGuardianStats(boss, guardianStats[3]);
            Assert.False(session.Campaign.PortalReady);
            Assert.True(boss.GetComponent<EnemyVisual>().IsTank);
            Assert.False(boss.transform.Find("Robot enemigo").gameObject.activeSelf);
            Assert.Greater(boss.transform.localScale.x, session.Player.transform.localScale.x * 2);
            var bounds = new Bounds(boss.transform.position, Vector3.zero);
            foreach (var renderer in boss.GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(renderer.bounds);
            Assert.Greater(bounds.size.x, 5); Assert.Greater(bounds.size.y, 4);
            Assert.Greater(boss.GetComponent<CharacterController>().radius * boss.transform.localScale.x, 2.5f);
            Assert.True(hud.BossHealthVisible); Assert.AreEqual(1, hud.BossHealthFraction);
            Assert.That(hud.BossHealthText, Does.Contain("100%"));
            float protectedHealth = boss.Health.Current;
            session.DamageEnemy(boss,1000000); boss.Health.ApplyDamage(1000000);
            Assert.AreEqual(protectedHealth,boss.Health.Current);
            Assert.AreEqual(1, session.Enemies.Count);
            Assert.AreSame(boss, session.Enemies[0]);
            Vector3 spawn = session.World.Current.Spawn;
            session.Player.Teleport(spawn); boss.Recover(spawn + Vector3.forward * 3.2f);
            session.DebugInvulnerability();
            float playerHealth = session.PlayerHealth.Current;
            float contactDeadline = Time.time + 1.6f;
            while (session.PlayerHealth.Current == playerHealth && Time.time < contactDeadline) yield return null;
            Assert.Less(session.PlayerHealth.Current, playerHealth, "El blindaje ampliado debe poder dañar por contacto antes de disparar los cañones.");
            session.DebugInvulnerability();
            FinalArenaTests.DisablePillars(session);
            float before = boss.Health.Current;
            session.DamageEnemy(boss, before * .25f);
            Assert.Less(boss.Health.Current, before);
            Assert.That(hud.BossHealthFraction, Is.EqualTo(boss.Health.Current / boss.Health.Maximum).Within(.00001f));
            Assert.That(hud.BossHealthText, Does.Contain(Mathf.CeilToInt(boss.Health.Current).ToString("N0")));
            Assert.That(hud.BossHealthText, Does.Contain(Mathf.CeilToInt(boss.Health.Maximum).ToString("N0")));
            session.OpenInventory(); float paused = boss.Health.Current;
            yield return null; yield return null;
            Assert.AreEqual(paused, boss.Health.Current); Assert.True(hud.BossHealthVisible);
            session.CloseInventory();
            session.DamageEnemy(boss, boss.Health.Maximum * 10);
            Assert.Null(session.Boss); Assert.False(hud.BossHealthVisible);
            Assert.True(session.Campaign.BossDefeated); Assert.True(session.Campaign.PortalReady);
            var recycled = session.RentEnemy(); Assert.AreSame(boss, recycled);
            recycled.Initialize(session, session.World.Current.Spawn + Vector3.right * 8, true, 1, EnemyKind.Basic);
            Assert.False(recycled.GetComponent<EnemyVisual>().IsTank);
            Assert.True(recycled.transform.Find("Robot enemigo").gameObject.activeSelf);
            Assert.AreEqual(9, recycled.GetComponentsInChildren<MeshRenderer>().Length);
            Assert.That(recycled.GetComponent<CharacterController>().radius, Is.EqualTo(.45f).Within(.001f));
            Assert.That(recycled.GetComponent<CharacterController>().height, Is.EqualTo(2).Within(.001f));
            session.RemoveLostEnemy(recycled);
            session.BeginRun(true);
            Assert.False(hud.BossHealthVisible); Assert.AreEqual("", hud.BossHealthText);
            Assert.AreEqual(0, session.Campaign.StageIndex);
        }

        private static void VerifyGuardianStats(EnemyController guardian, (float Health, float Damage, float Speed) stats)
        {
            Assert.AreEqual(stats.Health, guardian.Health.Maximum, .01f);
            Assert.AreEqual(stats.Damage, guardian.AttackDamage, .001f);
            Assert.AreEqual(stats.Speed, guardian.MovementSpeed, .001f);
        }

        private void VerifyRegularStats(int phase)
        {
            EnemyKind[] kinds =
            {
                EnemyKind.Basic, EnemyKind.Runner, EnemyKind.Tank, EnemyKind.Gunner,
                EnemyKind.Elite, EnemyKind.Swarm, EnemyKind.Sniper, EnemyKind.Kamikaze
            };
            (float Health, float Damage, float Speed)[,] expected =
            {
                { (25, 12, 2.5f), (17, 12, 4), (105, 18, 1.5f), (35, 12, 1.8f),
                    (140, 12, 2.5f), (25, 12, 4.88f), (15, 20, 2.63f), (25, 25, 6.38f) },
                { (36, 13.44f, 2.7f), (31, 13.44f, 4.32f), (152.25f, 20.16f, 1.62f), (63, 13.44f, 1.94f),
                    (300, 13.44f, 2.7f), (50, 13.44f, 5.27f), (30, 22.4f, 2.84f), (45, 28, 6.89f) },
                { (47.5f, 14.88f, 2.9f), (45, 14.88f, 4.64f), (199.5f, 22.32f, 1.74f), (85, 14.88f, 2.09f),
                    (450, 14.88f, 2.9f), (75, 14.88f, 5.66f), (45, 24.8f, 3.05f), (60, 31, 7.4f) }
            };
            var spawner = new EnemySpawner(session);
            for (int i = 0; i < kinds.Length; i++)
            {
                var enemy = spawner.SpawnAt(session.World.Current.Spawn + Vector3.right * 8, false, kinds[i]);
                Assert.NotNull(enemy);
                var stats = expected[phase, i];
                string label = $"Fase {phase + 1}, {kinds[i]}";
                Assert.AreEqual(stats.Health, enemy.Health.Maximum, .001f, label);
                Assert.AreEqual(stats.Damage, enemy.AttackDamage, .001f, label);
                Assert.AreEqual(stats.Speed, enemy.MovementSpeed, .001f, label);
                session.RemoveLostEnemy(enemy);
            }
        }

        private IEnumerator VerifySectorAttacks(int stage)
        {
            var boss = session.Boss;
            for (int i = session.Enemies.Count - 1; i >= 0; i--)
                if (session.Enemies[i] != boss) session.RemoveLostEnemy(session.Enemies[i]);
            var world = session.World.Current;
            Vector3 spawn = world.Spawn;
            session.Player.Teleport(spawn);
            boss.Recover(world.Terrain.Ground(spawn.x, spawn.z + 8) + Vector3.up * .05f);
            Physics.SyncTransforms();
            if (stage == 1)
            {
                yield return WaitForAttack("Disparo marcado");
                float deadline = Time.time + 2;
                while (session.ActiveEnemyShots == 0 && Time.time < deadline) yield return null;
                Assert.Greater(session.ActiveEnemyShots, 0);
                yield return WaitForAttack("Preparando abanico");
            }
            else
            {
                yield return WaitForAttack("Preparando embestida");
                yield return WaitForAttack("Blindaje expuesto");
                Assert.AreEqual(0, boss.Armor);
                yield return WaitForAttack("Preparando ráfaga");
                Assert.AreEqual(20, boss.Armor);
                yield return WaitForAttack("Ráfaga corta");
            }

            IEnumerator WaitForAttack(string label)
            {
                float deadline = Time.time + 8;
                while (boss.AttackLabel != label && Time.time < deadline) yield return null;
                Assert.AreEqual(label, boss.AttackLabel);
            }
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (session != null && session.Ready) session.ReturnToMenu();
            Time.timeScale = 1;
            yield return null;
        }
    }
}
