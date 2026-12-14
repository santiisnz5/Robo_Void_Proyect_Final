using UnityEngine;
using UnityEngine.InputSystem;

namespace RobotSurvivor.Prototype
{
    public sealed partial class PrototypeHUD
    {
        private RobotSelectionPreview chassisPreview;
        private bool quickSelection, previewDirty;
        private float previewYaw;
        private float nextAnimatedPreview;
        private const float PreviewInterval = 1f / 24f;
        private string chassisStatLine;
        public bool CharacterSelectionOpen { get; private set; }
        public RobotChassisId PreviewChassis { get; private set; }

        public void OpenCharacterSelection(bool quick)
        {
            if (!session.Ready || session.State != RunState.MainMenu || settingsOpen || CharacterSelectionOpen) return;
            CloseMainMenuPage();
            quickSelection = quick;
            PreviewChassis = session.CanDeployChassis(session.SelectedChassis, quick) ? session.SelectedChassis : RobotChassisId.Centinela;
            RefreshChassisStatLine();
            previewYaw = 25;
            previewDirty = CharacterSelectionOpen = true;
        }

        public void SelectChassis(RobotChassisId id)
        {
            if (!CharacterSelectionOpen || !RobotChassis.Contains(id) || id == PreviewChassis) return;
            PreviewChassis = id;
            RefreshChassisStatLine();
            previewDirty = true;
        }

        private void RefreshChassisStatLine()
        {
            var chassis = RobotChassis.Get(PreviewChassis);
            chassisStatLine = $"{chassis.BaseSpeed(session.Settings):0.##} m/s   ·   {chassis.BaseHealth(session.Settings):0.##} PS";
        }

        public void ConfirmCharacterSelection()
        {
            if (!CharacterSelectionOpen || session.State != RunState.MainMenu || settingsOpen ||
                !session.CanDeployChassis(PreviewChassis, quickSelection)) return;
            CloseCharacterSelection();
            session.StartNewRun(quickSelection, PreviewChassis, animateLanding: true);
        }

        public void CloseCharacterSelection()
        {
            CharacterSelectionOpen = false;
            chassisPreview?.Dispose();
            chassisPreview = null;
        }

        private void UpdateCharacterSelection()
        {
            if (!CharacterSelectionOpen) return;
            var keyboard = Keyboard.current;
            if (session.State != RunState.MainMenu || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame))
            {
                CloseCharacterSelection();
                return;
            }
            if (keyboard != null)
            {
                if (keyboard.upArrowKey.wasPressedThisFrame)
                    SelectChassis((RobotChassisId)(((int)PreviewChassis + RobotChassis.Count - 1) % RobotChassis.Count));
                if (keyboard.downArrowKey.wasPressedThisFrame)
                    SelectChassis((RobotChassisId)(((int)PreviewChassis + 1) % RobotChassis.Count));
            }
            bool animated = RobotLocomotion.HasCustomAnimations(PreviewChassis);
            float now = Time.unscaledTime;
            if ((!previewDirty && (!animated || now < nextAnimatedPreview)) ||
                SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            chassisPreview ??= new RobotSelectionPreview(session);
            chassisPreview.Render(PreviewChassis, previewYaw, now);
            nextAnimatedPreview = previewDirty ? now + PreviewInterval : Mathf.Max(now, nextAnimatedPreview + PreviewInterval);
            previewDirty = false;
        }

        private void RotateChassis(float angle)
        {
            previewYaw = Mathf.Repeat(previewYaw + angle, 360);
            previewDirty = true;
        }

        public void ToggleMovementPreview()
        {
            if (!CharacterSelectionOpen || !RobotLocomotion.HasCustomAnimations(PreviewChassis) || chassisPreview == null) return;
            chassisPreview.ToggleWalk();
            previewDirty = true;
        }

        public void PlayEvasionPreview()
        {
            if (!CharacterSelectionOpen || !RobotLocomotion.HasCustomAnimations(PreviewChassis) || chassisPreview == null) return;
            chassisPreview.PlayEvasion(Time.unscaledTime);
            previewDirty = true;
        }

        private static readonly Color HangarPanelFill = new Color(.02f, .045f, .065f, .94f);
        private static readonly Color HangarTileFace = new Color(.07f, .11f, .15f);

