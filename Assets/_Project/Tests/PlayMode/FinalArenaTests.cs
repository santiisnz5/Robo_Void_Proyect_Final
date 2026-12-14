using System.Collections;
using NUnit.Framework;
using RobotSurvivor.Prototype;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobotSurvivor.Tests
{
    public sealed class FinalArenaTests
    {
        private GameSession session;
        public static void DisablePillars(GameSession game)
        {
            foreach (var pillar in game.World.Current.Final.Pillars)
                pillar.Tick(pillar.transform.position + Vector3.right * 4, ShieldPillar.ChannelSeconds);
            game.World.Tick(game);
        }

        [UnityTest] public IEnumerator FinalArenaRequiresClimbingAndFourContinuousChannelsBeforeVictory()
        {
            yield return SceneManager.LoadSceneAsync("02_VoxelRoguelike");
            session = Object.FindAnyObjectByType<GameSession>(); float deadline = Time.realtimeSinceStartup + 60;
            while (!session.Ready && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.True(session.Ready,session.LoadingError);
            session.BeginRun(true); session.DebugInvulnerability(); session.Weapon.enabled = false;
            for (int phase = 0; phase < 3; phase++)
            {
                session.DebugTimer(); session.Campaign.MarkBossSpawned(); session.Campaign.MarkBossDefeated(); session.DebugTeleportPortal(); Assert.True(session.TryEnterPortal());
                while (session.State == RunState.Transitioning) yield return null;
                session.Weapon.enabled = false;
            }
            Assert.NotNull(session.Boss); Assert.Less(session.Campaign.StageSeconds,2);
            var arena = session.World.Current; var final = arena.Final; var boss = session.Boss;
            Assert.NotNull(final); Assert.True(session.BossShielded); Assert.True(boss.Health.Invulnerable);
            Assert.AreEqual(1, session.Enemies.Count);
            Assert.IsEmpty(arena.Beacons);
            Assert.IsNull(session.Objectives);
            boss.enabled = false;
            Assert.AreEqual(120, arena.Terrain.Width);
            Assert.AreEqual(120, arena.Terrain.Radar.width);
            Assert.AreEqual(60, arena.Exploration.Fog.width);
            Assert.Greater(arena.Terrain.Height(48, -4), 4);
            Assert.False(arena.Exploration.Reveal(new Vector3(61, 0, 0)));
            float health = boss.Health.Current;
            session.DamageEnemy(boss,1000000); Assert.AreEqual(0,boss.Health.ApplyDamage(1000000));
            Assert.AreEqual(health,boss.Health.Current); Assert.False(session.Campaign.PortalReady);
            var first = final.Pillars[0];
            var orbit = first.transform.Find("Órbita de proximidad");
            Assert.False(orbit.gameObject.activeSelf);
            var quadrants = new System.Collections.Generic.HashSet<int>();
            foreach (var pillar in final.Pillars)
            {
                Vector3 summit = pillar.transform.position;
                Assert.Greater(summit.y, 6);
                Assert.AreEqual(arena.Terrain.Height(summit.x,summit.z),summit.y);
                Assert.True(quadrants.Add(ArenaLayout.Quadrant(summit)));
                Assert.False(pillar.Contains(new Vector3(summit.x + 4, 0, summit.z)));
                Assert.True(pillar.Contains(summit + Vector3.right * 10));
                Assert.False(pillar.Contains(summit + Vector3.right * 12));
                Assert.True(arena.Navigation.Reachable(pillar.transform.position + Vector3.right * 4));
            }
            WalkToSummit(first);
            yield return new WaitForSeconds(.4f);
            Assert.Greater(first.Progress,0); Assert.Less(first.Progress,20);
            Assert.True(orbit.gameObject.activeSelf);
            Vector3 offset = orbit.GetChild(0).position - first.transform.position;
            Assert.AreEqual(11f, new Vector2(offset.x, offset.z).magnitude, .01f);
            Assert.False(session.TryOpenRewardPillar(first.Reward));
            session.OpenInventory(); float paused = first.Progress;
            yield return new WaitForSecondsRealtime(.2f); Assert.AreEqual(paused,first.Progress);
            session.CloseInventory();
            session.Player.Teleport(first.transform.position + Vector3.right * 12);
            yield return null; yield return null; Assert.AreEqual(0,first.Progress);
            Assert.False(orbit.gameObject.activeSelf);
            Time.timeScale = 20;
            for (int i = 0; i < final.Pillars.Length; i++)
            {
                var pillar = final.Pillars[i]; session.Player.Teleport(pillar.transform.position + Vector3.right * 4);
                deadline = Time.realtimeSinceStartup + 12;
                while (!pillar.Disabled && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.True(pillar.Disabled,"El pilar debe desactivarse a los 20 segundos dentro del radio.");
                Assert.AreEqual(i+1,final.DisabledCount);
                if (i < 3) { Assert.True(boss.Health.Invulnerable); session.DamageEnemy(boss,1000000); Assert.AreEqual(health,boss.Health.Current); }
                if (i == 0)
                {
                    Assert.True(session.TryOpenRewardPillar(pillar.Reward));
                    Assert.AreEqual(3, session.PillarOffers.Count);
                    Assert.True(session.ChoosePillarReward(1));
                    Assert.True(pillar.Reward.Used);
                    Assert.True(session.BossShielded);
                    Time.timeScale = 20;
                }
            }
            Time.timeScale = 1; yield return null;
            Assert.False(session.BossShielded); Assert.False(boss.Health.Invulnerable);
            Assert.Less(session.Campaign.StageSeconds,session.Campaign.Duration);
            session.Campaign.Tick(600);
            session.DebugStress();
            yield return new WaitForSeconds(.6f);
            Assert.AreEqual(1, session.Enemies.Count);
            Assert.AreSame(boss, session.Enemies[0]);
            session.DamageEnemy(boss,1000000); Assert.True(session.Campaign.PortalReady); Assert.Null(session.Boss);
            yield return null;
            Assert.IsEmpty(session.Enemies);
            session.DebugTeleportPortal();
            Assert.True(session.TryEnterPortal());
            Assert.AreEqual(RunState.Transitioning, session.State);
            deadline = Time.realtimeSinceStartup + 5;
            while ((session.State == RunState.Transitioning || session.PortalFadeOpacity > 0) &&
                Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(RunState.Victory, session.State);
            Assert.AreEqual(0, session.PortalFadeOpacity);
            var positions = (Vector3[])arena.Layout.ShieldPillars.Clone();
            session.BeginRun(true); session.World.Activate(3,false);
            Assert.True(final.ShieldActive); Assert.AreEqual(0,final.DisabledCount);
            Assert.False(first.Reward.Used);
            Assert.False(first.Reward.Ready);
            bool changed = false;
            for (int i = 0; i < 4; i++) if ((positions[i]-arena.Layout.ShieldPillars[i]).sqrMagnitude > 1) changed = true;
            Assert.True(changed,"Los pilares deben recolocarse al comenzar otro intento.");
        }

        private void WalkToSummit(ShieldPillar pillar)
        {
            var player = session.Player;
            var controller = player.GetComponent<CharacterController>();
            Vector3 summit = pillar.transform.position;
            var terrain = session.World.Current.Terrain;
            float inward = summit.z > 0 ? -1 : 1;
            Vector3 approach = default;
            bool clear = false;
            Physics.SyncTransforms();
            foreach (float offset in new[] { 4f, -4f, 5.5f, -5.5f })
            {
                approach = terrain.Ground(summit.x + offset, summit.z + inward * 24);
                clear = true;
                for (int distance = 24; distance >= 4; distance--)
                {
                    Vector3 feet = terrain.Ground(approach.x, summit.z + inward * distance);
                    if (!Physics.CheckCapsule(feet + Vector3.up * .5f, feet + Vector3.up * 1.5f, .48f,
                        (1 << 8) | (1 << 10) | (1 << 14), QueryTriggerInteraction.Ignore)) continue;
                    clear = false;
                    break;
                }
                if (clear) break;
            }
            Assert.True(clear, "Debe haber un paso despejado por la ladera interior.");
            player.Teleport(approach + Vector3.up * .05f);
            Assert.False(pillar.Contains(player.transform.position));
            Vector3 stride = Vector3.back * (inward * .1f) + Vector3.down * .04f;
            for (int step = 0; step < 250 && !pillar.Contains(player.transform.position); step++)
                controller.Move(stride);
            Assert.True(pillar.Contains(player.transform.position),
                $"Debe poder subir caminando. Inicio {approach}, llegada {player.transform.position}, cima {summit}.");
            Assert.Greater(player.transform.position.y - approach.y, 4);
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (session != null && session.Ready) session.ReturnToMenu();
            yield return null;
        }
    }
}
