using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    /// <summary>
    /// Unity-native replacement for the Three.js scene atmosphere: palette transitions,
    /// moon, stars, illuminated portal frames and reusable mobile-friendly materials.
    /// Attach to the generated game root; all geometry is created by Unity.
    /// </summary>
    public sealed class NeonWorldVisuals : MonoBehaviour
    {
        static readonly Color[] Accent =
        {
            Hex("#85bca9"), Hex("#8faabd"), Hex("#b7a176"), Hex("#8d9fbd"), Hex("#8aafa0")
        };
        static readonly Color[] Secondary =
        {
            Hex("#a89bb8"), Hex("#b294a6"), Hex("#83aaa0"), Hex("#ad93a8"), Hex("#b1a37f")
        };
        static readonly Color[] Sky =
        {
            Hex("#0d1220"), Hex("#111421"), Hex("#17131f"), Hex("#101622"), Hex("#14141f")
        };

        readonly List<Transform> movingFrames = new List<Transform>();
        Material accentMat, secondaryMat, starMat, moonMat;
        Transform moon;
        float clock;

        static Color Hex(string value)
        {
            Color color;
            ColorUtility.TryParseHtmlString(value, out color);
            return color;
        }

        Material MakeMaterial(string name, Color color, float emission)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            var material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            return material;
        }

        void Awake()
        {
            accentMat = MakeMaterial("NeonWorldAccent", Accent[0], .55f);
            secondaryMat = MakeMaterial("NeonWorldSecondary", Secondary[0], .4f);
            starMat = MakeMaterial("NeonWorldStars", new Color(.72f,.72f,.95f), .25f);
            moonMat = MakeMaterial("NeonWorldMoon", Secondary[0], .18f);
            BuildMoonAndStars();
            BuildPortalFrames();
        }

        void BuildMoonAndStars()
        {
            moon = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            moon.name = "NeonMoon";
            moon.SetParent(transform, false);
            moon.position = new Vector3(-25f, 22f, -86f);
            moon.localScale = Vector3.one * 3.2f;
            ApplyMaterial(moon.gameObject, moonMat);

            // A bounded number of static star meshes avoids per-frame allocations.
            var root = new GameObject("NeonStarField").transform;
            root.SetParent(transform, false);
            var random = new System.Random(7314);
            for (int i = 0; i < 72; i++)
            {
                var star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                star.name = "Star_" + i;
                star.transform.SetParent(root, false);
                star.transform.localPosition = new Vector3(
                    (float)random.NextDouble() * 100f - 50f,
                    8f + (float)random.NextDouble() * 38f,
                    24f - (float)random.NextDouble() * 160f);
                float size = .045f + (float)random.NextDouble() * .07f;
                star.transform.localScale = Vector3.one * size;
                ApplyMaterial(star, starMat);
                RemoveCollider(star);
            }
            RemoveCollider(moon.gameObject);
        }

        void BuildPortalFrames()
        {
            for (int i = 0; i < 4; i++)
            {
                var frame = new GameObject("NeonPortal_" + i).transform;
                frame.SetParent(transform, false);
                frame.position = new Vector3(0f, 0f, -18f - i * 36f);
                Material material = i % 2 == 0 ? accentMat : secondaryMat;
                MakePart("LeftPillar", frame, new Vector3(-4.05f,1.65f,0f), new Vector3(.12f,3.3f,.12f), material);
                MakePart("RightPillar", frame, new Vector3(4.05f,1.65f,0f), new Vector3(.12f,3.3f,.12f), material);
                MakePart("Header", frame, new Vector3(0f,3.3f,0f), new Vector3(8.15f,.12f,.12f), material);
                movingFrames.Add(frame);
            }
        }

        void MakePart(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            ApplyMaterial(part, material);
            RemoveCollider(part);
        }

        static void ApplyMaterial(GameObject target, Material material)
        {
            var renderer = target.GetComponent<Renderer>();
            if (renderer != null && material != null) renderer.sharedMaterial = material;
        }

        static void RemoveCollider(GameObject target)
        {
            var collider = target.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        public void SetLevel(int level)
        {
            int index = (Mathf.Max(1, level) - 1) % Accent.Length;
            SetColor(accentMat, Accent[index], .55f);
            SetColor(secondaryMat, Secondary[index], .4f);
            SetColor(moonMat, Secondary[index], .18f);
            RenderSettings.ambientSkyColor = Sky[index];
            RenderSettings.fogColor = Sky[index];
            Camera camera = Camera.main;
            if (camera != null) camera.backgroundColor = Sky[index];
        }

        static void SetColor(Material material, Color color, float emission)
        {
            if (material == null) return;
            material.color = color;
            if (material.HasProperty("_EmissionColor"))
                material.SetColor("_EmissionColor", color * emission);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .04f);
            clock += dt;
            if (moon != null) moon.Rotate(Vector3.up, dt * 1.2f, Space.World);
            for (int i = 0; i < movingFrames.Count; i++)
            {
                Transform frame = movingFrames[i];
                if (frame == null) continue;
                frame.position += Vector3.forward * (16f * dt * .72f);
                if (frame.position.z > 10f) frame.position -= Vector3.forward * 144f;
            }
        }
    }
}
