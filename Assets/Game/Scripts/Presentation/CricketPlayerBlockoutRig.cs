using System.Collections.Generic;
using UnityEngine;

namespace IPLLegends.Presentation
{
    public enum CricketPlayerRole { Batter, Bowler, Fielder }

    /// <summary>
    /// Creates a lightweight visual player mannequin for spawn/layout testing.
    /// Replace this blockout with a licensed or original skinned character before release.
    /// </summary>
    [ExecuteAlways]
    public sealed class CricketPlayerBlockoutRig : MonoBehaviour
    {
        [SerializeField] private Color kitColor = new Color(0.12f, 0.28f, 0.62f);
        [SerializeField] private Color skinColor = new Color(0.62f, 0.43f, 0.31f);
        [SerializeField] private Color trimColor = new Color(0.94f, 0.82f, 0.30f);
        [SerializeField, Min(0.01f)] private float scale = 1f;
        [SerializeField] private CricketPlayerRole role = CricketPlayerRole.Fielder;
        [SerializeField] private string franchiseId = "CSK";
        [SerializeField] private bool buildOnStart;
        private const string RootName = "__PlayerBlockoutVisual";
        public string FranchiseId => franchiseId;
        public CricketPlayerRole Role => role;
        private readonly List<Material> generatedMaterials = new List<Material>();

        private void OnDestroy()
        {
            ClearRig();
        }

        private void Start()
        {
            if (UnityEngine.Application.isPlaying && buildOnStart && transform.Find(RootName) == null)
                BuildRig();
        }

        public void ConfigureAppearance(string teamId, CricketPlayerRole playerRole)
        {
            franchiseId = string.IsNullOrWhiteSpace(teamId) ? "CSK" : teamId.Trim().ToUpperInvariant();
            role = playerRole;
            FranchiseKitStyleCatalog.KitPalette palette = FranchiseKitStyleCatalog.Get(franchiseId);
            kitColor = palette.Primary;
            trimColor = palette.Trim;
            BuildRig();
        }

        private static Color TeamKitColor(string team)
        {
            switch (team)
            {
                case "CSK": return new Color(0.93f, 0.72f, 0.20f);
                case "DC": return new Color(0.15f, 0.35f, 0.78f);
                case "GT": return new Color(0.20f, 0.25f, 0.38f);
                case "KKR": return new Color(0.35f, 0.27f, 0.62f);
                case "LSG": return new Color(0.16f, 0.55f, 0.67f);
                case "MI": return new Color(0.12f, 0.32f, 0.75f);
                case "PBKS": return new Color(0.78f, 0.16f, 0.20f);
                case "RR": return new Color(0.83f, 0.48f, 0.68f);
                case "RCB": return new Color(0.72f, 0.12f, 0.16f);
                case "SRH": return new Color(0.92f, 0.34f, 0.12f);
                default: return new Color(0.18f, 0.30f, 0.58f);
            }
        }

