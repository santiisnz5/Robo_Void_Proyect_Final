using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed partial class PrototypeHUD
    {
        private enum MapIcon { Player, Computer, Scrap, Pickup, Beacon, Generator, Elite, Miniboss, Boss, Portal, Pillar, RewardPillar }

        private const int MapIconSize = 9;
        private static readonly byte[,] MapIconRows =
        {
            { 8, 28, 62, 127, 62, 28, 8 },
            { 0, 127, 65, 65, 127, 8, 62 },
            { 8, 8, 8, 127, 8, 8, 8 },
            { 8, 24, 56, 126, 28, 24, 16 },
            { 8, 42, 8, 62, 8, 8, 28 },
            { 62, 34, 119, 85, 119, 34, 62 },
            { 65, 99, 119, 127, 127, 62, 0 },
            { 62, 127, 85, 127, 62, 42, 62 },
            { 65, 107, 127, 42, 62, 62, 34 },
            { 28, 54, 99, 65, 99, 54, 28 },
            { 28, 62, 42, 42, 42, 62, 127 },
            { 8, 28, 62, 127, 62, 8, 62 }
        };
        private static readonly Color MapPickup = new Color32(255, 208, 92, 255);
        private static readonly Color MapMiniBoss = new Color32(255, 104, 116, 255);
        private Texture2D mapIcons;

        private void DrawMap()
        {
            HudPanel(new Rect(1167, 247, 177, 189), HudSteel);
            DrawPixelText(new Rect(1172, 255, 166, 11), "RADAR · NORTE", 1.5f, HudText, TextAnchor.UpperCenter);
            DrawTerrainMap(new Rect(1183, 272, 145, 145), false);
            DrawPixelText(new Rect(1172, 422, 166, 10), "TAB · AMPLIAR", 1.3f, HudSteel, TextAnchor.UpperCenter);
        }

        private void DrawTerrainMap(Rect map, bool large)
        {
            var world = session.World.Current;
            float width = world.Terrain.Width;
            GUI.DrawTexture(map, world.Terrain.Radar);
            foreach (var obstacle in world.Obstacles)
            {
                Vector2 point = MapPoint(obstacle.position, map);
                float w = obstacle.size.x / width * map.width, h = obstacle.size.z / width * map.height;
                Fill(new Rect(point.x - w / 2, point.y - h / 2, w, h), new Color(.27f, .32f, .39f));
            }
            GUI.DrawTexture(map, world.Exploration.Fog);
            DrawPortalRoute(map, large);

            foreach (var pile in world.ScrapPiles)
            {
                if (!pile.isActiveAndEnabled || (pile.Searched && !pile.HasPickup)) continue;
                DrawMapPin(map, large, pile.transform.position, pile.HasPickup ? MapIcon.Pickup : MapIcon.Scrap,
                    pile.HasPickup ? MapPickup : (Color)ScrapPile.MarkerColor);
            }
            foreach (var computer in world.Computers)
                if (computer.isActiveAndEnabled && !computer.Used)
                    DrawMapPin(map, large, computer.transform.position, MapIcon.Computer, HudCyan);
            foreach (var pillar in world.RewardPillars)
                if (pillar.Available) DrawMapPin(map, large, pillar.transform.position, MapIcon.RewardPillar, RewardPillar.Accent);

            for (int i = 0; i < world.Beacons.Length; i++)
            {
                if (session.Objectives.IsActivated(i) && !large) continue;
                Color color = BeaconTower.StatusColor(session.Objectives.CanActivateBeacon(i), session.Objectives.IsActivated(i));
                Vector3 position = world.Beacons[i].Position;
                DrawMapPin(map, large, position, MapIcon.Beacon, color);
                if (large)
                {
                    Vector2 p = MapPoint(position, map);
                    DrawPixelTextShadow(new Rect(p.x + 13, p.y - 5, 14, 10), BeaconMapNumbers[i], 1.3f, color);
                }
            }
            if (session.Objectives?.Defense.Claimed == false)
                DrawMapPin(map, large, world.Layout.Defense, MapIcon.Generator, VoxelPalette.PortalCore);
            if (session.Objectives?.Kills.Claimed == false)
            {
                var elite = session.MarkedElite;
                DrawMapPin(map, large, elite != null ? elite.transform.position : world.Layout.Elite,
                    MapIcon.Elite, VoxelPalette.Elite);
            }
            foreach (var enemy in session.Enemies)
            {
                if (enemy == session.MarkedElite) continue;
                if (enemy.Kind == EnemyKind.Elite)
                    DrawMapPin(map, large, enemy.transform.position, MapIcon.Elite, VoxelPalette.Elite, false);
                else if (enemy.Kind == EnemyKind.Miniboss)
                    DrawMapPin(map, large, enemy.transform.position, MapIcon.Miniboss, MapMiniBoss, false);
            }

            if (world.Final != null)
                foreach (var pillar in world.Final.Pillars)
                {
                    Color color = pillar.Reward.Ready ? (Color)RewardPillar.Accent :
                        pillar.Disabled ? HudGreen : (Color)VoxelPalette.PortalVortex;
                    DrawMapPin(map, large, pillar.transform.position, MapIcon.Pillar,
                        color);
                }
            DrawMapPin(map, large, world.Layout.Portal, MapIcon.Portal, MapPortalColor(world));
            if (session.Boss != null)
            {
                if (large) DrawMapPulse(MapPoint(session.Boss.transform.position, map), VoxelPalette.EnemyCore, 0);
                DrawMapPin(map, large, session.Boss.transform.position, MapIcon.Boss, VoxelPalette.EnemyCore);
            }

            Vector2 player = MapPoint(session.Player.transform.position, map);
            if (large) DrawMapPulse(player, Color.white, .5f);
            Vector3 forward = session.Player.transform.forward;
            float facingSize = large ? 5 : 3;
            Vector2 facing = player + new Vector2(forward.x, -forward.z) * (large ? 12 : 8);
            Fill(new Rect(facing.x - facingSize / 2, facing.y - facingSize / 2, facingSize, facingSize), teal);
            DrawMapIcon(player, MapIcon.Player, Color.white, large ? 16 : 9);
        }

        private void DrawPortalRoute(Rect map, bool large)
        {
            var route = session.PortalRoute;
            if (route == null || route.Count < 2) return;
            var matrix = GUI.matrix;
            Vector2 from = MapPoint(route[0], map);
            float thickness = large ? 2.7f : 1.3f;
            for (int i = 1; i < route.Count; i++)
            {
                Vector2 to = MapPoint(route[i], map);
                Vector2 delta = to - from;
                if (delta.sqrMagnitude > .0025f)
                {
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
                    Fill(new Rect(from.x, from.y - thickness * .5f, delta.magnitude + thickness * .4f, thickness), PortalGuide.Accent);
                    GUI.matrix = matrix;
                }
                from = to;
            }
        }

        /// <summary>Onda que se expande desde un marcador importante del mapa grande.</summary>
        private void DrawMapPulse(Vector2 point, Color color, float offset)
        {
            float phase = Mathf.Repeat(Time.unscaledTime * .9f + offset, 1);
            color.a = (1 - phase) * .7f;
            DrawMapIcon(point, MapIcon.Portal, color, 16 + 26 * phase);
        }

        private void DrawMapPin(Rect map, bool large, Vector3 position, MapIcon icon, Color color, bool showInFog = true)
        {
            bool revealed = session.World.Current.Exploration.IsRevealed(position);
            if (!revealed && !(showInFog && (large || icon == MapIcon.Pillar))) return;
            if (!revealed) color = Color.Lerp(color, HudInk, .25f);
            float size = large ? 14 : 7;
            if (icon is MapIcon.Pillar or MapIcon.RewardPillar or MapIcon.Portal or MapIcon.Boss or MapIcon.Miniboss)
                size += large ? 5 : 2;
            DrawMapIcon(MapPoint(position, map), icon, color, size);
        }

        private string mapPortalTitle = "", mapPortalDetail = "", mapPortalBearing = "", mapSize = "", mapExploration = "";
        private readonly string[] mapObjectiveTitles = new string[3], mapObjectiveRewards = new string[3];
        private readonly string[] mapBeaconLabels = new string[ObjectiveTracker.BeaconCount];
        private readonly string[] mapBeaconProgress = new string[ObjectiveTracker.BeaconCount];
        private static readonly string[] BeaconMapNumbers = { "1", "2", "3" };
        private const string BeaconMapRequirement = "Cumple cada misión en el sector y pulsa E junto a su baliza.";

        private void RefreshMapPortalLabels()
        {
            var world = session.World?.Current;
            if (world == null) return;
            var campaign = session.Campaign;
            (mapPortalTitle, mapPortalDetail) =
                campaign.PortalReady ? ("PORTAL ABIERTO", campaign.IsFinalStage ?
                    "Cruza el portal para escapar del complejo." : "Entra para avanzar a la siguiente fase.") :
                campaign.BossActive && !campaign.IsFinalStage ? ("PORTAL SELLADO", "Derrota al guardián del sector para abrirlo.") :
                campaign.CanSummonGuardian ? ("PORTAL DEL GUARDIÁN", campaign.Overloaded ?
                    "Sobrecarga activa: actívalo con E y enfrenta al guardián para avanzar." :
                    "Actívalo con E cuando quieras para invocar al guardián del sector.") :
                ("PORTAL BLOQUEADO", "Desactiva los cuatro pilares y derrota al guardián colosal.");
            mapPortalBearing = Bearing(world.Layout.Portal);
            for (int i = 0; i < objectiveLabels.Length; i++)
            {
                string label = objectiveLabels[i] ?? "";
                int split = label.IndexOf('\n');
                mapObjectiveTitles[i] = split < 0 ? label : label.Substring(0, split);
                mapObjectiveRewards[i] = split < 0 ? "" : label.Substring(split + 1);
            }
            if (session.Objectives is { } objectives)
                for (int i = 0; i < mapBeaconLabels.Length; i++)
                {
                    mapBeaconLabels[i] = objectives.IsActivated(i) ? $"BALIZA {i + 1} · ACTIVA" :
                        objectives.CanActivateBeacon(i) ? $"BALIZA {i + 1} · LISTA" : $"BALIZA {i + 1}";
                    mapBeaconProgress[i] = $"{ObjectiveTracker.BeaconMapLabel(i)} {objectives.BeaconProgressAt(i)}/{objectives.BeaconGoalAt(i)}";
                }
            int width = world.Terrain.Width;
            mapSize = $"{width} × {width} M";
            mapExploration = $"EXPLORACIÓN {world.Exploration.Fraction:0%}";
        }

        private Color MapPortalColor(StageWorld.Arena world) =>
            session.Campaign.PortalReady ? (Color)VoxelPalette.PortalVortex :
            session.Campaign.BossActive ? (Color)VoxelPalette.Overload : world.Gate.Accent;

        private void DrawWorldMap()
        {
            // El mapa no tiene controles: solo se dibuja en el evento de pintado.
            if (Event.current.type != EventType.Repaint) return;
            InitializeCombatStyles();
            if (menuGlyphAtlas == null) CreateMenuArt();
            Shade();
            var world = session.World.Current;
            Color accent = world.Gate.Accent;

            DrawPixelText(new Rect(64, 22, 700, 13), "COMBATE EN CURSO / MAPA DEL SECTOR", 1.8f, MenuSteel);
            DrawExtrudedText("MAPA DEL SECTOR", 64, 42, 4.6f, MenuCyan, MenuGold);
            Fill(new Rect(64, 84, 1238, 1), MenuEdge);
            Fill(new Rect(64, 82, 100, 3), accent);

            var map = new Rect(72, 104, 576, 576);
            HudPanel(new Rect(map.x - 8, map.y - 8, map.width + 16, map.height + 16), accent);
            DrawTerrainMap(map, true);
            DrawMapGrid(map, world.Terrain.Width);

            DrawMapSidebar(world, accent);
            DrawPixelTextShadow(new Rect(64, 704, 600, 11), "EL COMBATE CONTINÚA · WASD PARA DESPLAZARTE", 1.5f, MenuGold);
            float x = 1302 - HudKeyWidth("TAB", "SUELTA PARA VOLVER") - HudKeyWidth("I", "INVENTARIO") - HudKeyWidth("ESC", "PAUSA") + 14;
            x = HudKey(x, 700, "TAB", "SUELTA PARA VOLVER");
            x = HudKey(x, 700, "I", "INVENTARIO");
            HudKey(x, 700, "ESC", "PAUSA");
        }

        /// <summary>Retícula cada 50 m, marcas de borde, brújula y escala sobre el mapa grande.</summary>
        private void DrawMapGrid(Rect map, float width)
        {
            var line = new Color(.42f, .78f, .82f, .09f);
            var tick = new Color(.42f, .78f, .82f, .55f);
            int cells = Mathf.Max(1, Mathf.RoundToInt(width / 50));
            for (int i = 1; i < cells; i++)
            {
                float t = i / (float)cells;
                Fill(new Rect(map.x + map.width * t, map.y, 1, map.height), line);
                Fill(new Rect(map.x, map.y + map.height * t, map.width, 1), line);
                Fill(new Rect(map.x + map.width * t, map.y, 1, 6), tick);
                Fill(new Rect(map.x + map.width * t, map.yMax - 6, 1, 6), tick);
                Fill(new Rect(map.x, map.y + map.height * t, 6, 1), tick);
                Fill(new Rect(map.xMax - 6, map.y + map.height * t, 6, 1), tick);
            }

            var compass = new Rect(map.center.x - 16, map.y - 20, 32, 24);
            CutCorners(compass, 4, MenuGold);
            CutCorners(new Rect(compass.x + 2, compass.y + 2, compass.width - 4, compass.height - 4), 3, new Color(.32f, .18f, .09f));
            DrawPixelText(compass, "N", 2.4f, MenuGold, TextAnchor.MiddleCenter);
            Fill(new Rect(map.center.x - 1, compass.yMax, 2, 6), MenuGold);

            float scale = 50f / width * map.width;
            var bar = new Rect(map.x + 14, map.yMax - 22, scale, 4);
            Fill(new Rect(bar.x - 4, bar.y - 16, scale + 8, 26), new Color(.02f, .04f, .06f, .75f));
            Fill(bar, MenuText);
            Fill(new Rect(bar.x, bar.y - 4, 1, 8), MenuText);
            Fill(new Rect(bar.xMax - 1, bar.y - 4, 1, 8), MenuText);
            DrawPixelText(new Rect(bar.x, bar.y - 14, scale, 9), "50 M", 1.3f, MenuText, TextAnchor.UpperCenter);
        }

        private void DrawMapSidebar(StageWorld.Arena world, Color accent)
        {
            var panel = new Rect(696, 96, 606, 592);
            HangarPanel(panel, accent);
            const float x = 722, width = 554;

            DrawPixelText(new Rect(x, 116, width, 17), phaseLabel, FitPixel(phaseLabel, width, 2.4f, 1.4f), MenuText);
            DrawPixelText(new Rect(x, 144, 200, 11), mapSize, 1.6f, MenuSteel);
            DrawPixelText(new Rect(x + width - 260, 144, 260, 11), mapExploration, 1.6f, accent, TextAnchor.UpperRight);
            PixelMeter(new Rect(x, 162, width, 6), world.Exploration.Fraction, accent);

            // Estado del portal del guardián.
            Color portal = MapPortalColor(world);
            var card = new Rect(x, 182, width, 58);
            CutCorners(card, 5, new Color(portal.r, portal.g, portal.b, .55f));
            CutCorners(new Rect(card.x + 2, card.y + 2, card.width - 4, card.height - 4), 3, new Color(.04f, .073f, .095f, .98f));
            DrawMapIcon(new Vector2(card.x + 26, card.center.y), MapIcon.Portal, portal, 30);
            DrawPixelText(new Rect(card.x + 50, card.y + 11, 330, 12), mapPortalTitle, 1.8f, portal);
            DrawPixelText(new Rect(card.xMax - 160, card.y + 12, 148, 11), mapPortalBearing, 1.6f, MenuText, TextAnchor.UpperRight);
            Label(new Rect(card.x + 49, card.y + 28, card.width - 60, 26), mapPortalDetail, small, MenuText);

            if (world.Final == null)
            {
                DrawMapObjectives(x, width);
                DrawMapBeaconStatus(x, width);
            }
            else DrawMapShieldPillars(world, x, width);
            DrawMapLegend(x);
        }

        private void DrawMapBeaconStatus(float x, float width)
        {
            Label(new Rect(x, 429, width, 18), BeaconMapRequirement, small, MenuText);
            float columnWidth = width / mapBeaconLabels.Length;
            for (int i = 0; i < mapBeaconLabels.Length; i++)
            {
                Color color = BeaconTower.StatusColor(session.Objectives.CanActivateBeacon(i), session.Objectives.IsActivated(i));
                var badge = new Rect(x + i * columnWidth, 451, columnWidth - 6, 34);
                Fill(badge, new Color(color.r, color.g, color.b, .11f));
                DrawPixelText(new Rect(badge.x, badge.y + 5, badge.width, 10), mapBeaconLabels[i], 1.3f, color, TextAnchor.UpperCenter);
                DrawPixelText(new Rect(badge.x, badge.y + 20, badge.width, 10), mapBeaconProgress[i], 1.25f, MenuText, TextAnchor.UpperCenter);
            }
        }

        private void DrawMapObjectives(float x, float width)
        {
            SettingsSection(new Rect(x, 254, width, 20), "OBJETIVOS " + hudObjectiveCount);
            var objectives = session.Objectives;
            for (int i = 0; i < 3; i++)
            {
                bool done = i == 0 ? objectives.Kills.Claimed : i == 1 ? objectives.Devices.Claimed : objectives.Defense.Claimed;
                float y = 282 + i * 48;
                Color edge = done ? HudGreen : MenuSteel;
                Fill(new Rect(x, y, width, 42), new Color(.42f, .78f, .82f, .04f));
                Fill(new Rect(x, y, 3, 42), done ? HudGreen : (Color)MenuCyan);
                CutCorners(new Rect(x + 14, y + 8, 14, 14), 2, edge);
                Fill(new Rect(x + 16, y + 10, 10, 10), done ? HudGreen : HudInk);
                string title = mapObjectiveTitles[i];
                DrawPixelText(new Rect(x + 40, y + 9, width - 52, 12), title, FitPixel(title, width - 52, 1.7f, 1.2f),
                    done ? HudGreen : (Color)MenuText);
                Label(new Rect(x + 39, y + 23, width - 52, 20), mapObjectiveRewards[i], hudReward, done ? (Color)MenuSteel : HudGreen);
            }
        }

        private void DrawMapShieldPillars(StageWorld.Arena world, float x, float width)
        {
            SettingsSection(new Rect(x, 254, width, 20), $"PILARES DE ESCUDO {world.Final.DisabledCount}/4");
            Label(new Rect(x, 278, width, 22), $"Permanece {ShieldPillar.ChannelSeconds:0} s en cada órbita de {ShieldPillar.Radius:0} m para retirar el escudo.", small, MenuText);
            for (int i = 0; i < world.Final.Pillars.Length; i++)
            {
                var pillar = world.Final.Pillars[i];
                float y = 304 + i * 30;
                Color color = pillar.Disabled ? HudGreen : (Color)VoxelPalette.PortalVortex;
                DrawPixelText(new Rect(x, y + 4, 300, 11), pillarLabels[i], FitPixel(pillarLabels[i], 300, 1.5f, 1), color);
                PixelMeter(new Rect(x + 310, y + 5, 170, 8), pillar.Progress / ShieldPillar.ChannelSeconds, color);
                DrawPixelText(new Rect(x + 486, y + 3, 68, 11), $"{pillar.Progress:0.0}/20S", 1.5f, MenuText, TextAnchor.UpperRight);
            }
        }

        private void DrawMapLegend(float x)
        {
            bool final = session.Campaign.IsFinalStage;
            SettingsSection(new Rect(x, 490, 300, 20), "LEYENDA");
            LegendEntry(x, 0, 0, MapIcon.Player, Color.white, "TU POSICIÓN");
            LegendEntry(x, 0, 1, MapIcon.Computer, HudCyan, "COMPUTADORA");
            LegendEntry(x, 0, 2, MapIcon.Scrap, ScrapPile.MarkerColor, "CHATARRA");
            LegendEntry(x, 0, 3, MapIcon.Pickup, MapPickup, "POTENCIADOR");
            LegendEntry(x, 0, 4, MapIcon.RewardPillar, RewardPillar.Accent, "PILAR DE RECOMPENSA");
            LegendEntry(x, 1, 0, MapIcon.Boss, VoxelPalette.EnemyCore, final ? "JEFE FINAL" : "GUARDIÁN");
            LegendEntry(x, 1, 1, MapIcon.Portal, VoxelPalette.Overload, "PORTAL SELLADO");
            LegendEntry(x, 1, 2, MapIcon.Portal, VoxelPalette.PortalVortex, "PORTAL ABIERTO");
            if (final)
            {
                LegendEntry(x, 1, 3, MapIcon.Pillar, VoxelPalette.PortalVortex, "PILAR DE ESCUDO");
                return;
            }
            LegendEntry(x, 0, 5, MapIcon.Beacon, amber, "BALIZA PENDIENTE");
            LegendEntry(x, 0, 6, MapIcon.Beacon, VoxelPalette.Visor, "BALIZA LISTA");
            LegendEntry(x, 1, 3, MapIcon.Portal, session.World.Current.Gate.Accent, "PORTAL DEL GUARDIÁN");
            LegendEntry(x, 1, 4, MapIcon.Elite, VoxelPalette.Elite, "ÉLITE");
            LegendEntry(x, 1, 5, MapIcon.Miniboss, MapMiniBoss, "MINIJEFE");
            LegendEntry(x, 1, 6, MapIcon.Generator, VoxelPalette.PortalCore, "GENERADOR");
        }

        private void LegendEntry(float x, int column, int row, MapIcon icon, Color color, string label)
        {
            x += column * 280;
            float y = 517 + row * 22;
            DrawMapIcon(new Vector2(x + 10, y + 9), icon, color, 18);
            DrawPixelText(new Rect(x + 26, y + 4, 250, 10), label, 1.4f, MenuText);
        }

        private Vector2 MapPoint(Vector3 point, Rect map)
        {
            var terrain = session.World.Current.Terrain;
            return new Vector2(map.x + Mathf.Clamp01((point.x + terrain.Extent) / terrain.Width) * map.width,
                map.y + Mathf.Clamp01((terrain.Extent - point.z) / terrain.Width) * map.height);
        }

        private void DrawMapIcon(Vector2 point, MapIcon icon, Color color, float size)
        {
            if (mapIcons == null) mapIcons = BuildMapIcons();
            float slice = 1f / MapIconRows.GetLength(0);
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(new Rect(point.x - size * .5f, point.y - size * .5f, size, size),
                mapIcons, new Rect((int)icon * slice, 0, slice, 1));
            GUI.color = previous;
        }

        private static Texture2D BuildMapIcons()
        {
            int count = MapIconRows.GetLength(0), width = count * MapIconSize;
            var pixels = new Color32[width * MapIconSize];
            for (int icon = 0; icon < count; icon++)
            for (int y = 0; y < MapIconSize; y++)
            for (int x = 0; x < MapIconSize; x++)
            {
                int index = icon * MapIconSize + x + (MapIconSize - 1 - y) * width;
                if (MapIconPixel(icon, x, y)) pixels[index] = new Color32(255, 255, 255, 255);
                else if (MapIconPixel(icon, x - 1, y) || MapIconPixel(icon, x + 1, y) ||
                         MapIconPixel(icon, x, y - 1) || MapIconPixel(icon, x, y + 1))
                    pixels[index] = new Color32(14, 14, 14, 255);
            }
            var texture = new Texture2D(width, MapIconSize, TextureFormat.RGBA32, false)
            {
                name = "Marcadores del mapa", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static bool MapIconPixel(int icon, int x, int y) =>
            x >= 1 && x <= 7 && y >= 1 && y <= 7 && (MapIconRows[icon, y - 1] & (128 >> x)) != 0;
    }
}
