using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using RobotSurvivor.Prototype;
namespace RobotSurvivor.Tests
{
    public sealed class FullRunTests
    {
        private GameSession session;
        [UnitySetUp] public IEnumerator LoadGame()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("02_VoxelRoguelike");
            session = Object.FindAnyObjectByType<GameSession>(); Assert.NotNull(session);
            float deadline = Time.realtimeSinceStartup + 45;
            while (!session.Ready && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.True(session.Ready, session.LoadingError ?? "La carga no termino."); Assert.AreEqual(RunState.MainMenu, session.State);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (session != null && session.Ready) session.ReturnToMenu();
            Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; yield return null;
        }
        [UnityTest] public IEnumerator MusicFadesBetweenHangarCombatAndGuardianAndPausesWithInventory()
        {
            var audio = session.GetComponent<GameAudio>();
            var sources = audio.GetComponents<AudioSource>();
            float volume = session.Preferences.Master * session.Preferences.Music;
            Assert.Greater(volume, 0);
            var hangar = Track("HangarLoop");
            Assert.NotNull(hangar);
            Assert.AreEqual(volume, hangar.volume, .001f);

            session.BeginRun(true);
            session.Weapon.enabled = false;
            var combat = Track("NormalLoop");
            Assert.NotNull(combat);
            Assert.True(combat.loop);
            Assert.Zero(combat.volume);
            yield return WaitForCrossfade(combat, hangar);
            Assert.Zero(hangar.volume);

            session.OpenInventory();
            Assert.False(combat.isPlaying);
            session.CloseInventory();
            Assert.True(combat.isPlaying);

            session.DebugTeleportPortal();
            Physics.SyncTransforms();
            Assert.True(session.TrySummonGuardian());
            var pressure = Track("OverloadLoop");
            Assert.NotNull(pressure);
            Assert.Zero(pressure.volume);
            yield return WaitForCrossfade(pressure, combat);
            Assert.Zero(combat.volume);

            session.ReturnToMenu();
            hangar = Track("HangarLoop");
            Assert.NotNull(hangar);
            yield return WaitForCrossfade(hangar, pressure);
            Assert.Zero(pressure.volume);

            AudioSource Track(string clip) => System.Array.Find(sources, source => source.clip != null && source.clip.name == clip);

            IEnumerator WaitForCrossfade(AudioSource incoming, AudioSource outgoing)
            {
                float deadline = Time.realtimeSinceStartup + 5;
                while ((incoming.volume < volume - .0001f || outgoing.isPlaying) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.AreEqual(volume, incoming.volume, .001f);
            }
        }

        [UnityTest] public IEnumerator MainMenuPagesStayReadOnlyCloseWithEscapeAndResetWhenPlaying()
        {
            var oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                var hud = session.GetComponent<PrototypeHUD>();
                var stats = session.Stats;
                int attempts = session.Preferences.Attempts, wins = session.Preferences.Victories;
                foreach (var page in new[] { PrototypeHUD.MainMenuPage.Challenges, PrototypeHUD.MainMenuPage.Inventory, PrototypeHUD.MainMenuPage.Progress })
                {
                    hud.OpenMainMenuPage(page);
                    yield return null; yield return null;
                    Assert.AreEqual(page, hud.ActiveMainMenuPage);
                    Assert.AreEqual(RunState.MainMenu, session.State);
                    Assert.AreEqual(0, Time.timeScale);
                    Assert.AreSame(stats, session.Stats);
                    Assert.AreEqual(1, session.Stats.WeaponCount);
                    Assert.AreEqual(0, session.Stats.StrengthCount);
                    Assert.AreEqual(attempts, session.Preferences.Attempts);
                    Assert.AreEqual(wins, session.Preferences.Victories);
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null; yield return null;
                Assert.AreEqual(PrototypeHUD.MainMenuPage.None, hud.ActiveMainMenuPage);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null; yield return null;
                session.SettingsOpen = true;
                hud.OpenMainMenuPage(PrototypeHUD.MainMenuPage.Inventory);
                Assert.AreEqual(PrototypeHUD.MainMenuPage.None, hud.ActiveMainMenuPage);
                session.SettingsOpen = false;
                hud.OpenMainMenuPage(PrototypeHUD.MainMenuPage.Inventory);
                session.StartNewRun(true);
                yield return null; yield return null;
                Assert.AreEqual(PrototypeHUD.MainMenuPage.None, hud.ActiveMainMenuPage);
                Assert.AreEqual(RunState.Playing, session.State);
                hud.OpenMainMenuPage(PrototypeHUD.MainMenuPage.Progress);
                Assert.AreEqual(PrototypeHUD.MainMenuPage.None, hud.ActiveMainMenuPage);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = oldBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor;
#endif
            }
        }

        [UnityTest] public IEnumerator MissionsOnlyRequireTheirSingleObjectiveAndKeepPreviouslyEarnedRewards()
        {
            const string prefix = "RobotSurvivor.v2.";
            var integers = new System.Collections.Generic.List<string>
            {
                "BestPhase", "BestKills", "Victories", "Attempts", "MissionSchema", "Challenge.ScrapSearched",
                "Challenge.ElitesDefeated", "Challenge.ComputersUsed", "Challenge.MinibossesDefeated",
                "Challenge.GeneratorsDefended", "Challenge.BeaconSetsActivated"
            };
            var savedMissions = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var mission in Challenges.All)
            {
                string key = "Mission." + mission.Category + "." + mission.RewardId;
                BackupMission(prefix + key);
                BackupMission(prefix + key + ".Best");
                integers.Add(key + ".BestSingle");
                integers.Add(key + ".BestSingle.2");
            }
            var saved = new int[integers.Count];
            for (int i = 0; i < saved.Length; i++)
            {
                saved[i] = PlayerPrefs.GetInt(prefix + integers[i], -1);
                PlayerPrefs.DeleteKey(prefix + integers[i]);
            }
            bool hadTime = PlayerPrefs.HasKey(prefix + "BestTime");
            float originalTime = PlayerPrefs.GetFloat(prefix + "BestTime");
            PlayerPrefs.SetInt(prefix + "Challenge.MinibossesDefeated", 2);
            PlayerPrefs.SetString(prefix + "Mission.Chassis." + (int)RobotChassisId.Bastion, "complete");
            PlayerPrefs.SetString(prefix + "Mission.Chassis." + (int)RobotChassisId.Espectro + ".Best", "180,4,1");
            PlayerPrefs.SetInt(prefix + "Mission.Weapon." + (int)WeaponId.MicroDroneBay + ".BestSingle", 6);

            try
            {
                yield return LoadGame();
                var hud = session.GetComponent<PrototypeHUD>();
                hud.OpenCharacterSelection(false);
                hud.SelectChassis(RobotChassisId.Espectro);
                hud.ConfirmCharacterSelection();
                Assert.IsTrue(hud.CharacterSelectionOpen);
                Assert.AreEqual(RunState.MainMenu, session.State);
                hud.CloseCharacterSelection();
                Assert.True(session.Preferences.IsUnlocked(UnlockCategory.Item, (int)ItemEffect.Shield));
                Assert.True(session.Preferences.IsUnlocked(UnlockCategory.Chassis, (int)RobotChassisId.Bastion));
                Assert.False(session.Preferences.IsUnlocked(UnlockCategory.Weapon, (int)WeaponId.MicroDroneBay));
                var droneMission = Challenges.ForReward(UnlockCategory.Weapon, (int)WeaponId.MicroDroneBay);
                Assert.AreEqual(-1, session.Preferences.ChallengeProgress(droneMission));

                var scout = Challenges.ForReward(UnlockCategory.Chassis, (int)RobotChassisId.Espectro);
                session.StartNewRun(true, RobotChassisId.Espectro);
                Assert.AreEqual(RobotChassisId.Espectro, session.SelectedChassis);
                Assert.True(session.Stats.CanUpgradeWeapon(WeaponId.HomingMissiles));
                session.Defeat();
                Assert.AreEqual(180, session.Preferences.ChallengeProgress(scout));

                StartNormalRun();
                Assert.False(session.Stats.CanUpgradeWeapon(WeaponId.HomingMissiles));
                Assert.False(session.Stats.CanUpgradeStrength(StrengthId.Projectiles));
                DefeatEnemies(200);
                yield return Advance();
                DefeatEnemies(25);
                session.Defeat();
                Assert.False(session.Preferences.Completed(scout));
                Assert.AreEqual(200, session.Preferences.ChallengeProgress(scout));

                StartNormalRun();
                DefeatEnemies(20);
                session.Defeat();
                Assert.False(session.Preferences.Completed(scout));
                Assert.AreEqual(200, session.Preferences.ChallengeProgress(scout));

                StartNormalRun();
                DefeatEnemies(220);
                Assert.AreEqual(0, session.Campaign.StageIndex);
                session.Defeat();
                Assert.That(session.NewUnlocks, Does.Contain(scout));

                yield return LoadGame();
                Assert.True(session.Preferences.Completed(scout));
                Assert.True(session.Preferences.IsUnlocked(UnlockCategory.Item, (int)ItemEffect.Shield));
                Assert.False(session.Preferences.IsUnlocked(UnlockCategory.Strength, (int)StrengthId.Projectiles));
                session.StartNewRun(false, RobotChassisId.Espectro);
                Assert.AreEqual(RobotChassisId.Espectro, session.SelectedChassis);
                Assert.AreEqual(1, session.Stats.WeaponCount);
                session.ReturnToMenu();
            }
            finally
            {
                if (session != null && session.Ready) session.ReturnToMenu();
                for (int i = 0; i < saved.Length; i++)
                {
                    if (saved[i] < 0) PlayerPrefs.DeleteKey(prefix + integers[i]);
                    else PlayerPrefs.SetInt(prefix + integers[i], saved[i]);
                }
                foreach (var entry in savedMissions)
                {
                    if (entry.Value == null) PlayerPrefs.DeleteKey(entry.Key);
                    else PlayerPrefs.SetString(entry.Key, entry.Value);
                }
                if (hadTime) PlayerPrefs.SetFloat(prefix + "BestTime", originalTime);
                else PlayerPrefs.DeleteKey(prefix + "BestTime");
                PlayerPrefs.Save();
            }

            void BackupMission(string key)
            {
                savedMissions.Add(key, PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null);
                PlayerPrefs.DeleteKey(key);
            }

            void StartNormalRun()
            {
                session.StartNewRun(false, RobotChassisId.Centinela);
                session.Weapon.enabled = false;
            }

            void DefeatEnemies(int count)
            {
                var spawner = new EnemySpawner(session);
                for (int i = 0; i < count; i++)
                {
                    var enemy = spawner.SpawnAt(session.Player.transform.position + Vector3.forward * 5, true);
                    Assert.NotNull(enemy);
                    session.DamageEnemy(enemy, 100000);
                }
            }

            IEnumerator Advance()
            {
                session.Campaign.Tick(session.Campaign.Duration + 1); session.Campaign.MarkBossSpawned(); session.Campaign.MarkBossDefeated();
                var world = session.World.Current;
                Vector3 portal = world.Layout.Portal;
                session.Player.Teleport(world.Terrain.Ground(portal.x, portal.z - 2) + Vector3.up * .05f);
                Physics.SyncTransforms();
                Assert.True(session.TryEnterPortal());
                float deadline = Time.realtimeSinceStartup + 10;
                while (session.State == RunState.Transitioning && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.AreEqual(RunState.Playing, session.State);
                Assert.AreEqual(1, session.Campaign.StageIndex);
            }
        }
        [UnityTest] public IEnumerator DeploymentFromHangarLandsBeforeTheFirstWaveAndCleansUpOnCancellation()
        {
            var hud = session.GetComponent<PrototypeHUD>();
            var visual = session.Player.transform.Find("Robot articulado");
            Assert.NotNull(visual);
            hud.OpenCharacterSelection(false);
            hud.ConfirmCharacterSelection();
            Assert.AreEqual(RunState.Deploying, session.State);

            Vector3 spawn = session.World.Current.Spawn;
            float deadline = Time.realtimeSinceStartup + 6;
            while (session.DeploymentProgress < .12f && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(RunState.Deploying, session.State);
            Assert.Greater(visual.localPosition.y, 3);
            Assert.AreEqual(spawn, session.Player.transform.position);
            Assert.AreEqual(0, session.Elapsed);
            Assert.AreEqual(0, session.Enemies.Count);
            Vector3 cameraInAir = session.FollowCamera.transform.position;

            while (session.DeploymentProgress < .60f && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(RunState.Deploying, session.State);
            Assert.AreEqual(Vector3.zero, visual.localPosition);
            Assert.AreEqual(0, session.Elapsed);
            Assert.Greater(Vector3.Distance(cameraInAir, session.FollowCamera.transform.position), 1);

            yield return WaitForDeployment();
            Assert.Less(session.Elapsed, .5f);
            Assert.AreEqual(Vector3.zero, visual.localPosition);
            Assert.AreEqual(0, session.DeploymentProgress);
            Assert.AreEqual(3, System.Linq.Enumerable.Count(session.Enemies, enemy => enemy.Kind == EnemyKind.Basic));

            session.BeginRun(false, animateLanding: true);
            yield return null;
            Assert.AreEqual(RunState.Deploying, session.State);
            session.ReturnToMenu();
            yield return null;
            Assert.AreEqual(RunState.MainMenu, session.State);
            Assert.AreEqual(Vector3.zero, visual.localPosition);
            Assert.AreEqual(0, session.DeploymentProgress);
        }

        private IEnumerator WaitForDeployment()
        {
            float deadline = Time.realtimeSinceStartup + 6;
            while (session.State == RunState.Deploying && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(RunState.Playing, session.State);
        }

        [UnityTest] public IEnumerator CharacterSelectionPreviewsWithoutStartingAndEquipsConfirmedChassis()
        {
            var hud = session.GetComponent<PrototypeHUD>();
            var head = session.Player.transform.Find("Robot articulado/Torso/Casco").GetComponent<MeshFilter>();
            var originalHead = head.sharedMesh;
            int attempts = session.Preferences.Attempts;
            hud.OpenCharacterSelection(false);
            hud.SelectChassis(RobotChassisId.Bastion);
            yield return null; yield return null;
            Assert.IsTrue(hud.CharacterSelectionOpen);
            Assert.AreEqual(RunState.MainMenu, session.State);
            Assert.AreEqual(0, Time.timeScale);
            Assert.AreSame(originalHead, head.sharedMesh);
            Assert.AreEqual(attempts, session.Preferences.Attempts);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var target = System.Array.Find(Resources.FindObjectsOfTypeAll<RenderTexture>(), t => t.name == "Vista 3D de chasis" && t.IsCreated());
                Assert.NotNull(target, "El expositor no preparó su vista 3D.");
                var old = RenderTexture.active;
                var pixels = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
                try
                {
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    int violet = 0;
                    foreach (var p in pixels.GetPixels32())
                        if (p.r > p.g + 14 && p.b > p.r + 12 && p.r > 45) violet++;
                    Assert.Greater(violet, 500, "La armadura violeta no aparece en el render.");
                }
                finally
                {
                    RenderTexture.active = old;
                    Object.Destroy(pixels);
                }
            }
            hud.CloseCharacterSelection();
            Assert.IsFalse(hud.CharacterSelectionOpen);
            Assert.AreEqual(attempts, session.Preferences.Attempts);
            hud.OpenCharacterSelection(true);
            Assert.AreEqual(RobotChassisId.Centinela, hud.PreviewChassis);
            hud.SelectChassis(RobotChassisId.Espectro);
            hud.ConfirmCharacterSelection();
            yield return WaitForDeployment();
            Assert.IsFalse(hud.CharacterSelectionOpen);
            Assert.AreEqual(RunState.Playing, session.State);
            Assert.True(session.QuickMode);
            Assert.AreEqual(RobotChassisId.Espectro, session.SelectedChassis);
            Assert.AreNotSame(originalHead, head.sharedMesh);
            Assert.AreEqual(WeaponId.NutGun, session.Stats.WeaponInSlot(0));
            Assert.AreEqual(1, session.Stats.WeaponCount);
            Assert.AreEqual(attempts, session.Preferences.Attempts);
            var equipped = head.sharedMesh;
            session.BeginRun(false);
            Assert.AreSame(equipped, head.sharedMesh);
            session.ReturnToMenu();
            hud.OpenCharacterSelection(true);
            hud.SelectChassis(RobotChassisId.Centinela);
            hud.ConfirmCharacterSelection();
            yield return WaitForDeployment();
            Assert.AreSame(originalHead, head.sharedMesh);
        }

        [UnityTest] public IEnumerator AeroXKeepsItsModelAndPassiveUntilAnotherChassisIsConfirmed()
        {
            var preview = session.GetComponent<PrototypeHUD>();
            var torso = session.Player.transform.Find("Robot articulado/Torso/Peto").GetComponent<MeshFilter>();
            var original = torso.sharedMesh;
            float baseSpeed = session.Settings.moveSpeed, baseHealth = session.Settings.playerHealth;
            preview.OpenCharacterSelection(true);
            preview.SelectChassis(RobotChassisId.AeroX);
            yield return null; yield return null;
            Assert.AreEqual(RobotChassisId.AeroX, preview.PreviewChassis);
            Assert.AreEqual(RunState.MainMenu, session.State);
            Assert.AreEqual(baseSpeed, session.Stats.MoveSpeed);
            Assert.AreEqual(baseHealth, session.Stats.MaxHealth);
            Assert.AreSame(original, torso.sharedMesh);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var target = System.Array.Find(Resources.FindObjectsOfTypeAll<RenderTexture>(),
                    t => t.name == "Vista 3D de chasis" && t.IsCreated());
                Assert.NotNull(target);
                var old = RenderTexture.active;
                var pixels = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
                try
                {
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    int amber = 0, visor = 0;
                    var colors = pixels.GetPixels32();
                    for (int i = 0; i < colors.Length; i++)
                    {
                        var p = colors[i];
                        if (p.r > 130 && p.r > p.g + 25 && p.g > p.b + 32) amber++;
                        if (i >= colors.Length / 2 && p.g > 180 && p.g > p.r + 55 && p.b > p.r + 35) visor++;
                    }
                    Assert.Greater(amber, 500, "El blindaje ámbar no aparece en el expositor.");
                    Assert.Greater(visor, 150, "El visor cian no aparece en el expositor.");
                }
                finally
                {
                    RenderTexture.active = old;
                    Object.Destroy(pixels);
                }
            }
            preview.ConfirmCharacterSelection();
            yield return WaitForDeployment();
            Assert.AreEqual(RunState.Playing, session.State);
            Assert.AreEqual(RobotChassisId.AeroX, session.SelectedChassis);
            Assert.That(session.Stats.MoveSpeed, Is.EqualTo(baseSpeed * 1.25f).Within(.001f));
            Assert.That(session.PlayerHealth.Current, Is.EqualTo(baseHealth * .8f).Within(.001f));
            Assert.AreEqual(session.Stats.MaxHealth, session.PlayerHealth.Maximum);
            Assert.AreEqual(WeaponId.WindNeedler, session.Stats.WeaponInSlot(0));
            Assert.Greater(torso.sharedMesh.bounds.size.x, original.bounds.size.x * 1.7f, "Faltan las aletas del torso.");
            var aero = torso.sharedMesh;
            session.BeginRun(false);
            Assert.AreSame(aero, torso.sharedMesh);
            Assert.That(session.Stats.MoveSpeed, Is.EqualTo(baseSpeed * 1.25f).Within(.001f));
            Assert.That(session.PlayerHealth.Current, Is.EqualTo(baseHealth * .8f).Within(.001f));
            session.ReturnToMenu();
            preview.OpenCharacterSelection(true);
            preview.SelectChassis(RobotChassisId.Centinela);
            preview.ConfirmCharacterSelection();
            yield return WaitForDeployment();
            Assert.AreSame(original, torso.sharedMesh);
            Assert.AreEqual(baseHealth, session.PlayerHealth.Current);
            Assert.AreEqual(baseSpeed, session.Stats.MoveSpeed);
        }

        [UnityTest] public IEnumerator TeslaVRingsAnimateInHangarAndPlayAndFreezeWhenPaused()
        {
            var hud = session.GetComponent<PrototypeHUD>();
            var torso = session.Player.transform.Find("Robot articulado/Torso");
            var left = torso.Find("Hombro Izquierda/Hombrera Izquierda").GetComponent<MeshFilter>();
            var right = torso.Find("Hombro Derecha/Hombrera Derecha").GetComponent<MeshFilter>();
            var standard = left.sharedMesh;
            hud.OpenCharacterSelection(true);
            hud.SelectChassis(RobotChassisId.TeslaV);
            yield return null; yield return null;
            Assert.AreEqual(RunState.MainMenu, session.State);
            Assert.AreSame(standard, left.sharedMesh);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var target = System.Array.Find(Resources.FindObjectsOfTypeAll<RenderTexture>(),
                    t => t.name == "Vista 3D de chasis" && t.IsCreated());
                Assert.NotNull(target);
                var old = RenderTexture.active;
                var snapshot = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
                try
                {
                    RenderTexture.active = target;
                    snapshot.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    var pixels = snapshot.GetPixels32();
                    int cyan = 0;
                    for (int i = pixels.Length / 2; i < pixels.Length; i++)
                    {
                        var c = pixels[i];
                        if (c.g > 185 && c.b > 185 && c.g > c.r + 55) cyan++;
                    }
                    Assert.Greater(cyan, 600, "No se ven los aros de energía en el expositor.");
                }
                finally
                {
                    RenderTexture.active = old;
                    Object.Destroy(snapshot);
                }
                var model = GameObject.Find("Modelo de exposición");
                Assert.NotNull(model);
                var ring = model.transform.Find("Aros flotantes/Aro de energía");
                Assert.NotNull(ring);
                var before = ring.localRotation;
                yield return new WaitForSecondsRealtime(.22f);
                Assert.Greater(Quaternion.Angle(before, ring.localRotation), 10f);
            }
            hud.ConfirmCharacterSelection();
            yield return WaitForDeployment();
            Assert.AreEqual(RunState.Playing, session.State);
            Assert.AreEqual(RobotChassisId.TeslaV, session.SelectedChassis);
            Assert.AreNotSame(left.sharedMesh, right.sharedMesh);
            var decorations = session.Player.transform.Find("Robot articulado/Aros flotantes");
            Assert.NotNull(decorations);
            Assert.AreEqual(5, decorations.childCount);
            var playerRing = decorations.GetChild(0);
            Assert.AreEqual(Vector3.one * .8f, playerRing.localScale);
            var rotation = playerRing.localRotation;
            var position = playerRing.localPosition;
            yield return new WaitForSecondsRealtime(.22f);
            Assert.Greater(Quaternion.Angle(rotation, playerRing.localRotation), 10f);
            Assert.Greater(Vector3.Distance(position, playerRing.localPosition), .015f);
            session.OpenInventory();
            rotation = playerRing.localRotation;
            yield return new WaitForSecondsRealtime(.12f);
            Assert.AreEqual(rotation, playerRing.localRotation);
            var shoulder = left.transform.parent;
            var hip = torso.parent.Find("Cadera Derecha");
            var shoulderRotation = shoulder.localRotation;
            var hipRotation = hip.localRotation;
            var lastRing = decorations.GetChild(4);
            Vector3 upperPosition = playerRing.position, lowerPosition = lastRing.position;
            shoulder.localRotation = Quaternion.Euler(55, 18, 0) * shoulderRotation;
            hip.localRotation = Quaternion.Euler(-45, 0, 0) * hipRotation;
            Assert.AreEqual(upperPosition, playerRing.position);
            Assert.AreEqual(lowerPosition, lastRing.position);
            shoulder.localRotation = shoulderRotation;
            hip.localRotation = hipRotation;
            session.CloseInventory();
            Assert.AreEqual(WeaponId.InductionNet, session.Stats.WeaponInSlot(0));
            var tesla = left.sharedMesh;
            session.BeginRun(false);
            Assert.AreSame(tesla, left.sharedMesh);
            Assert.Greater(session.Stats.WeaponDamage(WeaponId.ElectricCoil), session.Catalog.Weapon(WeaponId.ElectricCoil).damage);
            session.ReturnToMenu();
            hud.OpenCharacterSelection(true);
            hud.SelectChassis(RobotChassisId.Centinela);
            hud.ConfirmCharacterSelection();
            yield return WaitForDeployment();
            Assert.AreSame(standard, left.sharedMesh);
            Assert.IsFalse(playerRing.gameObject.activeInHierarchy);
        }

        [UnityTest] public IEnumerator BioCoreRendersNeonReactorAndEquipsItFromTheHangar()
        {
            var hud = session.GetComponent<PrototypeHUD>();
            var torso = session.Player.transform.Find("Robot articulado/Torso/Peto").GetComponent<MeshFilter>();
            var original = torso.sharedMesh;
            hud.OpenCharacterSelection(true);
            hud.SelectChassis(RobotChassisId.BioCore);
            yield return null; yield return null;
            Assert.AreEqual(RunState.MainMenu, session.State);
            Assert.AreSame(original, torso.sharedMesh);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var target = System.Array.Find(Resources.FindObjectsOfTypeAll<RenderTexture>(),
                    t => t.name == "Vista 3D de chasis" && t.IsCreated());
                Assert.NotNull(target);
                var previous = RenderTexture.active;
                var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                try
                {
                    RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    int green = 0;
                    foreach (var pixel in texture.GetPixels32())
                        if (pixel.g > 185 && pixel.g > pixel.b + 80 && pixel.g > pixel.r + 28) green++;
                    Assert.Greater(green, 500, "El reactor verde debe verse encendido en el hangar.");
                }
                finally
                {
                    RenderTexture.active = previous;
                    Object.Destroy(texture);
                }
            }
            hud.ConfirmCharacterSelection();
            yield return WaitForDeployment();
            Assert.AreEqual(RobotChassisId.BioCore, session.SelectedChassis);
            Assert.AreEqual(RunState.Playing, session.State);
            Assert.AreNotSame(original, torso.sharedMesh);
            Assert.AreEqual(WeaponId.IsotopeEmitter, session.Stats.WeaponInSlot(0));
        }

