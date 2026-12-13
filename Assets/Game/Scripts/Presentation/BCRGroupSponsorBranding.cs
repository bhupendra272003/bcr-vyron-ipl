using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Shared, offline BCR GROUP sponsor identity for player kits and venue boards.</summary>
    public static class BCRGroupSponsorBranding
    {
        private const string LogoResourcePath = "BCRGroupLogo";
        private static Material logoMaterial;
        private static Material boardMaterial;
        private static Material jerseyPatchMaterial;

        public static bool HasLogoAsset => Resources.Load<Texture2D>(LogoResourcePath) != null;

        public static GameObject CreateJerseySponsor(Transform parent)
        {
            if (parent == null) return null;
            GameObject sponsor = new GameObject("BCR_GROUP_Jersey_Sponsor");
            sponsor.transform.SetParent(parent, false);

            GameObject patch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            patch.name = "BCR_GROUP_Sponsor_Patch";
            patch.transform.SetParent(sponsor.transform, false);
            patch.transform.localPosition = new Vector3(0f, 1.34f, 0.255f);
            patch.transform.localScale = new Vector3(0.275f, 0.195f, 0.012f);
            RemoveCollider(patch);
            patch.GetComponent<Renderer>().sharedMaterial = GetJerseyPatchMaterial();

            GameObject logo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            logo.name = "BCR_GROUP_Logo";
            logo.transform.SetParent(sponsor.transform, false);
            logo.transform.localPosition = new Vector3(0f, 1.34f, 0.265f);
            logo.transform.localScale = new Vector3(0.235f, 0.155f, 1f);
            RemoveCollider(logo);
            logo.GetComponent<Renderer>().sharedMaterial = GetLogoMaterial();

            CreateLabel(sponsor.transform, "BCR GROUP", new Vector3(0f, 1.215f, 0.265f),
                0.045f, 36);
            return sponsor;
        }

        public static string GetOwnerBrandLabel(string franchiseCode)
        {
            switch ((franchiseCode ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "RR": return "C&R GROUP";
                case "MI": return "RELIANCE";
                case "CSK": return "INDIA CEMENTS";
                case "RCB": return "UNITED SPIRITS";
                case "SRH": return "SUN TV";
                case "DC": return "JSW - GMR";
                case "GT": return "CVC";
                case "AG": return "ADANI";
                case "PBKS": return "PREITY ZINTA";
                case "KKR": return "KNIGHT RIDERS";
                default: return string.Empty;
            }
        }

        public static GameObject CreateOwnerSponsorPatch(Transform parent, string franchiseCode)
        {
            if (parent == null) return null;
            string label = GetOwnerBrandLabel(franchiseCode);
            if (string.IsNullOrEmpty(label)) return null;
            GameObject patch = new GameObject("Franchise_Owner_Sponsor_" + franchiseCode);
            patch.transform.SetParent(parent, false);
            GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "Owner_Sponsor_Patch";
            plate.transform.SetParent(patch.transform, false);
            plate.transform.localPosition = new Vector3(-0.395f, 1.43f, 0.135f);
            plate.transform.localScale = new Vector3(0.19f, 0.12f, 0.014f);
            RemoveCollider(plate);
            plate.GetComponent<Renderer>().sharedMaterial = GetJerseyPatchMaterial();
            GameObject wordmark = new GameObject("Owner_Sponsor_Wordmark");
            wordmark.transform.SetParent(patch.transform, false);
            wordmark.transform.localPosition = new Vector3(-0.395f, 1.43f, 0.145f);
            TextMesh text = wordmark.AddComponent<TextMesh>();
            text.text = label;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.characterSize = 0.012f;
            text.fontSize = 22;
            text.color = new Color(0.08f, 0.08f, 0.08f);
            return patch;
        }

        public static int CreateStadiumSponsorBoards(Transform parent)
        {
            if (parent == null) return 0;
            Vector3[] positions =
            {
                new Vector3(0f, 1.35f, 25f),
                new Vector3(0f, 1.35f, -25f),
                new Vector3(30f, 1.35f, 0f),
                new Vector3(-30f, 1.35f, 0f)
            };
            float[] rotations = { 180f, 0f, -90f, 90f };

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.name = "BCR_GROUP_Stadium_Sponsor_Board_" + (i + 1);
                board.transform.SetParent(parent, false);
                board.transform.localPosition = positions[i];
                board.transform.localRotation = Quaternion.Euler(0f, rotations[i], 0f);
                board.transform.localScale = new Vector3(8.5f, 2.1f, 0.28f);
                board.GetComponent<Renderer>().sharedMaterial = GetBoardMaterial();
                RemoveCollider(board);

                GameObject logo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                logo.name = "BCR_GROUP_Sponsor_Logo";
                logo.transform.SetParent(board.transform, false);
                logo.transform.localPosition = new Vector3(0f, 0.12f, 0.151f);
                logo.transform.localScale = new Vector3(2.45f, 1.62f, 1f);
                logo.GetComponent<Renderer>().sharedMaterial = GetLogoMaterial();
                RemoveCollider(logo);

                CreateLabel(board.transform, "BCR GROUP  |  OFFICIAL SPONSOR",
                    new Vector3(0f, -0.78f, 0.16f), 0.13f, 48);
            }
            return positions.Length;
        }

        private static Material GetLogoMaterial()
        {
            if (logoMaterial != null) return logoMaterial;
            Texture2D logo = Resources.Load<Texture2D>(LogoResourcePath);
            if (logo == null)
                throw new MissingReferenceException("BCR GROUP logo asset is missing at Resources/BCRGroupLogo.png.");
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) throw new System.InvalidOperationException("No supported shader is available for BCR GROUP sponsor branding.");
            logoMaterial = new Material(shader) { name = "BCR_GROUP_Official_Logo_Material", mainTexture = logo };
            return logoMaterial;
        }

        private static Material GetJerseyPatchMaterial()
        {
            if (jerseyPatchMaterial != null) return jerseyPatchMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new System.InvalidOperationException("No supported shader is available for the BCR GROUP jersey patch.");
            jerseyPatchMaterial = new Material(shader)
            {
                name = "BCR_GROUP_Jersey_Patch_Material",
                color = new Color(0.93f, 0.76f, 0.34f)
            };
            return jerseyPatchMaterial;
        }

        private static Material GetBoardMaterial()
        {
            if (boardMaterial != null) return boardMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new System.InvalidOperationException("No supported shader is available for BCR GROUP sponsor boards.");
            boardMaterial = new Material(shader) { name = "BCR_GROUP_Sponsor_Board_Material", color = new Color(0.025f, 0.035f, 0.055f) };
            return boardMaterial;
        }

        private static void CreateLabel(Transform parent, string value, Vector3 position, float characterSize, int fontSize)
        {
            GameObject label = new GameObject("BCR_GROUP_Sponsor_Name");
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            TextMesh text = label.AddComponent<TextMesh>();
            text.text = value;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.characterSize = characterSize;
            text.fontSize = fontSize;
            text.color = new Color(0.93f, 0.76f, 0.34f);
        }

        private static void RemoveCollider(GameObject target)
        {
            Collider collider = target.GetComponent<Collider>();
            if (collider == null) return;
            if (UnityEngine.Application.isPlaying) Object.Destroy(collider);
            else Object.DestroyImmediate(collider);
        }
    }
}