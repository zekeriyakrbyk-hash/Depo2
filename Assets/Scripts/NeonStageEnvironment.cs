using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    public sealed class NeonStageEnvironment : MonoBehaviour
    {
        readonly List<Transform> props = new List<Transform>();
        readonly List<float> sideOffsets = new List<float>();
        readonly List<float> baseHeights = new List<float>();
        readonly List<string> propKinds = new List<string>();
        readonly List<Material> ownedMaterials = new List<Material>();
        readonly List<Texture2D> ownedTextures = new List<Texture2D>();
        NeonTrackController track;
        int stage = -1;
        float roadSpeed;
        Light stageLight;

        static readonly string[] Names = { "NEON CITY", "BAMBU ORMANI", "KIYI YOLU", "DAĞ GEÇİDİ", "GECE METROPOLÜ" };
        public static string GetStageName(int index) => Names[Mathf.Abs(index) % Names.Length];

        public void Initialize(NeonTrackController road) { track = road; SetStage(0); }

        public void SetStage(int stageIndex)
        {
            stage = Mathf.Max(0, stageIndex);
            ClearProps();
            if (track) track.SetTheme(stage);
            ApplyAtmosphere();
            CreateMaterials();
            if (stage % Names.Length == 1) BuildBamboo();
            else if (stage % Names.Length == 2) BuildCoast();
            else if (stage % Names.Length == 3) BuildMountain();
            else BuildCity(stage % Names.Length == 4);
        }

        public void Tick(float speed, float dt)
        {
            roadSpeed = speed;
            for (int i = 0; i < props.Count; i++)
            {
                Transform item = props[i];
                if (!item) continue;
                Vector3 p = item.position;
                p.z += roadSpeed * dt;
                if (p.z > 26f) p.z -= 132f;
                float side = sideOffsets[i];
                p.x = (track ? track.CenterAt(p.z) : 0f) + side;
                p.y = (track ? track.HeightAt(p.z) : 0f) + baseHeights[i];
                item.position = p;
            }
        }

        void ApplyAtmosphere()
        {
            Color[] skies = { new Color(.18f,.27f,.36f), new Color(.28f,.40f,.28f), new Color(.30f,.48f,.58f), new Color(.40f,.39f,.34f), new Color(.035f,.045f,.10f) };
            RenderSettings.ambientLight = skies[stage % skies.Length];
            if (!stageLight)
            {
                GameObject lightObject = new GameObject("Stage_Directional_Light");
                stageLight = lightObject.AddComponent<Light>();
                stageLight.type = LightType.Directional;
                stageLight.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            }
            stageLight.intensity = stage % Names.Length == 4 ? 0.72f : stage % Names.Length == 3 ? 1.18f : 1f;
            stageLight.color = stage % Names.Length == 1 ? new Color(.82f, 1f, .78f)
                : stage % Names.Length == 2 ? new Color(.78f, .91f, 1f)
                : stage % Names.Length == 4 ? new Color(.62f, .70f, 1f) : Color.white;
            Camera cam = Camera.main;
            if (cam) cam.backgroundColor = skies[stage % skies.Length] * (stage % Names.Length == 4 ? .55f : 1f);
        }

        void CreateMaterials()
        {
            Color[] palettes =
            {
                new Color(.12f,.24f,.31f), new Color(.15f,.34f,.18f),
                new Color(.16f,.34f,.39f), new Color(.34f,.31f,.27f),
                new Color(.12f,.14f,.25f)
            };
            Material ground = MakeMaterial("StageGround", palettes[stage % palettes.Length], .72f, .12f);
            Material accent = MakeMaterial("StageAccent", stage % Names.Length == 1 ? new Color(.24f,.48f,.20f) : new Color(.55f,.62f,.68f), .35f, .24f);
            if (!ground || !accent)
            {
                Debug.LogError("[NeonStage] Stage setup skipped because required materials are unavailable.");
                return;
            }
            materialsGround = ground; materialsAccent = accent;
            facadeMaterial = MakeMaterial("Building_Facade_Detailed", new Color(.78f,.82f,.86f), .08f, .24f);
            accentFacadeMaterial = MakeMaterial("Building_Facade_Accent", new Color(.68f,.75f,.82f), .12f, .28f);
            facadeMaterial.mainTexture = CreateFacadeTexture(new Color(.78f,.82f,.86f), new Color(.16f,.23f,.30f));
            accentFacadeMaterial.mainTexture = CreateFacadeTexture(new Color(.68f,.75f,.82f), new Color(.18f,.28f,.34f));
            windowMaterial = MakeMaterial("Building_Window_Lit", new Color(.8f,.68f,.38f), .05f, .5f);
            if (windowMaterial.HasProperty("_EmissionColor"))
            {
                windowMaterial.EnableKeyword("_EMISSION");
                windowMaterial.SetColor("_EmissionColor", new Color(1.1f,.72f,.28f));
            }
        }
        Material materialsGround, materialsAccent, windowMaterial, facadeMaterial, accentFacadeMaterial;

        Texture2D CreateFacadeTexture(Color wall, Color glass)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Procedural_Building_Facade";
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int cellX = x % 32, cellY = y % 32;
                bool window = cellX >= 7 && cellX <= 24 && cellY >= 8 && cellY <= 25;
                bool trim = cellY <= 3 || cellY >= 29;
                float grain = .94f + Mathf.PerlinNoise(x * .11f, y * .11f) * .10f;
                Color pixel = window ? glass : trim ? wall * .72f : wall * grain;
                texture.SetPixel(x, y, pixel);
            }
            texture.Apply(false, true);
            ownedTextures.Add(texture);
            return texture;
        }

        Material MakeMaterial(string name, Color color, float metallic = 0f, float smoothness = .18f)
        {
            Material keepMaterial = Resources.Load<Material>("Keep");
            Shader shader = keepMaterial != null ? keepMaterial.shader : null;
            if (!shader) shader = Shader.Find("Standard");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
            {
                Debug.LogError("[NeonStage] No included shader found. Stage materials cannot be created.");
                return null;
            }
            var material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            ownedMaterials.Add(material);
            return material;
        }

        void BuildCity(bool night)
        {
            for (int i = 0; i < 16; i++)
            {
                float z = -100f + i * 8f;
                float h = 7f + (i % 4) * 2.6f;
                AddProp(PrimitiveType.Cube, -12.2f, z, h * .5f, new Vector3(7f,h,7.6f), facadeMaterial, "City_Block");
                AddProp(PrimitiveType.Cube, 12.2f, z - 4f, h * .55f, new Vector3(7f,h + 2f,7.6f), accentFacadeMaterial, "City_Block");
                // Keep facade detail readable while limiting primitive count on mobile.
                for (int floor = 0; floor < 2; floor++)
                {
                    for (int window = 0; window < 2; window++)
                    {
                        float wz = z - 2.2f + window * 2.4f;
                        AddProp(PrimitiveType.Cube, -8.62f, wz, 1.4f + floor * 3.1f,
                            new Vector3(.10f,.82f,.92f), windowMaterial, "City_Window_Lit");
                        AddProp(PrimitiveType.Cube, 8.62f, wz - 4f, 1.5f + floor * 3.1f,
                            new Vector3(.10f,.82f,.92f), windowMaterial, "City_Window_Lit");
                    }
                }
                // Four shadow-free point lights are enough to suggest a lit avenue
                // without burdening lower-end Android GPUs with eight dynamic lights.
                if (i % 4 == 0)
                {
                    float lampSide = (i / 4) % 2 == 0 ? -6.15f : 6.15f;
                    AddProp(PrimitiveType.Cylinder, lampSide, z, 2.3f, new Vector3(.09f,2.3f,.09f), materialsAccent, "Street_Lamp");
                    AddProp(PrimitiveType.Cube, lampSide, z, 4.55f, new Vector3(.10f,2.1f,.10f), materialsAccent, "Street_Lamp_Arm");
                    Transform lampGlow = AddProp(PrimitiveType.Sphere, lampSide, z - .8f, 4.7f, new Vector3(.42f,.22f,.42f), windowMaterial, "Street_Lamp_Glow");
                    var lamp = new GameObject("Street_Lamp_PointLight").AddComponent<Light>();
                    lamp.transform.SetParent(lampGlow, false);
                    lamp.type = LightType.Point;
                    lamp.color = new Color(1f, .72f, .38f);
                    lamp.intensity = 1.15f;
                    lamp.range = 9f;
                    lamp.shadows = LightShadows.None;
                    lamp.transform.localPosition = Vector3.zero;
                }
            }
        }

        void BuildBamboo()
        {
            for (int i = 0; i < 52; i++)
            {
                float z = -105f + (i % 26) * 5f;
                float side = (i < 26 ? -1f : 1f) * (7.4f + (i % 4) * .65f);
                float height = 8f + (i % 5) * .8f;
                var trunk = AddProp(PrimitiveType.Cylinder, side, z, height * .5f,
                    new Vector3(.22f, height * .5f, .22f), materialsGround, "Bamboo_Trunk");
                trunk.localRotation = Quaternion.Euler(0f, 0f, (i % 3 - 1) * 3f);
                AddProp(PrimitiveType.Sphere, side, z, height + .15f,
                    new Vector3(1.5f,.55f,1.1f), materialsAccent, "Bamboo_Canopy");
            }
        }

        void BuildCoast()
        {
            for (int i = 0; i < 22; i++)
            {
                float z = -105f + i * 6f;
                float side = i % 2 == 0 ? -9f : 9f;
                AddProp(PrimitiveType.Cylinder, side, z, 3.3f, new Vector3(.18f,3.3f,.18f), materialsGround, "Coastal_Palm");
                AddProp(PrimitiveType.Sphere, side, z, 6.5f, new Vector3(2f,.5f,1.8f), materialsAccent, "Palm_Crown");
            }
        }

        void BuildMountain()
        {
            for (int i = 0; i < 26; i++)
            {
                float z = -105f + i * 5f;
                float side = i % 2 == 0 ? -9f : 9f;
                AddProp(PrimitiveType.Cube, side, z, 3f, new Vector3(4f,6f,5f), materialsGround, "Mountain_Rock");
            }
        }

        Transform AddProp(PrimitiveType type, float side, float z, float height, Vector3 scale, Material mat, string label)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = label;
            go.transform.SetParent(transform, true);
            go.transform.localScale = scale;
            go.transform.position = new Vector3((track ? track.CenterAt(z) : 0f) + side,
                (track ? track.HeightAt(z) : 0f) + height, z);
            var renderer = go.GetComponent<Renderer>();
            if (renderer) renderer.sharedMaterial = mat;

            // Scenery is decorative only. Hundreds of primitive colliders add mobile
            // physics broad-phase work and can interfere with touch-driven runner gameplay.
            var collider = go.GetComponent<Collider>();
            if (collider) Destroy(collider);

            props.Add(go.transform);
            sideOffsets.Add(side);
            baseHeights.Add(height);
            propKinds.Add(label);
            return go.transform;
        }

        void ClearProps()
        {
            foreach (var item in props) if (item) Destroy(item.gameObject);
            props.Clear(); sideOffsets.Clear(); baseHeights.Clear(); propKinds.Clear();
            foreach (var material in ownedMaterials) if (material) Destroy(material);
            ownedMaterials.Clear();
            foreach (var texture in ownedTextures) if (texture) Destroy(texture);
            ownedTextures.Clear();
        }

        void OnDestroy() { ClearProps(); }
    }
}