        [UnityTest] public IEnumerator AzelRendersCobaltArmorAndEquipsItFromTheHangar()
        {
            var hud = session.GetComponent<PrototypeHUD>();
            var head = session.Player.transform.Find("Robot articulado/Torso/Casco").GetComponent<MeshFilter>();
            var original = head.sharedMesh;
            hud.OpenCharacterSelection(true);
            hud.SelectChassis(RobotChassisId.Azel);
            yield return null; yield return null;
            Assert.AreEqual(RunState.MainMenu, session.State);
            Assert.AreSame(original, head.sharedMesh);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var target = System.Array.Find(Resources.FindObjectsOfTypeAll<RenderTexture>(),
                    t => t.name == "Vista 3D de chasis" && t.IsCreated());
                Assert.NotNull(target);
                var previous = RenderTexture.active;
                var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                try
                {
                    RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    int blue = 0, visor = 0, white = 0;
                    var pixels = texture.GetPixels32();
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        var p = pixels[i];
                        if (p.b > 105 && p.b > p.g + 40 && p.b > p.r + 70) blue++;
                        if (i >= pixels.Length / 2 && p.g > 175 && p.b > 175 && p.g > p.r + 55) visor++;
                        if (p.r > 135 && Mathf.Abs(p.r-p.b) < 46 && Mathf.Abs(p.r-p.g) < 28) white++;
                    }
                    Assert.Greater(blue, 600, "No se ve el blindaje cobalto.");
                    Assert.Greater(visor, 100, "No se ve el visor cian.");
                    Assert.Greater(white, 400, "No se ven las placas blancas.");
                }
                finally
                {
                    RenderTexture.active = previous;
                    Object.Destroy(texture);
                }
            }
            hud.ConfirmCharacterSelection();
            yield return WaitForDeployment();
            Assert.AreEqual(RobotChassisId.Azel, session.SelectedChassis);
            Assert.AreEqual(RunState.Playing, session.State);
            Assert.AreNotSame(original, head.sharedMesh);
            Assert.AreEqual(WeaponId.CobaltStinger, session.Stats.WeaponInSlot(0));
        }

        [UnityTest] public IEnumerator PyrosRendersFieryArmorAndEquipsItFromTheHangar()
        {
            var hud = session.GetComponent<PrototypeHUD>();
            var torso = session.Player.transform.Find("Robot articulado/Torso/Peto").GetComponent<MeshFilter>();
            var original = torso.sharedMesh;
            hud.OpenCharacterSelection(true);
            hud.SelectChassis(RobotChassisId.Pyros);
            yield return null; yield return null;
            Assert.AreEqual(RunState.MainMenu, session.State);
            Assert.AreSame(original, torso.sharedMesh);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var target = System.Array.Find(Resources.FindObjectsOfTypeAll<RenderTexture>(),
                    t => t.name == "Vista 3D de chasis" && t.IsCreated());
                Assert.NotNull(target);
                var previous = RenderTexture.active;
                var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                try
                {
                    RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    int red = 0, hot = 0;
                    foreach (var pixel in texture.GetPixels32())
                    {
                        if (pixel.r > 70 && pixel.r > pixel.g * 2 && pixel.r > pixel.b * 2) red++;
                        if (pixel.r > 220 && pixel.g > 105 && pixel.r > pixel.b + 100) hot++;
                    }
                    Assert.Greater(red, 1000, "No se ve el blindaje carmesí.");
                    Assert.Greater(hot, 200, "No se ven el visor y el núcleo naranja.");
                }
                finally
                {
                    RenderTexture.active = previous;
                    Object.Destroy(texture);
                }
            }
            hud.ConfirmCharacterSelection();
            yield return WaitForDeployment();
            Assert.AreEqual(RobotChassisId.Pyros, session.SelectedChassis);
            Assert.AreEqual(RunState.Playing, session.State);
            Assert.AreNotSame(original, torso.sharedMesh);
            Assert.AreEqual(WeaponId.SlagCannon, session.Stats.WeaponInSlot(0));
        }

        [UnityTest] public IEnumerator HeldMapAllowsMovementRevealsTerrainAndReleasesImmediately()
        {
            var oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                session.BeginRun(true); session.Weapon.enabled = false;
                var map = session.World.Current.Exploration;
                int first = map.RevealedCells;
                Vector3 start = session.Player.transform.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab, Key.S)); InputSystem.Update();
                yield return null;
                Assert.True(session.MapOpen); Assert.False(session.InventoryOpen); Assert.AreEqual(1, Time.timeScale);
                for (int i = 0; i < 35; i++) yield return null;
                Assert.Greater(Vector3.Distance(start, session.Player.transform.position), .3f);
                session.Player.Teleport(session.World.Current.Terrain.Ground(60, 60) + Vector3.up * .05f);
                yield return null; yield return null;
                Assert.Greater(map.RevealedCells, first);
                Assert.True(map.IsRevealed(start)); Assert.True(map.IsRevealed(session.Player.transform.position));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                Assert.False(session.MapOpen); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.I));
                yield return null; yield return null;
                Assert.True(session.InventoryOpen); Assert.False(session.MapOpen); Assert.AreEqual(0, Time.timeScale);
                session.CloseInventory();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab)); InputSystem.Update();
                session.GainExperience(20);
                Assert.False(session.MapOpen);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = oldBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor;
