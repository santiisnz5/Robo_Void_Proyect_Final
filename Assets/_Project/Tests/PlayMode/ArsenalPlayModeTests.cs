using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using RobotSurvivor.Prototype;
namespace RobotSurvivor.Tests
{
    public sealed class ArsenalPlayModeTests
    {
        private GameSession session;
        [UnitySetUp] public IEnumerator Load()
        {
            Time.timeScale = 1; yield return SceneManager.LoadSceneAsync("02_VoxelRoguelike");
            session = Object.FindAnyObjectByType<GameSession>(); float end = Time.realtimeSinceStartup+60;
            while (!session.Ready && Time.realtimeSinceStartup < end) yield return null;
            Assert.True(session.Ready,session.LoadingError);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        { if (session != null && session.Ready) session.ReturnToMenu(); Time.timeScale = 1; yield return null; }
        private void Prepare(WeaponId id, bool sightTest = true)
        {
            if (sightTest) session.BeginRun(true); else session.StartNewRun(true);
            session.Weapon.enabled = false; session.DebugInvulnerability();
            for (int i = session.Enemies.Count-1; i >= 0; i--) session.RemoveLostEnemy(session.Enemies[i]);
            if (session.Stats.WeaponLevel(id) == 0) Assert.True(session.Stats.Apply(new UpgradeChoice(UpgradeCategory.Weapon,(int)id)));
            session.Weapon.SyncMounts();
        }
        private EnemyController Enemy(Vector3 at, EnemyKind kind = EnemyKind.Basic)
        { var enemy = session.RentEnemy(); Assert.NotNull(enemy); enemy.Initialize(session,at,true,100,kind); Physics.SyncTransforms(); return enemy; }

        [UnityTest] public IEnumerator GreenItemsAffectArmoredTargetsAndEnemyProjectileHits()
        {
            Prepare(WeaponId.NutGun);
            session.DebugInvulnerability();
            var catalog = session.Catalog;
            int penetrator = System.Array.FindIndex(catalog.items, item => item.effect == ItemEffect.ArmorPenetration);
            int protection = System.Array.FindIndex(catalog.items, item => item.effect == ItemEffect.ProjectileProtection);
            Assert.GreaterOrEqual(penetrator, 0);
            Assert.GreaterOrEqual(protection, 0);
            session.Stats.AddItem(penetrator); session.Stats.AddItem(penetrator);
            session.Stats.AddItem(protection); session.Stats.AddItem(protection);

            var tank = Enemy(new Vector3(-5, .05f, 0), EnemyKind.Tank);
            float health = tank.Health.Current;
            session.DamageEnemy(tank, 100, .5f);
            Assert.That(health - tank.Health.Current, Is.EqualTo(10000 / (100 + tank.Armor * .5f * .88f)).Within(.01f));

            float playerHealth = session.PlayerHealth.Current;
            Vector3 center = session.Player.transform.position + Vector3.up;
            session.FireEnemy(center + Vector3.forward * 3, Vector3.back, 30);
            float deadline = Time.realtimeSinceStartup + 3;
            while (session.PlayerHealth.Current >= playerHealth && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(playerHealth - session.PlayerHealth.Current, Is.EqualTo(30f / 1.12f).Within(.01f));
        }

        [UnityTest] public IEnumerator WeaponAudioPlaysOncePerVolleyAndUsesIndependentImpactSound()
        {
            Prepare(WeaponId.NutGun);
            session.DebugAddProjectiles();
            session.DebugAddProjectiles();
            var weapon = session.Weapon.Runtime(WeaponId.NutGun);
            var audio = session.GetComponent<GameAudio>();
            var sources = audio.GetComponents<AudioSource>();
            weapon.Tick(.1f);
            Assert.Zero(CountPlaying("Arma · NutGun"));
            var target = Enemy(new Vector3(0, .05f, 5));
            weapon.Tick(.1f);
            Assert.Greater(session.ActiveShots, 1);
            Assert.AreEqual(1, CountPlaying("Arma · NutGun"));
            session.ShowWeaponImpact(WeaponId.NutGun, target.AimPoint);
            session.ShowWeaponImpact(WeaponId.NutGun, target.AimPoint);
            Assert.AreEqual(1, CountPlaying("Impacto · Metal"));
            session.OpenInventory();
            Assert.Zero(CountPlaying("Arma · NutGun"));
            Assert.Zero(CountPlaying("Impacto · Metal"));
            session.CloseInventory();
            yield return null;

            int CountPlaying(string clip) => System.Array.FindAll(sources,
                source => source.isPlaying && source.clip != null && source.clip.name == clip).Length;
        }

        [UnityTest] public IEnumerator EveryWeaponDealsDamageAndStopsWhileInventoryIsOpen()
        {
            foreach (WeaponId id in System.Enum.GetValues(typeof(WeaponId)))
            {
                Prepare(id);
                Vector3 point = id == WeaponId.OrbitalSaw ? new Vector3(session.Stats.WeaponRange(id),.05f,0) : new Vector3(0,.05f,5);
                var enemy = Enemy(point); float before = enemy.Health.Current; var weapon = session.Weapon.Runtime(id);
                float deadline = Time.time+4;
                while (enemy.Health.Current >= before && Time.time < deadline) { weapon.Tick(Time.deltaTime); yield return null; }
                Assert.Less(enemy.Health.Current,before,"No causó daño: "+id);
                session.OpenInventory(); before = enemy.Health.Current;
                for (int i = 0; i < 4; i++) { weapon.Tick(.1f); yield return null; }
                Assert.AreEqual(before,enemy.Health.Current,"Atacó en pausa: "+id);
                session.CloseInventory();
            }
        }

        [UnityTest] public IEnumerator NewCrowdWeaponsSlowAndDamageOnlyEnemiesTheyCanReach()
        {
            Prepare(WeaponId.InductionNet);
            var lead = Enemy(new Vector3(0, .05f, 4));
            var neighbor = Enemy(new Vector3(1.5f, .05f, 4.1f));
            var covered = Enemy(new Vector3(-1.6f, .05f, 4.1f));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.layer = 8;
            wall.transform.position = new Vector3(-.8f, 1.2f, 3);
            wall.transform.localScale = new Vector3(.2f, 3, 3.4f);
            try
            {
                Physics.SyncTransforms();
                session.Weapon.Runtime(WeaponId.InductionNet).Tick(.01f);
                Assert.Less(lead.Health.Current, lead.Health.Maximum);
                Assert.Less(neighbor.Health.Current, neighbor.Health.Maximum);
                Assert.That(neighbor.SlowMultiplier, Is.EqualTo(.6f).Within(.001f));
                Assert.AreEqual(covered.Health.Maximum, covered.Health.Current);
            }
            finally { Object.Destroy(wall); }
            yield return null;

            Prepare(WeaponId.SlagCannon);
            lead = Enemy(new Vector3(0, .05f, 4));
            neighbor = Enemy(new Vector3(1.5f, .05f, 4.1f));
            session.Weapon.Runtime(WeaponId.SlagCannon).Tick(.01f);
            float deadline = Time.realtimeSinceStartup + 3;
            while (lead.Health.Current == lead.Health.Maximum && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.Less(lead.Health.Current, lead.Health.Maximum);
            Assert.Less(neighbor.Health.Current, neighbor.Health.Maximum);

            Prepare(WeaponId.IsotopeEmitter);
            var emitter = session.Weapon.Runtime(WeaponId.IsotopeEmitter);
            int initialLimit = emitter.Count * 3;
            for (int i = 0; i < initialLimit; i++)
                Enemy(new Vector3((i % 3 - 1) * .7f, .05f, 3 + i / 3 * .4f));
            var last = Enemy(new Vector3(0, .05f, 5));
            emitter.Tick(.01f);
            Assert.AreEqual(initialLimit, emitter.SelectedTargets);
            Assert.AreEqual(last.Health.Maximum, last.Health.Current);
            Assert.True(session.Stats.Apply(new UpgradeChoice(UpgradeCategory.Strength, (int)StrengthId.Projectiles)));
            emitter.Tick(2);
            Assert.AreEqual(initialLimit + 1, emitter.SelectedTargets);
            Assert.Less(last.Health.Current, last.Health.Maximum);
        }

        [UnityTest] public IEnumerator TurretRotatesWithoutMovingTheLineOfSightSocket()
        {
            Prepare(WeaponId.PlasmaRadiator);
            var mounts = session.Player.GetComponent<RobotMounts>(); Vector3 muzzle = session.Weapon.FirePoint(WeaponId.PlasmaRadiator);
            Vector3 target = new Vector3(-6,1,-6);
            session.Weapon.AimVisual(WeaponId.PlasmaRadiator,target,1);
            Assert.AreEqual(muzzle,session.Weapon.FirePoint(WeaponId.PlasmaRadiator));
            Assert.Less(Vector3.Dot(mounts.ModuleForward(WeaponId.PlasmaRadiator),Vector3.forward),0);
            yield return null;
        }
        [UnityTest] public IEnumerator TargetSelectionSkipsCoveredClosestEnemyAndIgnoresCameraHeading()
        {
            Prepare(WeaponId.NutGun);
            var hidden = Enemy(new Vector3(0,.05f,4)); var visible = Enemy(new Vector3(-6,.05f,0));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = 8;
            wall.transform.position = new Vector3(0,1.5f,2); wall.transform.localScale = new Vector3(2,3,.4f);
            try
            {
                Physics.SyncTransforms(); var targets = new EnemyController[8];
                int count = session.Targets.Select(session.Weapon.Muzzle,20,targets,8);
                Assert.AreEqual(1,count); Assert.AreSame(visible,targets[0]); Assert.False(session.Weapon.CanTarget(hidden));
                session.FollowCamera.enabled = false; session.FollowCamera.transform.rotation = Quaternion.Euler(0,90,0);
                Assert.True(session.Weapon.CanTarget(visible));
            }
            finally { Object.Destroy(wall); }
            yield return null;
        }
        [UnityTest] public IEnumerator MultishotDistributesCyclicallyAndPiercingStopsAtCover()
        {
            Prepare(WeaponId.NutGun);
            session.Stats.Apply(new UpgradeChoice(UpgradeCategory.Strength,(int)StrengthId.Projectiles));
            var left = Enemy(new Vector3(-5,.05f,0)); var right = Enemy(new Vector3(5,.05f,0));
            float before = left.Health.Current;
            session.Weapon.Runtime(WeaponId.NutGun).Tick(.01f);
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(before-session.Stats.WeaponDamage(WeaponId.NutGun)*2,left.Health.Current,.01f);
            Assert.AreEqual(before-session.Stats.WeaponDamage(WeaponId.NutGun)*2,right.Health.Current,.01f);
            Prepare(WeaponId.PneumaticNailer);
            var first = Enemy(new Vector3(0,.05f,3)); var second = Enemy(new Vector3(0,.05f,6)); var blocked = Enemy(new Vector3(0,.05f,11));
            before = first.Health.Current;
            session.FireWeapon(WeaponId.PneumaticNailer,new Vector3(0,1,0),Vector3.forward,50,first,ProjectileKind.Piercing);
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(before-50,first.Health.Current,.01f); Assert.AreEqual(before-50,second.Health.Current,.01f);
            Assert.AreEqual(before,blocked.Health.Current);
        }
        [UnityTest] public IEnumerator DiscReflectsFromWallAndConsumesABounce()
        {
            Prepare(WeaponId.RicochetDisc);
            session.FireWeapon(WeaponId.RicochetDisc,new Vector3(0,1,7),Vector3.forward,20,null,ProjectileKind.Ricochet);
            yield return new WaitForSeconds(.2f);
            var shots = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
            Assert.AreEqual(1,shots.Length); Assert.Less(shots[0].Direction.z,0); Assert.AreEqual(2,shots[0].BouncesRemaining);
        }
        [UnityTest] public IEnumerator ProjectilesHitShouldersAndRotorHousingsOutsideMovementCapsules()
        {
            Prepare(WeaponId.NutGun);
            var soldier = Enemy(new Vector3(-2, .05f, 4));
            var drone = Enemy(new Vector3(2, .05f, 4), EnemyKind.Gunner);
            float soldierHealth = soldier.Health.Current, droneHealth = drone.Health.Current;
            session.FireWeapon(WeaponId.NutGun, new Vector3(-1.34f, 1.5f, 0), Vector3.forward, 10, null, ProjectileKind.Kinetic);
            session.FireWeapon(WeaponId.NutGun, new Vector3(3, 1.27f, 0), Vector3.forward, 10, null, ProjectileKind.Kinetic);
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(soldierHealth - 10, soldier.Health.Current, .01f);
            Assert.AreEqual(droneHealth - 10, drone.Health.Current, .01f);
        }

        [UnityTest] public IEnumerator ShotsStartingInsideAnEnemyHitAndPiercingOnlyCountsOneHit()
        {
            Prepare(WeaponId.PneumaticNailer);
            var close = Enemy(new Vector3(.8f, .05f, 4));
            var behind = Enemy(new Vector3(0, .05f, 6));
            float initial = close.Health.Current;
            // Move the enemy after the last physics sync and fire inside the two overlapping hitboxes.
            close.transform.position -= Vector3.right * .8f;
            session.FireWeapon(WeaponId.PneumaticNailer, new Vector3(0, .98f, 4), Vector3.forward, 10, null, ProjectileKind.Piercing);
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(initial - 10, close.Health.Current, .01f);
            Assert.AreEqual(initial - 10, behind.Health.Current, .01f);
        }

        [UnityTest] public IEnumerator AcidSlowsAndPooledEnemiesClearStatus()
        {
            Prepare(WeaponId.AcidMortar);
            var enemy = Enemy(new Vector3(0,.05f,4)); float before = enemy.Health.Current;
            session.Deploy(WeaponId.AcidMortar,new Vector3(0,.05f,4),Vector3.zero,5,WeaponActorMode.AcidPuddle);
            yield return null; yield return null;
            Assert.AreEqual(.7f,enemy.SlowMultiplier,.001f); Assert.Less(enemy.Health.Current,before);
            session.RemoveLostEnemy(enemy); var reused = session.RentEnemy(); Assert.AreSame(enemy,reused);
            reused.Initialize(session,new Vector3(-5,.05f,-5),true,100);
            Assert.AreEqual(1,reused.SlowMultiplier);
        }
        [UnityTest] public IEnumerator BioCorePulsesThroughOpenSpaceAndConvertsAbsorptionRatherThanHealthLoss()
        {
            session.StartNewRun(true, RobotChassisId.BioCore);
            Prepare(WeaponId.NutGun);
            session.DebugInvulnerability();
            Assert.AreEqual(35, session.Stats.Armor);
            float health = session.PlayerHealth.Current;
            session.ReceiveDamage(10);
            Assert.That(health - session.PlayerHealth.Current, Is.EqualTo(10f * 100 / 135).Within(.001f));
            Assert.AreEqual(0, session.Progression.Experience, "La fracción se conserva hasta completar un punto.");
            yield return new WaitForSeconds(.5f);
            session.ReceiveDamage(10);
            Assert.AreEqual(1, session.Progression.Experience);
            Assert.AreEqual(1, session.Stats.AbsorbedExperienceTotal);
            session.ReceiveDamage(10);
            Assert.AreEqual(1, session.Progression.Experience, "Un golpe ignorado no da EXP.");

            var nearby = Enemy(new Vector3(0, .05f, 3));
            var outside = Enemy(new Vector3(0, .05f, 8));
            var covered = Enemy(new Vector3(-3, .05f, 0));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.layer = 8;
            wall.transform.position = new Vector3(-1.5f, 1.5f, 0);
            wall.transform.localScale = new Vector3(.4f, 3, 2);
            Physics.SyncTransforms();
            try
            {
                session.OpenInventory();
                float remaining = session.RadioactivePulseRemaining;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.AreEqual(remaining, session.RadioactivePulseRemaining);
                session.CloseInventory();
                float deadline = Time.time + 7;
                while (nearby.SlowMultiplier > .99f && Time.time < deadline) yield return null;
                Assert.AreEqual(.35f, nearby.SlowMultiplier, .001f);
                Assert.AreEqual(1, covered.SlowMultiplier);
                Assert.AreEqual(1, outside.SlowMultiplier);
                nearby.Slow(.3f, 4);
                yield return new WaitForSeconds(2.6f);
                Assert.AreEqual(.7f, nearby.SlowMultiplier, .001f, "La ralentización del pulso expira aparte de la de ácido.");
            }
            finally { Object.Destroy(wall); }
            session.StartNewRun(true, RobotChassisId.Centinela);
            Assert.AreEqual(0, session.Stats.Armor);
            Assert.AreEqual(0, session.RadioactivePulseRemaining);
        }

        [UnityTest] public IEnumerator AzelCriticalHitsAndDefeatsGrantOneProjectileBlockAndABriefSprint()
        {
            session.StartNewRun(true, RobotChassisId.Azel);
            Prepare(WeaponId.NutGun);
            session.DebugInvulnerability();
            var enemy = Enemy(new Vector3(0, .05f, 5));
            float move = session.Stats.MoveSpeed;
            Assert.AreEqual(.2f, session.Stats.CriticalChance, .001f);
            var state = Random.state;
            int criticals = 0;
            try
            {
                Random.InitState(4210);
                for (int i = 0; i < 30; i++)
                {
                    float before = enemy.Health.Current;
                    session.DamageEnemy(enemy, 1);
                    if (before - enemy.Health.Current > 1.5f) criticals++;
                }
            }
            finally { Random.state = state; }
            Assert.That(criticals, Is.InRange(1, 29));
            Assert.IsFalse(session.Stats.CobaltGuardReady);
            session.DamageEnemy(enemy, 99999);
            session.DamageEnemy(Enemy(new Vector3(0, .05f, 5)), 99999);
            Assert.IsTrue(session.Stats.CobaltGuardReady);
            Assert.That(session.Stats.MoveSpeed, Is.EqualTo(move * 1.35f).Within(.001f));
            session.OpenInventory();
            float remaining = session.Stats.CobaltRemaining;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.AreEqual(remaining, session.Stats.CobaltRemaining);
            session.CloseInventory();

            Vector3 point = session.Player.transform.position + Vector3.up;
            float health = session.PlayerHealth.Current;
            session.FireEnemy(point + Vector3.right * 1.8f, Vector3.left, 12);
            yield return new WaitForSeconds(.33f);
            Assert.AreEqual(health, session.PlayerHealth.Current);
            Assert.IsFalse(session.Stats.CobaltGuardReady);
            Assert.Greater(session.Stats.MoveSpeed, move);
            session.FireEnemy(point + Vector3.right * 1.8f, Vector3.left, 12);
            yield return new WaitForSeconds(.33f);
            Assert.Less(session.PlayerHealth.Current, health);
            yield return new WaitForSeconds(.5f);

            session.DamageEnemy(Enemy(new Vector3(0, .05f, 5)), 99999);
            Assert.IsTrue(session.Stats.CobaltGuardReady);
            health = session.PlayerHealth.Current;
            session.ReceiveDamage(10);
            Assert.Less(session.PlayerHealth.Current, health, "El contacto y los peligros no son proyectiles.");
            Assert.IsTrue(session.Stats.CobaltGuardReady);
            yield return new WaitForSeconds(1.9f);
            Assert.IsFalse(session.Stats.CobaltGuardReady);
            Assert.AreEqual(move, session.Stats.MoveSpeed);
        }

        [UnityTest] public IEnumerator PyrosHeatBurnsNearbyEnemiesAndBothDamageEventsActivateCadence()
        {
            session.StartNewRun(true, RobotChassisId.Pyros);
            Prepare(WeaponId.NutGun);
            Assert.That(session.PlayerHealth.Current, Is.EqualTo(session.Settings.playerHealth * 1.25f).Within(.01f));
            var nearby = Enemy(new Vector3(0, .05f, 2.6f));
            var far = Enemy(new Vector3(-6, .05f, 0));
            float before = nearby.Health.Current, distantHealth = far.Health.Current;
            float deadline = Time.time + 5;
            while (nearby.Health.Current == before && Time.time < deadline) yield return null;
            Assert.Less(nearby.Health.Current, before, "La proximidad por sí sola debe acumular calor.");
            Assert.AreEqual(distantHealth, far.Health.Current);
            Assert.AreEqual(1f, session.Stats.AttackRate);
            float cooldown = session.Stats.ShotInterval;
            session.DamageEnemy(far, 5);
            Assert.That(session.Stats.ShotInterval, Is.EqualTo(cooldown / 1.25f).Within(.001f));
            session.OpenInventory();
            float remaining = session.Stats.ThermalCadenceRemaining;
            yield return new WaitForSecondsRealtime(.15f);
            Assert.AreEqual(remaining, session.Stats.ThermalCadenceRemaining);
            session.CloseInventory();

            Prepare(WeaponId.NutGun);
            Assert.Zero(session.Stats.ThermalCadenceRemaining);
            session.DebugInvulnerability();
            nearby = Enemy(new Vector3(0, .05f, 2.6f));
            before = nearby.Health.Current;
            session.ReceiveDamage(10);
            Assert.That(session.Stats.AttackRate, Is.EqualTo(1.25f).Within(.001f));
            deadline = Time.time + 1;
            while (nearby.Health.Current == before && Time.time < deadline) yield return null;
            Assert.Less(nearby.Health.Current, before, "Recibir daño debe quemar antes de que cargue el aura.");
            yield return new WaitForSeconds(3.1f);
            Assert.Zero(session.Stats.ThermalCadenceRemaining, "El DoT no debe reactivar la cadencia por sí solo.");
        }

        [UnityTest] public IEnumerator TeslaInductionAddsARealChainHitAndExtendsTheAcidPuddle()
        {
            foreach (var chassis in new[] { RobotChassisId.Centinela, RobotChassisId.TeslaV })
            {
                bool tesla = chassis == RobotChassisId.TeslaV;
                session.StartNewRun(true, chassis);
                Prepare(WeaponId.ElectricCoil, false);
                Vector3 origin = session.Player.transform.position;
                var enemies = new[] {
                    Enemy(origin + Vector3.forward * 2), Enemy(origin + Vector3.forward * 3.5f),
                    Enemy(origin + Vector3.forward * 5), Enemy(origin + Vector3.forward * 6.5f)
                };
                float firstHealth = enemies[0].Health.Current, lastHealth = enemies[3].Health.Current;
                var coil = session.Weapon.Runtime(WeaponId.ElectricCoil);
                coil.Tick(.01f);
                Assert.That(firstHealth - enemies[0].Health.Current, Is.EqualTo(coil.Definition.damage * (tesla ? 1.2f : 1)).Within(.01f));
                Assert.AreEqual(tesla, enemies[3].Health.Current < lastHealth);
                Assert.AreEqual(session.Stats.WeaponDamage(tesla ? WeaponId.InductionNet : WeaponId.NutGun), session.Stats.Damage);

                float radius = session.Catalog.Weapon(WeaponId.AcidMortar).areaRadius;
                var affected = Enemy(origin + Vector3.right * (radius * 1.09f));
                session.Deploy(WeaponId.AcidMortar, origin, origin, 5, WeaponActorMode.AcidPuddle);
                yield return null; yield return null;
                Assert.That(affected.SlowMultiplier, Is.EqualTo(tesla ? .7f : 1f).Within(.001f));
            }
        }

        [UnityTest] public IEnumerator SawCountIsEquidistantAndAttackSpeedIncreasesRotation()
        {
            Prepare(WeaponId.OrbitalSaw);
            session.Stats.Apply(new UpgradeChoice(UpgradeCategory.Strength,(int)StrengthId.Projectiles));
            var saw = (OrbitalSawWeapon)session.Weapon.Runtime(WeaponId.OrbitalSaw); saw.Tick(.1f);
            var angles = new System.Collections.Generic.List<float>();
            foreach (var filter in session.Player.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh != session.Art.blade) continue;
                Vector3 offset = filter.transform.position-session.Player.transform.position;
                angles.Add(Mathf.Repeat(Mathf.Atan2(offset.z,offset.x)*Mathf.Rad2Deg,360));
            }
            Assert.AreEqual(4,angles.Count); angles.Sort();
            for (int i = 0; i < angles.Count; i++) Assert.AreEqual(90,Mathf.Repeat(angles[(i+1)%4]-angles[i],360),.01f);
            float start = saw.OrbitAngle; saw.Tick(.1f); float normal = saw.OrbitAngle-start;
            session.Stats.Apply(new UpgradeChoice(UpgradeCategory.Strength,(int)StrengthId.AttackRate));
            start = saw.OrbitAngle; saw.Tick(.1f); Assert.Greater(saw.OrbitAngle-start,normal*1.1f);
            yield return null;
        }
        [UnityTest] public IEnumerator GravityChoosesTheDensestConeAndPushesThroughTheController()
        {
            Prepare(WeaponId.GravityPulse,false);
            var a = Enemy(new Vector3(4,.05f,0)); var b = Enemy(new Vector3(4,.05f,1)); var c = Enemy(new Vector3(4,.05f,-1));
            var lone = Enemy(new Vector3(0,.05f,-5));
            float before = a.Health.Current; Vector3 position = a.transform.position;
            session.Weapon.Runtime(WeaponId.GravityPulse).Tick(.01f);
            Assert.Less(a.Health.Current,before); Assert.Less(b.Health.Current,before); Assert.Less(c.Health.Current,before);
            Assert.AreEqual(before,lone.Health.Current);
            yield return null; yield return null; Assert.Greater(a.transform.position.x,position.x);
        }
        [UnityTest] public IEnumerator LaserRetargetsAfterDeathWithoutRestartingActivation()
        {
            Prepare(WeaponId.IndustrialLaser);
            var first = Enemy(new Vector3(0,.05f,3)); var laser = (IndustrialLaserWeapon)session.Weapon.Runtime(WeaponId.IndustrialLaser);
            laser.Tick(.01f); laser.Tick(.02f); float remaining = laser.ActiveSeconds;
            first.Health.ApplyDamage(100000);
            var next = Enemy(new Vector3(-4,.05f,0)); float before = next.Health.Current;
            for (int i = 0; i < 12; i++) { laser.Tick(.02f); yield return null; }
            Assert.Less(next.Health.Current,before); Assert.Less(laser.ActiveSeconds,remaining); Assert.Greater(laser.ActiveSeconds,0);
        }
        [UnityTest] public IEnumerator EnoughGravityWavesCoverEveryDirection()
        {
            Prepare(WeaponId.GravityPulse);
            int waves = Mathf.CeilToInt(360f / session.Catalog.Weapon(WeaponId.GravityPulse).coneAngle);
            for (int i = 0; i < waves; i++)
                Assert.True(session.Stats.Apply(new UpgradeChoice(UpgradeCategory.Strength, (int)StrengthId.Projectiles)));
            var enemies = new EnemyController[12];
            for (int i = 0; i < enemies.Length; i++)
            {
                float a = i*Mathf.PI/6;
                enemies[i] = Enemy(new Vector3(Mathf.Cos(a)*5,.05f,Mathf.Sin(a)*5));
            }
            session.Weapon.Runtime(WeaponId.GravityPulse).Tick(.01f);
            foreach (var enemy in enemies) Assert.Less(enemy.Health.Current,enemy.Health.Maximum,"Dirección sin cubrir: "+enemy.transform.position);
            yield return null;
        }
        [UnityTest] public IEnumerator DronesExpireAndNewRunReleasesAllTacticalUnits()
        {
            Prepare(WeaponId.MicroDroneBay); Enemy(new Vector3(0,.05f,5));
            session.Weapon.Runtime(WeaponId.MicroDroneBay).Tick(.01f);
            Assert.AreEqual(session.Stats.WeaponProjectiles(WeaponId.MicroDroneBay),session.ActiveActors(WeaponId.MicroDroneBay));
            yield return new WaitForSeconds(5.4f);
            Assert.AreEqual(0,session.ActiveActors(WeaponId.MicroDroneBay));
            session.Deploy(WeaponId.MagneticMineLayer,Vector3.up,Vector3.zero,10,WeaponActorMode.Mine);
            Assert.Greater(session.ActiveActors(WeaponId.MagneticMineLayer),0);
            session.BeginRun(true); Assert.AreEqual(0,session.ActiveActors(WeaponId.MagneticMineLayer));
        }
        [UnityTest] public IEnumerator MagneticMineFusePausesAndDetonatesAfterAttachment()
        {
            Prepare(WeaponId.MagneticMineLayer); var enemy = Enemy(new Vector3(0,.05f,3)); float before = enemy.Health.Current;
            session.Deploy(WeaponId.MagneticMineLayer,Vector3.up,new Vector3(0,.1f,3),30,WeaponActorMode.Mine);
            yield return new WaitForSeconds(.7f); Assert.AreEqual(before,enemy.Health.Current);
            session.OpenInventory(); yield return new WaitForSecondsRealtime(.25f); Assert.AreEqual(before,enemy.Health.Current);
            session.CloseInventory(); yield return new WaitForSeconds(.6f); Assert.Less(enemy.Health.Current,before);
        }
        [UnityTest] public IEnumerator PlasmaPenetrationAndLifestealUseEffectiveDamageWithAGlobalCap()
        {
            Prepare(WeaponId.PlasmaRadiator); var tank = Enemy(new Vector3(0,.05f,4),EnemyKind.Tank);
            float before = tank.Health.Current; session.DamageEnemy(tank,100,.5f);
            Assert.AreEqual(before-10000/115f,tank.Health.Current,.01f);
            for (int i = 0; i < 5; i++) session.Stats.Apply(new UpgradeChoice(UpgradeCategory.Strength,(int)StrengthId.Lifesteal));
            session.PlayerHealth.ApplyDamage(50); before = session.PlayerHealth.Current;
            session.DamageEnemy(tank,5000); session.DamageEnemy(tank,5000);
            Assert.LessOrEqual(session.PlayerHealth.Current-before,session.Stats.MaxHealth*session.Settings.lifestealHealthPerSecond+.001f);
            Assert.Greater(session.PlayerHealth.Current,before);
            yield return null;
        }
    }
}
