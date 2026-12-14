using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>
    /// Pantalla de fin de intento (robot destruido o escape completado) con el acabado del menú principal:
    /// título en relieve, recorrido por fases, estadísticas con contador animado, récords y desbloqueos.
    /// </summary>
    public sealed partial class PrototypeHUD
    {
        private const float ResultLeft = 343, ResultWidth = 680;
        private RunState resultState = RunState.MainMenu;
        private float resultStarted;

        private void DrawDeathSequence()
        {
            if (Event.current.type == EventType.Repaint && session.DeathFadeOpacity > 0)
                FadeScreen(session.DeathFadeOpacity);
            if (!session.CanContinueDeath) return;
            if (menuGlyphAtlas == null) CreateMenuArt();
            if (MenuButton(new Rect(548, 636, 270, 60), "SIGUIENTE", MenuTone.Gold, 2.8f, MenuIconPlay))
                session.TryContinueFromDeath();
        }

        private void DrawResult()
        {
            if (menuGlyphAtlas == null) CreateMenuArt();
            if (session.State != resultState)
            {
                resultState = session.State;
                resultStarted = Time.unscaledTime;
            }
            bool victory = session.State == RunState.Victory;
            Color accent = victory ? (Color)MenuCyan : VoxelPalette.EnemyCore;
            float age = Time.unscaledTime - resultStarted;
            float entrance = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .55f));
            bool repaint = Event.current.type == EventType.Repaint;

            if (repaint) DrawResultBackdrop(victory, age);
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.Translate(new Vector3(0, (1 - entrance) * 36, 0));
            try
            {
                if (repaint)
                {
                    HangarPanel(new Rect(313, 44, 740, 680), accent);
                    DrawResultHeader(victory, accent);
                    DrawResultPhases(victory);
                    DrawResultStats(victory, accent, age);
                    DrawResultHistory();
                    if (session.NewUnlocks.Count > 0) DrawResultUnlocks();
                    else DrawNextChallenge();
                    DrawPixelText(new Rect(ResultLeft, 672, ResultWidth, 10), victory
                        ? "HAS ESCAPADO DEL COMPLEJO · LOS DESBLOQUEOS SE CONSERVAN"
                        : "LA MUERTE BORRA EL EQUIPO DEL INTENTO · LOS DESBLOQUEOS SE CONSERVAN",
                        1.4f, MenuSteel, TextAnchor.UpperCenter);
                }
                if (MenuButton(new Rect(ResultLeft, 592, 332, 62), victory ? "JUGAR DE NUEVO" : "REINTENTAR",
                        MenuTone.Gold, 2.8f, MenuIconRestart))
                    session.BeginRun(false, animateLanding: true);
                else if (MenuButton(new Rect(ResultLeft + 348, 592, 332, 62), "MENÚ PRINCIPAL", MenuTone.Steel, 2.6f, MenuIconQuit))
                    session.ReturnToMenu();
            }
            finally { GUI.matrix = matrix; }
        }

        private void DrawResultBackdrop(bool victory, float age)
        {
            Shade();
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            float w = Screen.width, h = Screen.height;
            Color tint = victory ? (Color)MenuCyan : VoxelPalette.EnemyCore;
            // Destello inicial y viñeta del color del resultado.
            float flash = Mathf.Clamp01(1 - age / .45f);
            Fill(new Rect(0, 0, w, h), new Color(tint.r, tint.g, tint.b, .05f + .03f * Mathf.Sin(age * 2.4f) + .25f * flash));
            for (int i = 0; i < 6; i++)
            {
                float band = h * .035f * (i + 1);
                var shade = new Color(tint.r * .4f, tint.g * .1f, tint.b * .15f, .07f);
                if (victory) shade = new Color(tint.r * .1f, tint.g * .3f, tint.b * .35f, .06f);
                Fill(new Rect(0, 0, w, band), shade);
                Fill(new Rect(0, h - band, w, band), shade);
            }
            if (!victory)
            {
                // Líneas de interferencia que bajan por la pantalla.
                for (int i = 0; i < 3; i++)
                {
                    float y = Mathf.Repeat(age * (90 + i * 47) + i * h * .37f, h);
                    Fill(new Rect(0, y, w, 1 + i), new Color(tint.r, tint.g, tint.b, .12f));
                }
            }
            GUI.matrix = matrix;
        }

        private void DrawResultHeader(bool victory, Color accent)
        {
            var chassis = RobotChassis.Get(session.SelectedChassis);
            DrawPixelText(new Rect(ResultLeft, 66, ResultWidth, 13), victory ? "MISIÓN CUMPLIDA / FIN DEL INTENTO" : "SEÑAL PERDIDA / FIN DEL INTENTO",
                1.8f, MenuSteel, TextAnchor.UpperCenter);
            string title = victory ? "ESCAPE COMPLETADO" : "ROBOT DESTRUIDO";
            const float pixel = 6.2f;
            float x = 683 - PixelTextWidth(title, pixel) / 2;
            DrawExtrudedText(title, x, 90, pixel, victory ? (Color)MenuCyan : MenuRed, victory ? (Color)MenuGold : MenuRed);
            Fill(new Rect(ResultLeft, 152, ResultWidth, 1), MenuEdge);
            Fill(new Rect(683 - 50, 150, 100, 3), accent);

            PixelFrame(new Rect(ResultLeft, 166, 56, 56), chassis.Armor, HudInk);
            Color previous = GUI.color;
            GUI.color = victory ? Color.white : new Color(.7f, .55f, .55f, 1);
            GUI.DrawTexture(new Rect(ResultLeft + 6, 172, 44, 44), hudIcons.Portrait(session.SelectedChassis));
            GUI.color = previous;
            DrawExtrudedText(chassis.Name, ResultLeft + 70, 172, 3, chassis.Armor, chassis.Armor);
            DrawPixelText(new Rect(ResultLeft + 70, 203, 420, 11), phaseLabel, FitPixel(phaseLabel, 420, 1.5f, 1), MenuSteel);
            DrawPixelText(new Rect(ResultLeft + ResultWidth - 240, 176, 240, 11),
                session.RunAssisted ? (session.QuickMode ? "PRUEBA RÁPIDA" : "PARTIDA CON AYUDAS") : "PARTIDA NORMAL",
                1.6f, session.RunAssisted ? (Color)MenuGold : MenuCyan, TextAnchor.UpperRight);
            if (!session.RunAssisted)
                DrawPixelText(new Rect(ResultLeft + ResultWidth - 240, 196, 240, 11), "INTENTO Nº " + session.Preferences.Attempts,
                    1.5f, MenuSteel, TextAnchor.UpperRight);
        }

        private void DrawResultPhases(bool victory)
        {
            int stage = session.Campaign.StageIndex;
            const float gap = 8, y = 238;
            float width = (ResultWidth - gap * 3) / 4;
            for (int i = 0; i < CampaignProgress.StageCount; i++)
            {
                var segment = new Rect(ResultLeft + i * (width + gap), y, width, 42);
                bool cleared = i < stage || victory;
                bool fell = !victory && i == stage;
                Color edge = fell ? MenuRed : cleared ? HudGreen : MenuSteel;
                CutCorners(new Rect(segment.x + 1, segment.y + 3, segment.width, segment.height), 5, new Color(0, 0, 0, .45f));
                CutCorners(segment, 5, cleared || fell ? edge : new Color(edge.r, edge.g, edge.b, .4f));
                CutCorners(new Rect(segment.x + 2, segment.y + 2, segment.width - 4, segment.height - 4), 3,
                    cleared || fell ? Color.Lerp(new Color(.04f, .073f, .095f), edge, .22f) : new Color(.04f, .073f, .095f, .98f));
                string name = i == CampaignProgress.StageCount - 1 ? "ARENA" : "FASE " + (i + 1);
                DrawPixelText(new Rect(segment.x, segment.y + 9, segment.width, 11), name, 1.7f,
                    cleared || fell ? (Color)MenuText : MenuSteel, TextAnchor.UpperCenter);
                DrawPixelText(new Rect(segment.x, segment.y + 25, segment.width, 9),
                    fell ? "CAÍDA" : cleared ? "SUPERADA" : "SIN ALCANZAR", 1.2f, edge, TextAnchor.UpperCenter);
                if (fell) MenuCorners(new Rect(segment.x - 3, segment.y - 3, segment.width + 6, segment.height + 6), 9, MenuRed);
            }
        }

        private void DrawResultStats(bool victory, Color accent, float age)
        {
            var preferences = session.Preferences;
            bool counted = !session.RunAssisted;
            // Las cifras suben durante 1,2 s, tras la entrada del panel.
            float count = Mathf.SmoothStep(0, 1, Mathf.Clamp01((age - .35f) / 1.2f));
            double seconds = session.Campaign.TotalSeconds;
            ResultStat(0, "TIEMPO TOTAL", Clock(seconds * count), MenuGold,
                counted && seconds > 0 && seconds >= preferences.BestTime - .05f);
            ResultStat(1, "BAJAS", Mathf.RoundToInt(session.Kills * count).ToString(), MenuRed,
                counted && session.Kills > 0 && session.Kills >= preferences.BestKills);
            ResultStat(2, "NIVEL", Mathf.Max(1, Mathf.RoundToInt(session.ResultLevel * count)).ToString(), MenuCyan, false);
            ResultStat(3, "OBJETIVOS", Mathf.RoundToInt(session.CompletedObjectives * count).ToString(), HudGreen, false);
        }

        private void ResultStat(int index, string label, string value, Color accent, bool record)
        {
            const float gap = 12, y = 298, height = 96;
            float width = (ResultWidth - gap * 3) / 4;
            var card = new Rect(ResultLeft + index * (width + gap), y, width, height);
            CutCorners(new Rect(card.x + 2, card.y + 3, card.width, card.height), 6, new Color(.015f, .027f, .044f, .9f));
            CutCorners(card, 6, new Color(accent.r, accent.g, accent.b, record ? .9f : .5f));
            CutCorners(new Rect(card.x + 2, card.y + 2, card.width - 4, card.height - 4), 4, new Color(.04f, .073f, .095f, .98f));
            Fill(new Rect(card.x + 12, card.y + 13, 3, 10), accent);
            DrawPixelText(new Rect(card.x + 21, card.y + 14, card.width - 30, 10), label, FitPixel(label, card.width - 30, 1.4f, 1), MenuSteel);
            float pixel = FitPixel(value, card.width - 24, 4, 2.4f);
            DrawExtrudedText(value, card.center.x - PixelTextWidth(value, pixel) / 2, card.y + 40, pixel, accent, accent);
            if (!record) return;
            var badge = new Rect(card.center.x - 44, card.yMax - 18, 88, 14);
            CutCorners(badge, 3, MenuGold);
            DrawPixelText(badge, "NUEVO RÉCORD", 1.1f, new Color(.18f, .1f, .03f), TextAnchor.MiddleCenter);
        }

        private void DrawResultHistory()
        {
            var p = session.Preferences;
            var rect = new Rect(ResultLeft, 412, ResultWidth, 12);
            if (session.RunAssisted)
                DrawPixelText(rect, "LAS PRUEBAS Y PARTIDAS CON AYUDAS QUEDAN FUERA DEL HISTORIAL Y LOS DESAFÍOS", 1.4f, MenuGold, TextAnchor.UpperCenter);
            else
                DrawPixelText(rect, $"INTENTOS {p.Attempts} · VICTORIAS {p.Victories} · FASE MÁXIMA {p.BestPhase}/4 · MEJOR TIEMPO {Clock(p.BestTime)}",
                    1.5f, MenuSteel, TextAnchor.UpperCenter);
        }

        private void DrawResultUnlocks()
        {
            var unlocked = session.NewUnlocks;
            var card = new Rect(ResultLeft, 438, ResultWidth, 136);
            CutCorners(card, 6, new Color(HudGreen.r, HudGreen.g, HudGreen.b, .6f));
            CutCorners(new Rect(card.x + 2, card.y + 2, card.width - 4, card.height - 4), 4, new Color(.03f, .08f, .06f, .97f));
            MenuCorners(new Rect(card.x - 4, card.y - 4, card.width + 8, card.height + 8), 12, HudGreen);
            DrawPixelText(new Rect(card.x + 16, card.y + 12, 400, 13), $"DESBLOQUEADO · {unlocked.Count}", 1.9f, HudGreen);
            int shown = Mathf.Min(4, unlocked.Count);
            float slot = (card.width - 32) / 4;
            for (int i = 0; i < shown; i++)
            {
                var challenge = unlocked[i];
                float x = card.x + 16 + i * slot;
                var frame = new Rect(x, card.y + 36, 52, 52);
                PixelFrame(frame, HudGreen, HudInk);
                GUI.DrawTexture(new Rect(frame.x + 5, frame.y + 5, 42, 42), RewardIcon(challenge.Category, challenge.RewardId));
                string name = challenge.RewardName(session.Catalog);
                DrawPixelText(new Rect(x + 60, card.y + 44, slot - 66, 11), Challenges.CategoryName(challenge.Category), 1.2f, MenuSteel);
                DrawPixelText(new Rect(x + 60, card.y + 58, slot - 66, 26), name, FitPixel(name, slot - 66, 1.6f, 1.1f), MenuText);
                DrawPixelText(new Rect(x, card.y + 96, slot - 8, 20), challenge.Title, 1.2f, HudGreen);
            }
            if (unlocked.Count > shown)
                DrawPixelText(new Rect(card.x + 16, card.yMax - 18, card.width - 32, 10), $"+{unlocked.Count - shown} MÁS EN DESAFÍOS",
                    1.3f, MenuGold, TextAnchor.UpperRight);
        }

        /// <summary>Sin desbloqueos nuevos, muestra el siguiente desafío pendiente y su avance.</summary>
        private void DrawNextChallenge()
        {
            ChallengeDefinition next = null;
            foreach (var challenge in Challenges.All)
                if (!session.Preferences.Completed(challenge)) { next = challenge; break; }
            var card = new Rect(ResultLeft, 438, ResultWidth, 136);
            CutCorners(card, 6, new Color(MenuSteel.r / 255f, MenuSteel.g / 255f, MenuSteel.b / 255f, .55f));
            CutCorners(new Rect(card.x + 2, card.y + 2, card.width - 4, card.height - 4), 4, new Color(.04f, .073f, .095f, .97f));
            if (next == null)
            {
                DrawPixelText(card, "TODOS LOS DESAFÍOS COMPLETADOS", 2.2f, HudGreen, TextAnchor.MiddleCenter);
                return;
            }
            int value = session.Preferences.ChallengeProgress(next);
            float fraction = Mathf.Max(0, value) / (float)next.Target;
            DrawPixelText(new Rect(card.x + 16, card.y + 12, 400, 13), "PRÓXIMO DESAFÍO", 1.9f, MenuCyan);
            var frame = new Rect(card.x + 16, card.y + 38, 64, 64);
            PixelFrame(frame, MenuGold, HudInk);
            Color previous = GUI.color;
            GUI.color = new Color(.6f, .66f, .7f, .7f);
            GUI.DrawTexture(new Rect(frame.x + 7, frame.y + 7, 50, 50), RewardIcon(next.Category, next.RewardId));
            GUI.color = previous;
            DrawPixelText(new Rect(card.x + 96, card.y + 40, 420, 14), next.Title, 2, MenuText);
            string reward = "RECOMPENSA · " + Challenges.CategoryName(next.Category) + " · " + next.RewardName(session.Catalog);
            DrawPixelText(new Rect(card.x + 96, card.y + 60, 560, 10), reward, FitPixel(reward, 560, 1.4f, 1), MenuGold);
            Label(new Rect(card.x + 95, card.y + 74, 440, 24), next.Objective, small, MenuText);
            DrawPixelText(new Rect(card.xMax - 136, card.y + 78, 120, 11), next.ProgressText(value), 1.6f, MenuCyan, TextAnchor.UpperRight);
            PixelMeter(new Rect(card.x + 96, card.y + 104, card.width - 112, 6), fraction, MenuCyan);
        }
    }
}