#endif
            }
        }

        [UnityTest] public IEnumerator NewAttemptsRerollEverySectorAndClearAllExploration()
        {
            session.StartNewRun(true);
            var previous = new ArenaLayout[4];
            var fog = new MapExploration[4];
            var oldGround = new VoxelTerrain[4];
            var oldSpawn = new Vector3[4];
            var oldStructures = new System.Collections.Generic.IReadOnlyList<Vector3>[4];
            var widths = new[] { 300, 350, 400, 120 };
            for (int stage = 0; stage < 4; stage++)
            {
                session.World.Activate(stage, false);
                var arena = session.World.Current;
                previous[stage] = arena.Layout;
                fog[stage] = arena.Exploration;
                oldGround[stage] = arena.Terrain;
                oldSpawn[stage] = arena.Spawn;
                oldStructures[stage] = arena.Factory?.StructureSites;
                Assert.AreEqual(widths[stage], arena.Terrain.Width);
                Assert.AreEqual(widths[stage], arena.Terrain.Radar.width);
                Assert.AreEqual(widths[stage] / MapExploration.CellSize, arena.Exploration.Fog.width);
                if (stage < 3)
                {
                    Assert.GreaterOrEqual(arena.Factory.StructureSites.Count, widths[stage] * widths[stage] / 4000);
                    var outerQuadrants = new System.Collections.Generic.HashSet<int>();
                    foreach (var site in arena.Factory.StructureSites)
                        if (Mathf.Max(Mathf.Abs(site.x), Mathf.Abs(site.z)) > arena.Terrain.Extent * .6f)
                            outerQuadrants.Add(ArenaLayout.Quadrant(site));
                    Assert.AreEqual(4, outerQuadrants.Count);
                }
                Vector3 farCorner = Vector3.one * (arena.Terrain.Extent - 10);
                fog[stage].Reveal(farCorner);
                Assert.True(fog[stage].IsRevealed(farCorner));
            }
            session.StartNewRun(true);
            for (int stage = 0; stage < 4; stage++)
            {
                session.World.Activate(stage, false);
                var world = session.World.Current;
                Assert.False(fog[stage].IsRevealed(Vector3.one * (world.Terrain.Extent - 10)));
                if (stage < 3)
                {
                    Assert.AreNotEqual(oldSpawn[stage], world.Spawn);
                    CollectionAssert.AreNotEqual(oldStructures[stage], world.Factory.StructureSites);
                    float heightChange = 0;
                    int inset = world.Terrain.Extent - 12;
                    for (int z = -inset; z <= inset; z += 24)
                    for (int x = -inset; x <= inset; x += 24)
                        heightChange = Mathf.Max(heightChange, Mathf.Abs(oldGround[stage].Height(x, z) - world.Terrain.Height(x, z)));
                    Assert.Greater(heightChange, 2f);
                    Physics.SyncTransforms();
                    var site = new Vector3(inset, 30, inset);
                    Assert.True(Physics.Raycast(site, Vector3.down, out var ground, 36f, 1 << 9));
                    Assert.That(ground.point.y, Is.EqualTo(world.Terrain.Height(site.x, site.z)).Within(.02f));
                }
                else
                {
                    Assert.AreSame(oldGround[stage], world.Terrain);
                    Assert.AreEqual(oldSpawn[stage], world.Spawn);
                    Assert.IsNull(world.Factory);
                }
                var layout = world.Layout;
                int expectedPillars = stage == 3 ? 3 : 4 + stage;
                Assert.AreEqual(expectedPillars, layout.RewardPillars.Length);
                Assert.AreEqual(expectedPillars, world.RewardPillars.Length);
                CollectionAssert.AreNotEqual(previous[stage].RewardPillars, layout.RewardPillars);
                foreach (var pillar in world.RewardPillars)
                {
                    Assert.True(pillar.isActiveAndEnabled);
                    Assert.False(pillar.Ready);
                    Assert.True(world.Navigation.Reachable(pillar.transform.position));
                }
                Assert.AreNotEqual(previous[stage].Defense, layout.Defense);
                Assert.AreNotEqual(previous[stage].Elite, layout.Elite);
                Assert.AreNotEqual(previous[stage].Portal, layout.Portal);
                for (int i = 0; i < 3; i++)
                {
                    Assert.AreNotEqual(previous[stage].Beacons[i], layout.Beacons[i]);
                    Assert.False(world.Navigation.Reachable(layout.Beacons[i]));
                    Assert.True(world.Navigation.Reachable(layout.Beacons[i] + Vector3.forward * 4));
                }
                Assert.AreEqual(stage == 3 ? 4 : 12, layout.Terminals.Length);
                var computerQuadrants = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < layout.Terminals.Length; i++)
                {
                    Assert.AreNotEqual(previous[stage].Terminals[i], layout.Terminals[i]);
                    Assert.True(world.Computers[i].isActiveAndEnabled);
                    Assert.False(world.Computers[i].Used);
                    computerQuadrants.Add(ArenaLayout.Quadrant(layout.Terminals[i]));
                    // Terminals block their own cells; their interaction perimeter must remain reachable.
                    Assert.True(world.Navigation.Reachable(layout.Terminals[i] + Vector3.forward * 2.5f) ||
                        world.Navigation.Reachable(layout.Terminals[i] + Vector3.back * 2.5f) ||
                        world.Navigation.Reachable(layout.Terminals[i] + Vector3.right * 2.5f) ||
                        world.Navigation.Reachable(layout.Terminals[i] + Vector3.left * 2.5f));
                }
                Assert.AreEqual(4, computerQuadrants.Count);
                Assert.True(world.Navigation.Reachable(layout.Defense));
                Assert.True(world.Navigation.Reachable(layout.Elite));
                Assert.True(world.Navigation.Reachable(layout.Portal));
                var kept = world.Layout;
                world.Exploration.Reveal(Vector3.zero);
                session.World.Activate(stage, false);
                Assert.AreSame(kept, world.Layout); Assert.True(world.Exploration.IsRevealed(Vector3.zero));
            }
            session.StartNewRun(true);
            yield return null;
        }

        [UnityTest] public IEnumerator FirstSectorFactoryHasSolidCoverAndDoesNotChangeOtherSectors()
        {
            session.BeginRun(true);
            var arena = session.World.Current;
            Assert.NotNull(arena.Factory);
            Assert.GreaterOrEqual(arena.Factory.AssemblyLines, 8);
            Assert.AreEqual(1, arena.Factory.FloorMaterial.GetFloat("_FactoryGrid"));
            Assert.True(arena.Factory.FloorMaterial.enableInstancing);
            var sharedFloor = (Texture2D)arena.Factory.FloorMaterial.GetTexture("_FloorAtlas");
            Assert.NotNull(sharedFloor);
            Assert.Greater(sharedFloor.mipmapCount, 1);
            Assert.AreEqual(TextureWrapMode.Repeat, sharedFloor.wrapMode);
            var accents = new System.Collections.Generic.HashSet<Color>();
            Assert.Greater(arena.Factory.Root.GetComponentsInChildren<Light>().Length, 1);
            Physics.SyncTransforms();
            Assert.True(Physics.Raycast(new Vector3(-5, 1.5f, -5), Vector3.left, out var hit, 8, 1 << 8));
            Assert.True(hit.collider.transform.IsChildOf(arena.Factory.Root));
            Assert.False(arena.Navigation.Reachable(new Vector3(-10, 0, -5)));
            session.World.Activate(1,false);
            Assert.NotNull(session.World.Current.Factory); Assert.True(session.World.Current.Factory.IsViolet);
            session.World.Activate(2,false);
            Assert.NotNull(session.World.Current.Factory); Assert.True(session.World.Current.Factory.IsRed);
            for (int sector = 3; sector < 4; sector++)
            {
                session.World.Activate(sector, false);
                Assert.Null(session.World.Current.Factory);
                foreach (var light in arena.Factory.Root.GetComponentsInChildren<Light>(true)) Assert.False(light.gameObject.activeInHierarchy);
            }
            var sky = RenderSettings.skybox;
            Vector3 moon = ((Vector3)sky.GetVector("_MoonDirection")).normalized;
            float moonRadius = sky.GetFloat("_MoonRadius") * Mathf.Rad2Deg;
            Vector3 moonRight = Vector3.Cross(Vector3.up, moon).normalized;
            Vector3 lowerMoon = Quaternion.AngleAxis(moonRadius, moonRight) * moon;
            var viewRotation = Quaternion.Euler(OrbitFollowCamera.DefaultPitch, 0, 0);
            Vector3 upperMoonInView = Quaternion.Inverse(viewRotation) * (Quaternion.AngleAxis(-moonRadius, moonRight) * moon);
            float verticalFieldOfView = session.FollowCamera.GetComponent<Camera>().fieldOfView;
            Assert.Less(upperMoonInView.y / upperMoonInView.z, Mathf.Tan(verticalFieldOfView * .5f * Mathf.Deg2Rad));
            var boundaryNames = new[] { "Límite norte", "Límite sur", "Límite este", "Límite oeste" };
            for (int sector = 0; sector < 4; sector++)
            {
                session.World.Activate(sector, false);
                var current = session.World.Current;
                var floor = System.Array.Find(current.Root.GetComponentsInChildren<MeshRenderer>(),
                    renderer => renderer.name.StartsWith("Terrazas "));
                Assert.NotNull(floor);
                Assert.AreSame(sharedFloor, floor.sharedMaterial.GetTexture("_FloorAtlas"));
                Color accent = floor.sharedMaterial.GetColor("_FloorLight");
                Assert.True(accents.Add(accent));
                var renderers = current.Root.GetComponentsInChildren<MeshRenderer>();
                var wall = System.Array.Find(renderers, renderer => renderer.name == "Límite norte");
                var equipment = System.Array.Find(renderers, renderer => renderer.name.StartsWith(
                    sector == 3 ? "Restos en la ladera" : "Cinta de ensamblaje"));
                Assert.NotNull(wall);
                Assert.NotNull(equipment);
                Assert.AreEqual(2, wall.sharedMaterial.GetFloat("_IndustrialMetal"));
                Assert.AreEqual(1, equipment.sharedMaterial.GetFloat("_IndustrialMetal"));
                Assert.AreEqual(0, equipment.sharedMaterial.GetFloat("_FactoryGrid"));
                Assert.AreEqual(accent, wall.sharedMaterial.GetColor("_FloorLight"));
                Assert.AreEqual(accent, equipment.sharedMaterial.GetColor("_FloorLight"));
                Physics.SyncTransforms();
                foreach (string boundary in boundaryNames)
                {
                    var renderer = System.Array.Find(renderers, candidate => candidate.name == boundary);
                    Assert.NotNull(renderer, boundary);
                    var collider = renderer.GetComponent<BoxCollider>();
                    Assert.AreEqual(12f, collider.bounds.size.y, .01f, boundary);
                    Assert.AreEqual(2f, Mathf.Min(collider.bounds.size.x, collider.bounds.size.z), .01f, boundary);
                }
                Vector3 viewOrigin = current.Terrain.Ground(0, 0) + Vector3.up * 1.4f + viewRotation * Vector3.back * 8;
                Assert.False(wall.GetComponent<BoxCollider>().Raycast(new Ray(viewOrigin, lowerMoon), out _, 300),
                    "El borde inferior de la luna debe verse por encima del perímetro desde el centro del sector.");
                var cabinet = current.Computers[0].GetComponent<MeshRenderer>();
                var scrap = current.ScrapPiles[0].transform.Find("Escombros voxel").GetComponent<MeshRenderer>();
                Assert.AreSame(equipment.sharedMaterial, cabinet.sharedMaterial);
                Assert.AreSame(equipment.sharedMaterial, scrap.sharedMaterial);
                foreach (var pillar in current.RewardPillars)
                    Assert.AreSame(equipment.sharedMaterial, pillar.GetComponent<MeshRenderer>().sharedMaterial);
                if (current.Final != null)
                {
                    foreach (var pillar in current.Final.Pillars)
                        Assert.AreSame(equipment.sharedMaterial, pillar.GetComponentInChildren<MeshRenderer>().sharedMaterial);
                }
            }
            session.StartNewRun(true);
            yield return null;
        }

        [UnityTest] public IEnumerator FullCampaignKeepsInventoryAndEndsInVictory()
        {
            session.StartNewRun(true); session.DebugInvulnerability(); session.DebugFullArsenal(); session.DebugItem(0);
            var stats = session.Stats; var progression = session.Progression; float max = session.PlayerHealth.Maximum;
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(i, session.Campaign.StageIndex);
                var arena = session.World.Current;
                Assert.AreEqual(i == 3 ? 4 : 12, arena.Layout.Terminals.Length);
                Assert.AreEqual(i == 3 ? 8 : 24, arena.Layout.ScrapSites.Length);
                foreach (var pile in arena.ScrapPiles) Assert.True(pile.isActiveAndEnabled);
                session.DebugTimer(); if (i < 3) { session.Campaign.MarkBossSpawned(); session.Campaign.MarkBossDefeated(); }
                if (i == 3) { Assert.NotNull(session.Boss); Assert.False(session.Campaign.PortalReady); FinalArenaTests.DisablePillars(session); session.DamageEnemy(session.Boss, 1000000); }
                Assert.True(session.Campaign.PortalReady); session.DebugTeleportPortal(); Assert.True(session.TryEnterPortal());
                while (session.State == RunState.Transitioning) yield return null;
                Assert.AreSame(stats, session.Stats); Assert.AreSame(progression, session.Progression);
                Assert.AreEqual(4, session.Stats.WeaponCount); Assert.AreEqual(1, session.Stats.ItemCount(0)); Assert.AreEqual(max, session.PlayerHealth.Maximum);
            }
            Assert.AreEqual(RunState.Victory, session.State); Assert.AreEqual(0, Time.timeScale);
            session.BeginRun(false); Assert.AreEqual(0, session.Campaign.StageIndex); Assert.AreEqual(1, session.Stats.WeaponCount); Assert.AreEqual(0, session.Stats.StrengthCount); Assert.AreEqual(0, session.Stats.ItemCount(0)); Assert.AreEqual(1, session.Progression.Level);
        }
        [UnityTest] public IEnumerator DeathAndRestartDiscardAllProgress()
        {
            session.StartNewRun(true);
            session.DebugFullArsenal();
            session.DebugItem(0);
            var camera = session.FollowCamera.GetComponent<Camera>();
            int worldMask = camera.cullingMask;
            var worldClear = camera.clearFlags;
            var robot = session.Player.transform.Find("Robot articulado");
            Quaternion upright = robot.localRotation;
            var body = robot.Find("Torso/Peto").GetComponent<MeshRenderer>();
            int bodyLayer = body.gameObject.layer;
            double elapsed = session.Campaign.TotalSeconds;

            session.PlayerHealth.ApplyDamage(99999);
            Assert.AreEqual(RunState.DeathSequence, session.State);
            Assert.Zero(Time.timeScale);
            Assert.IsEmpty(session.Enemies);
            Assert.False(session.TryContinueFromDeath());
            Assert.False(session.CanContinueDeath);
            float deadline = Time.realtimeSinceStartup + 8;
            while (!session.CanContinueDeath && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.True(session.CanContinueDeath);
            Assert.True(Cursor.visible);
            Assert.AreEqual(CameraClearFlags.SolidColor, camera.clearFlags);
            Assert.AreEqual(Color.black, camera.backgroundColor);
            Assert.AreEqual(1 << body.gameObject.layer, camera.cullingMask);
            Assert.AreNotEqual(worldMask, camera.cullingMask);
            Assert.Greater(Quaternion.Angle(upright, robot.localRotation), 60f);
            yield return null;
            Assert.AreEqual(RunState.DeathSequence, session.State);
            Assert.AreEqual(elapsed, session.Campaign.TotalSeconds);

            Assert.True(session.TryContinueFromDeath());
            Assert.AreEqual(RunState.Dead, session.State);
            Assert.AreEqual(worldMask, camera.cullingMask);
            Assert.AreEqual(worldClear, camera.clearFlags);
            Assert.AreEqual(bodyLayer, body.gameObject.layer);
            Assert.True(session.FollowCamera.enabled);
            Assert.False(session.TryContinueFromDeath());

            session.BeginRun(false);
            Assert.AreEqual(RunState.Playing, session.State);
            Assert.AreEqual(1, session.Stats.WeaponCount);
            Assert.AreEqual(0, session.Stats.ItemCount(0));
            Assert.AreEqual(session.Settings.playerHealth, session.PlayerHealth.Maximum);
            session.PlayerHealth.ApplyDamage(99999);
            deadline = Time.realtimeSinceStartup + 5;
            while (session.FollowCamera.enabled && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.False(session.FollowCamera.enabled);
            session.ReturnToMenu();
            Assert.AreEqual(RunState.MainMenu, session.State);
            Assert.AreEqual(worldMask, camera.cullingMask);
            Assert.AreEqual(bodyLayer, body.gameObject.layer);
            Assert.True(session.FollowCamera.enabled);
            Assert.False(session.CanContinueDeath);
        }
        [UnityTest] public IEnumerator OrbitCameraReachesNinetyDegreesAndKeepsItsHeading()
        {
            var background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                session.BeginRun(true);
                session.Weapon.enabled = false;
                var follow = session.FollowCamera;
                follow.Snap(30);
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(0, -4000) });
                yield return null;
                yield return null;

                Assert.Less(Vector3.Angle(follow.transform.forward, Vector3.down), .1f);
                Assert.Less(Vector3.Angle(follow.transform.right, Quaternion.Euler(0, 30, 0) * Vector3.right), .1f);
                Vector3 firstRight = follow.transform.right;
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(250, 0) });
                yield return null;
                yield return null;

                Assert.Less(Vector3.Angle(follow.transform.forward, Vector3.down), .1f);
                Assert.Greater(Vector3.Angle(firstRight, follow.transform.right), 5f);
                Assert.Less(Vector3.Angle(follow.transform.right, Quaternion.Euler(0, follow.Yaw, 0) * Vector3.right), .1f);
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(0, 4000) });
                yield return null;
                yield return null;

                Vector3 heading = Quaternion.Euler(0, follow.Yaw, 0) * Vector3.forward;
                Assert.AreEqual(8f, Vector3.Angle(follow.transform.forward, heading), .1f);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
