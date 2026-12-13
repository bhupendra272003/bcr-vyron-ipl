using System;
using System.Collections.Generic;
using UnityEngine;
using IPLLegends.Franchise;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Lightweight offline procedural stadium shell. Rebuilds only when the selected
    /// venue changes; the generated bowl uses a small number of meshes for mobile.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StadiumPresentationController : MonoBehaviour
    {
        [SerializeField] private string stadiumId = "sawai-mansingh";
        [SerializeField, Min(24)] private int ringSegments = 64;
        private const string GeneratedRootName = "M125_GeneratedStadium";
        private GameObject generatedRoot;
        private Material sharedMaterial;
        private readonly List<Mesh> generatedMeshes = new List<Mesh>();

        public string CurrentStadiumId => stadiumId;
        public int GeneratedSponsorBoardCount
        {
            get
            {
                if (generatedRoot == null) return 0;
                int count = 0;
                for (int i = 0; i < generatedRoot.transform.childCount; i++)
                    if (generatedRoot.transform.GetChild(i).name.StartsWith("BCR_GROUP_Stadium_Sponsor_Board_", StringComparison.Ordinal))
                        count++;
                return count;
            }
        }
        public int GeneratedTierCount
        {
            get
            {
                if (generatedRoot == null) return 0;
                Transform bowl = generatedRoot.transform.Find("SeatingBowl");
                if (bowl == null) return 0;
                int count = 0;
                for (int i = 0; i < bowl.childCount; i++)
                    if (bowl.GetChild(i).name.StartsWith("Tier_", StringComparison.Ordinal)) count++;
                return count;
            }
        }

        private void Start()
        {
            if (generatedRoot == null && !string.IsNullOrEmpty(stadiumId))
                Configure(stadiumId);
        }

        /// <summary>Automatically loads the primary home ground assigned to a franchise.</summary>
        public bool ConfigureForFranchise(string franchiseId)
        {
            List<StadiumRecord> venues = IPLStadiumCatalog.GetFranchiseGrounds(franchiseId, true);
            if (venues == null || venues.Count == 0) return false;
            foreach (StadiumRecord venue in venues)
                if (venue.isPrimaryHomeGround) return Configure(venue.stadiumId);
            return Configure(venues[0].stadiumId);
        }

        public bool ConfigureForFranchise(FranchiseBranding branding)
        {
            if (branding == null) return false;
            if (!string.IsNullOrWhiteSpace(branding.shortName))
                return ConfigureForFranchise(branding.shortName);
            return !string.IsNullOrWhiteSpace(branding.homeGroundId) && Configure(branding.homeGroundId);
        }

        public bool ConfigureForFranchise(FranchiseBranding branding)
        {
            if (branding == null) return false;
            if (!string.IsNullOrWhiteSpace(branding.shortName))
                return ConfigureForFranchise(branding.shortName);
            return !string.IsNullOrWhiteSpace(branding.homeGroundId) && Configure(branding.homeGroundId);
        }

        public bool Configure(string requestedStadiumId)
        {
            StadiumRecord record = IPLStadiumCatalog.GetById(requestedStadiumId);
            if (record == null) return false;
            stadiumId = record.stadiumId;
            ClearGenerated();
            generatedRoot = new GameObject(GeneratedRootName);
            generatedRoot.transform.SetParent(transform, false);
            BuildBowl(record);
            BuildRoof(record);
            BuildScoreboard(record);
            BuildFloodlights();
            BCRGroupSponsorBranding.CreateStadiumSponsorBoards(generatedRoot.transform);
            return true;
        }

        private void BuildBowl(StadiumRecord record)
        {
            GameObject bowl = new GameObject("SeatingBowl");
            bowl.transform.SetParent(generatedRoot.transform, false);
            Color seatColor = TeamColor(record.franchiseId);
            for (int tier = 0; tier < 4; tier++)
            {
                float innerX = 29f + tier * 3.0f;
                float innerZ = 24f + tier * 2.8f;
                float outerX = innerX + 3.5f;
                float outerZ = innerZ + 3.2f;
                float innerY = 1.1f + tier * 1.15f;
                float outerY = innerY + 0.85f;
                Mesh mesh = CreateTierMesh(innerX, innerZ, outerX, outerZ, innerY, outerY);
                GameObject tierObject = new GameObject("Tier_" + (tier + 1));
                tierObject.transform.SetParent(bowl.transform, false);
                MeshFilter filter = tierObject.AddComponent<MeshFilter>();
                MeshRenderer renderer = tierObject.AddComponent<MeshRenderer>();
                filter.sharedMesh = mesh;
                generatedMeshes.Add(mesh);
                renderer.sharedMaterial = GetMaterial();
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", Color.Lerp(seatColor, new Color(0.10f, 0.13f, 0.18f), tier * 0.12f));
                block.SetColor("_Color", Color.Lerp(seatColor, new Color(0.10f, 0.13f, 0.18f), tier * 0.12f));
                renderer.SetPropertyBlock(block);
            }
            CreateConcourse(bowl.transform);
        }

        private Mesh CreateTierMesh(float innerX, float innerZ, float outerX, float outerZ, float innerY, float outerY)
        {
            int segments = Mathf.Clamp(ringSegments, 24, 128);
            var vertices = new Vector3[segments * 4];
            var triangles = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a0 = (float)i / segments * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / segments * Mathf.PI * 2f;
                int v = i * 4;
                vertices[v] = new Vector3(Mathf.Cos(a0) * innerX, innerY, Mathf.Sin(a0) * innerZ);
                vertices[v + 1] = new Vector3(Mathf.Cos(a0) * outerX, outerY, Mathf.Sin(a0) * outerZ);
                vertices[v + 2] = new Vector3(Mathf.Cos(a1) * outerX, outerY, Mathf.Sin(a1) * outerZ);
                vertices[v + 3] = new Vector3(Mathf.Cos(a1) * innerX, innerY, Mathf.Sin(a1) * innerZ);
                int t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "StadiumTierMesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void CreateConcourse(Transform parent)
        {
            GameObject concourse = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            concourse.name = "OuterConcourse";
            concourse.transform.SetParent(parent, false);
            concourse.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            concourse.transform.localScale = new Vector3(91f, 0.45f, 78f);
            concourse.GetComponent<Collider>().enabled = false;
            concourse.GetComponent<Renderer>().sharedMaterial = GetMaterial();
            SetRendererColor(concourse.GetComponent<Renderer>(), new Color(0.18f, 0.20f, 0.22f));
        }

        private void BuildRoof(StadiumRecord record)
        {
            if (record.roofStyle == StadiumRoofStyle.Open) return;
            int segments = Mathf.Clamp(ringSegments, 24, 128);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            float innerX = 43f, innerZ = 36f, outerX = 47f, outerZ = 40f;
            for (int i = 0; i < segments; i++)
            {
                float angle = (i + 0.5f) / segments * 360f;
                bool gap = record.roofStyle == StadiumRoofStyle.PartialCanopy &&
                    (angle > 55f && angle < 125f || angle > 235f && angle < 305f);
                if (gap) continue;
                float a0 = (float)i / segments * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / segments * Mathf.PI * 2f;
                float height = record.roofStyle == StadiumRoofStyle.DistinctiveCanopy && i % 8 < 4 ? 14.5f : 13.2f;
                int v = vertices.Count;
                vertices.Add(new Vector3(Mathf.Cos(a0) * innerX, height, Mathf.Sin(a0) * innerZ));
                vertices.Add(new Vector3(Mathf.Cos(a0) * outerX, height - 0.2f, Mathf.Sin(a0) * outerZ));
                vertices.Add(new Vector3(Mathf.Cos(a1) * outerX, height - 0.2f, Mathf.Sin(a1) * outerZ));
                vertices.Add(new Vector3(Mathf.Cos(a1) * innerX, height, Mathf.Sin(a1) * innerZ));
                triangles.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
            }
            if (vertices.Count == 0) return;
            Mesh mesh = new Mesh { name = "StadiumRoofMesh" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            generatedMeshes.Add(mesh);
            GameObject roof = new GameObject("RoofCanopy");
            roof.transform.SetParent(generatedRoot.transform, false);
            roof.AddComponent<MeshFilter>().sharedMesh = mesh;
            roof.AddComponent<MeshRenderer>().sharedMaterial = GetMaterial();
            SetRendererColor(roof.GetComponent<Renderer>(), new Color(0.72f, 0.76f, 0.78f));
        }

        private void BuildScoreboard(StadiumRecord record)
        {
            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "VenueScoreboard";
            board.GetComponent<Collider>().enabled = false;
            board.transform.SetParent(generatedRoot.transform, false);
            board.transform.localPosition = new Vector3(0f, 8.5f, 42f);
            board.transform.localScale = new Vector3(13f, 5f, 0.8f);
            board.GetComponent<Renderer>().sharedMaterial = GetMaterial();
            SetRendererColor(board.GetComponent<Renderer>(), new Color(0.025f, 0.045f, 0.065f));
        }

        private void BuildFloodlights()
        {
            Vector3[] positions = { new Vector3(-43f, 0f, -38f), new Vector3(43f, 0f, -38f),
                new Vector3(-43f, 0f, 38f), new Vector3(43f, 0f, 38f) };
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "FloodlightTower_" + (i + 1);
                pole.GetComponent<Collider>().enabled = false;
                pole.transform.SetParent(generatedRoot.transform, false);
                pole.transform.localPosition = positions[i] + Vector3.up * 8f;
                pole.transform.localScale = new Vector3(0.32f, 8f, 0.32f);
                pole.GetComponent<Renderer>().sharedMaterial = GetMaterial();
                SetRendererColor(pole.GetComponent<Renderer>(), new Color(0.16f, 0.18f, 0.21f));
            }
        }

        private static void SetRendererColor(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }

        private Material GetMaterial()
        {
            if (sharedMaterial != null) return sharedMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new InvalidOperationException("No supported Unity shader is available for the stadium.");
            sharedMaterial = new Material(shader) { name = "M125_StadiumSharedMaterial" };
            return sharedMaterial;
        }

        private static Color TeamColor(string team)
        {
            switch (team)
            {
                case "CSK": return new Color(0.93f, 0.72f, 0.20f);
                case "MI": return new Color(0.12f, 0.32f, 0.75f);
                case "RCB": return new Color(0.72f, 0.12f, 0.16f);
                case "KKR": return new Color(0.35f, 0.27f, 0.62f);
                case "RR": return new Color(0.83f, 0.48f, 0.68f);
                case "SRH": return new Color(0.92f, 0.34f, 0.12f);
                case "DC": return new Color(0.15f, 0.35f, 0.78f);
                case "GT": return new Color(0.20f, 0.25f, 0.38f);
                case "LSG": return new Color(0.16f, 0.55f, 0.67f);
                case "PBKS": return new Color(0.78f, 0.16f, 0.20f);
                default: return new Color(0.20f, 0.30f, 0.50f);
            }
        }

        private void ClearGenerated()
        {
            Transform old = transform.Find(GeneratedRootName);
            if (old != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
            foreach (Mesh mesh in generatedMeshes)
            {
                if (mesh == null) continue;
                if (UnityEngine.Application.isPlaying) Destroy(mesh);
                else DestroyImmediate(mesh);
            }
            generatedMeshes.Clear();
            generatedRoot = null;
            if (sharedMaterial != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(sharedMaterial);
                else DestroyImmediate(sharedMaterial);
                sharedMaterial = null;
            }
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in generatedMeshes)
            {
                if (mesh == null) continue;
                if (UnityEngine.Application.isPlaying) Destroy(mesh);
                else DestroyImmediate(mesh);
            }
            generatedMeshes.Clear();
            if (sharedMaterial != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(sharedMaterial);
                else DestroyImmediate(sharedMaterial);
                sharedMaterial = null;
            }
            generatedRoot = null;
        }
    }
}