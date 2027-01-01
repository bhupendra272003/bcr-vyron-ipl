using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IPLLegends.Presentation.Tests
{
    public sealed class FrontEndCanvasHostPrefabContractTests
    {
        [Test]
        public void CanvasHostPrefabProvidesTheRequiredBootstrapComponent()
        {
            GameObject prefab = Resources.Load<GameObject>("FrontEndCanvasHost");
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<RectTransform>());
            Assert.IsNotNull(prefab.GetComponent<FrontEndCanvasHost>());

            GameObject instance = Object.Instantiate(prefab);
            try
            {
                Assert.IsNotNull(instance.GetComponent<Canvas>());
                Assert.IsNotNull(instance.GetComponent<CanvasScaler>());
                Assert.IsNotNull(instance.GetComponent<GraphicRaycaster>());
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void EventSystemPrefabProvidesTheRequiredBootstrapComponent()
        {
            GameObject prefab = Resources.Load<GameObject>("FrontEndEventSystemHost");
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<FrontEndEventSystemHost>());

            GameObject instance = Object.Instantiate(prefab);
            try
            {
                Assert.IsNotNull(instance.GetComponent<EventSystem>());
                Assert.IsNotNull(instance.GetComponent<StandaloneInputModule>());
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }
}
