using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed partial class PrototypeHUD
    {
        private const string MenuGlyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZ-ÁÍÉÓÚÑ0123456789.,:/·%+()!?←→×";
        private const float MenuPanPeriod = 28f;
        private static readonly Color32 MenuCyan = new Color32(103, 233, 235, 255);
        private static readonly Color32 MenuGold = new Color32(255, 183, 83, 255);
        private static readonly Color32 MenuText = new Color32(209, 223, 228, 255);
        private static readonly Color32 MenuSteel = new Color32(103, 129, 141, 255);
        private static readonly Color32 MenuRed = new Color32(214, 112, 112, 255);
        private static readonly byte[,] MenuLetterRows =
        {
            { 14, 17, 17, 31, 17, 17, 17 }, // A
            { 30, 17, 17, 30, 17, 17, 30 },
            { 15, 16, 16, 16, 16, 16, 15 },
            { 30, 17, 17, 17, 17, 17, 30 },
            { 31, 16, 16, 30, 16, 16, 31 },
            { 31, 16, 16, 30, 16, 16, 16 },
            { 15, 16, 16, 19, 17, 17, 15 },
            { 17, 17, 17, 31, 17, 17, 17 },
            { 31, 4, 4, 4, 4, 4, 31 },
            { 7, 2, 2, 2, 18, 18, 12 },
            { 17, 18, 20, 24, 20, 18, 17 },
            { 16, 16, 16, 16, 16, 16, 31 },
            { 17, 27, 21, 21, 17, 17, 17 },
            { 17, 25, 25, 21, 19, 19, 17 },
            { 14, 17, 17, 17, 17, 17, 14 },
            { 30, 17, 17, 30, 16, 16, 16 },
            { 14, 17, 17, 17, 21, 18, 13 },
            { 30, 17, 17, 30, 20, 18, 17 },
            { 15, 16, 16, 14, 1, 1, 30 },
            { 31, 4, 4, 4, 4, 4, 4 },
            { 17, 17, 17, 17, 17, 17, 14 },
            { 17, 17, 17, 17, 17, 10, 4 },
            { 17, 17, 17, 21, 21, 27, 17 },
            { 17, 17, 10, 4, 10, 17, 17 },
            { 17, 17, 10, 4, 4, 4, 4 },
            { 31, 1, 2, 4, 8, 16, 31 },    // Z
            { 0, 0, 0, 31, 31, 0, 0 },     // -
            { 6, 8, 14, 17, 31, 17, 17 },  // Á
            { 6, 8, 31, 4, 4, 4, 31 },     // Í
            { 6, 8, 31, 16, 30, 16, 31 },  // É
            { 6, 8, 14, 17, 17, 17, 14 },  // Ó
            { 6, 8, 17, 17, 17, 17, 14 },  // Ú
            { 14, 0, 17, 25, 21, 19, 17 }, // Ñ
            { 14, 17, 19, 21, 25, 17, 14 },// 0
            { 4, 12, 4, 4, 4, 4, 14 },
            { 14, 17, 1, 2, 4, 8, 31 },
            { 31, 2, 4, 2, 1, 17, 14 },
            { 2, 6, 10, 18, 31, 2, 2 },
            { 31, 16, 30, 1, 1, 17, 14 },
            { 6, 8, 16, 30, 17, 17, 14 },
            { 31, 1, 2, 4, 8, 8, 8 },
            { 14, 17, 17, 14, 17, 17, 14 },
            { 14, 17, 17, 15, 1, 2, 12 },  // 9
            { 0, 0, 0, 0, 0, 12, 12 },     // .
            { 0, 0, 0, 0, 12, 4, 8 },      // ,
            { 0, 12, 12, 0, 12, 12, 0 },   // :
            { 1, 1, 2, 4, 8, 16, 16 },     // /
            { 0, 0, 0, 12, 12, 0, 0 },     // ·
            { 24, 25, 2, 4, 8, 19, 3 },    // %
            { 0, 4, 4, 31, 4, 4, 0 },      // +
            { 2, 4, 8, 8, 8, 4, 2 },       // (
            { 8, 4, 2, 2, 2, 4, 8 },       // )
            { 4, 4, 4, 4, 4, 0, 4 },       // !
            { 14, 17, 1, 2, 4, 0, 4 },     // ?
            { 0, 4, 8, 31, 8, 4, 0 },      // ←
            { 0, 4, 2, 31, 2, 4, 0 },      // →
            { 0, 17, 10, 4, 10, 17, 0 }    // ×
        };
        private static readonly byte[,] MenuIconRows =
        {
            { 32, 48, 56, 60, 56, 48, 32 },    // Jugar
            { 62, 127, 107, 62, 28, 8, 62 },  // Desafíos
            { 28, 62, 99, 119, 85, 107, 127 },// Inventario
            { 7, 3, 85, 40, 77, 93, 127 },    // Progreso
            { 42, 28, 119, 99, 119, 28, 42 }, // Ajustes
            { 8, 42, 73, 73, 65, 34, 28 },    // Salir
            { 61, 67, 71, 64, 65, 34, 28 }    // Reiniciar
        };

        private Texture2D menuBackground, menuGlyphAtlas, menuShade;
        private enum MenuAction { None, Play, Challenges, Inventory, Progress, Settings }
        private MenuAction pendingMenuAction;

        private void DrawMenu()
        {
            if (Event.current.type == EventType.Repaint)
            {
                DrawMenuBackground();
                DrawMenuPanel();
                DrawMenuLogo();
            }

            if (DrawMenuRow(0, "JUGAR", pendingMenuAction == MenuAction.Play)) RequestMenuAction(MenuAction.Play);
            DrawMenuPageRow(1, "DESAFÍOS", MainMenuPage.Challenges, MenuAction.Challenges);
            DrawMenuPageRow(2, "INVENTARIO", MainMenuPage.Inventory, MenuAction.Inventory);
            DrawMenuPageRow(3, "PROGRESO", MainMenuPage.Progress, MenuAction.Progress);
            if (DrawMenuRow(4, "AJUSTES", pendingMenuAction == MenuAction.Settings)) RequestMenuAction(MenuAction.Settings);
            if (DrawMenuRow(5, "SALIR")) Application.Quit();

            if (Event.current.type == EventType.Repaint && !string.IsNullOrEmpty(session.LoadingError))
            {
                PixelFrame(new Rect(650, 665, 660, 62), MenuRed, HudInk);
                Label(new Rect(666, 676, 628, 49), session.LoadingError, small, MenuText);
            }
            if (ActiveMainMenuPage != MainMenuPage.None) DrawMainMenuPage();
        }

        private void RequestMenuAction(MenuAction action)
        {
            if (!string.IsNullOrEmpty(session.LoadingError)) return;
            pendingMenuAction = action;
            if (session.Ready) FinishPendingMenuAction();
        }

        private void FinishPendingMenuAction()
        {
            var action = pendingMenuAction;
            if (action == MenuAction.None) return;
            pendingMenuAction = MenuAction.None;
            if (session.State != RunState.MainMenu) return;

            switch (action)
            {
                case MenuAction.Play: OpenCharacterSelection(false); break;
                case MenuAction.Challenges: ToggleMenuPage(MainMenuPage.Challenges); break;
                case MenuAction.Inventory: ToggleMenuPage(MainMenuPage.Inventory); break;
                case MenuAction.Progress: ToggleMenuPage(MainMenuPage.Progress); break;
                case MenuAction.Settings:
                    CloseMainMenuPage();
                    settingsOpen = true;
                    break;
            }
        }

        private void ToggleMenuPage(MainMenuPage page)
        {
            if (ActiveMainMenuPage == page) CloseMainMenuPage();
            else OpenMainMenuPage(page);
        }

        private void DrawMenuBackground()
        {
            if (menuShade == null) CreateMenuArt();

            Matrix4x4 matrix = GUI.matrix;
            Color color = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            if (menuBackground != null)
            {
                float screenAspect = screen.width / screen.height;
                float imageAspect = (float)menuBackground.width / menuBackground.height;
                Rect uv = MenuBackgroundUV(screenAspect, imageAspect, Time.unscaledTime);
                GUI.color = Color.white;
                GUI.DrawTextureWithTexCoords(screen, menuBackground, uv, false);
            }
            else Fill(screen, ink);
            GUI.matrix = matrix;
            GUI.color = color;
        }

        internal static Rect MenuBackgroundUV(float screenAspect, float imageAspect, float time)
        {
            const float crop = .92f;
            float width = crop * Mathf.Min(1, screenAspect / imageAspect);
            float height = crop * Mathf.Min(1, imageAspect / screenAspect);
            float travel = Mathf.Min(.036f, (1 - width) * .45f);
            float framing = Mathf.Lerp(.62f, .5f, Mathf.InverseLerp(.75f, 1.5f, screenAspect));
            float center = Mathf.Clamp(framing, width / 2 + travel, 1 - width / 2 - travel);
            float offset = Mathf.Sin(time * (2 * Mathf.PI / MenuPanPeriod)) * travel;
            return new Rect(center + offset - width / 2, (1 - height) / 2, width, height);
        }

        private void DrawMenuPanel()
        {
            Color previous = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, 532, 768), menuShade);
            GUI.color = previous;

            var edge = new Color(.42f, .78f, .82f, .37f);
            Fill(new Rect(511, 0, 1, 260), edge);
            for (int i = 0; i < 10; i++) Fill(new Rect(510 - 3 * i, 260 + 3 * i, 4, 2), edge);
            Fill(new Rect(481, 288, 1, 480), edge);
            Fill(new Rect(83, 275, 371, 1), edge);
            Fill(new Rect(83, 711, 371, 1), edge);
            Fill(new Rect(83, 286, 1, 412), edge);
            Fill(new Rect(453, 286, 1, 412), edge);
            MenuCorners(new Rect(70, 262, 398, 459), 19, new Color(.44f, .87f, .89f, .67f));
        }

        private void DrawMenuLogo()
        {
            MenuCorners(new Rect(75, 45, 385, 207), 16, new Color(.45f, .87f, .89f, .48f));
            DrawMenuWord("ROBO-", 101, 60, 11.6f);
            DrawMenuWord("VOID", 137, 151, 11.6f, true);
            foreach (int x in new[] { 102, 418 })
            {
                Fill(new Rect(x + 2, 181, 27, 9), new Color(.03f, .21f, .25f));
                Fill(new Rect(x, 177, 26, 8), MenuCyan);
                Fill(new Rect(x + 2, 200, 27, 9), new Color(.38f, .16f, .07f));
                Fill(new Rect(x, 196, 26, 8), MenuGold);
            }
        }

        private void DrawMenuWord(string word, float x, float y, float pixel, bool firstGold = false) =>
            DrawExtrudedText(word, x, y, pixel, MenuCyan, firstGold ? MenuGold : MenuCyan);

        /// <summary>Texto de píxeles con relieve, el mismo acabado del logotipo ROBO-VOID.</summary>
        private void DrawExtrudedText(string text, float x, float y, float pixel, Color face, Color firstFace)
        {
            for (int i = 0; i < text.Length; i++, x += 6 * pixel)
            {
                int glyph = MenuGlyph(text[i]);
                if (glyph < 0) continue;
                Color tint = i == 0 ? firstFace : face;
                var front = new Rect(x, y, 5 * pixel, 7 * pixel);
                DrawMenuGlyph(glyph, new Rect(x + .52f * pixel, y + .69f * pixel, front.width, front.height), 5,
                    new Color(.04f, .072f, .09f, .92f));
                DrawMenuGlyph(glyph, new Rect(x + .26f * pixel, y + .43f * pixel, front.width, front.height), 5,
                    Color.Lerp(tint, new Color(.3f, .17f, .10f), .59f));
                DrawMenuGlyph(glyph, front, 5, tint);
                DrawMenuGlyph(glyph, front, 5, new Color(1, 1, 1, .25f), 3);
            }
        }

        private static int MenuGlyph(char letter)
        {
            letter = char.ToUpperInvariant(letter);
            if (letter == '—' || letter == '–' || letter == '−') letter = '-';
            return MenuGlyphs.IndexOf(letter);
        }

        private static float PixelTextWidth(string text, float pixel) =>
            string.IsNullOrEmpty(text) ? 0 : (text.Length * 6 - 1) * pixel;

        /// <summary>Mayor tamaño de píxel, entre minimum y pixel, con el que el texto cabe en una línea.</summary>
        private static float FitPixel(string text, float width, float pixel, float minimum)
        {
            float needed = PixelTextWidth(text, 1);
            return needed <= 0 ? pixel : Mathf.Clamp(width / needed, minimum, pixel);
        }

        private static int PixelLineEnd(string text, int start, int maxChars)
        {
            int limit = Mathf.Min(text.Length, start + maxChars);
            int lastSpace = -1;
            for (int i = start; i < limit; i++)
            {
                if (text[i] == '\n') return i;
                if (text[i] == ' ') lastSpace = i;
            }
            if (limit == text.Length || text[limit] == ' ' || text[limit] == '\n') return limit;
            return lastSpace > start ? lastSpace : limit;
        }

        private static int PixelNextLine(string text, int end) =>
            end < text.Length && (text[end] == ' ' || text[end] == '\n') ? end + 1 : end;

        /// <summary>Dibuja texto con la tipografía de píxeles del menú, con ajuste de línea dentro del rectángulo.</summary>
        private void DrawPixelText(Rect rect, string text, float pixel, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            if (string.IsNullOrEmpty(text)) return;
            int maxChars = Mathf.Max(1, Mathf.FloorToInt((rect.width + pixel) / (6 * pixel)));
            int lines = 0;
            for (int start = 0; start < text.Length; start = PixelNextLine(text, PixelLineEnd(text, start, maxChars))) lines++;

            float total = lines * 7 * pixel + (lines - 1) * 3 * pixel;
            int row = (int)anchor / 3, column = (int)anchor % 3;
            float y = row == 0 ? rect.y : row == 1 ? rect.center.y - total / 2 : rect.yMax - total;
            for (int start = 0; start < text.Length; y += 10 * pixel)
            {
                int end = PixelLineEnd(text, start, maxChars);
                float width = end > start ? ((end - start) * 6 - 1) * pixel : 0;
                float x = column == 0 ? rect.x : column == 1 ? rect.center.x - width / 2 : rect.xMax - width;
                for (int i = start; i < end; i++, x += 6 * pixel)
                {
                    int glyph = MenuGlyph(text[i]);
                    if (glyph >= 0) DrawMenuGlyph(glyph, new Rect(x, y, 5 * pixel, 7 * pixel), 5, color);
                }
                start = PixelNextLine(text, end);
            }
        }

        private void DrawMenuPageRow(int index, string label, MainMenuPage page, MenuAction action)
        {
            if (DrawMenuRow(index, label, ActiveMainMenuPage == page || pendingMenuAction == action))
                RequestMenuAction(action);
        }

        private bool DrawMenuRow(int index, string label, bool selected = false)
        {
            var rect = new Rect(101, 296 + index * 68, 337, 59);
            var tone = index == 0 ? MenuTone.Gold : index == 5 ? MenuTone.Red : MenuTone.Steel;
            return MenuButton(rect, label, tone, 3.4f, index, selected);
        }

        private enum MenuTone { Steel, Gold, Red }

        /// <summary>
        /// Botón con el acabado del menú principal: marco de esquinas cortadas, cara interior y
        /// etiqueta en la tipografía de píxeles. icon indica uno de los iconos del menú o -1.
        /// </summary>
        private bool MenuButton(Rect rect, string label, MenuTone tone, float pixel, int icon = -1, bool selected = false)
        {
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (Event.current.type != EventType.Repaint) return pressed;

            bool gold = tone == MenuTone.Gold;
            bool red = tone == MenuTone.Red;
            Color accent = gold ? MenuGold : red ? MenuRed : selected || hover ? MenuCyan : MenuSteel;
            Color text = gold || hover || selected ? accent : MenuText;
            if (gold)
                CutCorners(new Rect(rect.x - 5, rect.y - 4, rect.width + 10, rect.height + 8), 7,
                    new Color(1, .43f, .08f, hover ? .29f : .17f));
            CutCorners(new Rect(rect.x + 2, rect.y + 4, rect.width, rect.height), 6, new Color(.015f, .027f, .044f, .93f));
            CutCorners(rect, 6, accent);
            CutCorners(new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6), 4, new Color(.04f, .073f, .095f, .98f));
            var inset = new Rect(rect.x + 9, rect.y + 8, rect.width - 18, rect.height - 16);
            CutCorners(inset, 5, Color.Lerp(accent, new Color(.04f, .075f, .10f), .57f));
            var face = gold ? new Color(.32f, .18f, .09f) : red ? new Color(.18f, .12f, .14f) : new Color(.08f, .13f, .17f);
            if (hover || selected) face = Color.Lerp(face, accent, .2f);
            CutCorners(new Rect(inset.x + 2, inset.y + 2, inset.width - 4, inset.height - 4), 3, face);

            float scale = pixel / 3.4f;
            if (icon >= 0)
                DrawMenuGlyph(MenuGlyphs.Length + icon,
                    new Rect(rect.x + 24 * scale, rect.center.y - 3.6f * pixel, 7.2f * pixel, 7.2f * pixel), 7,
                    gold || red ? accent : text);
            DrawMenuLabel(new Vector2(rect.center.x + (icon >= 0 ? 17 * scale : 0), rect.center.y), label, pixel, text);
            return pressed;
        }

        private void MenuCorners(Rect r, float length, Color color)
        {
            const float thickness = 2;
            Fill(new Rect(r.x, r.y, length, thickness), color);
            Fill(new Rect(r.x, r.y, thickness, length), color);
            Fill(new Rect(r.xMax - length, r.y, length, thickness), color);
            Fill(new Rect(r.xMax - thickness, r.y, thickness, length), color);
            Fill(new Rect(r.x, r.yMax - thickness, length, thickness), color);
            Fill(new Rect(r.x, r.yMax - length, thickness, length), color);
            Fill(new Rect(r.xMax - length, r.yMax - thickness, length, thickness), color);
            Fill(new Rect(r.xMax - thickness, r.yMax - length, thickness, length), color);
        }

        private void DrawMenuLabel(Vector2 center, string text, float pixel, Color tint)
        {
            float x = center.x - PixelTextWidth(text, pixel) / 2;
            float y = center.y - 3.5f * pixel;
            foreach (char letter in text)
            {
                int glyph = MenuGlyph(letter);
                if (glyph >= 0)
                    DrawMenuGlyph(glyph, new Rect(x, y, 5 * pixel, 7 * pixel), 5, tint);
                x += 6 * pixel;
            }
        }

        private void DrawMenuGlyph(int index, Rect dest, int width, Color color, int rows = 7)
        {
            Color previous = GUI.color;
            GUI.color = color;
            dest.height *= rows / 7f;
            var uv = new Rect(index * 8f / menuGlyphAtlas.width, 1f - rows / 7f,
                (float)width / menuGlyphAtlas.width, rows / 7f);
            GUI.DrawTextureWithTexCoords(dest, menuGlyphAtlas, uv);
            GUI.color = previous;
        }

        private void CreateMenuArt()
        {
            menuBackground = Resources.Load<Texture2D>("Menu/RoboVoidMenuCity");
            int width = 8 * (MenuGlyphs.Length + MenuIconRows.GetLength(0));
            var pixels = new Color32[width * 7];
            for (int i = 0; i < width / 8; i++)
            {
                bool letter = i < MenuGlyphs.Length;
                int size = letter ? 5 : 7;
                for (int y = 0; y < 7; y++)
                {
                    int bits = letter ? MenuLetterRows[i, y] : MenuIconRows[i - MenuGlyphs.Length, y];
                    for (int x = 0; x < size; x++)
                        if ((bits & (1 << (size - 1 - x))) != 0)
                            pixels[(6 - y) * width + i * 8 + x] = new Color32(255, 255, 255, 255);
                }
            }
            menuGlyphAtlas = new Texture2D(width, 7, TextureFormat.RGBA32, false)
                { name = "Glifos Robo-Void", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            menuGlyphAtlas.SetPixels32(pixels);
            menuGlyphAtlas.Apply(false, true);

            menuShade = new Texture2D(128, 1, TextureFormat.RGBA32, false)
                { name = "Sombra del menú", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var shade = new Color32[menuShade.width];
            for (int x = 0; x < shade.Length; x++)
            {
                float alpha = 1 - Mathf.SmoothStep(.21f, 1, x / (shade.Length - 1f));
                shade[x] = new Color32(5, 14, 24, (byte)Mathf.RoundToInt(alpha * 234));
            }
            menuShade.SetPixels32(shade);
            menuShade.Apply(false, true);
        }
    }
}
