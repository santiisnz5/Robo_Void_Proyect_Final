using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>
    /// Pantallas de elección (subida de nivel, computadoras y pilares) con el acabado del menú principal.
    /// </summary>
    public sealed partial class PrototypeHUD
    {
        private const float ChoiceCardWidth = 376, ChoiceCardStep = 395, ChoiceCardTop = 196, ChoiceCardHeight = 420;
        private readonly string[] choiceTags = new string[3], choiceGlyphs = new string[3];
        private readonly Texture2D[] choiceIcons = new Texture2D[3];

        private void RefreshUpgradeCard(int slot, UpgradeChoice choice)
        {
            var stats = session.Stats;
            choiceTitles[slot] = stats.Title(choice);
            string description = stats.Description(choice);
            choiceIcons[slot] = null;
            choiceGlyphs[slot] = "+";
            switch (choice.Category)
            {
                case UpgradeCategory.Weapon:
                case UpgradeCategory.Strength:
                    // La primera línea de la descripción es el rango: "ARMA NUEVA · Nv. 0 → 1/8".
                    int split = description.IndexOf("\n\n", System.StringComparison.Ordinal);
                    choiceTags[slot] = split > 0 ? description.Substring(0, split) : "MEJORA";
                    choiceBodies[slot] = split > 0 ? description.Substring(split + 2) : description;
                    choiceIcons[slot] = choice.Category == UpgradeCategory.Weapon
                        ? hudIcons.Weapon(session.Catalog.weapons[choice.Index].id)
                        : hudIcons.Strength(session.Catalog.strengths[choice.Index].id);
                    break;
                default:
                    choiceTags[slot] = "MEJORA DE EMERGENCIA";
                    choiceBodies[slot] = description;
                    if (choice.Category == UpgradeCategory.ExtraPower) choiceGlyphs[slot] = "!";
                    break;
            }
        }

        private void RefreshItemCard(int slot, int index)
        {
            var item = session.Catalog.items[index];
            int copies = session.Stats.ItemCount(index);
            choiceTags[slot] = "ÍTEM " + GameCatalog.RarityName(item.rarity) + $" · Copias {copies} → {copies + 1}";
            choiceTitles[slot] = item.title;
            choiceBodies[slot] = item.description + $"\n\nBeneficio total: {session.Stats.ItemBenefit(index, copies + 1)}";
            choiceIcons[slot] = hudIcons.Item(item.effect);
            choiceGlyphs[slot] = "?";
        }

        private void RefreshPillarCard(int slot, PillarReward reward)
        {
            switch (reward.Kind)
            {
                case PillarRewardKind.Upgrade:
                    RefreshUpgradeCard(slot, reward.Upgrade);
                    break;
                case PillarRewardKind.Item:
                    RefreshItemCard(slot, reward.Amount);
                    break;
                case PillarRewardKind.Repair:
                    choiceTags[slot] = "RECOMPENSA INMEDIATA";
                    choiceTitles[slot] = "Reparación";
                    choiceBodies[slot] = $"Recupera el {RewardPillar.RepairFraction:P0} de tu salud máxima al instante.";
                    choiceIcons[slot] = null;
                    choiceGlyphs[slot] = "+";
                    break;
                case PillarRewardKind.Experience:
                    choiceTags[slot] = "RECOMPENSA INMEDIATA";
                    choiceTitles[slot] = "Experiencia";
                    choiceBodies[slot] = $"Gana {reward.Amount * session.Stats.ExperienceMultiplier} EXP al instante.";
                    choiceIcons[slot] = null;
                    choiceGlyphs[slot] = "XP";
                    break;
            }
        }

        private void DrawChoices()
        {
            bool items = session.State == RunState.ChoosingItem, pillar = session.State == RunState.ChoosingPillar;
            Color headline = pillar ? (Color)RewardPillar.Accent : items ? (Color)MenuGold : MenuCyan;
            if (menuGlyphAtlas == null) CreateMenuArt();
            if (Event.current.type == EventType.Repaint)
            {
                Shade();
                DrawPixelText(new Rect(100, 52, 900, 14), pillar ? "PILAR DE RECOMPENSA / ELIGE UNA" :
                    items ? "COMPUTADORA / ELIGE UN ÍTEM" : "COMBATE EN PAUSA / ELIGE UNA MEJORA", 2, MenuSteel);
                DrawExtrudedText(pillar ? "RECOMPENSA" : items ? "TERMINAL" : "SUBIDA DE NIVEL", 100, 76, 5.4f, headline, headline);
                var edge = new Color(.42f, .78f, .82f, .37f);
                Fill(new Rect(100, 133, 1166, 1), edge);
                Fill(new Rect(100, 131, 120, 3), headline);
                Label(new Rect(100, 142, 1166, 40), pillar ? "Elige una de tres recompensas. Esc cierra el menú y conserva las opciones." :
                    items ? "Las copias se acumulan. Escape cierra y conserva estas opciones." :
                    $"Elecciones pendientes: {session.Progression.PendingChoices} · Escoge una opción.", body, MenuText);
            }

            int selected = -1, count = 3;
            if (items)
                while (count > 0 && session.ItemOffers[count - 1] < 0) count--;
            float start = (1366 - (ChoiceCardWidth + (count - 1) * ChoiceCardStep)) * .5f;
            for (int i = 0; i < count; i++)
            {
                var rect = new Rect(start + i * ChoiceCardStep, ChoiceCardTop, ChoiceCardWidth, ChoiceCardHeight);
                Color accent = items ? GameCatalog.RarityColor(session.Catalog.items[session.ItemOffers[i]].rarity) :
                    pillar ? PillarCardColor(session.PillarOffers[i]) : MenuCyan;
                if (ChoiceCard(rect, i, accent)) selected = i;
            }
            if (Event.current.type == EventType.Repaint)
                Label(new Rect(100, 648, 1166, 54), pillar ? "Una recompensa por pilar. La recompensa se aplica en esta partida." :
                    "Todas las recompensas pertenecen a este intento. Las opciones descartadas pueden reaparecer más adelante.", small, MenuSteel);
            if (selected < 0) return;
            if (pillar) session.ChoosePillarReward(selected);
            else if (items) session.ChooseItem(selected);
            else session.Choose(selected);
            RefreshCache();
        }

        private bool ChoiceCard(Rect rect, int slot, Color accent)
        {
            if (Event.current.type == EventType.Repaint)
            {
                HangarPanel(rect, accent);
                Fill(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, 96), new Color(accent.r, accent.g, accent.b, .07f));
                Fill(new Rect(rect.x + 18, rect.y + 2, 90, 3), accent);

                var iconFrame = new Rect(rect.x + 18, rect.y + 18, 64, 64);
                PixelFrame(iconFrame, accent, HudInk);
                if (choiceIcons[slot] != null)
                    GUI.DrawTexture(new Rect(iconFrame.x + 7, iconFrame.y + 7, 50, 50), choiceIcons[slot]);
                else
                    DrawPixelText(iconFrame, choiceGlyphs[slot], 4, accent, TextAnchor.MiddleCenter);

                float textX = rect.x + 96, textWidth = rect.width - 114;
                string tag = choiceTags[slot];
                DrawPixelText(new Rect(textX, rect.y + 22, textWidth, 12), tag, FitPixel(tag, textWidth, 1.7f, 1.2f), accent);
                DrawPixelText(new Rect(textX, rect.y + 38, textWidth, 46), choiceTitles[slot], 2.4f, MenuText, TextAnchor.MiddleLeft);
                Fill(new Rect(rect.x + 18, rect.y + 98, rect.width - 36, 1), new Color(.42f, .78f, .82f, .3f));
            }

            float width = rect.width - 58;
            float height = small.CalcHeight(new GUIContent(choiceBodies[slot]), width) + 14;
            choiceScroll[slot] = GUI.BeginScrollView(new Rect(rect.x + 18, rect.y + 110, rect.width - 36, rect.height - 186),
                choiceScroll[slot], new Rect(0, 0, width + 2, height));
            try { Label(new Rect(0, 0, width, height), choiceBodies[slot], small, MenuText); }
            finally { GUI.EndScrollView(); }

            return MenuButton(new Rect(rect.x + 18, rect.yMax - 66, rect.width - 36, 48), "ELEGIR", MenuTone.Steel, 2.8f, 0);
        }

        private Color PillarCardColor(PillarReward reward) => reward.Kind switch
        {
            PillarRewardKind.Item => GameCatalog.RarityColor(session.Catalog.items[reward.Amount].rarity),
            PillarRewardKind.Repair => HudGreen,
            PillarRewardKind.Experience => VoxelPalette.Experience,
            _ => RewardPillar.Accent
        };
    }
}
