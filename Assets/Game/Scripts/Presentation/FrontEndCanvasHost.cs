using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>Serialized reusable Canvas host for the four offline front-end screens.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class FrontEndCanvasHost : MonoBehaviour
    {
        public static GameObject Create(string instanceName, int sortingOrder, bool addMatchSetupBackHandler = false)
        {
            GameObject prefab = Resources.Load<GameObject>("FrontEndCanvasHost");
            FrontEndCanvasHost sceneHost = Object.FindObjectOfType<FrontEndCanvasHost>();
            GameObject root = sceneHost != null ? sceneHost.gameObject :
                (prefab != null ? Object.Instantiate(prefab) : new GameObject(instanceName, typeof(RectTransform)));
            root.name = instanceName;
            EnsureCanvasComponents(root);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            if (addMatchSetupBackHandler && root.GetComponent<FrontEndMatchSetupBackHandler>() == null)
                root.AddComponent<FrontEndMatchSetupBackHandler>();
            return root;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            FrontEndEventSystemHost sceneHost = Object.FindObjectOfType<FrontEndEventSystemHost>();
            if (sceneHost != null) { sceneHost.EnsureComponents(); return; }
            GameObject prefab = Resources.Load<GameObject>("FrontEndEventSystemHost");
            if (prefab != null) { Object.Instantiate(prefab).name = "IPL LEGENDS UI Event System"; return; }
            new GameObject("IPL LEGENDS UI Event System", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private void Awake() { EnsureCanvasComponents(gameObject); }

        private static void EnsureCanvasComponents(GameObject root)
        {
            if (root.GetComponent<RectTransform>() == null) root.AddComponent<RectTransform>();
            if (root.GetComponent<Canvas>() == null) root.AddComponent<Canvas>();
            if (root.GetComponent<CanvasScaler>() == null) root.AddComponent<CanvasScaler>();
            if (root.GetComponent<GraphicRaycaster>() == null) root.AddComponent<GraphicRaycaster>();
        }
    }
}
