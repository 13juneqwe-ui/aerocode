using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Aerocode
{
    internal sealed class ThemePalette
    {
        public string Key;
        public string DisplayName;
        public bool IsDark;

        public Color ContentBack;
        public Color FieldBack;
        public Color FieldBorder;
        public Color FieldFocus;

        public Color Ink;
        public Color HeaderInk;
        public Color Muted;
        public Color Subtle;
        public Color DisabledText;
        public Color Link;
        public Color LinkHover;
        public Color Error;

        public Color Line;
        public Color LineSoft;
        public Color StrongLine;

        public Color HoverTop;
        public Color HoverBottom;
        public Color HoverBorder;
        public Color HoverFill;
        public Color PressedTop;
        public Color PressedBottom;
        public Color PressedBorder;
        public Color SelectionTop;
        public Color SelectionMid;
        public Color SelectionBottom;
        public Color SelectionBorder;

        public Color GlassTop;
        public Color GlassMid;
        public Color GlassBottom;
        public Color FrameBorder;
        public Color TitleText;
        public Color TitleGlow;

        public Color NavTop;
        public Color NavMid;
        public Color NavBottom;
        public Color CommandTop;
        public Color CommandMid;
        public Color CommandBottom;
        public Color NavPaneTop;
        public Color NavPaneBottom;
        public Color InputTop;
        public Color InputMid;
        public Color InputBottom;
        public Color StatusTop;
        public Color StatusMid;
        public Color StatusBottom;

        public Color ButtonTop;
        public Color ButtonMid;
        public Color ButtonBottom;
        public Color ButtonBorder;
        public Color ButtonText;
        public Color ButtonHoverTop;
        public Color ButtonHoverMid;
        public Color ButtonHoverBottom;
        public Color ButtonHoverBorder;
        public Color ButtonPressedTop;
        public Color ButtonPressedMid;
        public Color ButtonPressedBottom;
        public Color ButtonPressedBorder;
        public Color ButtonDisabledTop;
        public Color ButtonDisabledMid;
        public Color ButtonDisabledBottom;
        public Color ButtonDisabledBorder;
        public Color ButtonDisabledText;

        public Color PrimaryTop;
        public Color PrimaryMid;
        public Color PrimaryBottom;
        public Color PrimaryBorder;
        public Color PrimaryText;
        public Color PrimaryHoverTop;
        public Color PrimaryHoverMid;
        public Color PrimaryHoverBottom;
        public Color PrimaryHoverBorder;
        public Color PrimaryPressedTop;
        public Color PrimaryPressedMid;
        public Color PrimaryPressedBottom;
        public Color PrimaryPressedBorder;

        public Color OrbTop;
        public Color OrbMid;
        public Color OrbBottom;
        public Color OrbBorder;
        public Color OrbGlyphShadow;

        public Color CodeBack;
        public Color ChatBack;
        public Color ChatText;
        public Color ChatMuted;
        public Color ChatError;
        public Color UserColor;
        public Color AssistantColor;
        public Color Placeholder;

        public Color ScrollTrack;
        public Color ScrollThumbTop;
        public Color ScrollThumbMid;
        public Color ScrollThumbBottom;
        public Color ScrollThumbBorder;
        public Color ScrollGlyph;

        public Color MenuBack;
        public Color MenuBorder;
        public Color MenuImageMargin;
        public Color MenuSelectedTop;
        public Color MenuSelectedBottom;
        public Color MenuSelectedBorder;
        public Color MenuText;
        public Color MenuDisabledText;
        public Color MenuSeparator;
        public Color MenuSeparatorLight;

        public Color StatusLine;
        public Color StatusText;
        public Color StatusMuted;
        public Color StatusAccent;
    }

    internal static class ThemeManager
    {
        public static readonly string[] Keys = { "dark", "white", "green", "cyan", "red" };
        public static readonly string[] DisplayNames = { "Темный", "Белый", "Зеленый", "Голубой", "Красный" };

        private static readonly Dictionary<string, ThemePalette> Themes = BuildThemes();
        private static ThemePalette _current = Themes["white"];

        public static ThemePalette Current
        {
            get { return _current; }
        }

        public static string NormalizeKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return "white";
            switch (key.Trim().ToLowerInvariant())
            {
                case "dark":
                case "black":
                case "темный":
                case "тёмный":
                    return "dark";
                case "green":
                case "зеленый":
                case "зелёный":
                    return "green";
                case "cyan":
                case "lightblue":
                case "голубой":
                    return "cyan";
                case "red":
                case "красный":
                    return "red";
                case "white":
                case "light":
                case "белый":
                    return "white";
                default:
                    return "white";
            }
        }

        public static string DisplayName(string key)
        {
            string normalized = NormalizeKey(key);
            for (int i = 0; i < Keys.Length; i++)
                if (Keys[i] == normalized) return DisplayNames[i];
            return "Белый";
        }

        public static int IndexOfKey(string key)
        {
            string normalized = NormalizeKey(key);
            for (int i = 0; i < Keys.Length; i++)
                if (Keys[i] == normalized) return i;
            return 1;
        }

        public static void Apply(string key)
        {
            _current = Themes[NormalizeKey(key)];
        }

        public static void ApplyToStandardControls(Control root)
        {
            if (root == null) return;
            foreach (Control control in root.Controls)
            {
                ApplyToControl(control);
                if (control.HasChildren) ApplyToStandardControls(control);
            }
        }

        private static void ApplyToControl(Control control)
        {
            if (control == null) return;
            var p = _current;
            if (control is AeroButton) return;
            if (control is TextBoxBase)
            {
                control.BackColor = p.FieldBack;
                control.ForeColor = p.Ink;
                control.Invalidate();
                return;
            }
            if (control is ListBox)
            {
                control.BackColor = p.FieldBack;
                control.ForeColor = p.Ink;
                control.Invalidate();
                return;
            }
            if (control is ComboBox)
            {
                var combo = (ComboBox)control;
                combo.FlatStyle = FlatStyle.Flat;
                combo.BackColor = p.FieldBack;
                combo.ForeColor = p.Ink;
                combo.Invalidate();
                return;
            }
            if (control is CheckBox)
            {
                control.BackColor = p.ContentBack;
                control.ForeColor = p.Ink;
                control.Invalidate();
                return;
            }
            if (control is Label)
            {
                string tag = control.Tag as string;
                if (tag == "header") control.ForeColor = p.HeaderInk;
                else if (tag == "muted") control.ForeColor = p.Muted;
                else if (tag == "accent") control.ForeColor = p.Link;
                else control.ForeColor = p.Ink;
                if (control.BackColor != Color.Transparent && control.BackColor != p.ContentBack)
                    control.BackColor = p.ContentBack;
                control.Invalidate();
                return;
            }
            if (control is Panel)
            {
                string panelTag = control.Tag as string;
                if (control.BackColor != Color.Transparent)
                    control.BackColor = panelTag == "field" ? p.FieldBack : p.ContentBack;
                control.Invalidate();
            }
        }

        private static Color C(int r, int g, int b)
        {
            return Color.FromArgb(r, g, b);
        }

        private static Color Lighten(Color c, float t)
        {
            return Ui.Blend(c, Color.White, t);
        }

        private static Color Darken(Color c, float t)
        {
            return Ui.Blend(c, Color.Black, t);
        }

        private static Dictionary<string, ThemePalette> BuildThemes()
        {
            var map = new Dictionary<string, ThemePalette>(StringComparer.OrdinalIgnoreCase);
            Add(map, Light("white", "Белый", C(0, 102, 204), C(30, 57, 91), C(200, 220, 238),
                C(255, 255, 255), C(252, 254, 255), C(244, 249, 253), C(160, 182, 206), C(205, 219, 233), C(109, 118, 128)));
            Add(map, Light("cyan", "Голубой", C(0, 126, 167), C(8, 66, 92), C(174, 217, 236),
                C(245, 253, 255), C(246, 252, 255), C(231, 246, 251), C(131, 178, 201), C(190, 222, 234), C(88, 119, 132)));
            Add(map, Light("green", "Зеленый", C(46, 125, 50), C(29, 74, 43), C(196, 228, 202),
                C(250, 254, 249), C(248, 253, 247), C(237, 247, 236), C(145, 184, 152), C(203, 226, 207), C(105, 128, 111)));
            Add(map, Light("red", "Красный", C(179, 38, 30), C(103, 29, 33), C(238, 205, 205),
                C(255, 250, 250), C(255, 248, 248), C(253, 240, 240), C(194, 151, 153), C(232, 205, 206), C(130, 106, 108)));
            Add(map, Dark());
            return map;
        }

        private static void Add(Dictionary<string, ThemePalette> map, ThemePalette palette)
        {
            map[palette.Key] = palette;
        }

        private static ThemePalette Light(
            string key, string name, Color accent, Color headerInk, Color chrome, Color content,
            Color navPaneTop, Color navPaneBottom, Color line, Color lineSoft, Color muted)
        {
            var p = new ThemePalette
            {
                Key = key,
                DisplayName = name,
                IsDark = false,
                ContentBack = content,
                FieldBack = content,
                FieldBorder = line,
                FieldFocus = accent,
                Ink = C(26, 28, 32),
                HeaderInk = headerInk,
                Muted = muted,
                Subtle = Ui.Blend(muted, content, 0.35f),
                DisabledText = Ui.Blend(muted, content, 0.50f),
                Link = accent,
                LinkHover = Darken(accent, 0.18f),
                Error = C(176, 42, 42),
                Line = line,
                LineSoft = lineSoft,
                StrongLine = Ui.Blend(line, headerInk, 0.18f),
                HoverTop = Lighten(accent, 0.93f),
                HoverBottom = Lighten(accent, 0.76f),
                HoverBorder = Lighten(accent, 0.52f),
                HoverFill = Lighten(accent, 0.90f),
                PressedTop = Lighten(accent, 0.70f),
                PressedBottom = Lighten(accent, 0.53f),
                PressedBorder = Lighten(accent, 0.36f),
                SelectionTop = Lighten(accent, 0.90f),
                SelectionMid = Lighten(accent, 0.78f),
                SelectionBottom = Lighten(accent, 0.66f),
                SelectionBorder = Lighten(accent, 0.52f),
                GlassTop = Ui.Blend(chrome, Color.White, 0.36f),
                GlassMid = Ui.Blend(chrome, Color.White, 0.50f),
                GlassBottom = Ui.Blend(chrome, Color.White, 0.60f),
                FrameBorder = Ui.Blend(Darken(chrome, 0.50f), headerInk, 0.35f),
                TitleText = C(24, 28, 33),
                TitleGlow = Color.White,
                NavTop = Lighten(chrome, 0.32f),
                NavMid = chrome,
                NavBottom = Darken(chrome, 0.07f),
                CommandTop = Lighten(chrome, 0.78f),
                CommandMid = Lighten(chrome, 0.55f),
                CommandBottom = Lighten(chrome, 0.38f),
                NavPaneTop = navPaneTop,
                NavPaneBottom = navPaneBottom,
                InputTop = Lighten(chrome, 0.80f),
                InputMid = Lighten(chrome, 0.62f),
                InputBottom = Lighten(chrome, 0.48f),
                StatusTop = Lighten(chrome, 0.76f),
                StatusMid = Lighten(chrome, 0.58f),
                StatusBottom = Lighten(chrome, 0.42f),
                ButtonTop = Lighten(chrome, 0.93f),
                ButtonMid = Lighten(chrome, 0.72f),
                ButtonBottom = Lighten(chrome, 0.55f),
                ButtonBorder = Ui.Blend(line, chrome, 0.25f),
                ButtonText = headerInk,
                ButtonHoverTop = Lighten(accent, 0.96f),
                ButtonHoverMid = Lighten(accent, 0.86f),
                ButtonHoverBottom = Lighten(accent, 0.72f),
                ButtonHoverBorder = Lighten(accent, 0.42f),
                ButtonPressedTop = Lighten(accent, 0.74f),
                ButtonPressedMid = Lighten(accent, 0.64f),
                ButtonPressedBottom = Lighten(accent, 0.52f),
                ButtonPressedBorder = Lighten(accent, 0.35f),
                ButtonDisabledTop = Lighten(chrome, 0.92f),
                ButtonDisabledMid = Lighten(chrome, 0.84f),
                ButtonDisabledBottom = Lighten(chrome, 0.76f),
                ButtonDisabledBorder = Ui.Blend(line, content, 0.45f),
                ButtonDisabledText = Ui.Blend(muted, content, 0.50f),
                PrimaryTop = Lighten(accent, 0.78f),
                PrimaryMid = Lighten(accent, 0.58f),
                PrimaryBottom = Lighten(accent, 0.38f),
                PrimaryBorder = Darken(accent, 0.12f),
                PrimaryText = Darken(accent, 0.68f),
                PrimaryHoverTop = Lighten(accent, 0.86f),
                PrimaryHoverMid = Lighten(accent, 0.70f),
                PrimaryHoverBottom = Lighten(accent, 0.54f),
                PrimaryHoverBorder = Darken(accent, 0.05f),
                PrimaryPressedTop = Lighten(accent, 0.56f),
                PrimaryPressedMid = Lighten(accent, 0.44f),
                PrimaryPressedBottom = Lighten(accent, 0.31f),
                PrimaryPressedBorder = Darken(accent, 0.22f),
                OrbTop = Lighten(accent, 0.92f),
                OrbMid = Lighten(accent, 0.55f),
                OrbBottom = Darken(accent, 0.06f),
                OrbBorder = Darken(accent, 0.28f),
                OrbGlyphShadow = Darken(accent, 0.50f),
                CodeBack = Ui.Blend(content, chrome, 0.28f),
                ChatBack = content,
                ChatText = C(26, 28, 32),
                ChatMuted = muted,
                ChatError = C(176, 42, 42),
                UserColor = headerInk,
                AssistantColor = Darken(accent, 0.08f),
                Placeholder = Ui.Blend(muted, content, 0.35f),
                ScrollTrack = Ui.Blend(content, chrome, 0.20f),
                ScrollThumbTop = Lighten(chrome, 0.72f),
                ScrollThumbMid = Lighten(chrome, 0.48f),
                ScrollThumbBottom = Lighten(chrome, 0.28f),
                ScrollThumbBorder = Darken(chrome, 0.15f),
                ScrollGlyph = muted,
                MenuBack = content,
                MenuBorder = uiBlend(line, Darken(chrome, 0.20f), 0.55f),
                MenuImageMargin = Ui.Blend(content, chrome, 0.25f),
                MenuSelectedTop = Lighten(accent, 0.93f),
                MenuSelectedBottom = Lighten(accent, 0.76f),
                MenuSelectedBorder = Ui.Blend(line, accent, 0.25f),
                MenuText = headerInk,
                MenuDisabledText = Ui.Blend(muted, content, 0.50f),
                MenuSeparator = lineSoft,
                MenuSeparatorLight = content,
                StatusLine = line,
                StatusText = headerInk,
                StatusMuted = muted,
                StatusAccent = accent
            };
            return p;
        }

        private static Color uiBlend(Color a, Color b, float t)
        {
            return Ui.Blend(a, b, t);
        }

        private static ThemePalette Dark()
        {
            // Neutral, near-black OpenCode-style palette: less blue-grey mud,
            // high contrast text, soft neutral surfaces and a restrained blue accent.
            return new ThemePalette
            {
                Key = "dark",
                DisplayName = "Темный",
                IsDark = true,
                ContentBack = C(17, 17, 17),
                FieldBack = C(24, 24, 24),
                FieldBorder = C(58, 58, 58),
                FieldFocus = C(92, 156, 245),
                Ink = C(230, 230, 230),
                HeaderInk = C(255, 255, 255),
                Muted = C(154, 154, 154),
                Subtle = C(119, 119, 119),
                DisabledText = C(102, 102, 102),
                Link = C(110, 168, 254),
                LinkHover = C(150, 194, 255),
                Error = C(255, 123, 114),
                Line = C(48, 48, 48),
                LineSoft = C(34, 34, 34),
                StrongLine = C(85, 85, 85),
                HoverTop = C(37, 37, 37),
                HoverBottom = C(31, 31, 31),
                HoverBorder = C(74, 74, 74),
                HoverFill = C(32, 32, 32),
                PressedTop = C(46, 46, 46),
                PressedBottom = C(37, 37, 37),
                PressedBorder = C(90, 90, 90),
                SelectionTop = C(37, 53, 77),
                SelectionMid = C(31, 45, 66),
                SelectionBottom = C(26, 37, 55),
                SelectionBorder = C(77, 125, 191),
                GlassTop = C(36, 36, 36),
                GlassMid = C(29, 29, 29),
                GlassBottom = C(24, 24, 24),
                FrameBorder = C(38, 38, 38),
                TitleText = C(245, 245, 245),
                TitleGlow = C(0, 0, 0),
                NavTop = C(29, 29, 29),
                NavMid = C(24, 24, 24),
                NavBottom = C(21, 21, 21),
                CommandTop = C(31, 31, 31),
                CommandMid = C(26, 26, 26),
                CommandBottom = C(23, 23, 23),
                NavPaneTop = C(26, 26, 26),
                NavPaneBottom = C(20, 20, 20),
                InputTop = C(32, 32, 32),
                InputMid = C(26, 26, 26),
                InputBottom = C(23, 23, 23),
                StatusTop = C(32, 32, 32),
                StatusMid = C(25, 25, 25),
                StatusBottom = C(21, 21, 21),
                ButtonTop = C(42, 42, 42),
                ButtonMid = C(36, 36, 36),
                ButtonBottom = C(30, 30, 30),
                ButtonBorder = C(64, 64, 64),
                ButtonText = C(230, 230, 230),
                ButtonHoverTop = C(50, 50, 50),
                ButtonHoverMid = C(42, 42, 42),
                ButtonHoverBottom = C(35, 35, 35),
                ButtonHoverBorder = C(84, 84, 84),
                ButtonPressedTop = C(32, 32, 32),
                ButtonPressedMid = C(27, 27, 27),
                ButtonPressedBottom = C(23, 23, 23),
                ButtonPressedBorder = C(92, 92, 92),
                ButtonDisabledTop = C(34, 34, 34),
                ButtonDisabledMid = C(30, 30, 30),
                ButtonDisabledBottom = C(26, 26, 26),
                ButtonDisabledBorder = C(46, 46, 46),
                ButtonDisabledText = C(106, 106, 106),
                PrimaryTop = C(106, 168, 255),
                PrimaryMid = C(75, 142, 240),
                PrimaryBottom = C(58, 122, 216),
                PrimaryBorder = C(122, 179, 255),
                PrimaryText = Color.White,
                PrimaryHoverTop = C(125, 180, 255),
                PrimaryHoverMid = C(90, 155, 247),
                PrimaryHoverBottom = C(71, 136, 227),
                PrimaryHoverBorder = C(149, 194, 255),
                PrimaryPressedTop = C(63, 127, 220),
                PrimaryPressedMid = C(52, 112, 201),
                PrimaryPressedBottom = C(42, 96, 180),
                PrimaryPressedBorder = C(106, 160, 234),
                OrbTop = C(115, 174, 255),
                OrbMid = C(75, 142, 240),
                OrbBottom = C(55, 115, 205),
                OrbBorder = C(92, 156, 245),
                OrbGlyphShadow = C(25, 55, 105),
                CodeBack = C(30, 30, 30),
                ChatBack = C(17, 17, 17),
                ChatText = C(230, 230, 230),
                ChatMuted = C(154, 154, 154),
                ChatError = C(255, 123, 114),
                UserColor = C(255, 255, 255),
                AssistantColor = C(110, 168, 254),
                Placeholder = C(111, 111, 111),
                ScrollTrack = C(21, 21, 21),
                ScrollThumbTop = C(56, 56, 56),
                ScrollThumbMid = C(48, 48, 48),
                ScrollThumbBottom = C(40, 40, 40),
                ScrollThumbBorder = C(74, 74, 74),
                ScrollGlyph = C(154, 154, 154),
                MenuBack = C(27, 27, 27),
                MenuBorder = C(58, 58, 58),
                MenuImageMargin = C(23, 23, 23),
                MenuSelectedTop = C(38, 56, 80),
                MenuSelectedBottom = C(31, 46, 67),
                MenuSelectedBorder = C(79, 127, 184),
                MenuText = C(230, 230, 230),
                MenuDisabledText = C(111, 111, 111),
                MenuSeparator = C(48, 48, 48),
                MenuSeparatorLight = C(36, 36, 36),
                StatusLine = C(48, 48, 48),
                StatusText = C(214, 214, 214),
                StatusMuted = C(142, 142, 142),
                StatusAccent = C(110, 168, 254)
            };
        }
    }

    internal static class ExplorerPalette
    {
        private static ThemePalette T { get { return ThemeManager.Current; } }

        public static bool IsDark { get { return T.IsDark; } }
        public static Color ContentBack { get { return T.ContentBack; } }
        public static Color FieldBack { get { return T.FieldBack; } }
        public static Color FieldBorder { get { return T.FieldBorder; } }
        public static Color FieldFocus { get { return T.FieldFocus; } }
        public static Color Ink { get { return T.Ink; } }
        public static Color HeaderInk { get { return T.HeaderInk; } }
        public static Color Muted { get { return T.Muted; } }
        public static Color Subtle { get { return T.Subtle; } }
        public static Color DisabledText { get { return T.DisabledText; } }
        public static Color Link { get { return T.Link; } }
        public static Color LinkHover { get { return T.LinkHover; } }
        public static Color Error { get { return T.Error; } }
        public static Color Line { get { return T.Line; } }
        public static Color LineSoft { get { return T.LineSoft; } }
        public static Color StrongLine { get { return T.StrongLine; } }
        public static Color HoverTop { get { return T.HoverTop; } }
        public static Color HoverBottom { get { return T.HoverBottom; } }
        public static Color HoverBorder { get { return T.HoverBorder; } }
        public static Color HoverFill { get { return T.HoverFill; } }
        public static Color PressedTop { get { return T.PressedTop; } }
        public static Color PressedBottom { get { return T.PressedBottom; } }
        public static Color PressedBorder { get { return T.PressedBorder; } }
        public static Color SelectionTop { get { return T.SelectionTop; } }
        public static Color SelectionMid { get { return T.SelectionMid; } }
        public static Color SelectionBottom { get { return T.SelectionBottom; } }
        public static Color SelectionBorder { get { return T.SelectionBorder; } }
        public static Color GlassTop { get { return T.GlassTop; } }
        public static Color GlassMid { get { return T.GlassMid; } }
        public static Color GlassBottom { get { return T.GlassBottom; } }
        public static Color FrameBorder { get { return T.FrameBorder; } }
        public static Color TitleText { get { return T.TitleText; } }
        public static Color TitleGlow { get { return T.TitleGlow; } }
        public static Color NavTop { get { return T.NavTop; } }
        public static Color NavMid { get { return T.NavMid; } }
        public static Color NavBottom { get { return T.NavBottom; } }
        public static Color CommandTop { get { return T.CommandTop; } }
        public static Color CommandMid { get { return T.CommandMid; } }
        public static Color CommandBottom { get { return T.CommandBottom; } }
        public static Color NavPaneTop { get { return T.NavPaneTop; } }
        public static Color NavPaneBottom { get { return T.NavPaneBottom; } }
        public static Color InputTop { get { return T.InputTop; } }
        public static Color InputMid { get { return T.InputMid; } }
        public static Color InputBottom { get { return T.InputBottom; } }
        public static Color StatusTop { get { return T.StatusTop; } }
        public static Color StatusMid { get { return T.StatusMid; } }
        public static Color StatusBottom { get { return T.StatusBottom; } }
        public static Color ButtonTop { get { return T.ButtonTop; } }
        public static Color ButtonMid { get { return T.ButtonMid; } }
        public static Color ButtonBottom { get { return T.ButtonBottom; } }
        public static Color ButtonBorder { get { return T.ButtonBorder; } }
        public static Color ButtonText { get { return T.ButtonText; } }
        public static Color ButtonHoverTop { get { return T.ButtonHoverTop; } }
        public static Color ButtonHoverMid { get { return T.ButtonHoverMid; } }
        public static Color ButtonHoverBottom { get { return T.ButtonHoverBottom; } }
        public static Color ButtonHoverBorder { get { return T.ButtonHoverBorder; } }
        public static Color ButtonPressedTop { get { return T.ButtonPressedTop; } }
        public static Color ButtonPressedMid { get { return T.ButtonPressedMid; } }
        public static Color ButtonPressedBottom { get { return T.ButtonPressedBottom; } }
        public static Color ButtonPressedBorder { get { return T.ButtonPressedBorder; } }
        public static Color ButtonDisabledTop { get { return T.ButtonDisabledTop; } }
        public static Color ButtonDisabledMid { get { return T.ButtonDisabledMid; } }
        public static Color ButtonDisabledBottom { get { return T.ButtonDisabledBottom; } }
        public static Color ButtonDisabledBorder { get { return T.ButtonDisabledBorder; } }
        public static Color ButtonDisabledText { get { return T.ButtonDisabledText; } }
        public static Color PrimaryTop { get { return T.PrimaryTop; } }
        public static Color PrimaryMid { get { return T.PrimaryMid; } }
        public static Color PrimaryBottom { get { return T.PrimaryBottom; } }
        public static Color PrimaryBorder { get { return T.PrimaryBorder; } }
        public static Color PrimaryText { get { return T.PrimaryText; } }
        public static Color PrimaryHoverTop { get { return T.PrimaryHoverTop; } }
        public static Color PrimaryHoverMid { get { return T.PrimaryHoverMid; } }
        public static Color PrimaryHoverBottom { get { return T.PrimaryHoverBottom; } }
        public static Color PrimaryHoverBorder { get { return T.PrimaryHoverBorder; } }
        public static Color PrimaryPressedTop { get { return T.PrimaryPressedTop; } }
        public static Color PrimaryPressedMid { get { return T.PrimaryPressedMid; } }
        public static Color PrimaryPressedBottom { get { return T.PrimaryPressedBottom; } }
        public static Color PrimaryPressedBorder { get { return T.PrimaryPressedBorder; } }
        public static Color OrbTop { get { return T.OrbTop; } }
        public static Color OrbMid { get { return T.OrbMid; } }
        public static Color OrbBottom { get { return T.OrbBottom; } }
        public static Color OrbBorder { get { return T.OrbBorder; } }
        public static Color OrbGlyphShadow { get { return T.OrbGlyphShadow; } }
        public static Color CodeBack { get { return T.CodeBack; } }
        public static Color ChatBack { get { return T.ChatBack; } }
        public static Color ChatText { get { return T.ChatText; } }
        public static Color ChatMuted { get { return T.ChatMuted; } }
        public static Color ChatError { get { return T.ChatError; } }
        public static Color UserColor { get { return T.UserColor; } }
        public static Color AssistantColor { get { return T.AssistantColor; } }
        public static Color Placeholder { get { return T.Placeholder; } }
        public static Color ScrollTrack { get { return T.ScrollTrack; } }
        public static Color ScrollThumbTop { get { return T.ScrollThumbTop; } }
        public static Color ScrollThumbMid { get { return T.ScrollThumbMid; } }
        public static Color ScrollThumbBottom { get { return T.ScrollThumbBottom; } }
        public static Color ScrollThumbBorder { get { return T.ScrollThumbBorder; } }
        public static Color ScrollGlyph { get { return T.ScrollGlyph; } }
        public static Color MenuBack { get { return T.MenuBack; } }
        public static Color MenuBorder { get { return T.MenuBorder; } }
        public static Color MenuImageMargin { get { return T.MenuImageMargin; } }
        public static Color MenuSelectedTop { get { return T.MenuSelectedTop; } }
        public static Color MenuSelectedBottom { get { return T.MenuSelectedBottom; } }
        public static Color MenuSelectedBorder { get { return T.MenuSelectedBorder; } }
        public static Color MenuText { get { return T.MenuText; } }
        public static Color MenuDisabledText { get { return T.MenuDisabledText; } }
        public static Color MenuSeparator { get { return T.MenuSeparator; } }
        public static Color MenuSeparatorLight { get { return T.MenuSeparatorLight; } }
        public static Color StatusLine { get { return T.StatusLine; } }
        public static Color StatusText { get { return T.StatusText; } }
        public static Color StatusMuted { get { return T.StatusMuted; } }
        public static Color StatusAccent { get { return T.StatusAccent; } }
    }
}