        private void DrawCharacterSelection()
        {
            var selected = RobotChassis.Get(PreviewChassis);
            bool pyros = PreviewChassis == RobotChassisId.Pyros;
            bool azel = PreviewChassis == RobotChassisId.Azel;
            bool bio = PreviewChassis == RobotChassisId.BioCore;
            Color accent = pyros ? (Color)PyrosVoxelModels.Flame : azel ? (Color)AzelVoxelModels.Cyan : selected.Armor;
            bool repaint = Event.current.type == EventType.Repaint;
            if (menuGlyphAtlas == null) CreateMenuArt();

            if (repaint)
            {
                DrawHangarBackdrop();
                DrawPixelText(new Rect(52, 28, 700, 14), "ROBOT SURVIVOR / HANGAR DE DESPLIEGUE", 2, MenuCyan);
                DrawExtrudedText("SELECCIONA TU", 52, 54, 6, MenuCyan, MenuCyan);
                DrawExtrudedText("ROBOT", 52 + 14 * 36, 54, 6, MenuGold, MenuGold);
                var edge = new Color(.42f, .78f, .82f, .37f);
                Fill(new Rect(46, 121, 1274, 1), edge);
                Fill(new Rect(46, 119, 120, 3), MenuCyan);
                Fill(new Rect(1200, 119, 120, 3), MenuGold);
            }
            if (MenuButton(new Rect(1110, 46, 210, 54), "← VOLVER · ESC", MenuTone.Steel, 2.2f))
            {
                CloseCharacterSelection();
                return;
            }

            DrawChassisRoster();
            DrawChassisShowcase(accent);

            if (repaint)
            {
                HangarPanel(new Rect(938, 142, 382, 543), MenuSteel);
                Fill(new Rect(958, 168, 6, 70), accent);
                DrawPixelText(new Rect(976, 170, 320, 14), selected.Model, 2, accent);
                DrawExtrudedText(selected.Name, 976, 196, 5, accent, accent);
                Label(new Rect(955, 252, 348, 104), selected.Description, body, MenuText);
                Fill(new Rect(957, 363, 345, 1), new Color(.42f, .78f, .82f, .37f));
            }
            var starter = session.Catalog.Weapon(selected.StartingWeapon);
            Color weaponColor = ArsenalCatalog.Color(starter.id);
            bool lightweight = selected.MovementMultiplier != 1 || selected.HealthMultiplier != 1;
            if (repaint)
            {
                PixelFrame(new Rect(960, 381, 64, 64), weaponColor, HudInk);
                GUI.DrawTexture(new Rect(967, 388, 50, 50), hudIcons.Weapon(starter.id));
                DrawPixelText(new Rect(1037, 389, 270, 13), "ARMA INICIAL · NIVEL 1", 1.8f, weaponColor);
                DrawPixelText(new Rect(1037, 413, 270, 20), starter.title, FitPixel(starter.title, 266, 2.6f, 1.6f), MenuText);
                DrawPixelText(new Rect(957, 456, 346, 13), bio ? "PASIVA / PULSO RADIOACTIVO" :
                    azel ? "PASIVA / FILO DE COBALTO" : pyros ? "PASIVA / SOBRECARGA TÉRMICA" :
                    selected.EnergyAffinity ? "PASIVA / INDUCCIÓN DE CAMPO" :
                    lightweight ? "PASIVA / CHASIS LIGERO" : "CHASIS ESTÁNDAR", 1.8f, accent);
                DrawPixelText(new Rect(957, 477, 346, 17), chassisStatLine, 2.4f, MenuText);
            }
            if (bio)
                Label(new Rect(955, 500, 348, 63),
                    $"Cada {RadioactivePulse.Interval:0} s: −{RadioactivePulse.SlowFraction:0%} velocidad en {RadioactivePulse.Radius:0} m durante {RadioactivePulse.SlowDuration:0.#} s.\n+{selected.BaseArmor:0} de armadura base.\nConvierte el {RadioactivePulse.AbsorptionExperience:0%} del daño absorbido en EXP.", small, muted);
            else if (azel)
                Label(new Rect(955, 500, 348, 63),
                    $"{selected.CriticalChance:0%} de probabilidad de crítico · ×{RunStats.CobaltCriticalDamage:0.#} daño.\nCada baja: +{RunStats.CobaltMoveBonus:0%} velocidad durante {RunStats.CobaltDuration:0.#} s\ny un bloqueo de proyectil en ese intervalo.", small, muted);
            else if (pyros)
                Label(new Rect(955, 500, 348, 63),
                    $"La cercanía y los golpes acumulan calor.\nAl golpear o sufrir daño: +{ThermalOvercharge.CadenceBonus:0%} cadencia ({ThermalOvercharge.Duration:0} s)\ny quemadura a {ThermalOvercharge.Radius:0.#} m · {ThermalOvercharge.BurnDps:0} PS/s durante {ThermalOvercharge.Duration:0} s.", small, muted);
            else if (selected.EnergyAffinity)
                Label(new Rect(955, 500, 348, 61),
                    $"+{RobotChassis.EnergyDamageBonus:0%} de daño con armas de energía.\n+{RobotChassis.CoilJumpBonus} salto de la Bobina Eléctrica.\n+{RobotChassis.AreaRadiusBonus:0%} de radio en zonas de daño.", small, muted);
            else if (lightweight)
            {
                Label(new Rect(955, 520, 172, 27), $"{selected.MovementMultiplier - 1:+0%;-0%} velocidad base", small, VoxelPalette.Uncommon);
                Label(new Rect(1130, 520, 171, 27), $"{selected.HealthMultiplier - 1:+0%;-0%} salud base", small, VoxelPalette.Elite);
            }
            var requirement = Challenges.ForReward(UnlockCategory.Chassis, (int)PreviewChassis);
            bool locked = !session.CanDeployChassis(PreviewChassis, quickSelection);
            if (repaint)
            {
                var notice = new Rect(957, 564, 346, 30);
                if (locked) DrawPixelText(notice, "DESAFÍO " + requirement.Title + ": " + requirement.Objective, 1.6f, MenuGold, TextAnchor.LowerLeft);
                else DrawPixelText(notice, quickSelection ? "PRUEBA RÁPIDA · SIN PROGRESO DE DESAFÍOS" : "MODO / PARTIDA NORMAL",
                    1.8f, quickSelection ? (Color)MenuCyan : accent, TextAnchor.LowerLeft);
            }
            var confirm = new Rect(957, 606, 346, 62);
            bool pressed = locked
                ? MenuButton(confirm, "VER DESAFÍO", MenuTone.Steel, 3f, 1)
                : MenuButton(confirm, "CONFIRMAR Y JUGAR", MenuTone.Gold, 2.6f, 0);
            if (!pressed) return;
            if (locked) OpenChassisChallenge(requirement);
            else ConfirmCharacterSelection();
        }