#endif
            }
        }

        [UnityTest] public IEnumerator RobotWalkMovesLimbsAndStopsWhenPausedOrBlocked()
        {
            var oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var oldEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                session.BeginRun(true);
                session.Weapon.enabled = false;
                var locomotion = session.Player.GetComponent<RobotLocomotion>();
                Assert.NotNull(locomotion);
                var visual = session.Player.transform.Find("Robot articulado");
                var hip = visual.Find("Cadera Izquierda");
                var shoulder = visual.Find("Torso/Hombro Izquierda");
                var start = session.Player.transform.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                InputSystem.Update();
                Assert.True(keyboard.wKey.isPressed);
                Assert.Greater(session.GetComponent<PrototypeInput>().Move.y, .5f);
                float legMotion = 0, armMotion = 0;
                for (int frame = 0; frame < 24; frame++)
                {
                    yield return null;
                    legMotion = Mathf.Max(legMotion, Quaternion.Angle(Quaternion.identity, hip.localRotation));
                    armMotion = Mathf.Max(armMotion, Quaternion.Angle(Quaternion.identity, shoulder.localRotation));
                }
                Assert.Greater(session.Player.transform.position.z - start.z, .25f);
                Assert.Greater(legMotion, 12);
                Assert.Greater(armMotion, 8);
                session.OpenInventory();
                Quaternion pausedHip = hip.localRotation;
                for (int frame = 0; frame < 5; frame++) yield return null;
                Assert.Less(Quaternion.Angle(pausedHip, hip.localRotation), .001f);
                session.CloseInventory();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                for (int frame = 0; frame < 45; frame++) yield return null;
                Assert.Less(locomotion.MovementWeight, .02f);
                Assert.Less(Quaternion.Angle(Quaternion.identity, hip.localRotation), 1);

                session.Player.Teleport(new Vector3(0, .05f, 8));
                Assert.AreEqual(0, locomotion.MovementWeight);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                InputSystem.Update();
                for (int frame = 0; frame < 50; frame++) yield return null;
                Assert.Less(session.Player.transform.position.z, 8.2f);
                Assert.Less(locomotion.MovementWeight, .02f, "El robot debe detener la marcha al empujar una pared.");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = oldBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorInput;
#endif
            }
        }
        [UnityTest] public IEnumerator GroundAnimationKeepsPaceWithSlowAndBoostedMotion()
        {
            session.StartNewRun(true, RobotChassisId.AeroX);
            var gait = session.Player.GetComponent<RobotLocomotion>();
            var rig = session.Player.transform.Find("Robot articulado");
            var leftHip = rig.Find("Cadera Izquierda");
            var rightHip = rig.Find("Cadera Derecha");
            var chassis = new[] { RobotChassisId.Centinela, RobotChassisId.AeroX,
                RobotChassisId.Pyros, RobotChassisId.Azel, RobotChassisId.BioCore };

            foreach (var id in chassis)
            {
                int slow = CountChanges(id, 3);
                int fast = CountChanges(id, 12);
                Assert.Greater(slow, 0, "Debe animarse al avanzar lentamente: " + id);
                Assert.Greater(fast, slow, "El ritmo debe subir con la velocidad: " + id);
            }
            Assert.Greater(CountChanges(RobotChassisId.Centinela, 12), CountChanges(RobotChassisId.Centinela, 8));

            for (int i = 0; i < 60; i++)
                gait.Tick(Vector3.zero, 1f / 60, false, true);
            Assert.Less(gait.MovementWeight, .01f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, leftHip.localRotation), 1f);

            gait.ResetPose();
            const float poseStep = 1f / 120;
            gait.Tick(Vector3.zero, poseStep, false, true, chassis: RobotChassisId.AeroX);
            Vector3 idleLeft = rig.InverseTransformPoint(gait.HeelPosition(false));
            Vector3 idleRight = rig.InverseTransformPoint(gait.HeelPosition(true));
            float leftRecovery = 0, rightRecovery = 0, sharedLift = 0;
            for (int i = 0; i < 360; i++)
            {
                gait.Tick(Vector3.forward * (7.5f * poseStep), poseStep, false, true, chassis: RobotChassisId.AeroX);
                float leftLift = rig.InverseTransformPoint(gait.HeelPosition(false)).y - idleLeft.y;
                float rightLift = rig.InverseTransformPoint(gait.HeelPosition(true)).y - idleRight.y;
                leftRecovery = Mathf.Max(leftRecovery, leftLift);
                rightRecovery = Mathf.Max(rightRecovery, rightLift);
                sharedLift = Mathf.Max(sharedLift, Mathf.Min(leftLift, rightLift));
            }
            Assert.Greater(leftRecovery, .025f);
            Assert.Greater(rightRecovery, .025f);
            Assert.Less(sharedLift, .012f, "Siempre debe quedar un patín de apoyo.");
            for (int i = 0; i < 120; i++)
                gait.Tick(Vector3.zero, poseStep, false, true, chassis: RobotChassisId.AeroX);
            Assert.That(Vector3.Distance(idleLeft, rig.InverseTransformPoint(gait.HeelPosition(false))), Is.LessThan(.002f));
            Assert.That(Vector3.Distance(idleRight, rig.InverseTransformPoint(gait.HeelPosition(true))), Is.LessThan(.002f));
            yield return null;

            int CountChanges(RobotChassisId id, float speed)
            {
                gait.ResetPose();
                const float dt = 1f / 120;
                int changes = 0, lastSide = 0;
                for (int i = 0; i < 360; i++)
                {
                    gait.Tick(Vector3.forward * (speed * dt), dt, false, true, chassis: id);
                    float separation = id == RobotChassisId.AeroX
                        ? rig.InverseTransformVector(gait.HeelPosition(false) - gait.HeelPosition(true)).z
                        : (leftHip.localRotation * Vector3.down).z - (rightHip.localRotation * Vector3.down).z;
                    if (Mathf.Abs(separation) < .02f) continue;
                    int side = separation > 0 ? 1 : -1;
                    if (lastSide != 0 && side != lastSide) changes++;
                    lastSide = side;
                }
                return changes;
            }
        }

        [UnityTest] public IEnumerator HangarAnimatesEachAdvancedChassisWithoutMovingThePlayer()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Se necesita la vista 3D.");
            var hud = session.GetComponent<PrototypeHUD>();
            var player = session.Player.transform;
            Vector3 initialPosition = player.position;
            hud.OpenCharacterSelection(true);
            foreach (var id in new[] { RobotChassisId.AeroX, RobotChassisId.TeslaV, RobotChassisId.Pyros, RobotChassisId.Azel, RobotChassisId.BioCore })
            {
                hud.SelectChassis(id);
                yield return null; yield return null;
                var model = GameObject.Find("Modelo de exposición").transform;
                var torso = model.Find("Torso");
                var arm = torso.Find("Hombro Izquierda");
                var rightArm = torso.Find("Hombro Derecha");
                var locomotion = model.GetComponent<RobotLocomotion>();
                var leftBoot = model.Find("Cadera Izquierda/Rodilla Izquierda/Patín");
                var rightBoot = model.Find("Cadera Derecha/Rodilla Derecha/Patín");
                if (id == RobotChassisId.AeroX)
                {
                    Assert.IsNotNull(leftBoot);
                    Assert.IsNotNull(rightBoot);
                }
                else
                {
                    Assert.IsFalse(leftBoot != null && leftBoot.gameObject.activeSelf);
                    Assert.IsFalse(rightBoot != null && rightBoot.gameObject.activeSelf);
                }
                Vector3 leftRest = model.InverseTransformPoint(locomotion.HeelPosition(false));
                Vector3 rightRest = model.InverseTransformPoint(locomotion.HeelPosition(true));
                Vector3 torsoRest = torso.localPosition;
                var idleTorso = torso.localRotation;
                var idleArm = arm.localRotation;
                hud.ToggleMovementPreview();
                float moveAngle = 0, maxLateralDrift = 0, maxHeelHeightChange = 0, deepestCrouch = 0;
                float leftBodyLean = 0, rightBodyLean = 0;
                float maxBootTilt = 0;
                bool leftStrokeCoordinated = false, rightStrokeCoordinated = false;
                float deadline = Time.unscaledTime + (id == RobotChassisId.AeroX ? 1.65f : .32f);
                while (Time.unscaledTime < deadline)
                {
                    yield return null;
                    moveAngle = Mathf.Max(moveAngle, Quaternion.Angle(idleTorso, torso.localRotation), Quaternion.Angle(idleArm, arm.localRotation));
                    if (id == RobotChassisId.AeroX)
                    {
                        Vector3 leftSlide = model.InverseTransformPoint(locomotion.HeelPosition(false)) - leftRest;
                        Vector3 rightSlide = model.InverseTransformPoint(locomotion.HeelPosition(true)) - rightRest;
                        maxLateralDrift = Mathf.Max(maxLateralDrift, Mathf.Abs(leftSlide.x), Mathf.Abs(rightSlide.x));
                        maxHeelHeightChange = Mathf.Max(maxHeelHeightChange, Mathf.Abs(leftSlide.y), Mathf.Abs(rightSlide.y));
                        maxBootTilt = Mathf.Max(maxBootTilt, Vector3.Angle(model.up, leftBoot.up), Vector3.Angle(model.up, rightBoot.up));
                        Vector3 torsoShift = torso.localPosition - torsoRest;
                        deepestCrouch = Mathf.Max(deepestCrouch, -torsoShift.y);
                        leftBodyLean = Mathf.Max(leftBodyLean, -torsoShift.x);
                        rightBodyLean = Mathf.Max(rightBodyLean, torsoShift.x);
                        float leftArmDirection = (arm.localRotation * Vector3.down).z;
                        float rightArmDirection = (rightArm.localRotation * Vector3.down).z;
                        leftStrokeCoordinated |= leftSlide.z < -.14f && rightSlide.z > .14f &&
                            leftArmDirection > .1f && rightArmDirection < -.1f;
                        rightStrokeCoordinated |= rightSlide.z < -.14f && leftSlide.z > .14f &&
                            rightArmDirection > .1f && leftArmDirection < -.1f;
                    }
                }
                Assert.Greater(moveAngle, 7f, "Falta la pose de desplazamiento de " + id);
                if (id == RobotChassisId.AeroX)
                {
                    Assert.Less(maxLateralDrift, .005f, "Los talones de Aero-X deben conservar su posición lateral.");
                    Assert.Less(maxHeelHeightChange, .065f, "Los propulsores de Aero-X deben mantenerse cerca del suelo.");
                    Assert.Less(maxBootTilt, 8f, "El tobillo debe mantener el patín casi horizontal cuando se dobla la rodilla.");
                    Assert.Greater(deepestCrouch, .075f, "Aero-X debe agacharse al transferir el peso.");
                    Assert.Greater(Mathf.Min(leftBodyLean, rightBodyLean), .035f, "El torso debe cargar el peso sobre ambos apoyos.");
                    Assert.IsTrue(leftStrokeCoordinated && rightStrokeCoordinated,
                        "Aero-X debe alternar ambos brazos y piernas al deslizarse hacia delante y hacia atrás.");
                }
                var walkTorso = torso.localRotation;
                float evadeAngle = 0;
                hud.PlayEvasionPreview();
                deadline = Time.unscaledTime + .32f;
                while (Time.unscaledTime < deadline)
                {
                    yield return null;
                    evadeAngle = Mathf.Max(evadeAngle, Quaternion.Angle(walkTorso, torso.localRotation), Quaternion.Angle(idleArm, arm.localRotation));
                }
                Assert.Greater(evadeAngle, 12f, "Falta la pose de evasión de " + id);
            }
            Assert.AreEqual(RunState.MainMenu, session.State);
            Assert.AreEqual(initialPosition, player.position);
            Assert.AreEqual(RobotChassisId.Centinela, session.SelectedChassis);
        }

        [UnityTest] public IEnumerator ChassisEvasionsUseTheirOwnMovementAndCombatRules()
        {
            var background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            GameObject wall = null;
            try
            {
                yield return PrepareChassis(RobotChassisId.AeroX);
                var player = session.Player;
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.layer = 8;
                wall.transform.position = new Vector3(2.15f, 1.2f, 0);
                wall.transform.localScale = new Vector3(.45f, 3, 2);
                Physics.SyncTransforms();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftShift));
                yield return null;
                Assert.Greater(player.transform.position.x, 3.8f, "Aero-X debe atravesar una pared fina.");
                float health = session.PlayerHealth.Current;
                session.ReceiveDamage(20);
                Assert.AreEqual(health, session.PlayerHealth.Current);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                player.Teleport(new Vector3(0, .05f, 0));
                wall.transform.localScale = new Vector3(1.8f, 3, 2);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.1f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftShift));
                yield return null;
                Assert.Less(player.transform.position.x, 1.27f, "Aero-X debe quedarse delante de una pared gruesa.");
                Object.Destroy(wall);
                wall = null;

                yield return PrepareChassis(RobotChassisId.TeslaV);
                var departure = SpawnStationary(new Vector3(-1.7f, .05f, 0));
                var landing = SpawnStationary(new Vector3(5f, .05f, 1.5f));
                health = session.PlayerHealth.Current;
                session.ReceiveGroundDamage(20);
                Assert.AreEqual(health, session.PlayerHealth.Current);
                float landingHealth = landing.Health.Current;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftShift));
                yield return null;
                Assert.IsTrue(player.IsJumping);
                Assert.IsTrue(departure.IsStunned);
                float deadline = Time.time + 1.5f;
                while (player.IsJumping && Time.time < deadline) yield return null;
                Assert.IsFalse(player.IsJumping);
                Assert.Greater(player.transform.position.x, 3);
                Assert.Less(landing.Health.Current, landingHealth);
                Assert.IsTrue(landing.IsStunned);

                yield return PrepareChassis(RobotChassisId.Pyros);
                var displaced = SpawnStationary(new Vector3(-2.1f, .05f, 0));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftShift));
                yield return new WaitForSeconds(.12f);
                Assert.Greater(player.transform.position.x, 1);
                Assert.Less(displaced.transform.position.x, -2.5f);

                yield return PrepareChassis(RobotChassisId.Azel);
                var beamTarget = SpawnStationary(new Vector3(-5, .05f, 0));
                float beforeBeam = beamTarget.Health.Current;
                var weapon = session.Weapon.Runtime(WeaponId.CobaltStinger);
                weapon.Tick(.01f);
                Assert.Less(beamTarget.Health.Current, beforeBeam);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
                yield return null;
                health = session.PlayerHealth.Current;
                session.ReceiveDamage(20);
                Assert.AreEqual(health, session.PlayerHealth.Current);
                float healthBeforeRefire = beamTarget.Health.Current;
                weapon.Tick(0);
                Assert.Less(beamTarget.Health.Current, healthBeforeRefire);

                yield return PrepareChassis(RobotChassisId.BioCore);
                var inPuddle = SpawnStationary(new Vector3(0, .05f, 2.6f));
                float beforePuddle = inPuddle.Health.Current;
                health = session.PlayerHealth.Current;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftShift));
                yield return new WaitForSeconds(.48f);
                Assert.IsTrue(player.IsDodging);
                session.ReceiveDamage(20);
                Assert.AreEqual(health, session.PlayerHealth.Current);
                Assert.That(player.transform.position.x, Is.EqualTo(0).Within(.02f));
                Assert.Less(inPuddle.Health.Current, beforePuddle);
                Assert.NotNull(GameObject.Find("Foso tóxico"));
            }
            finally
            {
                if (wall != null) Object.Destroy(wall);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
#endif
            }

            IEnumerator PrepareChassis(RobotChassisId id)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                session.StartNewRun(true, id);
                session.BeginRun(true);
                session.Weapon.enabled = false;
                for (int i = session.Enemies.Count - 1; i >= 0; i--) session.RemoveLostEnemy(session.Enemies[i]);
                session.Player.Teleport(new Vector3(0, .05f, 0));
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.12f);
            }

            EnemyController SpawnStationary(Vector3 position)
            {
                var enemy = session.RentEnemy();
                Assert.NotNull(enemy);
                enemy.Initialize(session, position, true, 5);
                Physics.SyncTransforms();
                return enemy;
            }
        }

        [UnityTest] public IEnumerator SpaceMakesOnlyThePlayerJumpAndAnimateUntilLanding()
        {
            var oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var oldEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                session.BeginRun(true); session.Weapon.enabled = false; session.DebugInvulnerability();
                for (int i = session.Enemies.Count - 1; i >= 0; i--) session.RemoveLostEnemy(session.Enemies[i]);
                var enemy = session.RentEnemy();
                enemy.Initialize(session, new Vector3(0,.05f,-7), false, 1, EnemyKind.Basic);
                var player = session.Player;
                var visual = player.transform.Find("Robot articulado");
                var knee = visual.Find("Cadera Izquierda/Rodilla Izquierda");
                var shoulder = visual.Find("Torso/Hombro Izquierda");
                var torso = visual.Find("Torso");
                yield return new WaitForSeconds(.12f);
                float floor = player.transform.position.y, rest = torso.localPosition.y;
                float enemyFloor = enemy.transform.position.y;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return null;
                Assert.True(player.IsJumping);
                yield return new WaitForSeconds(.15f);
                Assert.Greater(Quaternion.Angle(Quaternion.identity, knee.localRotation), 15);
                Assert.Greater(Quaternion.Angle(Quaternion.identity, shoulder.localRotation), 15);
                session.OpenInventory();
                Vector3 paused = player.transform.position; Quaternion pose = knee.localRotation;
                yield return new WaitForSecondsRealtime(.12f);
                Assert.AreEqual(paused,player.transform.position); Assert.AreEqual(pose,knee.localRotation);
                session.CloseInventory();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                float peak = player.transform.position.y, enemyPeak = enemyFloor;
                float deadline = Time.realtimeSinceStartup + 4;
                while (player.IsJumping && Time.realtimeSinceStartup < deadline)
                {
                    peak = Mathf.Max(peak,player.transform.position.y);
                    enemyPeak = Mathf.Max(enemyPeak,enemy.transform.position.y);
                    yield return null;
                }
                Assert.False(player.IsJumping);
                Assert.That(peak-floor, Is.EqualTo(session.Settings.jumpHeight).Within(.16f));
                Assert.That(enemyPeak-enemyFloor, Is.LessThan(.1f));
                float lowestTorso = torso.localPosition.y;
                deadline = Time.time + .32f;
                while (Time.time < deadline)
                {
                    lowestTorso = Mathf.Min(lowestTorso,torso.localPosition.y);
                    Assert.False(player.IsJumping,"Mantener Espacio no debe repetir el salto al aterrizar.");
                    yield return null;
                }
                Assert.Less(lowestTorso,rest-.035f);
                Assert.That(torso.localPosition.y,Is.EqualTo(rest).Within(.02f));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = oldBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorInput;
#endif
            }
        }
        [UnityTest] public IEnumerator XpChoicesPauseAndCannotBeDoubleConsumed()
        {
            session.StartNewRun(true);
            var sources = session.GetComponent<GameAudio>().GetComponents<AudioSource>();
            var rewardMusic = System.Array.Find(sources, source => source.clip != null && source.clip.name == "RewardLoop");
            var combat = System.Array.Find(sources, source => source.clip != null && source.clip.name == "NormalLoop");
            Assert.NotNull(rewardMusic);
            Assert.NotNull(combat);
            Assert.False(rewardMusic.isPlaying);

            session.GainExperience(100);
            Assert.AreEqual(RunState.ChoosingUpgrade, session.State);
            Assert.AreEqual(4, session.Progression.PendingChoices);
            Assert.True(rewardMusic.isPlaying && rewardMusic.loop);
            Assert.False(combat.isPlaying);
            double time = session.Campaign.TotalSeconds; yield return null; Assert.AreEqual(time, session.Campaign.TotalSeconds);
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(3, session.Options.Count);
                Assert.True(rewardMusic.isPlaying);
                session.Choose(0);
            }
            Assert.AreEqual(RunState.Playing, session.State); session.Choose(0); Assert.AreEqual(0, session.Progression.PendingChoices);
            Assert.False(rewardMusic.isPlaying);
            Assert.True(combat.isPlaying);
        }
        [UnityTest] public IEnumerator EnemiesWalkAndRestoreTheirAppearanceWhenReused()
        {
            session.BeginRun(true);
            session.Weapon.enabled = false;
            var enemy = session.RentEnemy();
            enemy.Initialize(session, new Vector3(4, .05f, -4), false, 20);
            var gait = enemy.GetComponent<RobotLocomotion>();
            Assert.NotNull(gait);
            var rig = enemy.transform.Find("Robot enemigo");
            var hip = rig.Find("Cadera Izquierda");
            var shoulder = rig.Find("Torso/Hombro Izquierda");
            Vector3 start = enemy.transform.position;
            float legMotion = 0, armMotion = 0;
            for (int frame = 0; frame < 30; frame++)
            {
                yield return null;
                legMotion = Mathf.Max(legMotion, Quaternion.Angle(Quaternion.identity, hip.localRotation));
                armMotion = Mathf.Max(armMotion, Quaternion.Angle(Quaternion.identity, shoulder.localRotation));
            }
            Assert.Greater(Vector3.Distance(start, enemy.transform.position), .1f);
            Assert.Greater(legMotion, 18);
            Assert.Greater(armMotion, 14);
            session.OpenInventory();
            Quaternion pose = hip.localRotation;
            for (int frame = 0; frame < 5; frame++) yield return null;
            Assert.Less(Quaternion.Angle(pose, hip.localRotation), .001f);
            session.CloseInventory();
            session.RemoveLostEnemy(enemy);

            foreach (EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind)))
            {
                var reused = session.RentEnemy();
                Assert.AreSame(enemy, reused);
                reused.Initialize(session, new Vector3(4, .05f, -4), true, 1, kind);
                var crown = rig.Find("Corona flotante");
                var skull = rig.Find("Calavera roja flotante");
                if (kind == EnemyKind.Basic) Assert.AreEqual(25, reused.Health.Maximum);
                if (kind == EnemyKind.Runner) Assert.AreEqual(17, reused.Health.Maximum);
                if (kind == EnemyKind.Elite)
                {
                    Assert.AreEqual(140, reused.Health.Maximum);
                    Assert.IsNotNull(crown);
                    Assert.True(crown.gameObject.activeInHierarchy);
                    var bodyRenderer = rig.Find("Torso/Blindaje y nucleo").GetComponent<MeshRenderer>();
                    Assert.Greater(crown.position.y, bodyRenderer.bounds.max.y);
                    float restingHeight = crown.localPosition.y;
                    reused.GetComponent<EnemyVisual>().Tick(Vector3.zero, .25f, false, true, Vector3.zero);
                    Assert.Greater(crown.localPosition.y, restingHeight);
                    Assert.Greater(Quaternion.Angle(crown.localRotation, Quaternion.identity), 10f);
                }
                else if (crown != null) Assert.False(crown.gameObject.activeSelf);
                if (kind == EnemyKind.Miniboss) Assert.IsTrue(skull != null && skull.gameObject.activeInHierarchy);
                else if (skull != null) Assert.False(skull.gameObject.activeSelf);
                if (kind == EnemyKind.Sniper || kind == EnemyKind.Kamikaze)
                {
                    bool sniper = kind == EnemyKind.Sniper;
                    var visual = reused.GetComponent<EnemyVisual>();
                    Assert.AreEqual(sniper, visual.IsSniper);
                    Assert.AreEqual(!sniper, visual.IsKamikaze);
                    Assert.False(rig.gameObject.activeSelf);
                    var model = reused.transform.Find(sniper ? "Francotirador" : "Kamikaze monorrueda");
                    Assert.IsNotNull(model);
                    Assert.IsNotNull(model.Find(sniper ? "Ojo óptico" : "Rueda central"));
                    Assert.IsNotNull(model.Find(sniper ? "Brazo derecho y mira/Cañón de precisión" : "Chasis fijo/Núcleo carmesí"));
                    Assert.Greater(reused.GetComponent<CharacterController>().height, sniper ? 3f : 2.2f);
                    session.RemoveLostEnemy(reused);
                    reused = session.RentEnemy();
                    reused.Initialize(session, new Vector3(4, .05f, -4), true, 20, EnemyKind.Basic);
                    Assert.False(model.gameObject.activeSelf);
                    Assert.True(rig.gameObject.activeSelf);
                    session.RemoveLostEnemy(reused);
                    continue;
                }
                Assert.AreEqual(0, gait.MovementWeight);
                Assert.Less(Quaternion.Angle(Quaternion.identity, hip.localRotation), .001f);
                if (kind == EnemyKind.Miniboss)
                {
                    var visual = reused.GetComponent<EnemyVisual>();
                    var knee = hip.Find("Rodilla Izquierda");
                    const float step = 1f / 120;
                    float strongestStep = 0, strongestBend = 0;
                    bool counterSwing = false;
                    for (int frame = 0; frame < 240; frame++)
                    {
                        visual.Tick(Vector3.forward * (reused.MovementSpeed * step), step, false, true, Vector3.forward);
                        float leg = (hip.localRotation * Vector3.down).z;
                        float arm = (shoulder.localRotation * Vector3.down).z;
                        strongestStep = Mathf.Max(strongestStep, Mathf.Abs(leg));
                        strongestBend = Mathf.Max(strongestBend, Quaternion.Angle(Quaternion.identity, knee.localRotation));
                        counterSwing |= leg * arm < -.08f;
                    }
                    Assert.Greater(strongestStep, .4f, "El tamaño del minijefe no debe diluir la zancada.");
                    Assert.Greater(strongestBend, 30);
                    Assert.True(counterSwing);
                    for (int i = 0; i < 60; i++)
                        visual.Tick(Vector3.zero, 1f / 60, false, true, Vector3.forward);
                    Assert.AreEqual(0, gait.MovementWeight);
                }
                var body = rig.Find("Torso/Blindaje y nucleo").GetComponent<MeshFilter>().sharedMesh;
                Assert.AreSame(session.Art.enemies[(int)(kind == EnemyKind.Miniboss ? EnemyKind.Tank : kind)], body);
                bool hasRedCore = false;
                foreach (var color in body.colors32)
                {
                    if (color.a == 255 && color.r == VoxelPalette.EnemyCore.r &&
                        color.g == VoxelPalette.EnemyCore.g && color.b == VoxelPalette.EnemyCore.b) hasRedCore = true;
                }
                Assert.True(hasRedCore);
                var rightArm = rig.Find("Torso/Hombro Derecha/Codo Derecha/Antebrazo Derecha").GetComponent<MeshFilter>();
                Assert.AreSame(kind == EnemyKind.Gunner || kind == EnemyKind.Boss ? session.Art.enemyGunForearm : session.Art.enemyRightForearm,
                    rightArm.sharedMesh);
                var renderers = reused.GetComponentsInChildren<MeshRenderer>();
                Assert.AreEqual(kind == EnemyKind.Boss ? 5 : kind == EnemyKind.Gunner ? 6 :
                    kind is EnemyKind.Elite or EnemyKind.Miniboss ? 10 : 9, renderers.Length);
                Assert.AreEqual(kind == EnemyKind.Boss, reused.GetComponent<EnemyVisual>().IsTank);
                Assert.AreEqual(kind == EnemyKind.Gunner, reused.GetComponent<EnemyVisual>().IsDrone);
                Assert.AreEqual(kind != EnemyKind.Boss && kind != EnemyKind.Gunner, rig.gameObject.activeSelf);
                foreach (var renderer in renderers)
                    Assert.AreSame(renderer.transform == crown || renderer.transform == skull ||
                        renderer.GetComponent<MeshFilter>().sharedMesh == session.Art.droneExhaust
                        ? session.Art.surface : session.Art.enemySurface, renderer.sharedMaterial);
                session.RemoveLostEnemy(reused);
            }
        }
        [UnityTest] public IEnumerator ComputerCancelKeepsOffersAndUseIsSingle()
        {
            session.StartNewRun(true); var terminal = session.World.Current.Computers[session.World.Current.Computers.Length - 1];
            var sources = session.GetComponent<GameAudio>().GetComponents<AudioSource>();
            var rewardMusic = System.Array.Find(sources, source => source.clip != null && source.clip.name == "RewardLoop");
            var combat = System.Array.Find(sources, source => source.clip != null && source.clip.name == "NormalLoop");
            Assert.NotNull(rewardMusic);
            Assert.NotNull(combat);
            Assert.False(rewardMusic.isPlaying);
            var screen = terminal.transform.Find("Pantalla").GetComponent<MeshRenderer>();
            Assert.True(screen.enabled);
            Assert.AreSame(session.Art.terminalSurface, screen.sharedMaterial);
            Assert.That(terminal.GetComponent<BoxCollider>().size.y, Is.EqualTo(2.5f).Within(.001f));
            var at = terminal.transform.position;
            session.Player.Teleport(session.World.Current.Terrain.Ground(at.x, at.z - 2) + Vector3.up * .05f);
            Physics.SyncTransforms(); session.TryOpenComputer(terminal);
            Assert.AreEqual(RunState.ChoosingItem, session.State);
            Assert.False(combat.isPlaying);
            Assert.True(rewardMusic.isPlaying && rewardMusic.loop);
            rewardMusic.timeSamples = rewardMusic.clip.samples - rewardMusic.clip.frequency / 2;
            Assert.Greater(rewardMusic.timeSamples, rewardMusic.clip.samples / 2);
            float loopDeadline = Time.realtimeSinceStartup + 4;
            while (rewardMusic.timeSamples > rewardMusic.clip.frequency && Time.realtimeSinceStartup < loopDeadline)
                yield return null;
            Assert.True(rewardMusic.isPlaying);
            Assert.Less(rewardMusic.timeSamples, rewardMusic.clip.frequency);

            int first = session.ItemOffers[0];
            session.CancelComputer();
            Assert.False(terminal.Used);
            Assert.False(rewardMusic.isPlaying);
            Assert.True(combat.isPlaying);
            Assert.True(screen.enabled);
            session.TryOpenComputer(terminal);
            Assert.AreEqual(first, session.ItemOffers[0]);
            session.ChooseItem(0);
            Assert.False(rewardMusic.isPlaying);
            Assert.True(combat.isPlaying);
            Assert.True(terminal.Used);
            Assert.AreEqual(1, session.Stats.ItemCount(first));
            Assert.False(screen.enabled);
            Assert.True(terminal.GetComponent<MeshRenderer>().enabled);
            session.TryOpenComputer(terminal); Assert.AreEqual(RunState.Playing, session.State); yield return null;
            session.StartNewRun(true);
            Assert.False(terminal.Used);
            Assert.True(screen.enabled);
        }

        [UnityTest] public IEnumerator RewardPillarsRequireTenContinuousSecondsBeforeOpeningWithE()
        {
            var background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                session.StartNewRun(true);
                session.Weapon.enabled = false;
                var world = session.World.Current;
                Assert.AreEqual(4, world.RewardPillars.Length);
                var pillar = world.RewardPillars[0];
                Assert.False(session.TryOpenRewardPillar(pillar));
                Vector3 at = pillar.transform.position;
                Vector3 inside = world.Terrain.Ground(at.x, at.z - 2) + Vector3.up * .05f;
                var ring = pillar.transform.Find("Área de recompensa");
                var orbit = pillar.transform.Find("Órbita de proximidad");
                Assert.False(orbit.gameObject.activeSelf);
                Assert.NotNull(ring.GetComponent<MeshFilter>().sharedMesh);
                var ringRenderer = ring.GetComponent<MeshRenderer>();
                Assert.True(ringRenderer.enabled);
                var ringColor = new MaterialPropertyBlock();
                ringRenderer.GetPropertyBlock(ringColor);
                Assert.AreEqual(RewardPillar.Accent, (Color32)ringColor.GetColor("_BaseColor"));

                session.Player.Teleport(world.Terrain.Ground(at.x, at.z - 4.75f) + Vector3.up * .05f);
                Physics.SyncTransforms();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                yield return null;
                Assert.AreEqual(RunState.Playing, session.State);
                Assert.Greater(pillar.Progress, 0);
                Assert.True(orbit.gameObject.activeSelf);
                var segment = orbit.GetChild(0);
                var offset = segment.position - at;
                Assert.AreEqual(6f, new Vector2(offset.x, offset.z).magnitude, .01f);
                Vector3 segmentPosition = segment.position;
                yield return null;
                Assert.AreNotEqual(segmentPosition, segment.position);
                StringAssert.Contains("Permanece en el área", session.InteractionHint);
                Assert.False(session.TryOpenRewardPillar(pillar));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.AreEqual(RunState.Paused, session.State);
                float paused = pillar.Progress;
                yield return null;
                Assert.AreEqual(paused, pillar.Progress);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                session.Resume();
                session.Player.Teleport(world.Spawn);
                yield return null;
                yield return null;
                Assert.Zero(pillar.Progress);
                Assert.False(orbit.gameObject.activeSelf);

                session.Player.Teleport(inside);
                Physics.SyncTransforms();
                Time.timeScale = 12;
                float deadline = Time.realtimeSinceStartup + 20;
                while (pillar.Progress < 9 && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(pillar.Progress, Is.InRange(9f, RewardPillar.ChannelSeconds - .01f));
                Assert.False(session.TryOpenRewardPillar(pillar));
                while (!pillar.Ready && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.AreEqual(10, pillar.Progress);
                ringRenderer.GetPropertyBlock(ringColor);
                Assert.AreEqual(VoxelPalette.Uncommon, (Color32)ringColor.GetColor("_BaseColor"));
                Time.timeScale = 1;

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                yield return null;
                Assert.AreEqual(RunState.ChoosingPillar, session.State);
                var rewardMusic = System.Array.Find(session.GetComponents<AudioSource>(),
                    source => source.clip != null && source.clip.name == "RewardLoop");
                Assert.NotNull(rewardMusic);
                Assert.True(rewardMusic.isPlaying);
                Assert.AreEqual(0, Time.timeScale);
                Assert.AreEqual(3, session.PillarOffers.Count);
                Assert.AreEqual(PillarRewardKind.Upgrade, session.PillarOffers[0].Kind);
                Assert.AreEqual(PillarRewardKind.Item, session.PillarOffers[1].Kind);
                Assert.That(session.PillarOffers[2].Kind, Is.EqualTo(PillarRewardKind.Repair).Or.EqualTo(PillarRewardKind.Experience));
                var before = new System.Collections.Generic.List<PillarReward>(session.PillarOffers);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.AreEqual(RunState.Playing, session.State);
                Assert.True(pillar.Ready);
                Assert.True(session.TryOpenRewardPillar(pillar));
                CollectionAssert.AreEqual(before, session.PillarOffers);

                int item = session.PillarOffers[1].Amount;
                Assert.True(session.ChoosePillarReward(1));
                Assert.False(rewardMusic.isPlaying);
                Assert.AreEqual(1, session.Stats.ItemCount(item));
                Assert.AreEqual(1, session.Stats.WeaponCount);
                Assert.Zero(session.Stats.StrengthCount);
                Assert.True(pillar.Used);
                Assert.False(ringRenderer.enabled);
                Assert.False(orbit.gameObject.activeSelf);
                Assert.False(session.ChoosePillarReward(1));
                Assert.False(session.TryOpenRewardPillar(pillar));
                session.StartNewRun(true);
                Assert.False(pillar.Ready);
                Assert.Zero(pillar.Progress);
                Assert.True(ringRenderer.enabled);
                Assert.False(pillar.Used);
                Assert.False(orbit.gameObject.activeSelf);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
#endif
            }
        }

        [UnityTest] public IEnumerator TargetsCoverAllDirectionsAndRespectWall()
        {
            session.BeginRun(true); Physics.SyncTransforms(); Assert.AreEqual(5, session.Enemies.Count);
            int blocked = 0, visible = 0;
            foreach (var enemy in session.Enemies) { if (session.Weapon.CanTarget(enemy)) visible++; else blocked++; }
            Assert.AreEqual(4, visible); Assert.AreEqual(1, blocked);
            yield return null;
        }
        [UnityTest] public IEnumerator ScrapPilesRerollAndAnExperiencePileOpensOnlyOnce()
        {
            session.BeginRun(true);
            session.Weapon.enabled = false;
            var arena = session.World.Current;
            var oldSites = arena.Layout.ScrapSites;
            Assert.AreEqual(24, oldSites.Length);
            var quadrants = new System.Collections.Generic.HashSet<int>();
            foreach (var point in oldSites)
            {
                quadrants.Add(ArenaLayout.Quadrant(point));
                Assert.True(session.Navigation.Reachable(point));
            }
            Assert.AreEqual(4, quadrants.Count);
            var pile = FindScrap(ScrapReward.Experience);
            Assert.False(session.TrySearchScrap(pile));
            MoveToScrap(pile);
            Assert.True(session.TrySearchScrap(pile));
            Assert.True(pile.Searched);
            Assert.False(pile.HasPickup);
            Assert.False(session.TrySearchScrap(pile));
            Assert.AreEqual(4, session.ActiveExperience);
            float deadline = Time.time + 1.5f;
            while (session.ActiveExperience > 0 && Time.time < deadline) yield return null;
            Assert.AreEqual(0, session.ActiveExperience);
            Assert.That(session.Progression.LevelProgress * session.Progression.Required, Is.EqualTo(5.8f).Within(.001f));
            session.BeginRun(true);
            CollectionAssert.AreNotEqual(oldSites, session.World.Current.Layout.ScrapSites);
            foreach (var fresh in session.World.Current.ScrapPiles) Assert.False(fresh.Searched);
        }

        [UnityTest] public IEnumerator ScrapPowersBoostAttributesTemporarilyAndPullDistantExperience()
        {
            session.BeginRun(true);
            session.Weapon.enabled = false;
            session.DebugInvulnerability();
            foreach (var enemy in new System.Collections.Generic.List<EnemyController>(session.Enemies))
                session.RemoveLostEnemy(enemy);
            var stats = session.Stats;
            Assert.True(stats.Apply(new UpgradeChoice(UpgradeCategory.Strength, (int)StrengthId.Armor)));
            float damage = stats.Damage, speed = stats.MoveSpeed, armor = stats.Armor, rate = stats.AttackRate;
            float health = session.PlayerHealth.Maximum;
            yield return CollectScrap(ScrapReward.Attributes);
            Assert.That(stats.AttributeBoostRemaining, Is.InRange(19.5f, 20f));
            Assert.That(stats.Damage, Is.EqualTo(damage * 1.5f).Within(.001f));
            Assert.That(stats.MoveSpeed, Is.EqualTo(speed * 1.5f).Within(.001f));
            Assert.That(stats.Armor, Is.EqualTo(armor * 1.5f).Within(.001f));
            Assert.That(stats.AttackRate, Is.EqualTo(rate * 1.5f).Within(.001f));
            Assert.That(session.PlayerHealth.Maximum, Is.EqualTo(health * 1.5f).Within(.001f));
            float attributeTime = stats.AttributeBoostRemaining;
            session.OpenInventory();
            yield return null;
            yield return null;
            Assert.AreEqual(attributeTime, stats.AttributeBoostRemaining);
            session.CloseInventory();

            yield return CollectScrap(ScrapReward.DoubleExperience);
            Assert.AreEqual(2, stats.ExperienceMultiplier);
            var magnet = FindScrap(ScrapReward.Magnet);
            MoveToScrap(magnet);
            Vector3 far = session.Player.transform.position;
            far.x += far.x > 0 ? -52 : 52;
            far.y = session.World.Current.Terrain.Height(far.x, far.z) + .1f;
            var enemyDrop = new EnemySpawner(session).SpawnAt(far, true);
            Assert.NotNull(enemyDrop);
            session.DamageEnemy(enemyDrop, 99999);
            var orb = Object.FindAnyObjectByType<ExperiencePickup>();
            Assert.NotNull(orb);
            float expected = orb.Rarity == ExperienceRarity.Green ? 2 : orb.Rarity == ExperienceRarity.Blue ? 3.2f : 4.4f;
            Vector3 start = orb.transform.position;
            yield return null;
            Assert.AreEqual(start, orb.transform.position);
            yield return CollectScrap(ScrapReward.Magnet);
            float deadline = Time.time + 3.5f;
            while (session.ActiveExperience > 0 && Time.time < deadline) yield return null;
            Assert.AreEqual(0, session.ActiveExperience);
            Assert.That(session.Progression.LevelProgress * session.Progression.Required, Is.EqualTo(expected).Within(.001f));
            try
            {
                Time.timeScale = 14;
                yield return new WaitForSeconds(20.4f);
            }
            finally { Time.timeScale = 1; }
            Assert.AreEqual(0, stats.AttributeBoostRemaining);
            Assert.AreEqual(1, stats.ExperienceMultiplier);
            Assert.That(session.PlayerHealth.Maximum, Is.EqualTo(health).Within(.001f));
            Assert.That(stats.Damage, Is.EqualTo(damage).Within(.001f));
            session.GainExperience(1);
            Assert.That(session.Progression.LevelProgress * session.Progression.Required, Is.EqualTo(expected + 1).Within(.001f));
        }

        private ScrapPile FindScrap(ScrapReward reward)
        {
            var pile = System.Array.Find(session.World.Current.ScrapPiles, node => node.isActiveAndEnabled && node.Reward == reward);
            Assert.NotNull(pile);
            return pile;
        }

        private void MoveToScrap(ScrapPile pile)
        {
            Vector3 point = pile.transform.position;
            session.Player.Teleport(session.World.Current.Terrain.Ground(point.x, point.z) + Vector3.up * .05f);
            Physics.SyncTransforms();
        }

        private IEnumerator CollectScrap(ScrapReward reward)
        {
            var pile = FindScrap(reward);
            MoveToScrap(pile);
            Assert.True(session.TrySearchScrap(pile));
            Assert.True(pile.HasPickup);
            float deadline = Time.time + 1.2f;
            while (pile.HasPickup && Time.time < deadline) yield return null;
            Assert.False(pile.HasPickup);
        }

        [UnityTest] public IEnumerator OrbRarityBoundariesGrantFractionalExperienceThroughCollection()
        {
            session.BeginRun(true);
            session.Weapon.enabled = false;
            for (int i = session.Enemies.Count - 1; i >= 0; i--) session.RemoveLostEnemy(session.Enemies[i]);
            var spawner = new EnemySpawner(session);
            var rolls = new[] { 79, 80, 95, 0, 94 };
            var rarities = new[] { ExperienceRarity.Green, ExperienceRarity.Blue, ExperienceRarity.Red, ExperienceRarity.Green, ExperienceRarity.Blue };
            session.GainExperience(3);
            var cumulativeXp = new[] { 4f, 5.6f, 7.8f, 8.8f, 10.4f };
            for (int i = 0; i < rolls.Length; i++)
            {
                var enemy = spawner.SpawnAt(session.Player.transform.position + Vector3.right * 7, true);
                var randomState = Random.state;
                try
                {
                    int seed = 0;
                    do { Random.InitState(seed++); }
                    while (Random.Range(0, 100) != rolls[i] && seed < 3000);
                    Assert.Less(seed, 3000);
                    Random.InitState(seed - 1);
                    session.DamageEnemy(enemy, 99999);
                }
                finally { Random.state = randomState; }

                var drop = Object.FindAnyObjectByType<ExperiencePickup>();
                Assert.NotNull(drop);
                Assert.AreEqual(rarities[i], drop.Rarity);
                drop.transform.position = session.Player.transform.position + Vector3.up * .7f + Vector3.right * 4;
                float deadline = Time.time + 1;
                while (session.ActiveExperience > 0 && Time.time < deadline) yield return null;
                Assert.AreEqual(0, session.ActiveExperience);
                float levelXp = i == rolls.Length - 1 ? cumulativeXp[i] - 10 : cumulativeXp[i];
                Assert.That(session.Progression.LevelProgress * session.Progression.Required, Is.EqualTo(levelXp).Within(.001f));
            }
            Assert.AreEqual(2, session.Progression.Level);
            Assert.AreEqual(RunState.ChoosingUpgrade, session.State);
        }

        [UnityTest] public IEnumerator ExperienceOrbsAccumulatePastPrewarmAndPreserveEveryReward()
        {
            session.BeginRun(true);
            session.Weapon.enabled = false;
            for (int i = session.Enemies.Count - 1; i >= 0; i--) session.RemoveLostEnemy(session.Enemies[i]);

            var spawner = new EnemySpawner(session);
            Vector3 player = session.Player.transform.position;
            int distantDrops = session.Settings.experiencePoolSize + 256;
            Vector3 firstKill = player + Vector3.forward * 15;
            double expected = 0;
            var randomState = Random.state;
            try
            {
                Random.InitState(320);
                ExperienceRarity firstRarity = DefeatAt(firstKill);
                for (int i = 1; i < distantDrops; i++)
                    DefeatAt(firstKill + Vector3.forward * (i * .2f));
                Assert.AreEqual(distantDrops, session.ActiveExperience);

                Vector3 recentKill = player + Vector3.right * 5;
                ExperienceRarity rarity = DefeatAt(recentKill);
                Assert.AreEqual(distantDrops + 1, session.ActiveExperience);
                var orbs = Object.FindObjectsByType<ExperiencePickup>(FindObjectsSortMode.None);
                Assert.AreEqual(distantDrops + 1, orbs.Length);
                var firstDrop = System.Array.Find(orbs, orb =>
                    (orb.transform.position - (firstKill + Vector3.up * .3f)).sqrMagnitude < .0001f);
                Assert.NotNull(firstDrop, "La primera orbe debe seguir en el lugar donde salió.");
                Assert.AreEqual(firstRarity, firstDrop.Rarity);
                var localDrop = System.Array.Find(orbs, orb =>
                    (orb.transform.position - (recentKill + Vector3.up * .3f)).sqrMagnitude < .0001f);
                Assert.NotNull(localDrop, "Debe aparecer una orbe donde acaba de morir el enemigo.");
                Assert.AreEqual(rarity, localDrop.Rarity);
                foreach (var orb in orbs) orb.transform.position = player + Vector3.up * .7f;
            }
            finally { Random.state = randomState; }

            for (int frame = 0; frame <= distantDrops && session.ActiveExperience > 0; frame++)
            {
                if (session.State == RunState.ChoosingUpgrade) session.Choose(0);
                yield return null;
            }
            Assert.AreEqual(0, session.ActiveExperience);
            var progression = session.Progression;
            double gained = progression.LevelProgress * progression.Required;
            for (int level = 1; level < progression.Level; level++)
                gained += level switch { 1 => 10, 2 => 17, _ => 24 + (level - 3) * 8 };
            Assert.That(gained, Is.EqualTo(expected).Within(.001));

            ExperienceRarity DefeatAt(Vector3 position)
            {
                var enemy = spawner.SpawnAt(position, true);
                Assert.NotNull(enemy);
                var beforeRoll = Random.state;
                int roll = Random.Range(0, 100);
                Random.state = beforeRoll;
                double multiplier = roll < 80 ? 1 : roll < 95 ? 1.6 : 2.2;
                expected += System.Math.Round(enemy.ExperienceValue * multiplier * 1000) / 1000;
                enemy.Health.ApplyDamage(99999);
                return roll < 80 ? ExperienceRarity.Green : roll < 95 ? ExperienceRarity.Blue : ExperienceRarity.Red;
            }
        }

        [UnityTest] public IEnumerator DefeatsAndPlayTimeKeepTheFixedSpawnIntervalAndEnemyStats()
        {
            session.BeginRun(true);
            session.Weapon.enabled = false;
            for (int i = session.Enemies.Count - 1; i >= 0; i--) session.RemoveLostEnemy(session.Enemies[i]);
            Vector3 player = session.Player.transform.position;
            var spawner = new EnemySpawner(session);
            float interval = session.Settings.spawnInterval;
            spawner.Tick(interval + .01f);
            Assert.AreEqual(1, session.Enemies.Count);
            var enemy = session.Enemies[0];
            enemy.Health.ApplyDamage(enemy.Health.Maximum * .4f);
            float oldHealth = enemy.Health.Maximum, oldDamage = enemy.AttackDamage, oldSpeed = enemy.MovementSpeed;

            spawner.Tick(interval - .02f);
            Assert.AreEqual(1, session.Enemies.Count);
            spawner.Reset();

            session.Campaign.Tick(session.Campaign.Duration + 35);
            yield return null;
            Assert.True(session.Campaign.Overloaded);
            Assert.AreEqual(oldHealth, enemy.Health.Maximum);
            Assert.That(enemy.Health.Current / enemy.Health.Maximum, Is.EqualTo(.6f).Within(.001f));
            Assert.AreEqual(oldDamage, enemy.AttackDamage);
            Assert.AreEqual(oldSpeed, enemy.MovementSpeed);

            spawner.Tick(interval - .02f);
            Assert.AreEqual(1, session.Enemies.Count);
            spawner.Tick(.03f);
            Assert.AreEqual(2, session.Enemies.Count);
            for (int i = 0; i < 24; i++)
            {
                var target = spawner.SpawnAt(player + Vector3.right * 7, true);
                Assert.NotNull(target);
                session.DamageEnemy(target, 9999);
            }
            Assert.AreEqual(24, session.Kills);
            spawner.Tick(interval - .02f);
            Assert.AreEqual(2, session.Enemies.Count);
            spawner.Tick(.03f);
            Assert.AreEqual(3, session.Enemies.Count);
            var newEnemy = spawner.SpawnAt(player + Vector3.forward * 8, false, enemy.Kind);
            Assert.AreEqual(oldHealth, newEnemy.Health.Maximum);
            Assert.AreEqual(oldDamage, newEnemy.AttackDamage);
            Assert.AreEqual(oldSpeed, newEnemy.MovementSpeed);
            session.StartNewRun(true);
            Assert.AreEqual(0, session.Kills);
        }

        [UnityTest] public IEnumerator RegularEnemiesSpawnOneAtATimeEvenAfterALongFrame()
        {
            session.BeginRun(true);
            session.Weapon.enabled = false;
            for (int i = session.Enemies.Count - 1; i >= 0; i--) session.RemoveLostEnemy(session.Enemies[i]);
            var spawner = new EnemySpawner(session);
            Assert.AreEqual(.45f, session.Settings.spawnInterval, .001f);
            spawner.Tick(session.Settings.spawnInterval + .01f);
            int opening = session.Enemies.Count;
            Assert.AreEqual(1, opening);
            session.Campaign.Tick(120);
            spawner.Tick(20);
            Assert.AreEqual(opening + 1, session.Enemies.Count);
            Vector3 fromPlayer = session.Enemies[1].transform.position - session.Player.transform.position;
            Assert.LessOrEqual(new Vector2(fromPlayer.x, fromPlayer.z).magnitude, 16.01f);
            for (int i = 0; i < 4; i++) spawner.Tick(0);
            float delay = session.Settings.spawnInterval;
            spawner.Tick(delay - .05f);
            Assert.AreEqual(opening + 1, session.Enemies.Count, "Los fotogramas largos no acumulan apariciones.");
            spawner.Tick(.06f);
            Assert.AreEqual(opening + 2, session.Enemies.Count);

            for (int i = 0; i < 60; i++) spawner.Tick(delay);
            Assert.AreEqual(14, session.Enemies.Count);
            session.RemoveLostEnemy(session.Enemies[0]);
            spawner.Tick(delay);
            Assert.AreEqual(14, session.Enemies.Count);

            Vector3 player = session.Player.transform.position;
            for (int i = session.Enemies.Count; i < session.Settings.enemyPoolSize; i++)
                Assert.NotNull(spawner.SpawnAt(player + new Vector3(i, .05f, 60), true));
            spawner.Tick(delay);
            Assert.AreEqual(session.Settings.enemyPoolSize, session.Enemies.Count);

            // The nearest eligible target can now be added after the original pool reservation.
            var nearby = spawner.SpawnAt(player + Vector3.right * 2, true);
            var output = new EnemyController[1];
            Assert.AreEqual(1, session.Targets.Select(nearby.AimPoint + Vector3.up * .1f, 200, output, 1));
            Assert.AreSame(nearby, output[0]);
            yield return null;
        }

        [UnityTest] public IEnumerator FirstSectorSwarmReplenishesAndUpgradesItsSurvivors()
        {
            session.StartNewRun(false);
            session.DebugInvulnerability();
            session.Weapon.enabled = false;
            Advance(270.05);
            yield return null;
            yield return null;
            Assert.AreEqual(15, Count(SwarmWave.Rush));
            session.RemoveLostEnemy(Find(SwarmWave.Rush));
            yield return null;
            Assert.AreEqual(14, Count(SwarmWave.Rush));
            Advance(273);
            yield return null;
            yield return null;
            Assert.AreEqual(15, Count(SwarmWave.Rush));

            Advance(330.1);
            yield return null;
            session.RemoveLostEnemy(Find(SwarmWave.Rush));
            Advance(333);
            yield return null;
            Assert.AreEqual(14, Count(SwarmWave.Rush));

            Advance(600.1);
            yield return null;
            yield return null;
            Assert.AreEqual(3, Count(SwarmWave.Easy));
            Advance(618.05);
            yield return null;
            yield return null;
            Assert.AreEqual(6, Count(SwarmWave.Easy));
            session.RemoveLostEnemy(Find(SwarmWave.Easy));
            Assert.AreEqual(5, Count(SwarmWave.Easy));
            Advance(619.1);
            yield return null;
            yield return null;
            Assert.AreEqual(6, Count(SwarmWave.Easy));
            var survivor = Find(SwarmWave.Easy);
            var properties = new MaterialPropertyBlock();
            AssertColor(SwarmWave.Easy);
            float health = 40;
            Assert.AreEqual(health, survivor.Health.Maximum, .01f);
            survivor.Health.ApplyDamage(health * .5f);
            Advance(660.1);
            yield return null;
            yield return null;
            AssertTier(SwarmWave.Normal, 2, 80);
            Advance(780.1);
            yield return null;
            yield return null;
            AssertTier(SwarmWave.Hard, 3, 120);

            for (int stage = 1; stage <= 2; stage++)
            {
                session.DebugDefeatBoss();
                session.DebugTeleportPortal();
                Assert.True(session.TryEnterPortal());
                while (session.State == RunState.Transitioning) yield return null;
                Assert.AreEqual(stage, session.Campaign.StageIndex);
                Advance(270.05);
                yield return null;
                yield return null;
                Assert.AreEqual(15, Count(SwarmWave.Rush));
                var (regular, specialist, specialistCount) = SectorEncounters.RushRoster(stage);
                Assert.AreEqual(specialistCount, CountRushKind(specialist));
                Assert.AreEqual(15 - specialistCount, CountRushKind(regular));
                session.RemoveLostEnemy(System.Linq.Enumerable.First(session.Enemies,
                    enemy => enemy.Wave == SwarmWave.Rush && enemy.Kind == specialist));
                Advance(273);
                yield return null;
                Assert.AreEqual(specialistCount, CountRushKind(specialist));
                Advance(600.1);
                yield return null;
                yield return null;
                survivor = Find(SwarmWave.Easy);
                health = stage == 1 ? 120 : 240;
                Assert.AreEqual(health, survivor.Health.Maximum, .01f);
                Assert.AreEqual(12f, survivor.AttackDamage, .01f);
                Assert.AreEqual(4.875f, survivor.MovementSpeed, .01f);
                AssertColor(SwarmWave.Easy);
                survivor.Health.ApplyDamage(health * .5f);
                Advance(660.1);
                yield return null;
                yield return null;
                AssertTier(SwarmWave.Normal, 2, stage == 1 ? 240 : 160);
                Advance(780.1);
                yield return null;
                yield return null;
                AssertTier(SwarmWave.Hard, 3, stage == 1 ? 360 : 720);
            }

            session.RemoveLostEnemy(survivor);
            var reused = session.RentEnemy();
            Assert.AreSame(survivor, reused);
            reused.Initialize(session, session.Player.transform.position + Vector3.right * 5, true, 1, EnemyKind.Swarm);
            foreach (var part in reused.transform.Find("Robot enemigo").GetComponentsInChildren<MeshRenderer>())
            {
                part.GetPropertyBlock(properties);
                Assert.True(properties.isEmpty, part.name);
            }

            void Advance(double seconds) => session.Campaign.Tick(seconds - session.Campaign.StageSeconds);
            EnemyController Find(SwarmWave wave) => System.Linq.Enumerable.First(session.Enemies, enemy => enemy.Wave == wave);
            int Count(SwarmWave wave) => System.Linq.Enumerable.Count(session.Enemies, enemy => enemy.Wave == wave);
            int CountRushKind(EnemyKind kind) => System.Linq.Enumerable.Count(session.Enemies,
                enemy => enemy.Wave == SwarmWave.Rush && enemy.Kind == kind);
            void AssertColor(SwarmWave wave)
            {
                var parts = survivor.transform.Find("Robot enemigo").GetComponentsInChildren<MeshRenderer>();
                Assert.AreEqual(9, parts.Length);
                foreach (var part in parts)
                {
                    part.GetPropertyBlock(properties);
                    Assert.AreEqual(SectorEncounters.ColorFor(wave), (Color32)properties.GetColor("_PaletteOverride"), part.name);
                }
            }
            void AssertTier(SwarmWave wave, int multiplier, float maximumHealth)
            {
                Assert.AreEqual(wave, survivor.Wave);
                Assert.AreEqual(maximumHealth, survivor.Health.Maximum, .01f);
                Assert.AreEqual(maximumHealth * .5f, survivor.Health.Current, .01f);
                Assert.True(System.Linq.Enumerable.Any(session.Enemies, enemy =>
                    enemy != survivor && enemy.Wave == wave && Mathf.Approximately(enemy.Health.Maximum, maximumHealth)),
                    "Las demás unidades de la dificultad deben tener la misma vida máxima.");
                Assert.AreEqual(12f * multiplier, survivor.AttackDamage, .01f);
                Assert.AreEqual(4.875f * multiplier, survivor.MovementSpeed, .01f);
                AssertColor(wave);
            }
        }

        [UnityTest] public IEnumerator MinibossesArriveEveryThreeMinutesWithFloatingSkullsAndResetPerPhase()
        {
            session.StartNewRun(true);
            session.DebugInvulnerability();
            session.Weapon.enabled = false;
            session.Campaign.Tick(EnemySpawner.MinibossInterval - 1);
            yield return null;
            Assert.AreEqual(0, MinibossCount());
            session.OpenInventory();
            double pausedAt = session.Campaign.StageSeconds;
            yield return null;
            Assert.AreEqual(pausedAt, session.Campaign.StageSeconds);
            session.CloseInventory();

            session.Campaign.Tick(1.2);
            yield return WaitForMinibosses(1);
            EnemyController first = null;
            foreach (var enemy in session.Enemies)
                if (enemy.Kind == EnemyKind.Miniboss) first = enemy;
            Assert.NotNull(first);
            while (first.IsEmerging) yield return null;
            Assert.Greater(first.transform.localScale.x, 2.5f);
            AssertMinibossStats(968, 20.40f, 1.90f);
            var skull = first.transform.Find("Robot enemigo/Calavera roja flotante");
            Assert.NotNull(skull);
            var skullFilter = skull.GetComponent<MeshFilter>();
            Assert.NotNull(skullFilter.sharedMesh);
            Assert.Greater(skull.GetComponent<MeshRenderer>().bounds.min.y, first.AimPoint.y + 1);
            float skullHeight = skull.localPosition.y;
            first.GetComponent<EnemyVisual>().Tick(Vector3.zero, .25f, false, true, Vector3.zero);
            Assert.That(skull.localPosition.y, Is.Not.EqualTo(skullHeight).Within(.005f));

            session.Campaign.Tick(2 * EnemySpawner.MinibossInterval - session.Campaign.StageSeconds + .2);
            yield return WaitForMinibosses(2);
            Assert.True(first.isActiveAndEnabled);
            AssertMinibossStats(3240, 20.40f, 1.90f);
            session.Campaign.Tick(EnemySpawner.MinibossInterval * 3 - session.Campaign.StageSeconds + .2);
            yield return null;
            yield return null;
            Assert.AreEqual(2, MinibossCount());
            session.Campaign.MarkBossSpawned(); session.Campaign.MarkBossDefeated(); session.DebugTeleportPortal();
            Assert.True(session.TryEnterPortal());
            while (session.State == RunState.Transitioning) yield return null;
            Assert.AreEqual(1, session.Campaign.StageIndex);
            Assert.AreEqual(0, MinibossCount());
            session.Campaign.Tick(EnemySpawner.MinibossInterval + .1);
            yield return WaitForMinibosses(1);
            AssertMinibossStats(1500, 22.85f, 2.05f);
            session.Campaign.Tick(2 * EnemySpawner.MinibossInterval - session.Campaign.StageSeconds + .2);
            yield return WaitForMinibosses(2);
            AssertMinibossStats(4000, 22.85f, 2.05f);
            session.DebugDefeatBoss();
            session.DebugTeleportPortal();
            Assert.True(session.TryEnterPortal());
            while (session.State == RunState.Transitioning) yield return null;
            Assert.AreEqual(2, session.Campaign.StageIndex);
            session.Campaign.Tick(EnemySpawner.MinibossInterval + .1);
            yield return WaitForMinibosses(1);
            AssertMinibossStats(4300, 25.30f, 2.20f);
            session.Campaign.Tick(2 * EnemySpawner.MinibossInterval - session.Campaign.StageSeconds + .2);
            yield return WaitForMinibosses(2);
            AssertMinibossStats(6700, 25.30f, 2.20f);

            session.DebugDefeatBoss();
            session.DebugTeleportPortal();
            Assert.True(session.TryEnterPortal());
            while (session.State == RunState.Transitioning) yield return null;
            Assert.AreEqual(3, session.Campaign.StageIndex);
            Assert.AreEqual(0, MinibossCount());
            session.Campaign.Tick(EnemySpawner.MinibossInterval + .1);
            yield return WaitForMinibosses(1);
            AssertMinibossStats(822.5f, 27.74f, 2.36f);
            session.Campaign.Tick(2 * EnemySpawner.MinibossInterval - session.Campaign.StageSeconds + .2);
            yield return WaitForMinibosses(2);
            session.Campaign.Tick(EnemySpawner.MinibossInterval);
            session.DebugStress();
            yield return new WaitForSeconds(.5f);
            Assert.AreEqual(3, session.Enemies.Count);
            Assert.AreEqual(2, MinibossCount());
            foreach (var enemy in session.Enemies)
                if (enemy.Kind == EnemyKind.Miniboss) VerifyMiniboss(enemy, 822.5f, 27.74f, 2.36f);

            void AssertMinibossStats(float health, float damage, float speed)
            {
                var enemy = System.Linq.Enumerable.FirstOrDefault(session.Enemies,
                    e => e.Kind == EnemyKind.Miniboss && Mathf.Approximately(e.Health.Maximum, health));
                Assert.NotNull(enemy, $"Falta un minijefe con {health} PS.");
                VerifyMiniboss(enemy, health, damage, speed);
            }

            void VerifyMiniboss(EnemyController enemy, float health, float damage, float speed)
            {
                Assert.AreEqual(health, enemy.Health.Maximum, .01f);
                Assert.AreEqual(damage, enemy.AttackDamage, .001f);
                Assert.AreEqual(speed, enemy.MovementSpeed, .001f);
            }
            int MinibossCount()
            {
                int count = 0;
                foreach (var enemy in session.Enemies)
                    if (enemy.Kind == EnemyKind.Miniboss) count++;
                return count;
            }

            IEnumerator WaitForMinibosses(int expected)
            {
                float deadline = Time.realtimeSinceStartup + 10;
                while (MinibossCount() < expected && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.AreEqual(expected, MinibossCount(),
                    $"Minijefes de la fase {session.Campaign.StageIndex + 1} a los {session.Campaign.StageSeconds:0.00} s");
            }
        }

        [UnityTest] public IEnumerator EnemiesEmergeAndTheFirstThreeSectorsSpawnSmallEliteGroups()
        {
            session.StartNewRun(true);
            session.DebugInvulnerability();
            session.Weapon.enabled = false;
            Vector3 nearby = session.Player.transform.position + Vector3.forward * 5;
            var first = new EnemySpawner(session).SpawnAt(nearby, false);
            Assert.NotNull(first);
            var rig = first.transform.Find("Robot enemigo");
            Assert.IsTrue(first.IsEmerging);
            Assert.Less(rig.localPosition.y, -1);
            float health = first.Health.Current;
            session.DamageEnemy(first, 5);
            Assert.AreEqual(health, first.Health.Current);
            session.OpenInventory();
            Vector3 buried = rig.localPosition;
            yield return null;
            Assert.AreEqual(buried, rig.localPosition);
            session.CloseInventory();
            float readyAt = Time.realtimeSinceStartup + 2;
            while (first.IsEmerging && Time.realtimeSinceStartup < readyAt) yield return null;
            Assert.IsFalse(first.IsEmerging);
            Assert.That(rig.localPosition.y, Is.EqualTo(0).Within(.001f));
            session.DamageEnemy(first, 5);
            Assert.Less(first.Health.Current, health);

            session.Campaign.Tick(90);
            yield return null;
            Assert.AreEqual(0, Reinforcements().Count);

            double[] checkAt = { 126, 56, 46 };
            for (int stage = 0; stage < checkAt.Length; stage++)
            {
                Assert.AreEqual(stage, session.Campaign.StageIndex);
                Assert.AreEqual(0, Reinforcements().Count);
                session.Campaign.Tick(checkAt[stage] - session.Campaign.StageSeconds);
                yield return WaitForElites();
                var squad = Reinforcements();
                Assert.That(squad.Count, Is.InRange(2, stage == 0 ? 2 : 3));
                foreach (var enemy in squad)
                {
                    Assert.True(enemy.transform.Find("Robot enemigo/Corona flotante").gameObject.activeInHierarchy);
                    session.RemoveLostEnemy(enemy);
                }
                Assert.AreEqual(0, Reinforcements().Count);
                if (stage == checkAt.Length - 1) break;

                session.DebugTimer(); session.Campaign.MarkBossSpawned(); session.Campaign.MarkBossDefeated();
                session.DebugTeleportPortal();
                Assert.True(session.TryEnterPortal());
                while (session.State == RunState.Transitioning) yield return null;
            }

            System.Collections.Generic.List<EnemyController> Reinforcements()
            {
                var squad = new System.Collections.Generic.List<EnemyController>();
                foreach (var enemy in session.Enemies)
                    if (enemy.Kind == EnemyKind.Elite && enemy != session.MarkedElite) squad.Add(enemy);
                return squad;
            }

            IEnumerator WaitForElites()
            {
                float deadline = Time.realtimeSinceStartup + 4;
                while (Time.realtimeSinceStartup < deadline) yield return null;
                foreach (var enemy in Reinforcements()) Assert.False(enemy.IsEmerging);
            }
        }

        [UnityTest] public IEnumerator PoolBudgetsHoldUnderStress()
        {
            session.StartNewRun(true); session.DebugInvulnerability(); session.DebugFullArsenal(); session.DebugStress();
            float until = Time.realtimeSinceStartup + 4; while (Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(RunState.Playing, session.State); Assert.Greater(session.Enemies.Count, 0);
            Assert.LessOrEqual(session.ActiveShots, session.Settings.projectilePoolSize);
            Assert.LessOrEqual(session.ActiveEnemyShots, session.Settings.enemyProjectilePoolSize);
        }
        [UnityTest] public IEnumerator HitsShakeTheCameraAndFadeTheRedFlash()
        {
            session.BeginRun(true);
            session.Weapon.enabled = false;
            yield return null;
            var follow = session.FollowCamera.transform;
            Quaternion standing = follow.rotation;
            float health = session.PlayerHealth.Current;
            session.ReceiveDamage(20);
            Assert.Less(session.PlayerHealth.Current, health);
            Assert.Greater(session.DamageFlashOpacity, .15f);

            float largestShake = 0;
            float deadline = Time.unscaledTime + .23f;
            while (Time.unscaledTime < deadline)
            {
                yield return null;
                largestShake = Mathf.Max(largestShake, Quaternion.Angle(standing, follow.rotation));
            }
            Assert.Greater(largestShake, .2f);
            yield return new WaitForSecondsRealtime(.36f);
            Assert.Zero(session.DamageFlashOpacity);
            session.DebugInvulnerability();
            session.ReceiveDamage(20);
            Assert.Zero(session.DamageFlashOpacity);
        }

        [UnityTest] public IEnumerator PortalGuideAppearsAtOverloadAndTracksThePortalState()
        {
            session.BeginRun(true);
            session.Weapon.enabled = false;
            session.Campaign.Tick(599.5);
            yield return null;
            Assert.Null(session.RuntimeRoot.Find("Guía hacia el portal"));
            session.Campaign.Tick(1);
            yield return null;
            var guide = session.RuntimeRoot.Find("Guía hacia el portal").GetComponent<LineRenderer>();
            Assert.True(guide.enabled);
            Assert.Greater(guide.positionCount, 2);
            Assert.True(session.Campaign.MarkBossSpawned());
            yield return null;
            Assert.False(guide.enabled);
            Assert.True(session.Campaign.MarkBossDefeated());
            yield return null;
            Assert.True(guide.enabled);
            session.StartNewRun(true);
            yield return null;
            Assert.False(guide.enabled);
        }

        [UnityTest] public IEnumerator PortalRequiresEAndShowsTraversalOnBothSidesOfTheFade()
        {
            var oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                session.BeginRun(true);
                session.Weapon.enabled = false;
                Vector3 portal = session.World.Current.Layout.Portal;
                session.Player.Teleport(portal + Vector3.up * .05f);
                Physics.SyncTransforms();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                yield return null;
                Assert.AreEqual(RunState.Playing, session.State);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                session.DebugTimer(); session.Campaign.MarkBossSpawned(); session.Campaign.MarkBossDefeated();
                yield return new WaitForSeconds(.2f);
                Assert.AreEqual(0, session.Campaign.StageIndex);
                Assert.AreEqual("E · Entrar al portal", session.InteractionHint);
                session.DebugTeleportPortal();
                Physics.SyncTransforms();
                Vector3 departureStart = session.Player.transform.position;
                Transform arrival = null;
                Vector3 arrivalStart = Vector3.zero;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                float deadline = Time.realtimeSinceStartup + 6;
                bool fadedOut = false, changedInBlack = false, fadedIn = false, walkedIn = false, walkedOut = false;
                while (Time.realtimeSinceStartup < deadline)
                {
                    float opacity = session.PortalFadeOpacity;
                    if (session.Campaign.StageIndex == 0)
                    {
                        if (opacity > 0 && opacity < 1) fadedOut = true;
                        if (opacity < .8f && Vector3.Distance(session.Player.transform.position, departureStart) > .6f)
                            walkedIn = true;
                    }
                    if (session.Campaign.StageIndex == 1)
                    {
                        if (opacity == 1) changedInBlack = true;
                        if (opacity > 0 && opacity < 1) fadedIn = true;
                        if (arrival == null)
                        {
                            arrival = session.World.Current.Root.transform.Find("Portal de llegada");
                            Assert.IsTrue(arrival != null && arrival.gameObject.activeInHierarchy);
                            arrivalStart = session.Player.transform.position;
                            Assert.Less(Vector3.Dot(arrival.forward, arrivalStart - arrival.position), 0);
                        }
                        if (opacity == 0 && arrival.gameObject.activeInHierarchy &&
                            Vector3.Dot(arrival.forward, session.Player.transform.position - arrivalStart) > 1.4f)
                            walkedOut = true;
                        if (session.State == RunState.Playing) break;
                    }
                    yield return null;
                }
                Assert.AreEqual(1, session.Campaign.StageIndex);
                Assert.AreEqual(RunState.Playing, session.State);
                Assert.True(fadedOut && changedInBlack && fadedIn);
                Assert.True(walkedIn && walkedOut);
                Assert.False(arrival.gameObject.activeSelf);
                Assert.Less(Vector3.Distance(session.Player.transform.position, session.World.Current.Spawn), .25f);
                Assert.AreEqual(0, session.PortalFadeOpacity);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = oldBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor;
#endif
            }
        }

        [UnityTest] public IEnumerator ObjectivesAreSpreadAndReachableOnDifferentRolls()
        {
            var state = Random.state;
            try
            {
                Random.InitState(441);
                session.StartNewRun(true);
                for (int sector = 0; sector < 4; sector++)
                {
                    session.World.Activate(sector);
                    var first = session.World.Current.Layout;
                    var terrain = session.World.Current.Terrain;
                    for (int z = -terrain.Extent; z < terrain.Extent; z += 2)
                    for (int x = -terrain.Extent; x < terrain.Extent; x += 2)
                    {
                        float height = terrain.Height(x, z);
                        Assert.That(Mathf.Abs(terrain.Height(x + 1, z) - height), Is.LessThan(.521f));
                        Assert.That(Mathf.Abs(terrain.Height(x, z + 1) - height), Is.LessThan(.521f));
                    }
                    for (int roll = 0; roll < 8; roll++)
                    {
                        session.World.Activate(sector);
                        Physics.SyncTransforms();
                        var arena = session.World.Current;
                        var layout = arena.Layout;
                        Assert.AreNotEqual(first.Defense, layout.Defense);
                        var quadrants = new System.Collections.Generic.HashSet<int> { ArenaLayout.Quadrant(layout.Defense) };
                        foreach (Vector3 beacon in layout.Beacons)
                        {
                            quadrants.Add(ArenaLayout.Quadrant(beacon));
                            Assert.True(arena.Navigation.Reachable(beacon + Vector3.forward * 4));
                            Assert.True(Physics.Raycast(beacon + Vector3.up * 2, Vector3.down, out var floor, 3, 1 << 9));
                            Assert.AreEqual(beacon.y, floor.point.y, .02f);
                        }
                        Assert.AreEqual(4, quadrants.Count);
                        Assert.True(arena.Navigation.Reachable(layout.Defense));
                        Assert.True(arena.Navigation.Reachable(layout.Elite));
                        Assert.True(arena.Navigation.Reachable(layout.Portal));
                        Assert.Greater(Vector3.Distance(arena.Spawn, layout.Portal), 25);
                    }
                }
                session.StartNewRun(true);
            }
            finally { Random.state = state; }
            yield return null;
        }

        [UnityTest] public IEnumerator PlayerCanClimbAndDescendVoxelHill()
        {
            session.BeginRun(true);
            var arena = session.World.Current;
            foreach (var terminal in arena.Computers) terminal.GetComponent<Collider>().enabled = false;
            Vector3 peak = Vector3.zero;
            for (int z = 24; z <= 58; z += 2)
            for (int x = -58; x <= 58; x += 2)
            {
                var point = arena.Terrain.Ground(x, z);
                if (point.y > peak.y && ArenaLayout.ClearsObstacles(point, 4, arena.Obstacles)) peak = point;
            }
            Assert.Greater(peak.y, 6);
            Vector3 valley = Vector3.zero;
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI / 8;
                Vector3 direction = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                var near = peak + direction * 16;
                if (Mathf.Abs(near.x) >= 67 || Mathf.Abs(near.z) >= 67) continue;
                Vector3 candidate = arena.Terrain.Ground(near.x, near.z);
                bool clear = true;
                for (int j = 0; j <= 16; j++)
                    clear &= ArenaLayout.ClearsObstacles(peak + direction * j, 1.5f, arena.Obstacles);
                if (!clear || peak.y - candidate.y < 3 || (valley != Vector3.zero && candidate.y >= valley.y)) continue;
                valley = candidate;
            }
            Assert.AreNotEqual(Vector3.zero, valley);
            session.Player.Teleport(valley + Vector3.up * .05f);
            var controller = session.Player.GetComponent<CharacterController>();
            session.Player.enabled = false;
            foreach (Vector3 destination in new[] { peak, valley })
            {
                const float step = .025f;
                float verticalSpeed = 0;
                for (int i = 0; i < 190; i++)
                {
                    Vector3 horizontal = Vector3.ProjectOnPlane(destination - session.Player.transform.position, Vector3.up);
                    if (horizontal.sqrMagnitude < .02f && controller.isGrounded) break;
                    if (controller.isGrounded && verticalSpeed < 0) verticalSpeed = -2;
                    verticalSpeed += session.Settings.gravity * step;
                    controller.Move(Vector3.ClampMagnitude(horizontal, session.Stats.MoveSpeed * step) + Vector3.up * (verticalSpeed * step));
                    yield return null;
                }
                Vector3 actual = session.Player.transform.position;
                Assert.That(Vector3.Distance(destination, actual), Is.LessThan(.55f),
                    $"Destino {destination:F2}; posición {actual:F2}; suelo {arena.Terrain.Height(actual.x, actual.z):F2}.");
            }
        }

        [UnityTest] public IEnumerator GuidedMissileHitsAndDamagesNearbyEnemy()
        {
            session.BeginRun(true);
            session.Weapon.enabled = false;
            var direct = session.RentEnemy();
            direct.Initialize(session, new Vector3(0, .05f, -4), true, 20);
            var nearby = session.RentEnemy();
            nearby.Initialize(session, new Vector3(1.8f, .05f, -4), true, 20);
            Physics.SyncTransforms();
            Vector3 from = session.Weapon.FirePoint(WeaponId.HomingMissiles);
            session.Fire(from, (direct.AimPoint - from).normalized, 100, direct);
            yield return new WaitForSeconds(.5f);
            Assert.AreEqual(direct.Health.Maximum - 100, direct.Health.Current, .01f);
            Assert.AreEqual(nearby.Health.Maximum - 70, nearby.Health.Current, .01f);
        }

        [UnityTest] public IEnumerator ObjectivesSpawnAndAwardTheirExactBonuses()
        {
            session.StartNewRun(true);
            session.DebugInvulnerability();
            session.Weapon.enabled = false;
            float deadline = Time.realtimeSinceStartup + 15;
            while ((session.MarkedElite == null || session.MarkedElite.IsEmerging) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.NotNull(session.MarkedElite);
            Assert.False(session.MarkedElite.IsEmerging);
            session.DamageEnemy(session.MarkedElite, 100000);
            yield return null;
            Assert.True(session.Objectives.Kills.Claimed);
            Assert.AreEqual(1, session.CompletedObjectives);
            Assert.IsNull(session.MarkedElite);
            while (session.State == RunState.ChoosingUpgrade) session.Choose(0);
            var objectives = session.Objectives;
            var world = session.World.Current;
            Vector3 firstSite = world.Layout.Beacons[0];
            var tower = world.Beacons[0];
            var lamp = tower.transform.Find("Luces de enlace").GetComponent<MeshRenderer>();
            var orbit = tower.transform.Find("Órbita de proximidad");
            Assert.False(orbit.gameObject.activeSelf);
            Assert.Greater(tower.GetComponent<MeshFilter>().sharedMesh.bounds.size.y, 6f);
            Assert.IsNull(tower.transform.Find("Perímetro de combate"));
            Assert.AreSame(session.Art.effects, lamp.sharedMaterial);

            MoveBeside(firstSite, 4);
            yield return PressActivation();
            Assert.False(objectives.IsActivated(0));
            Assert.True(orbit.gameObject.activeSelf);
            StringAssert.Contains("Elimina enemigos", session.InteractionHint);

            session.Player.Teleport(world.Spawn);
            Assert.Greater(Vector3.Distance(world.Spawn, firstSite), BeaconTower.InteractionRange);
            Assert.AreEqual(1, objectives.BeaconProgressAt(0));
            Assert.AreEqual(50, objectives.BeaconGoalAt(0));
            for (int kill = 1; kill < objectives.BeaconGoalAt(0); kill++)
            {
                Assert.False(objectives.CanActivateBeacon(0));
                KillAt(world.Spawn + Vector3.right * 3);
            }
            Assert.True(objectives.CanActivateBeacon(0));
            Assert.False(session.TryActivateBeacon(0));
            Assert.Zero(objectives.BeaconProgressAt(1));
            Assert.Zero(objectives.BeaconProgressAt(2));

            Vector3[] approaches = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right };
            var scrapPiles = System.Array.FindAll(world.ScrapPiles, pile => pile.isActiveAndEnabled);
            Assert.AreEqual(scrapPiles.Length, objectives.BeaconGoalAt(1));
            for (int i = 0; i < scrapPiles.Length; i++)
            {
                Assert.False(objectives.CanActivateBeacon(1));
                var pile = scrapPiles[i];
                foreach (Vector3 direction in approaches)
                {
                    MoveTo(pile.transform.position + direction * 2);
                    if (session.TrySearchScrap(pile)) break;
                }
                Assert.True(pile.Searched, $"Chatarra {i + 1}");
                Assert.False(session.TrySearchScrap(pile));
                Assert.AreEqual(i + 1, objectives.BeaconProgressAt(1));
            }
            Assert.True(objectives.CanActivateBeacon(1));
            var terminals = System.Array.FindAll(world.Computers, terminal => terminal.isActiveAndEnabled);
            Assert.AreEqual(terminals.Length, objectives.BeaconGoalAt(2));
            for (int i = 0; i < terminals.Length; i++)
            {
                Assert.False(objectives.CanActivateBeacon(2));
                var terminal = terminals[i];
                foreach (Vector3 direction in approaches)
                {
                    MoveTo(terminal.transform.position + direction * 2);
                    session.TryOpenComputer(terminal);
                    if (session.State == RunState.ChoosingItem) break;
                }
                Assert.AreEqual(RunState.ChoosingItem, session.State, $"Computadora {i + 1}");
                if (i == 0)
                {
                    session.CancelComputer();
                    Assert.Zero(objectives.BeaconProgressAt(2));
                    session.TryOpenComputer(terminal);
                }
                session.ChooseItem(0);
                Assert.AreEqual(i + 1, objectives.BeaconProgressAt(2));
            }
            Assert.True(objectives.CanActivateBeacon(2));

            for (int i = 0; i < world.Beacons.Length; i++)
            {
                MoveBeside(world.Layout.Beacons[i], 4);
                if (i == 0) yield return PressActivation();
                else Assert.True(session.TryActivateBeacon(i));
                Assert.True(objectives.IsActivated(i));
                Assert.False(session.TryActivateBeacon(i));
            }
            objectives.Defense.Add(objectives.Defense.Target);
            yield return null;
            Assert.AreEqual(3, session.CompletedObjectives);
            Assert.AreEqual(.1f, session.Stats.ObjectiveDamage, .001f);
            Assert.AreEqual(20, session.Stats.ObjectiveHealth);
            session.StartNewRun(true);
            for (int i = 0; i < world.Beacons.Length; i++) Assert.Zero(session.Objectives.BeaconProgressAt(i));
            Assert.False(session.Objectives.IsActivated(0));
            Assert.False(orbit.gameObject.activeSelf);

            void MoveBeside(Vector3 at, float distance) => MoveTo(at + Vector3.back * distance);

            void MoveTo(Vector3 at)
            {
                session.Player.Teleport(world.Terrain.Ground(at.x, at.z) + Vector3.up * .05f);
                Physics.SyncTransforms();
            }

            void KillAt(Vector3 point)
            {
                var enemy = session.RentEnemy();
                Assert.NotNull(enemy);
                enemy.Initialize(session, world.Terrain.Ground(point.x, point.z) + Vector3.up * .05f, true, 1);
                session.DamageEnemy(enemy, 100000);
            }

            IEnumerator PressActivation()
            {
                var background = InputSystem.settings.backgroundBehavior;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                var keyboard = InputSystem.AddDevice<Keyboard>();
                try
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                    yield return null;
                    yield return null;
                }
                finally
                {
                    InputSystem.RemoveDevice(keyboard);
                    InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
                    InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
#endif
                }
            }
        }

        [UnityTest] public IEnumerator ProjectilesStopAtTheWallBeforeTheHiddenEnemy()
        {
            session.BeginRun(true); session.Weapon.enabled = false;
            EnemyController hidden = null;
            foreach (var enemy in session.Enemies) if (enemy.transform.position.z > 12) hidden = enemy;
            Assert.NotNull(hidden); float before = hidden.Health.Current;
            Vector3 from = session.Weapon.Muzzle;
            session.Fire(from, (hidden.AimPoint - from).normalized, 9999, null);
            yield return new WaitForSeconds(.8f);
            Assert.AreEqual(before, hidden.Health.Current); Assert.AreEqual(0, session.ActiveShots);
        }
    }
}
