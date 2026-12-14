using System;
using System.Text;
using UnityEngine;
namespace RobotSurvivor.Prototype
{
    [RequireComponent(typeof(GameSession))]
    public sealed partial class PrototypeHUD : MonoBehaviour
    {
        private GameSession session;
        private GUIStyle body, small, heading, title, button, card, centered, toggle;
        private readonly StringBuilder builder = new StringBuilder(2048);
        private readonly string[] choiceTitles = new string[3], choiceBodies = new string[3];
        private readonly string[] objectiveLabels = new string[3];
        private readonly Vector2[] choiceScroll = new Vector2[3];
        private string metrics = "";
        private string healthLabel, phaseLabel, portalLabel;
        private float nextRefresh;
        private int lastRevision = -1;
        private RunState lastState;
        private bool settingsOpen { get => session.SettingsOpen; set => session.SettingsOpen = value; }
        private readonly Color ink = VoxelPalette.Floor, panel = VoxelPalette.Grid, muted = VoxelPalette.Common, teal = VoxelPalette.Visor, amber = VoxelPalette.Robot;
        private void Awake()
        {
            session = GetComponent<GameSession>();
            session.CombatDamage += AddDamagePopup;
            session.CombatCleared += ClearDamagePopups;
        }
        private void OnDestroy()
        {
            if (session != null)
            {
                session.CombatDamage -= AddDamagePopup;
                session.CombatCleared -= ClearDamagePopups;
            }
            hudIcons.Dispose();
            if (mapIcons != null) Destroy(mapIcons);
            CloseCharacterSelection();
            if (numberAtlas != null) Destroy(numberAtlas);
            if (menuGlyphAtlas != null) Destroy(menuGlyphAtlas);
            if (menuShade != null) Destroy(menuShade);
        }
        private void Update()
        {
            if (!session.Ready) return;
            UpdateMainMenuPage();
            if (session.State is not (RunState.Dead or RunState.Victory)) resultState = RunState.MainMenu;
            if (!session.InventoryOpen && session.State != RunState.Paused) inventoryNeedsRefresh = true;
            if (lastState != session.State) settingsOpen = false;
            if (Time.unscaledTime >= nextRefresh || lastRevision != session.Revision || lastState != session.State) RefreshCache();
            FinishPendingMenuAction();
        }
        private void LateUpdate() => UpdateCharacterSelection();
        private void Styles()
        {
            if (body != null) return;
            body = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = false }; body.normal.textColor = Color.white;
            small = new GUIStyle(body) { fontSize = 15 }; small.normal.textColor = muted;
            heading = new GUIStyle(body) { fontSize = 26, fontStyle = FontStyle.Bold };
            title = new GUIStyle(heading) { fontSize = 54 };
            centered = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true, padding = new RectOffset(15, 15, 10, 10) };
            card = new GUIStyle(button) { fontSize = 18, alignment = TextAnchor.UpperLeft, padding = new RectOffset(22, 22, 20, 20) };
            toggle = new GUIStyle(GUI.skin.toggle) { fontSize = 18, wordWrap = true }; toggle.normal.textColor = Color.white;
        }
        private void RefreshCache()
        {
            if (lastState != session.State || lastRevision != session.Revision)
            {
                Array.Clear(choiceScroll, 0, choiceScroll.Length);
                inventoryNeedsRefresh = true;
            }
            lastState = session.State; lastRevision = session.Revision; nextRefresh = Time.unscaledTime + .2f;
            if (session.Stats == null) return;
            healthLabel = $"{session.PlayerHealth.Current:0} / {session.PlayerHealth.Maximum:0}";
            if (session.World != null && session.World.Current != null)
            {
                phaseLabel = $"FASE {session.Campaign.StageIndex + 1}/4 · {session.World.Current.Definition.title.ToUpperInvariant()}";
                var campaign = session.Campaign;
                portalLabel = campaign.PortalReady ? "PORTAL ABIERTO · ACÉRCATE Y PRESIONA E" :
                    campaign.IsFinalStage ? (session.BossShielded ? "DESACTIVA LOS CUATRO PILARES" : "ESCUDO CAÍDO · DERROTA AL GUARDIÁN") :
                    campaign.BossActive ? "DERROTA AL GUARDIÁN PARA ABRIR EL PORTAL" :
                    "SOBRECARGA · ACTIVA EL PORTAL Y ENFRENTA AL GUARDIÁN";
            }
            RefreshPillarLabels();
            var stats = session.Stats;
            if (session.Preferences.ShowMetrics)
                metrics = $"{session.FramesPerSecond:0} FPS | Pico: {session.PeakFrameMs:0.0} ms\nEnemigos: {session.Enemies.Count} | Balas: {session.ActiveShots} + {session.ActiveEnemyShots}\nEXP: {session.ActiveExperience} | Solicitudes omitidas: {session.PoolMisses}\nPerfil {(session.Lightweight ? "Ligero" : "Equilibrado")} · F3 cambia";
            RefreshObjectiveLabels();
            RefreshCombatLabels();
            if (session.State == RunState.ChoosingUpgrade)
            {
                for (int i = 0; i < session.Options.Count; i++) RefreshUpgradeCard(i, session.Options[i]);
            }
            if (session.State == RunState.ChoosingItem)
            {
                for (int i = 0; i < 3; i++)
                {
                    int index = session.ItemOffers[i];
                    if (index >= 0) RefreshItemCard(i, index);
                }
            }
            if (session.State == RunState.ChoosingPillar)
                for (int i = 0; i < session.PillarOffers.Count; i++) RefreshPillarCard(i, session.PillarOffers[i]);
        }

        private void RefreshObjectiveLabels()
        {
            if (session.Objectives != null)
            {
                var o = session.Objectives;
                var world = session.World.Current;
                var elite = session.MarkedElite;
                string eliteLocation = KnownBearing(elite != null ? elite.transform.position : world.Layout.Elite);
                objectiveLabels[0] = (o.Kills.Claimed ? "Élite eliminado" : $"Caza al élite · {eliteLocation}") +
                    $"\n+{session.EliteExperienceReward * session.Stats.ExperienceMultiplier} EXP";
                int beacon = NearestBeacon();
                string beaconDirection = beacon < 0 ? "" : $" · {Bearing(world.Beacons[beacon].Position)}";
                objectiveLabels[1] = (o.Devices.Claimed ? "Balizas activadas" :
                    $"Activa balizas {o.Devices.Progress:0}/{ObjectiveTracker.BeaconCount}{beaconDirection}") +
                    "\n+10% ataque durante el intento";
                objectiveLabels[2] = (o.Defense.Claimed ? "Generador defendido" :
                    $"Defiende {o.Defense.Progress:0}/{o.Defense.Target:0}s · {KnownBearing(world.Layout.Defense)}") +
                    "\n+20 salud máxima durante el intento";
            }
        }
        private static readonly string[] Directions = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };

        private string Bearing(Vector3 position)
        {
            Vector3 delta = position - session.Player.transform.position;
            delta.y = 0;
            if (delta.sqrMagnitude < 2.25f) return "aquí";
            int sector = Mathf.RoundToInt(Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg / 45);
            return $"{Directions[(sector + 8) % 8]} {delta.magnitude:0} m";
        }

        private string KnownBearing(Vector3 position) => session.World.Current.Exploration.IsRevealed(position) ? Bearing(position) : "Sin descubrir";

        private int NearestBeacon()
        {
            Vector3 player = session.Player.transform.position;
            int closest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < session.World.Current.Beacons.Length; i++)
            {
                Vector3 position = session.World.Current.Beacons[i].Position;
                float distance = (position - player).sqrMagnitude;
                if (session.Objectives.IsActivated(i) || distance >= best) continue;
                best = distance;
                closest = i;
            }
            return closest;
        }

        private void OnGUI()
        {
            if (session == null) return; Styles();
            Matrix4x4 previous = GUI.matrix; Color color = GUI.color; bool controlsEnabled = GUI.enabled;
            float scale = Mathf.Min(Screen.width / 1366f, Screen.height / 768f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1366 * scale) * .5f, (Screen.height - 768 * scale) * .5f, 0), Quaternion.identity, Vector3.one * scale);
            try
            {
                if (session.Ready && lastRevision != session.Revision) RefreshCache();
                // The settings overlay must consume input without activating buttons behind it.
                GUI.enabled = controlsEnabled && !settingsOpen && session.PortalFadeOpacity <= 0;
                if (Event.current.type == EventType.Repaint &&
                    (session.IsPlaying || session.State == RunState.DeathSequence) && session.FollowCamera.enabled)
                {
                    float flash = session.DamageFlashOpacity;
                    if (flash > 0) FadeScreen(flash, new Color(.88f, .01f, .03f));
                }
                if (session.State == RunState.MainMenu)
                {
                    if (CharacterSelectionOpen) DrawCharacterSelection();
                    else DrawMenu();
                }
                else if (session.State == RunState.Deploying)
                {
                    if (Event.current.type == EventType.Repaint) DrawDeploymentCinema();
                }
                else if (session.State == RunState.DeathSequence) DrawDeathSequence();
                else if (session.Ready)
                {
                    if (Event.current.type == EventType.Repaint && !session.MapOpen && session.State != RunState.Transitioning)
                        DrawCombat();
                    if (session.State is RunState.ChoosingUpgrade or RunState.ChoosingItem or RunState.ChoosingPillar) DrawChoices();
                    else if (session.State == RunState.Dead || session.State == RunState.Victory) DrawResult();
                    else if (session.DebugOpen) DrawDebug();
                    else if (session.InventoryOpen) DrawInventory();
                    else if (session.State == RunState.Paused) DrawPause();
                    else if (session.MapOpen) DrawWorldMap();
                }
                GUI.enabled = controlsEnabled;
                if (settingsOpen) DrawSettings();
                if (session.PortalFadeOpacity > 0) FadeScreen(session.PortalFadeOpacity);
            }
            finally { GUI.matrix = previous; GUI.color = color; GUI.enabled = controlsEnabled; }
        }
        private void Fill(Rect rect, Color color) { Color old = GUI.color; GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = old; }
        private void Panel(Rect rect) { Fill(rect, panel); Fill(new Rect(rect.x, rect.y, 3, rect.height), teal); }
        private void Label(Rect rect, string text, GUIStyle style, Color color) { Color old = GUI.color; GUI.color = color; GUI.Label(rect, text, style); GUI.color = old; }
        private void Bar(Rect rect, float value, Color color) { Fill(rect, new Color(.12f, .18f, .24f)); Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(value), rect.height), color); }
        private bool Button(Rect rect, string text) { return GUI.Button(rect, text, button); }
        private static string Clock(double seconds) { int n = Mathf.Max(0, (int)seconds); return (n / 60).ToString("00") + ":" + (n % 60).ToString("00"); }
        private void Shade()
        {
            // Cubre toda la ventana, incluidas las franjas fuera del área 1366 × 768.
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.015f, .025f, .045f, .94f));
            GUI.matrix = matrix;
        }

        private void FadeScreen(float opacity) => FadeScreen(opacity, Color.black);

        private void FadeScreen(float opacity, Color tint)
        {
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            tint.a = opacity;
            Fill(new Rect(0, 0, Screen.width, Screen.height), tint);
            GUI.matrix = matrix;
        }

        private void DrawDeploymentCinema()
        {
            float progress = session.DeploymentProgress;
            float entrance = Mathf.SmoothStep(0, 1, progress / .09f);
            float exit = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.87f, 1, progress));
            float height = Screen.height * .045f * entrance * (1 - exit);
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Fill(new Rect(0, 0, Screen.width, height), Color.black);
            Fill(new Rect(0, Screen.height - height, Screen.width, height), Color.black);
            float fade = 1 - Mathf.SmoothStep(0, 1, progress / .10f);
            if (fade > 0) Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, fade));
            GUI.matrix = matrix;
        }
        private void DrawDebug()
        {
            Shade(); Panel(new Rect(245, 49, 876, 670)); GUI.Label(new Rect(275, 72, 816, 45), "PRUEBAS DEL PROTOTIPO", heading);
            string[] labels = { "Equipar cuatro armas base", "+100 EXP", "+1 proyectil", "Acumular item de salud", "Activar sobrecarga", "Ir al portal", "Eliminar jefe", session.Invulnerable ? "Desactivar invulnerabilidad" : "Activar invulnerabilidad", "Solicitar 25 enemigos", "Prueba de paredes y 360 grados" };
            for (int i = 0; i < labels.Length; i++)
            {
                if (!Button(new Rect(275 + (i % 2) * 416, 150 + (i / 2) * 82, 400, 63), labels[i])) continue;
                switch (i)
                {
                    case 0: session.DebugFullArsenal(); break;
                    case 1: session.DebugExperience(); return;
                    case 2: session.DebugAddProjectiles(); break;
                    case 3: session.DebugItem(0); break;
                    case 4: session.DebugTimer(); break;
                    case 5: session.DebugTeleportPortal(); break;
                    case 6: session.DebugDefeatBoss(); break;
                    case 7: session.DebugInvulnerability(); break;
                    case 8: session.DebugStress(); break;
                    case 9: session.BeginRun(true); return;
                }
                RefreshCache();
            }
            GUI.Label(new Rect(275, 572, 810, 42), "Las ayudas marcan este intento como prueba. No se guardaran records.", small);
            if (Button(new Rect(275, 636, 816, 49), "Cerrar pruebas · F1 o Escape")) session.CloseDebug();
        }
    }
}
