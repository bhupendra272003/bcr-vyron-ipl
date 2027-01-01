using UnityEngine;
using UnityEngine.SceneManagement;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Persistent BCR Group brand layer for startup, scene transitions, front-end
    /// navigation and credits. Place the official artwork at
    /// Assets/Resources/BCRGroupLogo.png (or .jpg) so Resources.Load can find it.
    /// </summary>
    public sealed class BCRBrandingOverlay : MonoBehaviour
    {
        private const string LogoResourceName = "BCRGroupLogo";
        private static BCRBrandingOverlay instance;
        private static bool creditsVisible;
        private Texture2D logo;
        private float startupUntil;
        private float transitionUntil;
        private bool startupShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (instance != null) return;
            var root = new GameObject("BCR Group Branding");
            instance = root.AddComponent<BCRBrandingOverlay>();
            DontDestroyOnLoad(root);
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            logo = Resources.Load<Texture2D>(LogoResourceName);
            SceneManager.sceneLoaded += HandleSceneLoaded;
            startupUntil = Time.realtimeSinceStartup + 2.8f;
            startupShown = true;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (instance == this) instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            transitionUntil = Time.realtimeSinceStartup + 0.65f;
        }

        public static void ToggleCredits() { creditsVisible = !creditsVisible; }
        public static void CloseCredits() { creditsVisible = false; }

        private void OnGUI()
        {
            float scale = Mathf.Clamp(Screen.width / 900f, 0.72f, 1.2f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            if (startupShown && Time.realtimeSinceStartup < startupUntil)
            {
                DrawBackdrop(width, height);
                DrawLogo(new Rect(width * 0.22f, height * 0.13f, width * 0.56f, height * 0.57f));
                CenterLabel("BCR STUDIOS PRESENTS", height * 0.76f, 22, new Color(0.95f, 0.78f, 0.36f));
                CenterLabel("IPL LEGENDS", height * 0.82f, 42, Color.white);
                CenterLabel("A BCR GROUP EXPERIENCE  •  SINCE 2026", height * 0.91f, 15, new Color(0.82f, 0.72f, 0.52f));
                return;
            }
            startupShown = false;

            if (Time.realtimeSinceStartup < transitionUntil)
            {
                DrawBackdrop(width, height);
                DrawLogo(new Rect(width * 0.36f, height * 0.28f, width * 0.28f, height * 0.29f));
                CenterLabel("LOADING", height * 0.66f, 22, Color.white);
                return;
            }

            if (logo != null)
                GUI.DrawTexture(new Rect(18, 14, 118, 78), logo, ScaleMode.ScaleToFit, true);
            GUIStyle brand = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            brand.normal.textColor = new Color(0.93f, 0.72f, 0.30f);
            GUI.Label(new Rect(142, 26, 220, 24), "BCR GROUP", brand);
            GUIStyle sub = new GUIStyle(brand) { fontSize = 9, fontStyle = FontStyle.Normal };
            sub.normal.textColor = new Color(0.82f, 0.78f, 0.68f);
            GUI.Label(new Rect(142, 49, 240, 20), "BCR STUDIOS  •  IPL LEGENDS", sub);

            if (GUI.Button(new Rect(width - 112, 18, 94, 32), creditsVisible ? "CLOSE" : "CREDITS"))
                creditsVisible = !creditsVisible;

            if (creditsVisible) DrawCredits(width, height);
        }

        private void DrawCredits(float width, float height)
        {
            DrawBackdrop(width, height);
            GUI.Box(new Rect(width * 0.12f, height * 0.10f, width * 0.76f, height * 0.80f), GUIContent.none);
            DrawLogo(new Rect(width * 0.36f, height * 0.15f, width * 0.28f, height * 0.31f));
            CenterLabel("BCR GROUP  •  SINCE 2026", height * 0.49f, 24, new Color(0.96f, 0.77f, 0.34f));
            CenterLabel("BCR STUDIOS PRESENTS", height * 0.57f, 17, Color.white);
            CenterLabel("IPL LEGENDS", height * 0.63f, 34, Color.white);
            CenterLabel("Created by Bhupendra Singh Deora", height * 0.73f, 18, Color.white);
            CenterLabel("With respect and gratitude to Chandan Singh Deora & Rekha Kunwar", height * 0.79f, 13, new Color(0.85f, 0.80f, 0.69f));
            if (GUI.Button(new Rect(width * 0.42f, height * 0.84f, width * 0.16f, 38), "BACK"))
                creditsVisible = false;
        }

        private void DrawBackdrop(float width, float height)
        {
            GUI.color = new Color(0.018f, 0.025f, 0.045f, 0.98f);
            GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawLogo(Rect rect)
        {
            if (logo != null) GUI.DrawTexture(rect, logo, ScaleMode.ScaleToFit, true);
            else
            {
                CenterLabel("BCR GROUP", rect.y + rect.height * 0.35f, 38, new Color(0.96f, 0.77f, 0.34f));
                CenterLabel("OFFICIAL CREST", rect.y + rect.height * 0.55f, 12, Color.white);
            }
        }

        private static void CenterLabel(string value, float y, int size, Color color)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = color;
            GUI.Label(new Rect(0, y, Screen.width / Mathf.Clamp(Screen.width / 900f, 0.72f, 1.2f), size + 16), value, style);
        }
    }
}