        private void DrawHangarBackdrop()
        {
            DrawMenuBackground();
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.012f, .03f, .05f, .82f));
            GUI.matrix = matrix;
        }

        /// <summary>Panel translúcido con borde fino y escuadras, como el recuadro del menú principal.</summary>
        private void HangarPanel(Rect rect, Color accent)
        {
            CutCorners(new Rect(rect.x + 3, rect.y + 5, rect.width, rect.height), 9, new Color(0, 0, 0, .4f));
            CutCorners(rect, 9, new Color(accent.r, accent.g, accent.b, .42f));
            CutCorners(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), 7, HangarPanelFill);
            MenuCorners(new Rect(rect.x - 6, rect.y - 6, rect.width + 12, rect.height + 12), 18,
                new Color(accent.r, accent.g, accent.b, .75f));
        }

        private void DrawChassisRoster()
        {
            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint)
            {
                HangarPanel(new Rect(46, 142, 333, 543), MenuCyan);
                DrawPixelText(new Rect(64, 162, 280, 21), "CHASIS", 3, MenuText);
                Fill(new Rect(64, 191, 44, 2), MenuCyan);
            }
            int columns = RobotChassis.Count >= 8 ? 2 : 1;
            int rows = (RobotChassis.Count + columns - 1) / columns;
            float tileStep = Mathf.Min(104, 430f / rows);
            float columnStep = 308f / columns;
            int available = 0;
            for (int i = 0; i < RobotChassis.Count; i++)
            {
                var id = (RobotChassisId)i;
                var tile = new Rect(63 + i % columns * columnStep, 203 + i / columns * tileStep, columnStep - 9, tileStep - 7);
                bool canDeploy = session.CanDeployChassis(id, quickSelection);
                if (canDeploy) available++;
                if (ChassisTile(tile, id, id == PreviewChassis, canDeploy)) SelectChassis(id);
            }
            if (repaint)
                DrawPixelText(new Rect(65, 652, 290, 13), $"{available} / {RobotChassis.Count} DISPONIBLES", 1.8f, MenuSteel);
        }

        private bool ChassisTile(Rect tile, RobotChassisId id, bool active, bool canDeploy)
        {
            bool hover = GUI.enabled && tile.Contains(Event.current.mousePosition);
            bool pressed = GUI.Button(tile, GUIContent.none, GUIStyle.none);
            if (Event.current.type != EventType.Repaint) return pressed;

            var chassis = RobotChassis.Get(id);
            Color armor = chassis.Armor;
            Color accent = active ? (canDeploy ? armor : (Color)MenuRed) : hover ? (Color)MenuCyan : MenuSteel;
            if (!active && !hover && !canDeploy) accent.a = .55f;
            CutCorners(new Rect(tile.x + 2, tile.y + 3, tile.width, tile.height), 6, new Color(.015f, .027f, .044f, .93f));
            CutCorners(tile, 6, accent);
            CutCorners(new Rect(tile.x + 3, tile.y + 3, tile.width - 6, tile.height - 6), 4, new Color(.04f, .073f, .095f, .98f));
            Color face = active ? Color.Lerp(HangarTileFace, accent, .18f) : hover ? Color.Lerp(HangarTileFace, accent, .1f) : HangarTileFace;
            CutCorners(new Rect(tile.x + 6, tile.y + 6, tile.width - 12, tile.height - 12), 3, face);
            if (active) MenuCorners(new Rect(tile.x - 4, tile.y - 4, tile.width + 8, tile.height + 8), 11, accent);

            Color previous = GUI.color;
            GUI.color = canDeploy ? Color.white : new Color(.55f, .6f, .65f, .5f);
            GUI.DrawTexture(new Rect(tile.center.x - 23, tile.y + 8, 46, 46), hudIcons.Portrait(id));
            GUI.color = previous;

            Color name = !canDeploy ? (Color)MenuSteel : active ? armor : hover ? (Color)MenuCyan : MenuText;
            DrawPixelText(new Rect(tile.x + 6, tile.y + 60, tile.width - 12, 14), chassis.Name,
                FitPixel(chassis.Name, tile.width - 16, 2, 1.4f), name, TextAnchor.UpperCenter);
            if (!canDeploy)
                DrawPixelText(new Rect(tile.x + 6, tile.y + 79, tile.width - 12, 11), "BLOQUEADO", 1.5f, MenuRed, TextAnchor.UpperCenter);
            if (active) Fill(new Rect(tile.xMax - 16, tile.y + 9, 7, 7), accent);
            return pressed;
        }

        private void DrawChassisShowcase(Color accent)
        {
            var previewRect = new Rect(438, 184, 440, 440);
            if (Event.current.type == EventType.Repaint)
            {
                HangarPanel(new Rect(396, 142, 525, 543), accent);
                DrawPixelText(new Rect(416, 160, 480, 14), "EXPOSITOR / MODELO 3D", 2, accent);
                Fill(previewRect, new Color(.035f, .06f, .085f, 1));
                if (chassisPreview != null) GUI.DrawTexture(previewRect, chassisPreview.Texture);
                MenuCorners(new Rect(previewRect.x - 4, previewRect.y - 4, previewRect.width + 8, previewRect.height + 8), 14,
                    new Color(accent.r, accent.g, accent.b, .65f));
            }

            const float y = 634, height = 40;
            if (!RobotLocomotion.HasCustomAnimations(PreviewChassis))
            {
                if (MenuButton(new Rect(436, y, 150, height), "← GIRAR", MenuTone.Steel, 2)) RotateChassis(-30);
                if (MenuButton(new Rect(730, y, 150, height), "GIRAR →", MenuTone.Steel, 2)) RotateChassis(30);
                return;
            }
            bool walking = chassisPreview?.Walking == true;
            if (MenuButton(new Rect(436, y, 105, height), "← GIRAR", MenuTone.Steel, 1.9f)) RotateChassis(-30);
            if (MenuButton(new Rect(549, y, 105, height), walking ? "PARAR" : "MOVER", MenuTone.Steel, 1.9f, -1, walking)) ToggleMovementPreview();
            if (MenuButton(new Rect(662, y, 105, height), "EVASIÓN", MenuTone.Steel, 1.9f)) PlayEvasionPreview();
            if (MenuButton(new Rect(775, y, 105, height), "GIRAR →", MenuTone.Steel, 1.9f)) RotateChassis(30);
        }
    }
}
