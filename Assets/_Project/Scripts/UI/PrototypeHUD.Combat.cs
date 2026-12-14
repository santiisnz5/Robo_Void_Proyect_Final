using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed partial class PrototypeHUD
    {
        private static readonly Color HudCyan = new Color32(48, 225, 242, 255);
        private static readonly Color HudSteel = new Color32(104, 143, 164, 255);
        private static readonly Color HudText = new Color32(227, 247, 251, 255);
        private static readonly Color HudGreen = new Color32(99, 234, 81, 255);
        private static readonly Color HudInk = new Color(.025f, .045f, .075f, .94f);
        private static readonly Color[] StrengthColors =
        {
            new Color32(251, 93, 93, 255), VoxelPalette.Common, new Color32(84, 181, 255, 255),
            VoxelPalette.Uncommon, VoxelPalette.Legendary, VoxelPalette.Epic, VoxelPalette.PortalCore,
            VoxelPalette.Legendary, VoxelPalette.Coil, VoxelPalette.Saw, VoxelPalette.Robot,
            VoxelPalette.Uncommon, VoxelPalette.Experience
        };
        private static readonly string[] WeaponLabels =
        {
            "Lanzatuercas", "Sierra orbital", "Bobina eléctrica", "Lanzamisiles", "Disco de rebote", "Clavadora",
            "Mortero ácido", "Pulso gravitacional", "Láser industrial", "Plasma", "Microdrones", "Minas magnéticas",
            "Agujas", "Inducción", "Escoria", "Aguijón", "Isótopos"
        };
        private static readonly string[] StrengthLabels =
        {
            "Salud", "Ataque", "Armadura", "Movimiento", "Cadencia", "Proyectiles", "Robo de vida",
            "Precisión", "Alcance", "Área", "Esquiva", "Reparación", "Magnetismo"
        };

        private readonly HudPixelArt hudIcons = new HudPixelArt();
        private GUIStyle hudCaption, hudHeading, hudCounter, hudObjective, hudReward;
        private Texture2D numberAtlas;
        private const string NumberGlyphs = "0123456789:NV";
        private static readonly int[] NumberRows =
        {
            14,17,19,21,25,17,14, 4,12,4,4,4,4,14, 14,17,1,2,4,8,31,
            30,1,1,14,1,1,30, 2,6,10,18,31,2,2, 31,16,16,30,1,1,30,
            14,16,16,30,17,17,14, 31,1,2,4,8,8,8, 14,17,17,14,17,17,14,
            14,17,17,15,1,1,14, 0,4,4,0,4,4,0, 17,25,25,21,19,19,17, 17,17,17,17,17,10,4
        };
        private readonly string[] hudObjectiveTitle = new string[3];
        private readonly string[] hudObjectiveReward = new string[3];
        private string hudLevel, hudStage, hudTime, hudReactorXp, hudGoal, hudKills, hudDodge, hudObjectiveCount;
        private string hudAttributeBoost, hudExperienceBoost;
        private Camera hudCamera;
        private const float DamageLife = .85f;
        private struct DamagePopup
        {
            public Vector3 Position;
            public string Amount;
            public float Start;
            public bool PlayerHit, Critical;
        }
        private readonly DamagePopup[] damagePopups = new DamagePopup[40];
        private int damageCursor;

        private void InitializeCombatStyles()
        {
            if (hudCaption != null) return;
            hudCaption = new GUIStyle(centered) { fontSize = 12, fontStyle = FontStyle.Bold, padding = new RectOffset() };
            hudHeading = new GUIStyle(hudCaption) { fontSize = 17, wordWrap = false };
            hudCounter = new GUIStyle(hudCaption) { fontSize = 15, wordWrap = false };
            hudObjective = new GUIStyle(body) { fontSize = 14, fontStyle = FontStyle.Bold, padding = new RectOffset() };
            hudReward = new GUIStyle(hudObjective) { fontSize = 12, fontStyle = FontStyle.Normal };

            const int stride = 6;
            int width = stride * NumberGlyphs.Length;
            var pixels = new Color32[width * 7];
            for (int glyph = 0; glyph < NumberGlyphs.Length; glyph++)
            for (int row = 0; row < 7; row++)
            for (int col = 0; col < 5; col++)
                if ((NumberRows[glyph * 7 + row] & (16 >> col)) != 0)
                    pixels[(6 - row) * width + glyph * stride + col] = new Color32(255, 255, 255, 255);
            numberAtlas = new Texture2D(width, 7, TextureFormat.RGBA32, false)
            {
                name = "Números pixel del HUD", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            numberAtlas.SetPixels32(pixels);
            numberAtlas.Apply(false, true);
        }

        private void RefreshCombatLabels()
        {
            hudLevel = "NV " + session.Progression.Level;
            hudStage = $"FASE {session.Campaign.StageIndex + 1}/{CampaignProgress.StageCount}";
            hudTime = Clock(session.Campaign.StageSeconds);
            hudGoal = "SOBRECARGA " + Clock(session.Campaign.Duration);
            RefreshMapPortalLabels();
            hudKills = session.Kills.ToString();
            hudDodge = session.Player.DodgeCooldown <= 0 ? "LISTA" : session.Player.DodgeCooldown.ToString("0.0") + "S";
            if (session.Objectives != null)
            {
                var o = session.Objectives;
                int done = (o.Kills.Claimed ? 1 : 0) + (o.Devices.Claimed ? 1 : 0) + (o.Defense.Claimed ? 1 : 0);
                hudObjectiveCount = done + "/3";
            }
            if (session.Stats.AttributeBoostRemaining > 0)
                hudAttributeBoost = $"ATRIBUTOS +50% · {Mathf.CeilToInt(session.Stats.AttributeBoostRemaining)} s";
            if (session.Stats.ExperienceBoostRemaining > 0)
                hudExperienceBoost = $"EXP ×2 · {Mathf.CeilToInt(session.Stats.ExperienceBoostRemaining)} s";
            if (session.SelectedChassis == RobotChassisId.BioCore)
                hudReactorXp = $"PULSO RADIOACTIVO · +{session.Stats.AbsorbedExperienceTotal} EXP";
            for (int i = 0; i < objectiveLabels.Length; i++)
            {
                string objective = objectiveLabels[i];
                if (string.IsNullOrEmpty(objective)) continue;
                int split = objective.IndexOf('\n');
                string title = split < 0 ? objective : objective.Substring(0, split);
                int bearing = title.IndexOf(" · ", System.StringComparison.Ordinal);
                hudObjectiveTitle[i] = bearing < 0 ? title : title.Substring(0, bearing);
                string reward = i == 0 ? $"+{session.EliteExperienceReward * session.Stats.ExperienceMultiplier} EXP" :
                    i == 1 ? "+10% ataque" : "+20 salud máxima";
                hudObjectiveReward[i] = bearing < 0 ? reward : reward + title.Substring(bearing);
            }
        }

        private void DrawCombat()
        {
            InitializeCombatStyles();
            if (menuGlyphAtlas == null) CreateMenuArt();
            DrawDamagePopups();
            DrawMinibossHealth();
            DrawExperience();
            DrawVitals();
            DrawSectorClock();
            DrawScrapBoosts();
            DrawLoadout();
            DrawObjectivesHud();
            DrawMap();
            DrawItemStrip();
            DrawBossHealth();
            if (session.Preferences.ShowMetrics)
            {
                HudPanel(new Rect(1101, 446, 243, 94), HudSteel, false);
                Label(new Rect(1110, 451, 226, 84), metrics, small, MenuText);
            }
            DrawInteractionHint();
            if (Time.unscaledTime < session.NotificationUntil)
                DrawPixelTextShadow(new Rect(330, 540, 706, 40), session.Notification, 2.2f, MenuGold, TextAnchor.MiddleCenter);
            if (session.Stats.ThermalCadenceRemaining > 0)
                DrawPassiveBar("SOBRECARGA TÉRMICA · +25% CADENCIA", session.Stats.ThermalCadenceRemaining / ThermalOvercharge.Duration,
                    PyrosVoxelModels.Flame);
            if (session.Stats.CobaltRemaining > 0)
                DrawPassiveBar(session.Stats.CobaltGuardReady ? "FILO DE COBALTO · ESCUDO LISTO" : "FILO DE COBALTO · ESCUDO USADO",
                    session.Stats.CobaltRemaining / RunStats.CobaltDuration, HudCyan);
            if (session.SelectedChassis == RobotChassisId.BioCore)
                DrawPassiveBar(hudReactorXp, 1 - session.RadioactivePulseRemaining / RadioactivePulse.Interval, BioCoreVoxelModels.ReactorGreen);
            DrawCombatFooter();
        }

        /// <summary>Panel del HUD: el marco de esquinas cortadas del menú con escuadras opcionales.</summary>
        private void HudPanel(Rect rect, Color accent, bool brackets = true)
        {
            CutCorners(new Rect(rect.x + 2, rect.y + 3, rect.width, rect.height), 6, new Color(0, 0, 0, .45f));
            CutCorners(rect, 6, new Color(accent.r, accent.g, accent.b, .65f));
            CutCorners(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), 4, HudInk);
            if (brackets) MenuCorners(new Rect(rect.x - 3, rect.y - 3, rect.width + 6, rect.height + 6), 10, accent);
        }

        private void DrawPixelTextShadow(Rect rect, string text, float pixel, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            DrawPixelText(new Rect(rect.x + 1, rect.y + 2, rect.width, rect.height), text, pixel, new Color(0, 0, 0, .75f * color.a), anchor);
            DrawPixelText(rect, text, pixel, color, anchor);
        }

        private void DrawHudHeading(float x, float y, string text)
        {
            Fill(new Rect(x, y, 3, 10), HudCyan);
            DrawPixelTextShadow(new Rect(x + 8, y + 1, 300, 10), text, 1.4f, HudText);
        }

        private void DrawPassiveBar(string text, float fraction, Color color)
        {
            var rect = new Rect(27, 676, 296, 34);
            HudPanel(rect, color, false);
            DrawPixelText(new Rect(rect.x + 10, rect.y + 8, rect.width - 20, 10), text, FitPixel(text, rect.width - 20, 1.4f, 1), HudText);
            PixelMeter(new Rect(rect.x + 10, rect.y + 23, rect.width - 20, 4), fraction, color);
        }

        private void DrawInteractionHint()
        {
            string hint = session.InteractionHint;
            if (string.IsNullOrEmpty(hint)) return;
            bool keyed = hint.StartsWith("E · ", System.StringComparison.Ordinal);
            const float pixel = 2;
            string text = keyed ? HintWithoutKey(hint) : hint;
            float textWidth = PixelTextWidth(text, pixel);
            float total = textWidth + (keyed ? 42 : 0);
            var panel = new Rect(683 - total / 2 - 18, 590, total + 36, 40);
            HudPanel(panel, HudCyan);
            float x = panel.x + 18;
            if (keyed)
            {
                var key = new Rect(x, panel.y + 7, 30, 26);
                CutCorners(key, 3, MenuGold);
                CutCorners(new Rect(key.x + 2, key.y + 2, key.width - 4, key.height - 5), 2, new Color(.32f, .18f, .09f));
                DrawPixelText(key, "E", 2, MenuGold, TextAnchor.MiddleCenter);
                x += 42;
            }
            DrawPixelText(new Rect(x, panel.y + 13, textWidth + 2, 14), text, pixel, HudText);
        }

        private string cachedHint, cachedHintText;

        /// <summary>Texto de la pista sin el prefijo "E · ", calculado una vez por cada pista distinta.</summary>
        private string HintWithoutKey(string hint)
        {
            if (!ReferenceEquals(hint, cachedHint))
            {
                cachedHint = hint;
                cachedHintText = hint.Substring(4);
            }
            return cachedHintText;
        }

        private void DrawCombatFooter()
        {
            DrawPixelTextShadow(new Rect(30, 724, 80, 10), "BAJAS", 1.4f, HudSteel);
            DrawPixelTextShadow(new Rect(30, 737, 120, 14), hudKills, 2.2f, HudText);
            bool ready = session.Player.DodgeCooldown <= 0;
            DrawPixelTextShadow(new Rect(150, 724, 100, 10), "ESQUIVA", 1.4f, HudSteel);
            DrawPixelTextShadow(new Rect(150, 737, 140, 14), hudDodge, 2.2f, ready ? HudGreen : (Color)MenuGold);

            if (session.RunAssisted)
                DrawPixelTextShadow(new Rect(1042, 704, 300, 10), session.QuickMode ? "MODO RÁPIDO" : "PRUEBAS · SIN RÉCORDS",
                    1.4f, MenuGold, TextAnchor.UpperRight);
            float x = 1342 - HudKeyWidth("TAB", "MAPA") - HudKeyWidth("I", "INVENTARIO") - HudKeyWidth("ESC", "PAUSA") + 14;
            x = HudKey(x, 724, "TAB", "MAPA");
            x = HudKey(x, 724, "I", "INVENTARIO");
            HudKey(x, 724, "ESC", "PAUSA");
        }

        private static float HudKeyWidth(string key, string action) =>
            PixelTextWidth(key, 1.5f) + 12 + 6 + PixelTextWidth(action, 1.5f) + 14;

        private float HudKey(float x, float y, string key, string action)
        {
            var keyRect = new Rect(x, y, PixelTextWidth(key, 1.5f) + 12, 22);
            CutCorners(new Rect(keyRect.x + 1, keyRect.y + 2, keyRect.width, keyRect.height), 3, new Color(0, 0, 0, .5f));
            CutCorners(keyRect, 3, HudSteel);
            CutCorners(new Rect(keyRect.x + 2, keyRect.y + 2, keyRect.width - 4, keyRect.height - 5), 2, new Color(.08f, .13f, .17f));
            DrawPixelText(new Rect(keyRect.x, keyRect.y - 1, keyRect.width, keyRect.height), key, 1.5f, MenuGold, TextAnchor.MiddleCenter);
            DrawPixelTextShadow(new Rect(keyRect.xMax + 6, y + 6, 200, 11), action, 1.5f, HudText);
            return x + HudKeyWidth(key, action);
        }

        private void DrawScrapBoosts()
        {
            Draw(new Rect(395, 74, 175, 32), session.Stats.AttributeBoostRemaining, hudAttributeBoost, VoxelPalette.Legendary);
            Draw(new Rect(796, 74, 175, 32), session.Stats.ExperienceBoostRemaining, hudExperienceBoost, VoxelPalette.PortalVortex);

            void Draw(Rect rect, float time, string text, Color color)
            {
                if (time <= 0) return;
                HudPanel(rect, color, false);
                DrawPixelText(new Rect(rect.x + 8, rect.y + 7, rect.width - 16, 10), text, FitPixel(text, rect.width - 16, 1.4f, 1),
                    HudText, TextAnchor.UpperCenter);
                PixelMeter(new Rect(rect.x + 8, rect.y + 22, rect.width - 16, 4), time / RunStats.ScrapBoostDuration, color);
            }
        }

        private void DrawExperience()
        {
            HudPanel(new Rect(107, 18, 1237, 28), HudCyan, false);
            var meter = new Rect(114, 24, 1222, 16);
            PixelMeter(meter, session.Progression.LevelProgress, HudCyan);
            for (int i = 1; i < 20; i++)
                Fill(new Rect(meter.x + meter.width * i / 20f, meter.y, 1, i % 5 == 0 ? meter.height : 5), new Color(.02f, .04f, .06f, .55f));
            HudPanel(new Rect(23, 14, 89, 36), HudCyan);
            PixelNumbers(new Rect(24, 14, 86, 36), hudLevel, 2.4f, HudText);
        }

        private void DrawVitals()
        {
            Color armor = RobotChassis.Get(session.SelectedChassis).Armor;
            float fraction = session.PlayerHealth.Current / session.PlayerHealth.Maximum;
            Color health = fraction <= .3f ? (Color)VoxelPalette.EnemyCore : HudGreen;
            HudPanel(new Rect(92, 70, 250, 36), HudSteel, false);
            DrawPixelTextShadow(new Rect(100, 81, 34, 14), "HP", 2, HudText);
            var meter = new Rect(137, 77, 194, 22);
            PixelMeter(meter, fraction, health);
            for (int i = 1; i < 10; i++)
                Fill(new Rect(meter.x + meter.width * i / 10f, meter.yMax - 5, 1, 5), new Color(.02f, .04f, .06f, .5f));
            DrawPixelTextShadow(meter, healthLabel, 1.6f, Color.white, TextAnchor.MiddleCenter);
            HudPanel(new Rect(34, 62, 60, 59), armor);
            GUI.DrawTexture(new Rect(40, 67, 48, 48), hudIcons.Portrait(session.SelectedChassis));
        }

        private void DrawSectorClock()
        {
            var campaign = session.Campaign;
            HudPanel(new Rect(598, 45, 170, 79), HudSteel);
            DrawPixelText(new Rect(602, 53, 162, 11), hudStage, 1.6f, HudCyan, TextAnchor.UpperCenter);
            PixelNumbers(new Rect(601, 66, 164, 42), hudTime, 4.2f, campaign.Overloaded ? amber : HudText);
            var wave = SectorEncounters.At(campaign.StageSeconds, campaign.StageIndex).Wave;
            if (wave != SwarmWave.None)
                DrawPixelText(new Rect(602, 109, 162, 10), SectorEncounters.Label(wave), 1.25f,
                    SectorEncounters.ColorFor(wave), TextAnchor.UpperCenter);
            if (BossHealthVisible) return;
            if (campaign.Overloaded || campaign.IsFinalStage || campaign.BossSpawned)
            {
                float pixel = FitPixel(portalLabel, 600, 1.7f, 1.2f);
                float width = PixelTextWidth(portalLabel, pixel) + 24;
                var plate = new Rect(683 - width / 2, 130, width, 24);
                HudPanel(plate, amber, false);
                DrawPixelText(plate, portalLabel, pixel, amber, TextAnchor.MiddleCenter);
            }
            else if (wave == SwarmWave.None)
                DrawPixelText(new Rect(602, 109, 162, 10), hudGoal, 1.4f, HudSteel, TextAnchor.UpperCenter);
        }

        private void DrawLoadout()
        {
            DrawHudHeading(34, 125, "ARMAS");
            for (int slot = 0; slot < GameCatalog.WeaponSlots; slot++)
            {
                var rect = new Rect(34 + slot * 80, 138, 66, 66);
                WeaponId? equipped = session.Stats.WeaponInSlot(slot);
                if (!equipped.HasValue)
                {
                    DrawEmptySlot(rect);
                    continue;
                }
                WeaponId id = equipped.Value;
                Color edge = id == WeaponId.ElectricCoil ? (Color)VoxelPalette.Epic :
                    id == WeaponId.HomingMissiles ? (Color)VoxelPalette.Common : ArsenalCatalog.Color(id);
                DrawEquipmentTile(rect, edge, hudIcons.Weapon(id), session.Stats.WeaponLevel(id).ToString());
                DrawEquipmentName(rect, WeaponLabels[(int)id]);
            }
            DrawHudHeading(34, 238, "FORTALEZAS");
            int strengthSlot = 0;
            foreach (var strength in session.Catalog.strengths)
            {
                int level = session.Stats.StrengthLevel(strength.id);
                if (level == 0) continue;
                var rect = new Rect(34 + strengthSlot * 80, 262, 66, 66);
                Color edge = StrengthColors[(int)strength.id];
                DrawEquipmentTile(rect, edge, hudIcons.Strength(strength.id), level.ToString());
                DrawEquipmentName(rect, StrengthLabels[(int)strength.id]);
                strengthSlot++;
            }
            for (; strengthSlot < GameCatalog.StrengthSlots; strengthSlot++)
                DrawEmptySlot(new Rect(34 + strengthSlot * 80, 262, 66, 66));
        }

        private void DrawEmptySlot(Rect rect)
        {
            CutCorners(new Rect(rect.x + 1, rect.y + 2, rect.width, rect.height), 5, new Color(0, 0, 0, .3f));
            CutCorners(rect, 5, new Color(.34f, .47f, .55f, .5f));
            CutCorners(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), 3, new Color(.025f, .045f, .075f, .55f));
            DrawPixelText(rect, "+", 2.4f, new Color(.63f, .74f, .80f, .55f), TextAnchor.MiddleCenter);
        }

        private void DrawEquipmentTile(Rect rect, Color edge, Texture2D icon, string count)
        {
            Color tint = Color.Lerp(HudInk, edge, .19f);
            PixelFrame(rect, edge, tint);
            Fill(new Rect(rect.x + 6, rect.y + 3, rect.width - 12, 2), new Color(edge.r, edge.g, edge.b, .55f));
            float iconSize = rect.width - 12;
            GUI.DrawTexture(new Rect(rect.x + 6, rect.y + 4, iconSize, iconSize), icon);
            if (count.Length == 0) return;
            float pixel = FitPixel(count, rect.width - 14, 1.6f, .8f);
            float width = Mathf.Max(16, PixelTextWidth(count, pixel) + 8);
            var counter = new Rect(rect.xMax - width - 3, rect.yMax - 18, width, 15);
            CutCorners(counter, 2, new Color(edge.r, edge.g, edge.b, .8f));
            Fill(new Rect(counter.x + 1, counter.y + 1, counter.width - 2, counter.height - 2), HudInk);
            DrawPixelText(counter, count, pixel, Color.white, TextAnchor.MiddleCenter);
        }

        private void DrawEquipmentName(Rect tile, string name)
        {
            float pixel = FitPixel(name, tile.width + 12, 1.4f, 1f);
            float width = PixelTextWidth(name, pixel) + 8;
            var caption = new Rect(tile.center.x - width / 2, tile.yMax + 3, width, 7 * pixel + 6);
            Fill(caption, HudInk);
            DrawPixelText(caption, name, pixel, HudText, TextAnchor.MiddleCenter);
        }

        private void DrawObjectivesHud()
        {
            var objectives = session.Objectives;
            if (objectives == null) return;
            HudPanel(new Rect(1083, 64, 261, 171), HudSteel);
            Fill(new Rect(1087, 68, 253, 28), new Color(.18f, .30f, .37f, .55f));
            Fill(new Rect(1087, 96, 253, 1), new Color(.42f, .78f, .82f, .45f));
            DrawPixelTextShadow(new Rect(1099, 76, 180, 14), "OBJETIVOS", 2, HudText);
            DrawPixelText(new Rect(1250, 78, 80, 11), hudObjectiveCount, 1.6f, HudCyan, TextAnchor.UpperRight);
            for (int i = 0; i < 3; i++)
            {
                bool done = i == 0 ? objectives.Kills.Claimed : i == 1 ? objectives.Devices.Claimed : objectives.Defense.Claimed;
                float y = 105 + i * 42;
                Color edge = done ? HudGreen : HudSteel;
                CutCorners(new Rect(1095, y + 3, 12, 12), 2, edge);
                Fill(new Rect(1097, y + 5, 8, 8), done ? HudGreen : HudInk);
                string title = hudObjectiveTitle[i];
                DrawPixelText(new Rect(1114, y + 4, 222, 11), title, FitPixel(title, 222, 1.6f, 1.1f), done ? HudGreen : HudText);
                Label(new Rect(1114, y + 18, 222, 20), hudObjectiveReward[i], hudReward, done ? HudSteel : HudGreen);
            }
        }

        private void DrawItemStrip()
        {
            int count = 0;
            var items = session.Catalog.items;
            for (int i = 0; i < items.Length; i++) if (session.Stats.ItemCount(i) > 0) count++;
            if (count == 0) return;
            const int maxColumns = 14;
            int rows = (count + maxColumns - 1) / maxColumns;
            int columns = (count + rows - 1) / rows;
            float size = Mathf.Min(65, 900f / columns - 7);
            float stride = size + 7;
            int drawn = 0;
            for (int rarity = 0; rarity <= (int)ItemRarity.Legendary; rarity++)
            for (int i = 0; i < items.Length; i++)
            {
                int copies = session.Stats.ItemCount(i);
                if (copies == 0 || (int)items[i].rarity != rarity) continue;
                int row = drawn / columns;
                int rowCount = Mathf.Min(columns, count - row * columns);
                float x = (1366 - stride * rowCount + 7) / 2 + drawn % columns * stride;
                float y = 751 - size - (rows - 1 - row) * stride;
                DrawEquipmentTile(new Rect(x, y, size, size), GameCatalog.RarityColor(items[i].rarity),
                    hudIcons.Item(items[i].effect), "×" + copies);
                drawn++;
            }
        }

        private void PixelFrame(Rect rect, Color edge, Color background)
        {
            CutCorners(new Rect(rect.x, rect.y + 2, rect.width, rect.height), 5, new Color(0, 0, 0, .45f));
            CutCorners(rect, 5, edge);
            CutCorners(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), 3, background);
        }

        private void CutCorners(Rect r, float cut, Color color)
        {
            Fill(new Rect(r.x + cut, r.y, r.width - cut * 2, cut), color);
            Fill(new Rect(r.x, r.y + cut, r.width, r.height - cut * 2), color);
            Fill(new Rect(r.x + cut, r.yMax - cut, r.width - cut * 2, cut), color);
            Fill(new Rect(r.x + cut - 2, r.y + 2, 2, cut - 2), color);
            Fill(new Rect(r.xMax - cut, r.y + 2, 2, cut - 2), color);
            Fill(new Rect(r.x + cut - 2, r.yMax - cut, 2, cut - 2), color);
            Fill(new Rect(r.xMax - cut, r.yMax - cut, 2, cut - 2), color);
        }

        private void PixelMeter(Rect rect, float fraction, Color color)
        {
            Fill(rect, new Color(.035f, .105f, .15f, .98f));
            float width = rect.width * Mathf.Clamp01(fraction);
            if (width <= 0) return;
            Fill(new Rect(rect.x, rect.y, width, rect.height), color * new Color(.72f, .85f, .85f, 1));
            Fill(new Rect(rect.x, rect.y + 2, width, Mathf.Max(1, rect.height * .45f)), color);
        }

        private void PixelNumbers(Rect rect, string text, float pixel, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            float x = rect.center.x - (text.Length * 6 - 1) * pixel / 2;
            float y = rect.center.y - 3.5f * pixel;
            Color previous = GUI.color;
            float glyphWidth = 1f / NumberGlyphs.Length;
            for (int i = 0; i < text.Length; i++, x += 6 * pixel)
            {
                int glyph = NumberGlyphs.IndexOf(text[i]);
                if (glyph < 0) continue;
                var uv = new Rect(glyph * glyphWidth, 0, glyphWidth * 5 / 6, 1);
                GUI.color = new Color(0, 0, 0, color.a * .8f);
                GUI.DrawTextureWithTexCoords(new Rect(x + 1, y + 2, 5 * pixel, 7 * pixel), numberAtlas, uv);
                GUI.color = color;
                GUI.DrawTextureWithTexCoords(new Rect(x, y, 5 * pixel, 7 * pixel), numberAtlas, uv);
            }
            GUI.color = previous;
        }

        private void AddDamagePopup(Vector3 position, float damage, bool playerHit, bool critical)
        {
            damagePopups[damageCursor] = new DamagePopup
            {
                Position = position, Amount = Mathf.Max(1, Mathf.RoundToInt(damage)).ToString(),
                Start = Time.time, PlayerHit = playerHit, Critical = critical
            };
            damageCursor = (damageCursor + 1) % damagePopups.Length;
        }

        private void ClearDamagePopups()
        {
            System.Array.Clear(damagePopups, 0, damagePopups.Length);
            damageCursor = 0;
        }

        private void DrawDamagePopups()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (hudCamera == null) hudCamera = session.FollowCamera.GetComponent<Camera>();
            if (hudCamera == null) return;
            Matrix4x4 toHud = GUI.matrix.inverse;
            foreach (var popup in damagePopups)
            {
                float age = Time.time - popup.Start;
                if (popup.Amount == null || age >= DamageLife) continue;
                Vector3 screen = hudCamera.WorldToScreenPoint(popup.Position + Vector3.up * (age * 1.25f));
                if (screen.z <= 0 || screen.x < 0 || screen.x > Screen.width || screen.y < 0 || screen.y > Screen.height) continue;
                Vector3 point = toHud.MultiplyPoint3x4(new Vector3(screen.x, Screen.height - screen.y));
                Color color = popup.PlayerHit ? (Color)VoxelPalette.EnemyCore : popup.Critical ? HudCyan : (Color)VoxelPalette.Legendary;
                color.a = Mathf.Clamp01((DamageLife - age) / .28f);
                PixelNumbers(new Rect(point.x - 45, point.y - 12, 90, 24), popup.Amount, popup.Critical ? 2.8f : 2.2f, color);
                if (popup.Critical) DrawPixelTextShadow(new Rect(point.x - 48, point.y - 26, 96, 10), "CRÍTICO", 1.4f, color, TextAnchor.UpperCenter);
            }
        }
    }
}
