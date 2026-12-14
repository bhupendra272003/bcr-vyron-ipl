using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Premium BCR black, midnight navy and restrained gold mobile UI styles.</summary>
    public static class FrontEndUiStyles
    {
        public static GUIStyle title, subtitle, sectionTitle, primaryButton, secondaryButton, notice, pill, fieldLabel, muted;
        private static Texture2D gold, goldHover, soft, softHover, card, field;

        public static void Build()
        {
            if (title != null) return;
            gold = Texture(new Color(0.66f, 0.48f, 0.17f, 1f));
            goldHover = Texture(new Color(0.78f, 0.60f, 0.27f, 1f));
            soft = Texture(new Color(0.105f, 0.145f, 0.205f, 1f));
            softHover = Texture(new Color(0.16f, 0.21f, 0.28f, 1f));
            card = Texture(new Color(0.045f, 0.065f, 0.095f, 1f));
            field = Texture(new Color(0.075f, 0.095f, 0.13f, 1f));

            title = new GUIStyle(GUI.skin.label)
            {
                fontSize = 23, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft, wordWrap = true,
                padding = new RectOffset(2, 2, 4, 4)
            };
            title.normal.textColor = new Color(0.97f, 0.93f, 0.84f);

            subtitle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13, alignment = TextAnchor.MiddleLeft,
                wordWrap = true, padding = new RectOffset(2, 2, 2, 2)
            };
            subtitle.normal.textColor = new Color(0.72f, 0.77f, 0.84f);

            sectionTitle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 19, fontStyle = FontStyle.Bold,
                wordWrap = true, padding = new RectOffset(2, 2, 5, 5)
            };
            sectionTitle.normal.textColor = new Color(0.91f, 0.73f, 0.39f);

            primaryButton = ButtonStyle(gold, goldHover, 16);
            secondaryButton = ButtonStyle(soft, softHover, 15);

            notice = new GUIStyle(GUI.skin.box)
            {
                fontSize = 14, wordWrap = true,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(14, 14, 12, 12),
                margin = new RectOffset(4, 4, 6, 6)
            };
            notice.normal.background = card;
            notice.normal.textColor = new Color(0.96f, 0.86f, 0.65f);

            pill = new GUIStyle(GUI.skin.box)
            {
                fontSize = 14, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(12, 12, 9, 9)
            };
            pill.normal.background = field;
            pill.normal.textColor = new Color(0.91f, 0.80f, 0.58f);

            fieldLabel = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            fieldLabel.normal.textColor = new Color(0.83f, 0.86f, 0.91f);

            muted = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13, wordWrap = true,
                padding = new RectOffset(2, 2, 2, 4)
            };
            muted.normal.textColor = new Color(0.66f, 0.72f, 0.80f);
        }

        private static GUIStyle ButtonStyle(Texture2D normal, Texture2D hover, int fontSize)
        {
            var style = new GUIStyle(GUI.skin.button)
            {
                fontSize = fontSize, fontStyle = FontStyle.Bold,
                wordWrap = true, alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(12, 12, 12, 12),
                margin = new RectOffset(4, 4, 5, 5),
                fixedHeight = 52f
            };
            style.normal.background = normal;
            style.hover.background = hover;
            style.active.background = normal;
            style.normal.textColor = Color.white;
            style.hover.textColor = Color.white;
            style.active.textColor = Color.white;
            return style;
        }

        private static Texture2D Texture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}