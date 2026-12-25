using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    /// <summary>
    /// Lightweight, stage-themed obstacle/pickup motion. Visual-only children have no colliders;
    /// gameplay collision remains owned by NeonGameManager's deterministic lane/height checks.
    /// </summary>
    public sealed class NeonStageObstacleVisual : MonoBehaviour
    {
        static readonly Dictionary<int, Material> Materials = new Dictionary<int, Material>();
        readonly List<Transform> animatedParts = new List<Transform>();
        Transform visualRoot;
        string itemKind;
        int stageTheme;
        float phase;
        float spinRate;
        Vector3 baseScale;

        public void Configure(string kind, int stageIndex)
        {
            itemKind = kind;
            stageTheme = Mathf.Abs(stageIndex) % 5;
            phase = (GetEntityId().GetHashCode() & 1023) * 0.017f;
            spinRate = kind == "gem" ? 115f : kind == "magnet" ? 75f : 42f;
            baseScale = transform.localScale;

            visualRoot = new GameObject("StageVisual").transform;
            visualRoot.SetParent(transform, false);
            visualRoot.localPosition = Vector3.zero;
            visualRoot.localRotation = Quaternion.identity;

            Color accent = ThemeAccent(stageTheme);
            if (kind == "block")
            {
                AddPart(PrimitiveType.Cube, new Vector3(0f, .53f, -.49f), new Vector3(.88f, .09f, .08f), accent);
                AddPart(PrimitiveType.Cube, new Vector3(0f, -.53f, -.49f), new Vector3(.88f, .09f, .08f), accent);
                AddPart(PrimitiveType.Cube, new Vector3(-.49f, 0f, -.49f), new Vector3(.08f, .95f, .08f), accent);
                AddPart(PrimitiveType.Cube, new Vector3(.49f, 0f, -.49f), new Vector3(.08f, .95f, .08f), accent);
            }
            else if (kind == "barrier")
            {
                AddPart(PrimitiveType.Cylinder, new Vector3(-.52f, -.18f, 0f), new Vector3(.12f, .44f, .12f), accent);
                AddPart(PrimitiveType.Cylinder, new Vector3(.52f, -.18f, 0f), new Vector3(.12f, .44f, .12f), accent);
                AddPart(PrimitiveType.Cube, new Vector3(0f, .02f, -.38f), new Vector3(1.2f, .10f, .10f), accent);
            }
            else if (kind == "gem" || kind == "magnet" || kind == "flight" || kind == "longjump")
            {
                AddPart(PrimitiveType.Sphere, Vector3.zero, new Vector3(1.35f, 1.35f, 1.35f), accent);
                AddPart(PrimitiveType.Cube, new Vector3(0f, 0f, -.42f), new Vector3(.10f, 1.45f, .10f), Color.white);
            }
            else if (kind == "shoes")
            {
                AddPart(PrimitiveType.Cube, new Vector3(0f, .30f, -.40f), new Vector3(.9f, .12f, .12f), accent);
            }
        }

        void AddPart(PrimitiveType type, Vector3 localPosition, Vector3 localScale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = "AnimatedAccent";
            part.transform.SetParent(visualRoot, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            Collider collider = part.GetComponent<Collider>();
            if (collider) Destroy(collider);
            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer) renderer.sharedMaterial = GetMaterial(color);
            animatedParts.Add(part.transform);
        }

        static Color ThemeAccent(int theme)
        {
            switch (theme)
            {
                case 1: return new Color(.48f, .88f, .32f);
                case 2: return new Color(.25f, .86f, .94f);
                case 3: return new Color(1f, .58f, .25f);
                case 4: return new Color(.56f, .52f, 1f);
                default: return new Color(1f, .34f, .68f);
            }
        }

        static Material GetMaterial(Color color)
        {
            int key = ColorUtility.ToHtmlStringRGB(color).GetHashCode();
            if (Materials.TryGetValue(key, out Material cached) && cached) return cached;
            Shader shader = Shader.Find("Standard");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) return null;
            Material material = new Material(shader) { name = "Neon_Stage_Obstacle_Accent", color = color };
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", .22f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .48f);
            Materials[key] = material;
            return material;
        }

        void Update()
        {
            if (!visualRoot) return;
            float t = Time.time + phase;
            bool pickup = itemKind == "gem" || itemKind == "magnet" || itemKind == "flight" || itemKind == "longjump";
            if (pickup)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, t * spinRate, 0f);
                visualRoot.localPosition = new Vector3(0f, Mathf.Sin(t * 2.4f) * .10f, 0f);
            }
            else
            {
                float sway = stageTheme == 1 ? 5f : stageTheme == 2 ? 3f : 1.8f;
                visualRoot.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.4f) * sway, 0f, Mathf.Sin(t * 1.1f) * sway);
                visualRoot.localPosition = new Vector3(0f, Mathf.Sin(t * 2f) * .025f, 0f);
            }
        }

        void OnDestroy()
        {
            // Shared materials are intentionally retained for reuse during the run.
        }
    }
}