        [ContextMenu("Build Player Blockout Rig")]
        public void BuildRig()
        {
            ClearRig();
            var root = new GameObject(RootName);
            root.transform.SetParent(transform, false);
            root.transform.localScale = Vector3.one * scale;

            Material kit = MakeMaterial("Player Kit Blockout", kitColor);
            Material skin = MakeMaterial("Player Skin Blockout", skinColor);
            Material pads = MakeMaterial("Batting Pads Blockout", new Color(0.88f, 0.87f, 0.79f));
            Material shoes = MakeMaterial("Player Shoes Blockout", new Color(0.08f, 0.09f, 0.11f));
            Material trim = MakeMaterial("Player Kit Trim", trimColor);
            Material helmet = MakeMaterial("Player Helmet", Color.Lerp(kitColor, Color.black, 0.18f));
            Material glove = MakeMaterial("Player Gloves", new Color(0.92f, 0.90f, 0.82f));

            CreateCapsule("Torso", root.transform, new Vector3(0f, 1.18f, 0f), new Vector3(0.43f, 0.66f, 0.27f), kit);
            CreateSphere("Head", root.transform, new Vector3(0f, 1.88f, 0f), new Vector3(0.22f, 0.25f, 0.22f), skin);
            CreateBox("Jersey_Chest_Trim", root.transform, new Vector3(0f, 1.36f, 0.246f), new Vector3(0.44f, 0.055f, 0.018f), trim);
            CreateBox("Jersey_Waist_Trim", root.transform, new Vector3(0f, 0.91f, 0.19f), new Vector3(0.34f, 0.045f, 0.02f), trim);
            CreateCapsule("Neck", root.transform, new Vector3(0f, 1.68f, 0f), new Vector3(0.11f, 0.13f, 0.11f), skin);

            CreateLimb("Left Upper Arm", root.transform, new Vector3(-0.23f, 1.43f, 0f), new Vector3(-0.42f, 1.12f, 0.02f), 0.105f, kit);
            CreateLimb("Left Forearm", root.transform, new Vector3(-0.42f, 1.12f, 0.02f), new Vector3(-0.36f, 0.88f, 0.12f), 0.085f, skin);
            CreateLimb("Right Upper Arm", root.transform, new Vector3(0.23f, 1.43f, 0f), new Vector3(0.42f, 1.12f, 0.02f), 0.105f, kit);
            CreateLimb("Right Forearm", root.transform, new Vector3(0.42f, 1.12f, 0.02f), new Vector3(0.36f, 0.88f, 0.12f), 0.085f, skin);
            CreateSphere("Left Glove", root.transform, new Vector3(-0.36f, 0.86f, 0.13f), new Vector3(0.14f, 0.12f, 0.13f), glove);
            CreateSphere("Right Glove", root.transform, new Vector3(0.36f, 0.86f, 0.13f), new Vector3(0.14f, 0.12f, 0.13f), glove);

            CreateLimb("Left Thigh", root.transform, new Vector3(-0.12f, 0.88f, 0f), new Vector3(-0.16f, 0.47f, 0f), 0.14f, kit);
            CreateLimb("Left Shin Pad", root.transform, new Vector3(-0.16f, 0.47f, 0f), new Vector3(-0.16f, 0.12f, 0.04f), 0.105f, pads);
            CreateLimb("Right Thigh", root.transform, new Vector3(0.12f, 0.88f, 0f), new Vector3(0.16f, 0.47f, 0f), 0.14f, kit);
            CreateLimb("Right Shin Pad", root.transform, new Vector3(0.16f, 0.47f, 0f), new Vector3(0.16f, 0.12f, 0.04f), 0.105f, pads);
            CreateBox("Left Shoe", root.transform, new Vector3(-0.16f, 0.055f, 0.11f), new Vector3(0.2f, 0.11f, 0.34f), shoes);
            CreateBox("Right Shoe", root.transform, new Vector3(0.16f, 0.055f, 0.11f), new Vector3(0.2f, 0.11f, 0.34f), shoes);

            if (role == CricketPlayerRole.Batter)
            {
                CreateSphere("Batting_Helmet", root.transform, new Vector3(0f, 2.055f, -0.005f),
                    new Vector3(0.255f, 0.16f, 0.25f), helmet);
                CreateBox("Helmet_Grill_Crossbar", root.transform, new Vector3(0f, 1.91f, 0.19f),
                    new Vector3(0.30f, 0.025f, 0.025f), shoes);
                CreateBox("Helmet_Grill_Left", root.transform, new Vector3(-0.105f, 1.99f, 0.19f),
                    new Vector3(0.018f, 0.15f, 0.025f), shoes);
                CreateBox("Helmet_Grill_Right", root.transform, new Vector3(0.105f, 1.99f, 0.19f),
                    new Vector3(0.018f, 0.15f, 0.025f), shoes);
                CreateBox("Cricket_Bat_Blade", root.transform, new Vector3(0.53f, 0.68f, 0.18f),
                    new Vector3(0.13f, 0.72f, 0.045f), pads);
                CreateCapsule("Cricket_Bat_Handle", root.transform, new Vector3(0.53f, 1.12f, 0.18f),
                    new Vector3(0.035f, 0.18f, 0.035f), shoes);
            }
            else
            {
                CreateSphere("Player_Cap", root.transform, new Vector3(0f, 2.04f, 0f),
                    new Vector3(0.245f, 0.09f, 0.24f), helmet);
                CreateBox("Cap_Brim", root.transform, new Vector3(0f, 2.00f, 0.16f),
                    new Vector3(0.30f, 0.025f, 0.18f), trim);
            }

            CreateAnchor("Spine", root.transform, new Vector3(0f, 1.25f, 0f));
            CreateAnchor("Left Hand", root.transform, new Vector3(-0.36f, 0.88f, 0.12f));
            CreateAnchor("Right Hand", root.transform, new Vector3(0.36f, 0.88f, 0.12f));
            CreateAnchor("Head Look", root.transform, new Vector3(0f, 1.98f, 0f));
            BCRGroupSponsorBranding.CreateJerseySponsor(root.transform);
            BCRGroupSponsorBranding.CreateOwnerSponsorPatch(root.transform, franchiseId);

            // Attach the presentation controller to every generated player and bind the
            // new visual root so later rebuilds cannot leave animation targeting stale objects.
            CricketPlayerMotionController motion = GetComponent<CricketPlayerMotionController>();
            if (motion == null) motion = gameObject.AddComponent<CricketPlayerMotionController>();
            motion.BindVisualRoot(root.transform);

            // M130 adds joint pivots to the same visual root. Rebinding after every
            // rebuild prevents stale references and keeps sponsor/jersey children intact.
            CricketPlayerArticulatedMotionController articulated =
                GetComponent<CricketPlayerArticulatedMotionController>();
            if (articulated == null)
                articulated = gameObject.AddComponent<CricketPlayerArticulatedMotionController>();
            articulated.BindVisualRoot(root.transform);
        }

        [ContextMenu("Clear Player Blockout Rig")]
        public void ClearRig()
        {
            Transform old = transform.Find(RootName);
            if (old != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
            for (int i = 0; i < generatedMaterials.Count; i++)
            {
                if (generatedMaterials[i] == null) continue;
                if (UnityEngine.Application.isPlaying) Destroy(generatedMaterials[i]);
                else DestroyImmediate(generatedMaterials[i]);
            }
            generatedMaterials.Clear();
        }

        private static void CreateLimb(string label, Transform parent, Vector3 start, Vector3 end, float radius, Material material)
        {
            Vector3 delta = end - start;
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = label;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (start + end) * 0.5f;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            go.transform.localScale = new Vector3(radius * 2f, delta.magnitude * 0.5f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = material;
            RemoveCollider(go);
        }

        private static void CreateCapsule(string label, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = label; go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material; RemoveCollider(go);
        }

        private static void CreateSphere(string label, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = label; go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material; RemoveCollider(go);
        }

        private static void CreateBox(string label, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = label; go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material; RemoveCollider(go);
        }

        private static void CreateAnchor(string label, Transform parent, Vector3 position)
        {
            var anchor = new GameObject(label);
            anchor.transform.SetParent(parent, false);
            anchor.transform.localPosition = position;
        }

        private Material MakeMaterial(string label, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new System.InvalidOperationException("No supported shader is available for player visuals.");
            var material = new Material(shader) { name = label, color = color };
            generatedMaterials.Add(material);
            return material;
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(collider);
            else DestroyImmediate(collider);
        }
    }
}
