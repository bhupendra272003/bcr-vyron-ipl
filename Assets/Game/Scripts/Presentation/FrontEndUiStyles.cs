using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Shared premium dark-navy and BCR-gold IMGUI styles for the mobile front end.</summary>
    public static class FrontEndUiStyles
    {
        public static GUIStyle title, subtitle, sectionTitle, primaryButton, secondaryButton, notice, pill, fieldLabel, muted;
        private static Texture2D gold, soft, dim, card;

        public static void Build()
        {
            if (title != null) return;
            gold = Texture(ColorFor(0.72f, 0.55f, 0.22f));
            soft = Texture(ColorFor(0.15f, 0.20f, 0.27f));
            dim = Texture(ColorFor(0.09f, 0.12f, 0.17f));
            card = Texture(ColorFor(0.055f, 0.075f, 0.11f));
            title = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            title.normal.textColor = new Color(0.96f, 0.91f, 0.79f);
            subtitle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            subtitle.normal.textColor = new Color(0.77f, 0.81f, 0.87f);
            sectionTitle = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, wordWrap = true };
            sectionTitle.normal.textColor = new Color(0.91f, 0.75f, 0.43f);
            primaryButton = ButtonStyle(gold, new Color(0.82f, 0.66f, 0.32f));
            secondaryButton = ButtonStyle(soft, new Color(0.21f, 0.28f, 0.36f));
            notice = new GUIStyle(GUI.skin.box) { fontSize = 15, wordWrap = true, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(14,14,10,10) };
            notice.normal.textColor = new Color(0.95f, 0.86f, 0.66f);
            pill = new GUIStyle(GUI.skin.box) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(12,12,8,8) };
            pill.normal.background = card;
            pill.normal.textColor = new Color(0.88f, 0.78f, 0.55f);
            fieldLabel = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            fieldLabel.normal.textColor = new Color(0.80f, 0.84f, 0.90f);
            muted = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            muted.normal.textColor = new Color(0.62f, 0.68f, 0.76f);
        }

        private static GUIStyle ButtonStyle(Texture2D normal, Color hoverColor)
        {
            var style = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = true, padding = new RectOffset(10,10,10,10), fixedHeight = 50f };
            style.normal.background = normal;
            style.hover.background = Texture(hoverColor);
            style.active.background = normal;
            style.normal.textColor = Color.white;
            style.hover.textColor = Color.white;
            return style;
        }

        private static Color ColorFor(float r, float g, float b) { return new Color(r,g,b,1f); }
        private static Texture2D Texture(Color color)
        {
            var texture = new Texture2D(1,1,TextureFormat.RGBA32,false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.SetPixel(0,0,color);
            texture.Apply();
            return texture;
        }
    }
}