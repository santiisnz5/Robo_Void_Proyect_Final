using UnityEngine;
using UnityEngine.InputSystem;

namespace RobotSurvivor.Prototype
{
    public sealed partial class PrototypeHUD
    {
        public enum MainMenuPage { None, Challenges, Inventory, Progress }
        public MainMenuPage ActiveMainMenuPage { get; private set; }
        private int catalogTab;
        private Vector2 catalogScroll, challengeScroll;
        private const float ChallengeCardStep = 121;
        private static readonly string[] CatalogTabs = { "ARMAS", "FORTALEZAS", "ÍTEMS" };
        private static readonly Rect MenuPageRect = new Rect(744, 84, 570, 610);

        public void OpenMainMenuPage(MainMenuPage page)
        {
            if (session == null || !session.Ready || session.State != RunState.MainMenu || settingsOpen || CharacterSelectionOpen ||
                page < MainMenuPage.None || page > MainMenuPage.Progress) return;
            ActiveMainMenuPage = page;
            catalogScroll = challengeScroll = Vector2.zero;
        }

        public void CloseMainMenuPage()
        {
            ActiveMainMenuPage = MainMenuPage.None;
            catalogScroll = challengeScroll = Vector2.zero;
        }

        private void UpdateMainMenuPage()
        {
            if (ActiveMainMenuPage == MainMenuPage.None) return;
            if (session.State != RunState.MainMenu || (!settingsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
                CloseMainMenuPage();
        }

        private void DrawMainMenuPage()
        {
            if (Event.current.type == EventType.Repaint)
            {
                HangarPanel(MenuPageRect, MenuCyan);
                string name = ActiveMainMenuPage == MainMenuPage.Challenges ? "DESAFÍOS" :
                    ActiveMainMenuPage == MainMenuPage.Inventory ? "INVENTARIO" : "PROGRESO";
                DrawPixelText(new Rect(770, 104, 518, 13), "ROBO-VOID / MENÚ PRINCIPAL", 1.8f, MenuSteel);
                DrawExtrudedText(name, 770, 124, 5, MenuCyan, MenuGold);
                Fill(new Rect(770, 172, 518, 1), MenuEdge);
                Fill(new Rect(770, 170, 80, 3), MenuCyan);
            }
            switch (ActiveMainMenuPage)
            {
                case MainMenuPage.Challenges: DrawMenuChallenges(); break;
                case MainMenuPage.Inventory: DrawMenuCatalog(); break;
                case MainMenuPage.Progress: DrawMenuProgress(); break;
            }
            if (MenuButton(new Rect(770, 628, 518, 48), "← VOLVER AL INICIO · ESC", MenuTone.Steel, 2.2f)) CloseMainMenuPage();
        }

        // ─────────────────────────── Desafíos ────────────────────────────

        private void DrawMenuChallenges()
        {
            var preferences = session.Preferences;
            var challenges = Challenges.All;
            int completed = 0;
            foreach (var challenge in challenges)
                if (preferences.Completed(challenge)) completed++;
            if (Event.current.type == EventType.Repaint)
            {
                DrawPixelText(new Rect(770, 188, 518, 14), $"{completed} DE {challenges.Count} COMPLETADOS", 2, MenuCyan);
                DrawPixelText(new Rect(770, 189, 518, 12), $"{(float)completed / challenges.Count:0%}", 1.6f, MenuGold, TextAnchor.UpperRight);
                PixelMeter(new Rect(770, 210, 518, 6), (float)completed / challenges.Count, MenuCyan);
                Label(new Rect(770, 222, 518, 30),
                    "Cada desafío tiene un objetivo en partida normal y desbloquea equipo nuevo.", small, MenuText);
            }

            var viewport = new Rect(770, 256, 518, 360);
            challengeScroll = GUI.BeginScrollView(viewport, challengeScroll,
                new Rect(0, 0, 496, challenges.Count * ChallengeCardStep));
            try
            {
                if (Event.current.type == EventType.Repaint)
                    for (int i = 0; i < challenges.Count; i++)
                    {
                        float y = i * ChallengeCardStep;
                        if (y + ChallengeCardStep < challengeScroll.y || y > challengeScroll.y + viewport.height) continue;
                        ChallengeCard(y, challenges[i]);
                    }
            }
            finally { GUI.EndScrollView(); }
        }

        private void ChallengeCard(float y, ChallengeDefinition challenge)
        {
            var preferences = session.Preferences;
            bool unlocked = preferences.Completed(challenge);
            int value = preferences.ChallengeProgress(challenge);
            bool keptReward = unlocked && value < challenge.Target;
            float fraction = unlocked ? 1 : Mathf.Max(0, value) / (float)challenge.Target;
            Color accent = unlocked ? HudGreen : fraction > 0 ? (Color)MenuCyan : MenuSteel;

            var card = new Rect(0, y, 492, ChallengeCardStep - 8);
            CutCorners(new Rect(card.x + 2, card.y + 3, card.width - 2, card.height - 3), 6, new Color(.015f, .027f, .044f, .9f));
            CutCorners(new Rect(card.x, card.y, card.width - 2, card.height - 3), 6, new Color(accent.r, accent.g, accent.b, .55f));
            CutCorners(new Rect(card.x + 2, card.y + 2, card.width - 6, card.height - 7), 4, new Color(.04f, .073f, .095f, .98f));

            var frame = new Rect(12, y + 12, 52, 52);
            PixelFrame(frame, accent, HudInk);
            Color previous = GUI.color;
            GUI.color = unlocked ? Color.white : new Color(.6f, .66f, .7f, .6f);
            GUI.DrawTexture(new Rect(frame.x + 5, frame.y + 5, 42, 42), RewardIcon(challenge.Category, challenge.RewardId));
            GUI.color = previous;

            DrawPixelText(new Rect(76, y + 13, 400, 14), challenge.Title, 2, unlocked ? HudGreen : (Color)MenuText);
            string reward = (unlocked ? "OBTENIDO · " : "RECOMPENSA · ") + Challenges.CategoryName(challenge.Category) + " · " +
                challenge.RewardName(session.Catalog);
            DrawPixelText(new Rect(76, y + 33, 400, 10), reward, FitPixel(reward, 400, 1.4f, 1), unlocked ? HudGreen : (Color)MenuGold);
            Label(new Rect(75, y + 47, 300, 40), challenge.Objective, small, MenuText);
            DrawPixelText(new Rect(380, y + 52, 98, 12), keptReward ? "OBTENIDO" : challenge.ProgressText(value), 1.6f, accent,
                TextAnchor.UpperRight);
            PixelMeter(new Rect(76, y + 92, 402, 6), fraction, accent);
        }

        private Texture2D RewardIcon(UnlockCategory category, int rewardId) => category switch
        {
            UnlockCategory.Chassis => hudIcons.Portrait((RobotChassisId)rewardId),
            UnlockCategory.Weapon => hudIcons.Weapon((WeaponId)rewardId),
            UnlockCategory.Strength => hudIcons.Strength((StrengthId)rewardId),
            _ => hudIcons.Item((ItemEffect)rewardId)
        };

        private void OpenChassisChallenge(ChallengeDefinition challenge)
        {
            CloseCharacterSelection();
            OpenMainMenuPage(MainMenuPage.Challenges);
            for (int i = 0; i < Challenges.All.Count; i++)
            {
                if (Challenges.All[i] != challenge) continue;
                challengeScroll = new Vector2(0, i * ChallengeCardStep);
                break;
            }
        }

        // ──────────────────────────── Catálogo ───────────────────────────

        private void DrawMenuCatalog()
        {
            if (Event.current.type == EventType.Repaint)
                Label(new Rect(770, 182, 518, 36),
                    "El equipo desbloqueado puede salir en las mejoras de nivel o en las computadoras.", small, MenuText);
            for (int i = 0; i < CatalogTabs.Length; i++)
            {
                bool pressed = MenuButton(new Rect(770 + i * 177, 222, 164, 42), CatalogTabs[i], MenuTone.Steel, 2, -1, catalogTab == i);
                if (pressed && catalogTab != i) { catalogTab = i; catalogScroll = Vector2.zero; }
            }

            int count = catalogTab == 0 ? session.Catalog.weapons.Length :
                catalogTab == 1 ? session.Catalog.strengths.Length : session.Catalog.items.Length;
            const float textWidth = 420;
            float height = 4;
            int available = 0;
            for (int i = 0; i < count; i++)
            {
                CatalogEntry(i, out _, out string description, out _, out _, out bool locked);
                if (!locked) available++;
                height += CatalogEntryHeight(description, textWidth);
            }
            if (Event.current.type == EventType.Repaint)
                DrawPixelText(new Rect(770, 274, 518, 11), $"{available} / {count} DESBLOQUEADOS", 1.6f, MenuSteel);

            var viewport = new Rect(770, 292, 518, 324);
            catalogScroll = GUI.BeginScrollView(viewport, catalogScroll, new Rect(0, 0, 496, height));
            try
            {
                if (Event.current.type != EventType.Repaint) return;
                float y = 4;
                for (int i = 0; i < count; i++)
                {
                    CatalogEntry(i, out string name, out string description, out Color accent, out Texture2D icon, out bool locked);
                    float entryHeight = CatalogEntryHeight(description, textWidth);
                    if (y + entryHeight >= catalogScroll.y && y <= catalogScroll.y + viewport.height)
                        DrawCatalogEntry(y, entryHeight, name, description, accent, icon, locked, textWidth);
                    y += entryHeight;
                }
            }
            finally { GUI.EndScrollView(); }
        }

        private float CatalogEntryHeight(string description, float textWidth) =>
            48 + small.CalcHeight(new GUIContent(description), textWidth) + 16;

        private void DrawCatalogEntry(float y, float entryHeight, string name, string description, Color accent,
            Texture2D icon, bool locked, float textWidth)
        {
            var card = new Rect(0, y, 492, entryHeight - 8);
            Fill(card, new Color(.04f, .073f, .095f, .9f));
            Fill(new Rect(card.x, card.y, 3, card.height), accent);
            var frame = new Rect(12, y + 8, 40, 40);
            PixelFrame(frame, accent, HudInk);
            Color previous = GUI.color;
            GUI.color = locked ? new Color(.6f, .66f, .7f, .55f) : Color.white;
            GUI.DrawTexture(new Rect(frame.x + 4, frame.y + 4, 32, 32), icon);
            GUI.color = previous;
            DrawPixelText(new Rect(64, y + 12, 300, 13), name, FitPixel(name, 300, 1.9f, 1.2f), locked ? (Color)MenuSteel : accent);
            if (locked) DrawPixelText(new Rect(380, y + 13, 100, 11), "BLOQUEADO", 1.5f, MenuRed, TextAnchor.UpperRight);
            Label(new Rect(63, y + 32, textWidth, entryHeight - 40), description, small, MenuText);
        }

        private void CatalogEntry(int index, out string name, out string description, out Color accent, out Texture2D icon, out bool locked)
        {
            accent = MenuCyan;
            UnlockCategory category;
            int rewardId = index;
            if (catalogTab == 0)
            {
                category = UnlockCategory.Weapon;
                var entry = session.Catalog.weapons[index];
                name = entry.title;
                icon = hudIcons.Weapon(entry.id);
                accent = ArsenalCatalog.Color(entry.id);
                description = entry.description + $"\nNivel máximo: {entry.maxLevel} · 4 ranuras de armas.";
            }
            else if (catalogTab == 1)
            {
                category = UnlockCategory.Strength;
                var entry = session.Catalog.strengths[index];
                name = entry.title;
                icon = hudIcons.Strength(entry.id);
                accent = StrengthColors[(int)entry.id];
                description = entry.description + $"\nNivel ilimitado · {GameCatalog.StrengthSlots} tipos por intento.";
            }
            else
            {
                category = UnlockCategory.Item;
                var entry = session.Catalog.items[index];
                rewardId = (int)entry.effect;
                name = entry.title;
                icon = hudIcons.Item(entry.effect);
                accent = GameCatalog.RarityColor(entry.rarity);
                description = GameCatalog.RarityName(entry.rarity) + " · " + entry.description +
                    "\nUna copia: " + session.Stats.ItemBenefit(index, 1);
            }
            var challenge = Challenges.ForReward(category, rewardId);
            locked = challenge != null && !session.Preferences.Completed(challenge);
            if (locked) description = $"Desafío «{challenge.Title}»: {challenge.Objective}\n" + description;
        }

        // ──────────────────────────── Progreso ───────────────────────────

        private void DrawMenuProgress()
        {
            if (Event.current.type != EventType.Repaint) return;
            var p = session.Preferences;
            Label(new Rect(770, 182, 518, 44),
                "Historial de tus partidas normales. Las pruebas rápidas quedan fuera de estos récords.", small, MenuText);
            ProgressCard(770, 232, "INTENTOS", p.Attempts.ToString(), MenuCyan);
            ProgressCard(1037, 232, "VICTORIAS", p.Victories.ToString(), HudGreen);
            ProgressCard(770, 330, "FASE MÁXIMA", $"{p.BestPhase}/4", MenuCyan);
            ProgressCard(1037, 330, "MEJOR TIEMPO", Clock(p.BestTime), MenuGold);
            ProgressCard(770, 428, "MÁXIMAS BAJAS", p.BestKills.ToString(), MenuRed);
            ProgressCard(1037, 428, "TASA DE VICTORIA", p.Attempts > 0 ? $"{(float)p.Victories / p.Attempts:0%}" : "0%", HudGreen);

            DrawPixelText(new Rect(770, 534, 518, 12), "MÁXIMO SECTOR ALCANZADO", 1.7f, MenuText);
            const float gap = 8;
            float width = (518 - gap * 3) / 4;
            for (int i = 0; i < 4; i++)
            {
                var segment = new Rect(770 + i * (width + gap), 556, width, 40);
                bool reached = i < p.BestPhase;
                Color edge = reached ? (Color)MenuCyan : MenuSteel;
                CutCorners(new Rect(segment.x + 1, segment.y + 3, segment.width, segment.height), 5, new Color(0, 0, 0, .45f));
                CutCorners(segment, 5, reached ? edge : new Color(edge.r, edge.g, edge.b, .45f));
                CutCorners(new Rect(segment.x + 2, segment.y + 2, segment.width - 4, segment.height - 4), 3,
                    reached ? Color.Lerp(new Color(.04f, .073f, .095f), edge, .28f) : new Color(.04f, .073f, .095f, .98f));
                DrawPixelText(segment, i == 3 ? "ARENA" : "FASE " + (i + 1), 1.7f, reached ? (Color)MenuText : MenuSteel,
                    TextAnchor.MiddleCenter);
            }
        }

        private void ProgressCard(float x, float y, string label, string value, Color accent)
        {
            var card = new Rect(x, y, 251, 88);
            CutCorners(new Rect(card.x + 2, card.y + 3, card.width, card.height), 6, new Color(.015f, .027f, .044f, .9f));
            CutCorners(card, 6, new Color(accent.r, accent.g, accent.b, .5f));
            CutCorners(new Rect(card.x + 2, card.y + 2, card.width - 4, card.height - 4), 4, new Color(.04f, .073f, .095f, .98f));
            Fill(new Rect(card.x + 14, card.y + 12, 3, 11), accent);
            DrawPixelText(new Rect(card.x + 24, card.y + 13, card.width - 36, 11), label, 1.5f, MenuSteel);
            DrawExtrudedText(value, card.x + 16, card.y + 38, 4, accent, accent);
        }
    }
}
