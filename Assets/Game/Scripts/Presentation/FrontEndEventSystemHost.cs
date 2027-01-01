using UnityEngine;
using UnityEngine.EventSystems;

namespace IPLLegends.Presentation
{
    /// <summary>Serialized host that ensures a single uGUI EventSystem and pointer module.</summary>
    public sealed class FrontEndEventSystemHost : MonoBehaviour
    {
        private void Awake()
        {
            if (GetComponent<EventSystem>() == null) gameObject.AddComponent<EventSystem>();
            if (GetComponent<StandaloneInputModule>() == null) gameObject.AddComponent<StandaloneInputModule>();
        }
    }
}
