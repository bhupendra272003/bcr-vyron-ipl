using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Android Back/Escape route for the native Match Setup screen.</summary>
    public sealed class FrontEndMatchSetupBackHandler : MonoBehaviour
    {
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                SceneNavigator.Load(FrontEndSceneCatalog.TeamSelection);
        }
    }
}
