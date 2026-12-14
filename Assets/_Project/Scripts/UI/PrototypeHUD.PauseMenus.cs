using System.Collections.Generic;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>
    /// Menú de pausa, ajustes e inventario del intento con el acabado del menú principal.
    /// </summary>
    public sealed partial class PrototypeHUD
    {
        private const int MenuIconPlay = 0, MenuIconInventory = 2, MenuIconSettings = 4, MenuIconQuit = 5, MenuIconRestart = 6;
        private static readonly Color MenuEdge = new Color(.42f, .78f, .82f, .37f);
        private static readonly string[,] ControlHints =
        {
            { "WASD", "Mover" }, { "RATÓN", "Cámara" }, { "ESPACIO", "Saltar" }, { "SHIFT", "Esquiva" }, { "E", "Interactuar" },
            { "TAB", "Mapa (mantener)" }, { "I", "Inventario" }, { "ESC", "Pausa" }, { "F3", "Perfil gráfico" }, { "F1", "Pruebas" }
        };

        private readonly List<int> inventoryItems = new List<int>(24);
        private readonly List<string> inventoryBenefits = new List<string>(24);
        private readonly string[] statLabels = new string[20], statValues = new string[20];
        private int statCount;
        private string chassisNotes = "", objectiveBonus = "";
        private Vector2 inventoryScroll;
        private bool inventoryNeedsRefresh = true;

        // ───────────────────────────── Pausa ─────────────────────────────

        private void DrawPause()
        {
            Shade();
            if (menuGlyphAtlas == null) CreateMenuArt();
            var panel = new Rect(443, 84, 480, 600);
            if (Event.current.type == EventType.Repaint)
            {
                HangarPanel(panel, MenuCyan);
                DrawPixelText(new Rect(473, 108, 420, 13), "COMBATE DETENIDO", 1.8f, MenuSteel);
                DrawExtrudedText("PAUSA", 473, 130, 7, MenuCyan, MenuGold);
                DrawPixelText(new Rect(473, 194, 420, 13), phaseLabel, FitPixel(phaseLabel, 420, 1.8f, 1.2f), MenuCyan);
                DrawPixelText(new Rect(473, 214, 420, 13),
                    $"TIEMPO {Clock(session.Campaign.TotalSeconds)} · NIVEL {session.Progression.Level} · BAJAS {session.Kills}", 1.8f, MenuText);
                Fill(new Rect(473, 240, 420, 1), MenuEdge);
                Fill(new Rect(473, 238, 80, 3), MenuCyan);
            }

            const float x = 465, width = 436, height = 54, step = 64, pixel = 2.4f;
            float y = 258;
            if (MenuButton(new Rect(x, y, width, height), "CONTINUAR", MenuTone.Gold, pixel, MenuIconPlay)) session.Resume();
            if (MenuButton(new Rect(x, y += step, width, height), "AJUSTES Y CONTROLES", MenuTone.Steel, pixel, MenuIconSettings)) settingsOpen = true;
            if (MenuButton(new Rect(x, y += step, width, height), "INVENTARIO DEL INTENTO", MenuTone.Steel, pixel, MenuIconInventory)) session.OpenInventory();
            if (MenuButton(new Rect(x, y += step, width, height), "REINICIAR DESDE CERO", MenuTone.Steel, pixel, MenuIconRestart))
                session.BeginRun(false, animateLanding: true);
            if (MenuButton(new Rect(x, y += step, width, height), "ABANDONAR AL MENÚ", MenuTone.Red, pixel, MenuIconQuit)) session.ReturnToMenu();

            if (Event.current.type != EventType.Repaint) return;
            DrawPixelText(new Rect(473, 600, 420, 30), "REINICIAR O ABANDONAR ELIMINA TODAS LAS MEJORAS DEL INTENTO.", 1.6f, MenuRed);
            DrawPixelText(new Rect(473, 646, 420, 12), "ESC · VOLVER AL COMBATE", 1.6f, MenuSteel);
        }

        // ──────────────────────────── Ajustes ────────────────────────────

        private void DrawSettings()
        {
            Shade();
            if (menuGlyphAtlas == null) CreateMenuArt();
            var p = session.Preferences;
            if (Event.current.type == EventType.Repaint)
            {
                HangarPanel(new Rect(180, 40, 1006, 688), MenuCyan);
                DrawPixelText(new Rect(210, 62, 900, 13), "SISTEMA / CONFIGURACIÓN", 1.8f, MenuSteel);
                DrawExtrudedText("AJUSTES", 210, 84, 5.4f, MenuCyan, MenuGold);
                Fill(new Rect(210, 140, 946, 1), MenuEdge);
                Fill(new Rect(210, 138, 100, 3), MenuCyan);
                SettingsSection(new Rect(210, 160, 440, 20), "AUDIO Y CÁMARA");
                SettingsSection(new Rect(716, 160, 440, 20), "RENDIMIENTO Y PRUEBAS");
                SettingsSection(new Rect(210, 452, 946, 20), "CONTROLES");
            }

            float master = SettingsSlider(new Rect(210, 196, 440, 52), "VOLUMEN GENERAL", p.Master, 0, 1, $"{p.Master:0%}");
            float music = SettingsSlider(new Rect(210, 258, 440, 52), "MÚSICA", p.Music, 0, 1, $"{p.Music:0%}");
            float effects = SettingsSlider(new Rect(210, 320, 440, 52), "EFECTOS", p.Effects, 0, 1, $"{p.Effects:0%}");
            float sensitivity = SettingsSlider(new Rect(210, 382, 440, 52), "SENSIBILIDAD DEL RATÓN", p.Sensitivity, .25f, 3, $"×{p.Sensitivity:0.00}");
            bool light = SettingsToggle(new Rect(716, 196, 440, 66), p.Lightweight, "PERFIL LIGERO",
                "Menos sombras y menor resolución interna. F3 lo alterna en partida.");
            bool metricsOn = SettingsToggle(new Rect(716, 274, 440, 66), p.ShowMetrics, "MOSTRAR MÉTRICAS",
                "FPS, pico de fotograma y presupuestos de objetos en pantalla.");
            bool debug = SettingsToggle(new Rect(716, 352, 440, 66), p.DebugTools, "HERRAMIENTAS F1",
                "Habilita las pruebas. Las partidas con ayudas no cuentan para récords.");
            if (master != p.Master || music != p.Music || effects != p.Effects || sensitivity != p.Sensitivity ||
                light != p.Lightweight || metricsOn != p.ShowMetrics || debug != p.DebugTools)
            {
                p.Configure(master, music, effects, sensitivity, light, metricsOn, debug);
                session.ApplyPreferences();
            }

            if (Event.current.type == EventType.Repaint)
            {
                for (int i = 0; i < ControlHints.GetLength(0); i++)
                    ControlChip(new Rect(210 + i % 5 * 192, 488 + i / 5 * 46, 182, 36), ControlHints[i, 0], ControlHints[i, 1]);
                Label(new Rect(210, 586, 946, 26), "Los disparos son automáticos y respetan las paredes.", small, MenuText);
            }
            if (MenuButton(new Rect(483, 634, 400, 60), "GUARDAR Y VOLVER", MenuTone.Gold, 2.8f, MenuIconSettings))
            {
                p.Save();
                settingsOpen = false;
                RefreshCache();
            }
        }

        private void SettingsSection(Rect rect, string title)
        {
            Fill(new Rect(rect.x, rect.y + 2, 4, 14), MenuCyan);
            DrawPixelText(new Rect(rect.x + 14, rect.y + 2, rect.width - 14, 14), title, 2, MenuText);
        }

        /// <summary>Deslizador con el acabado del menú. El arrastre sigue activo fuera del rectángulo.</summary>
        private float SettingsSlider(Rect rect, string label, float value, float min, float max, string valueText)
        {
            var track = new Rect(rect.x, rect.y + 28, rect.width, 18);
            int id = GUIUtility.GetControlID(FocusType.Passive);
            var e = Event.current;
            bool hover = GUI.enabled && track.Contains(e.mousePosition);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (hover && e.button == 0)
                    {
                        GUIUtility.hotControl = id;
                        value = SliderValue(track, e.mousePosition.x, min, max);
                        e.Use();
                    }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id)
                    {
                        value = SliderValue(track, e.mousePosition.x, min, max);
                        e.Use();
                    }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id)
                    {
                        GUIUtility.hotControl = 0;
                        e.Use();
                    }
                    break;
                case EventType.Repaint:
                    bool active = hover || GUIUtility.hotControl == id;
                    Color accent = active ? (Color)MenuCyan : MenuSteel;
                    DrawPixelText(new Rect(rect.x, rect.y + 4, rect.width - 80, 13), label, 1.8f, active ? (Color)MenuCyan : MenuText);
                    DrawPixelText(new Rect(rect.xMax - 90, rect.y + 4, 90, 13), valueText, 1.8f, MenuGold, TextAnchor.UpperRight);
                    var bar = new Rect(track.x, track.center.y - 5, track.width, 10);
                    CutCorners(bar, 3, accent);
                    CutCorners(new Rect(bar.x + 2, bar.y + 2, bar.width - 4, bar.height - 4), 1, new Color(.04f, .073f, .095f, 1));
                    float t = Mathf.InverseLerp(min, max, value);
                    Fill(new Rect(bar.x + 3, bar.y + 3, (bar.width - 6) * t, bar.height - 6), MenuCyan);
                    for (int i = 1; i < 10; i++)
                        Fill(new Rect(bar.x + bar.width * i / 10f, bar.yMax + 2, 1, 3), new Color(.42f, .78f, .82f, .3f));
                    var knob = new Rect(bar.x + (bar.width - 14) * t, track.y - 2, 14, 22);
                    CutCorners(new Rect(knob.x + 1, knob.y + 2, knob.width, knob.height), 3, new Color(0, 0, 0, .5f));
                    CutCorners(knob, 3, active ? (Color)MenuGold : MenuText);
                    CutCorners(new Rect(knob.x + 3, knob.y + 3, knob.width - 6, knob.height - 6), 1, new Color(.08f, .13f, .17f));
                    break;
            }
            return value;
        }

        private static float SliderValue(Rect track, float mouseX, float min, float max) =>
            Mathf.Lerp(min, max, Mathf.InverseLerp(track.x + 7, track.xMax - 7, mouseX));

        private bool SettingsToggle(Rect rect, bool value, string title, string detail)
        {
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) value = !value;
            if (Event.current.type != EventType.Repaint) return value;

            Color accent = value ? (Color)MenuCyan : hover ? (Color)MenuText : MenuSteel;
            CutCorners(new Rect(rect.x + 2, rect.y + 3, rect.width, rect.height), 6, new Color(.015f, .027f, .044f, .93f));
            CutCorners(rect, 6, hover ? (Color)MenuCyan : new Color(MenuSteel.r / 255f, MenuSteel.g / 255f, MenuSteel.b / 255f, .6f));
            CutCorners(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), 4,
                hover ? new Color(.07f, .12f, .16f, .98f) : new Color(.04f, .073f, .095f, .98f));

            var box = new Rect(rect.x + 16, rect.center.y - 11, 22, 22);
            CutCorners(box, 3, accent);
            CutCorners(new Rect(box.x + 2, box.y + 2, box.width - 4, box.height - 4), 2, new Color(.04f, .073f, .095f, 1));
            if (value) CutCorners(new Rect(box.x + 5, box.y + 5, box.width - 10, box.height - 10), 1, MenuCyan);

            DrawPixelText(new Rect(rect.x + 52, rect.y + 12, rect.width - 130, 13), title, 1.9f, value || hover ? (Color)MenuCyan : MenuText);
            DrawPixelText(new Rect(rect.xMax - 70, rect.y + 12, 56, 13), value ? "SÍ" : "NO", 1.9f,
                value ? (Color)MenuGold : MenuSteel, TextAnchor.UpperRight);
            Label(new Rect(rect.x + 51, rect.y + 30, rect.width - 64, 34), detail, small, MenuText);
            return value;
        }

        private void ControlChip(Rect rect, string key, string action)
        {
            float keyWidth = Mathf.Max(34, PixelTextWidth(key, 1.7f) + 16);
            var keyRect = new Rect(rect.x, rect.y, keyWidth, rect.height);
            CutCorners(new Rect(keyRect.x + 1, keyRect.y + 3, keyRect.width, keyRect.height), 4, new Color(0, 0, 0, .5f));
            CutCorners(keyRect, 4, MenuSteel);
            CutCorners(new Rect(keyRect.x + 2, keyRect.y + 2, keyRect.width - 4, keyRect.height - 5), 3, new Color(.08f, .13f, .17f));
            DrawPixelText(keyRect, key, 1.7f, MenuGold, TextAnchor.MiddleCenter);
            Label(new Rect(keyRect.xMax + 8, rect.y + 7, rect.width - keyWidth - 8, 24), action, small, MenuText);
        }

        // ─────────────────────────── Inventario ──────────────────────────

        private void RefreshInventory()
        {
            var stats = session.Stats;
            var chassis = RobotChassis.Get(session.SelectedChassis);
            builder.Clear();
            if (chassis.EnergyAffinity)
                builder.Append("Inducción de campo: daño de energía y radio ampliados · ").Append(stats.CoilJumps)
                    .Append(" saltos de Bobina por rayo.\n");
            if (stats.CriticalChance > 0)
                builder.Append("Crítico: ").Append(stats.CriticalChance.ToString("0%"))
                    .Append(" de probabilidad · ×").Append(RunStats.CobaltCriticalDamage).Append(" de daño.\n");
            chassisNotes = builder.Length > 0 ? builder.ToString().TrimEnd() : chassis.Description;
            objectiveBonus = $"OBJETIVOS: +{stats.ObjectiveDamage * 100:0}% ATAQUE · +{stats.ObjectiveHealth:0} SALUD";

            inventoryItems.Clear();
            inventoryBenefits.Clear();
            var items = session.Catalog.items;
            for (int rarity = (int)ItemRarity.Legendary; rarity >= 0; rarity--)
                for (int i = 0; i < items.Length; i++)
                {
                    int copies = stats.ItemCount(i);
                    if (copies == 0 || (int)items[i].rarity != rarity) continue;
                    inventoryItems.Add(i);
                    inventoryBenefits.Add(stats.ItemBenefit(i, copies));
                }

            statCount = 0;
            AddStat("Daño principal", stats.Damage.ToString("0.0"));
            AddStat("Proyectiles", stats.ProjectileCount.ToString());
            AddStat("Armadura", $"{stats.Armor:0.#} · −{100 * stats.Armor / (100 + stats.Armor):0}%");
            AddStat("Robo de vida", $"{stats.Lifesteal * 100:0.##}%");
            AddStat("Velocidad", $"{stats.MoveSpeed:0.0} m/s");
            AddStat("Recogida", $"{stats.PickupRange:0.0} m");
            AddStat("Cadencia", $"×{stats.AttackRate:0.##}");
            AddStat("Escudo", $"{stats.ShieldAbsorption * 100:0.##}%");
            AddStat("Alcance", $"×{stats.RangeMultiplier:0.##}");
            AddStat("Radio de área", $"×{stats.AreaMultiplier:0.##}");
            AddStat("Recarga de esquiva", $"×{stats.DodgeRecoveryRate:0.##}");
            AddStat("Regeneración", $"{stats.Regeneration:0.##} PS/s");
            AddStat("Altura de salto", $"{stats.JumpHeight:0.##} m");
            AddStat("Crítico", stats.CriticalChance.ToString("0%"));
            if (stats.ProjectileProtection > 0 || stats.WeaponArmorPenetration > 0 || stats.ProjectileSpeedMultiplier > 1)
            {
                AddStat("Protección", stats.ProjectileProtection.ToString("0.#%"));
                AddStat("Penetración", stats.WeaponArmorPenetration.ToString("0%"));
                AddStat("Vel. de proyectil", $"×{stats.ProjectileSpeedMultiplier:0.##}");
            }
        }

        private void AddStat(string label, string value)
        {
            if (statCount >= statLabels.Length) return;
            statLabels[statCount] = label;
            statValues[statCount] = value;
            statCount++;
        }

        private void DrawInventory()
        {
            if (inventoryNeedsRefresh)
            {
                RefreshInventory();
                inventoryNeedsRefresh = false;
            }
            Shade();
            if (menuGlyphAtlas == null) CreateMenuArt();
            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint)
            {
                HangarPanel(new Rect(120, 48, 1126, 672), MenuCyan);
                DrawPixelText(new Rect(148, 70, 800, 13), "PAUSA / INVENTARIO DEL INTENTO", 1.8f, MenuSteel);
                DrawExtrudedText("INVENTARIO", 148, 92, 5.4f, MenuCyan, MenuGold);
                Fill(new Rect(148, 148, 1070, 1), MenuEdge);
                Fill(new Rect(148, 146, 100, 3), MenuCyan);
                DrawInventoryLoadout();
                DrawInventoryChassis();
                DrawInventoryStats();
            }
            DrawInventoryItems();
            if (MenuButton(new Rect(1016, 76, 202, 52), "← CERRAR · ESC", MenuTone.Steel, 2)) session.CloseInventory();
        }

        private void DrawInventoryLoadout()
        {
            var stats = session.Stats;
            SettingsSection(new Rect(148, 166, 450, 20), $"ARMAS {stats.WeaponCount} / {GameCatalog.WeaponSlots}");
            for (int slot = 0; slot < GameCatalog.WeaponSlots; slot++)
            {
                var tile = new Rect(156 + slot * 112, 196, 86, 86);
                WeaponId? equipped = stats.WeaponInSlot(slot);
                if (!equipped.HasValue)
                {
                    DrawEmptySlot(tile);
                    continue;
                }
                WeaponId id = equipped.Value;
                var definition = session.Catalog.Weapon(id);
                Color edge = id == WeaponId.ElectricCoil ? (Color)VoxelPalette.Epic :
                    id == WeaponId.HomingMissiles ? (Color)VoxelPalette.Common : ArsenalCatalog.Color(id);
                DrawEquipmentTile(tile, edge, hudIcons.Weapon(id), "");
                string name = WeaponLabels[(int)id];
                DrawPixelText(new Rect(tile.x - 10, tile.yMax + 8, tile.width + 20, 11), name,
                    FitPixel(name, tile.width + 20, 1.5f, 1), MenuText, TextAnchor.UpperCenter);
                DrawPixelText(new Rect(tile.x - 10, tile.yMax + 24, tile.width + 20, 11),
                    $"NV {stats.WeaponLevel(id)}/{definition.maxLevel}", 1.5f, edge, TextAnchor.UpperCenter);
            }

            SettingsSection(new Rect(148, 340, 450, 20), $"FORTALEZAS {stats.StrengthCount} / {GameCatalog.StrengthSlots}");
            int strengthSlot = 0;
            foreach (var strength in session.Catalog.strengths)
            {
                int level = stats.StrengthLevel(strength.id);
                if (level == 0 || strengthSlot >= GameCatalog.StrengthSlots) continue;
                var tile = new Rect(156 + strengthSlot * 112, 370, 86, 86);
                Color edge = StrengthColors[(int)strength.id];
                DrawEquipmentTile(tile, edge, hudIcons.Strength(strength.id), level.ToString());
                string name = StrengthLabels[(int)strength.id];
                DrawPixelText(new Rect(tile.x - 10, tile.yMax + 8, tile.width + 20, 11), name,
                    FitPixel(name, tile.width + 20, 1.5f, 1), MenuText, TextAnchor.UpperCenter);
                strengthSlot++;
            }
            for (; strengthSlot < GameCatalog.StrengthSlots; strengthSlot++)
                DrawEmptySlot(new Rect(156 + strengthSlot * 112, 370, 86, 86));
        }

        private void DrawInventoryChassis()
        {
            var chassis = RobotChassis.Get(session.SelectedChassis);
            SettingsSection(new Rect(148, 516, 450, 20), "CHASIS");
            PixelFrame(new Rect(156, 546, 64, 64), chassis.Armor, HudInk);
            GUI.DrawTexture(new Rect(163, 553, 50, 50), hudIcons.Portrait(session.SelectedChassis));
            DrawExtrudedText(chassis.Name, 234, 552, 3.2f, chassis.Armor, chassis.Armor);
            DrawPixelText(new Rect(234, 584, 360, 12), chassis.Model, 1.6f, MenuSteel);
            Label(new Rect(152, 618, 446, 58), chassisNotes, small, MenuText);
            DrawPixelText(new Rect(156, 682, 440, 12), objectiveBonus, FitPixel(objectiveBonus, 440, 1.6f, 1.1f), HudGreen);
        }

        private void DrawInventoryStats()
        {
            SettingsSection(new Rect(640, 452, 578, 20), "ESTADÍSTICAS");
            int rows = (statCount + 1) / 2;
            float rowHeight = Mathf.Min(24, 214f / Mathf.Max(1, rows));
            for (int i = 0; i < statCount; i++)
            {
                var row = new Rect(648 + i / rows * 290, 482 + i % rows * rowHeight, 274, rowHeight - 2);
                if (i % rows % 2 == 0) Fill(row, new Color(.42f, .78f, .82f, .05f));
                Label(new Rect(row.x + 6, row.y + 1, 150, row.height), statLabels[i], small, MenuText);
                DrawPixelText(new Rect(row.x + 120, row.y, row.width - 128, row.height), statValues[i], 1.6f, MenuGold,
                    TextAnchor.MiddleRight);
            }
        }

        private void DrawInventoryItems()
        {
            if (Event.current.type == EventType.Repaint)
                SettingsSection(new Rect(640, 166, 578, 20), $"ÍTEMS ACUMULADOS · {inventoryItems.Count}");
            var viewport = new Rect(640, 194, 578, 240);
            if (inventoryItems.Count == 0)
            {
                if (Event.current.type == EventType.Repaint)
                    Label(new Rect(648, 200, 560, 30), "Busca computadoras para obtener ítems.", small, MenuText);
                return;
            }

            const float rowHeight = 58;
            inventoryScroll = GUI.BeginScrollView(viewport, inventoryScroll, new Rect(0, 0, 556, inventoryItems.Count * rowHeight));
            try
            {
                if (Event.current.type != EventType.Repaint) return;
                var items = session.Catalog.items;
                for (int n = 0; n < inventoryItems.Count; n++)
                {
                    float y = n * rowHeight;
                    if (y + rowHeight < inventoryScroll.y || y > inventoryScroll.y + viewport.height) continue;
                    var item = items[inventoryItems[n]];
                    Color rarity = GameCatalog.RarityColor(item.rarity);
                    Fill(new Rect(0, y, 556, rowHeight - 6), new Color(.42f, .78f, .82f, .04f));
                    Fill(new Rect(0, y, 3, rowHeight - 6), rarity);
                    DrawEquipmentTile(new Rect(10, y + 4, 44, 44), rarity, hudIcons.Item(item.effect),
                        "×" + session.Stats.ItemCount(inventoryItems[n]));
                    DrawPixelText(new Rect(66, y + 6, 480, 12), item.title, 1.8f, rarity);
                    Label(new Rect(65, y + 22, 486, 30), inventoryBenefits[n], small, MenuText);
                }
            }
            finally { GUI.EndScrollView(); }
        }
    }
}
