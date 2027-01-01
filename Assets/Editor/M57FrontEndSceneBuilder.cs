#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using IPLLegends.Presentation;

namespace IPLLegends.EditorTools
{
    /// <summary>
    /// Deterministically rebuilds the four lightweight front-end scene shells.
    /// Gameplay and save data remain owned by the existing runtime services.
    /// </summary>
    public static class M57FrontEndSceneBuilder
    {
        private const string Folder = "Assets/Scenes";

        [MenuItem("IPLLegends/M57/Rebuild Front-End Scene Shells")]
        public static void RebuildAll()
        {
            if (!EditorUtility.DisplayDialog("Rebuild IPL LEGENDS Front-End Scenes",
                "This replaces the four front-end scene shells. The match blockout and player/career save data are not changed.",
                "Rebuild", "Cancel")) return;

            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            foreach (string sceneName in FrontEndSceneCatalog.FrontEndScenes)
                BuildScene(sceneName);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Front-End Scene Shells",
                "Four front-end scenes were rebuilt. Open each scene and run the project to verify runtime UI and navigation.",
                "OK");
        }

        private static void BuildScene(string sceneName)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = sceneName;

            GameObject cameraObject = new GameObject("FrontEnd Camera", typeof(Camera), typeof(AudioListener));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.045f, 0.075f, 1f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 250f;
            cameraObject.transform.position = new Vector3(0f, 13f, -22f);
            cameraObject.transform.rotation = Quaternion.Euler(24f, 0f, 0f);

            GameObject lightObject = new GameObject("FrontEnd Key Light", typeof(Light));
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject environment = new GameObject("FrontEnd Environment");
            CreateBlock("StadiumGround_Blockout", environment.transform,
                new Vector3(0f, -0.35f, 0f), new Vector3(90f, 0.7f, 90f),
                new Color(0.08f, 0.18f, 0.12f, 1f));
            CreateBlock("PitchSurface_Blockout", environment.transform,
                new Vector3(0f, 0.015f, 0f), new Vector3(3.05f, 0.03f, 20.12f),
                new Color(0.48f, 0.34f, 0.20f, 1f));

            GameObject systems = new GameObject("FrontEnd Systems");
            systems.AddComponent<FrontEndSceneController>();

            string path = Folder + "/" + sceneName + ".unity";
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new IOException("Could not save generated scene: " + path);
        }

        private static void CreateBlock(string objectName, Transform parent,
            Vector3 position, Vector3 scale, Color color)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = objectName;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            Renderer renderer = block.GetComponent<Renderer>();
            renderer.sharedMaterial = new Material(Shader.Find("Standard"));
            renderer.sharedMaterial.color = color;
        }

        [MenuItem("IPLLegends/M57/Validate Front-End Scene Assets")]
        public static void ValidateAssets()
        {
            int valid = 0;
            foreach (string sceneName in FrontEndSceneCatalog.FrontEndScenes)
            {
                string path = Folder + "/" + sceneName + ".unity";
                SceneAsset asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                if (asset == null)
                    Debug.LogError("Missing front-end scene asset: " + path);
                else
                {
                    valid++;
                    Debug.Log("Front-end scene asset exists: " + path);
                }
            }
            Debug.Log("M57 scene asset check: " + valid + "/" +
                FrontEndSceneCatalog.FrontEndScenes.Count + " scene assets found.");
        }
    }
}
#endif
