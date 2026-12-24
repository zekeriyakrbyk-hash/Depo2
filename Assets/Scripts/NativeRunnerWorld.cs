using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint.Native
{
    public sealed class NativeRunnerWorld : MonoBehaviour
    {
        [Header("World motion")]
        [Min(5f)] public float startSpeed = 17f;
        [Min(10f)] public float maximumSpeed = 42f;
        [Min(1f)] public float acceleration = .42f;
        [Min(20f)] public float spawnDistance = 85f;
        [Min(10f)] public float despawnDistance = 14f;
        public float roadWidth = 10f;
        public float segmentLength = 30f;

        readonly List<Transform> movingObjects = new List<Transform>();
        readonly List<Transform> roadSegments = new List<Transform>();
        readonly List<Transform> cityBlocks = new List<Transform>();
        Material roadMaterial, sidewalkMaterial, facadeA, facadeB, windowMaterial, lampMaterial, obstacleMaterial, pickupMaterial;
        Texture2D facadeTexture;
        float spawnTimer;
        float elapsed;
        bool running;
        int patternIndex;

        public float Speed { get; private set; }
        public float Distance { get; private set; }

        void Awake()
        {
            BuildMaterials();
            BuildRoad();
            BuildCity();
            Speed = startSpeed;
        }

        void Update()
        {
            if (!running) return;
            float dt = Mathf.Min(Time.deltaTime, .04f);
            elapsed += dt;
            Speed = Mathf.Min(maximumSpeed, startSpeed + elapsed * acceleration);
            Distance += Speed * dt;
            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                SpawnPattern();
                spawnTimer = Mathf.Max(.72f, 1.35f - elapsed * .006f) + Random.Range(0f, .28f);
            }
        }

        void BuildMaterials()
        {
            roadMaterial = MakeMaterial("Road_Asphalt", new Color(.075f,.085f,.105f), .12f, .24f);
            sidewalkMaterial = MakeMaterial("Concrete", new Color(.36f,.39f,.42f));
            facadeA = MakeMaterial("Facade_Stone", new Color(.75f,.78f,.82f));
            facadeB = MakeMaterial("Facade_BlueGlass", new Color(.48f,.60f,.68f), .22f, .48f);
            windowMaterial = MakeMaterial("Warm_Window", new Color(1f,.72f,.35f), .1f, .35f);
            lampMaterial = MakeMaterial("Lamp_Emissive", new Color(1f,.72f,.38f));
            obstacleMaterial = MakeMaterial("Obstacle_Neon", new Color(.88f,.12f,.22f));
            pickupMaterial = MakeMaterial("Crystal_Gold", new Color(1f,.76f,.12f), .35f, .7f);
            facadeTexture = BuildFacadeTexture();
            facadeA.mainTexture = facadeTexture;
            facadeB.mainTexture = facadeTexture;
        }

        Material MakeMaterial(string name, Color color, float metallic = 0f, float smoothness = .2f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var m = new Material(shader) { name = name, color = color };
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (name.Contains("Lamp") || name.Contains("Window"))
            {
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", color * 1.35f);
                }
            }
            return m;
        }

        Texture2D BuildFacadeTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = "Procedural_Building_Windows";
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int cx = x % 32, cy = y % 32;
                bool glass = cx > 6 && cx < 25 && cy > 6 && cy < 26;
                float variation = .92f + Mathf.PerlinNoise(x * .09f, y * .09f) * .12f;
                Color c = glass
                    ? new Color(.13f,.22f,.31f,1f)
                    : new Color(variation, variation, variation, 1f);
                tex.SetPixel(x, y, c);
            }
            tex.Apply(true, true);
            return tex;
        }

        void FixedUpdate()
        {
            if (running) MoveWorld(Time.fixedDeltaTime);
        }

        void BuildRoad()
        {
            for (int i = 0; i < 5; i++)
            {
                float z = i * segmentLength;
                var segment = CreateBox("Road_Segment", new Vector3(0f, -.18f, z),
                    new Vector3(roadWidth, .35f, segmentLength + .2f), roadMaterial, true);
                roadSegments.Add(segment.transform);

                for (int side = -1; side <= 1; side += 2)
                {
                    var sidewalk = CreateBox("Sidewalk", new Vector3(side * (roadWidth * .5f + .8f), -.05f, z),
                        new Vector3(1.6f, .5f, segmentLength), sidewalkMaterial, true);
                    roadSegments.Add(sidewalk.transform);
                    var stripe = CreateBox("Road_Edge", new Vector3(side * (roadWidth * .5f - .12f), .012f, z),
                        new Vector3(.10f, .025f, segmentLength), windowMaterial, false);
                    roadSegments.Add(stripe.transform);
                }
            }
        }

        void BuildCity()
        {
            for (int i = 0; i < 12; i++)
            {
                float z = i * 22f + 8f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float h = Random.Range(10f, 27f);
                    float x = side * Random.Range(9f, 13f);
                    var building = CreateBox("City_Building", new Vector3(x, h * .5f - .1f, z),
                        new Vector3(Random.Range(5f, 7f), h, Random.Range(8f, 13f)),
                        Random.value > .5f ? facadeA : facadeB, true);
                    cityBlocks.Add(building.transform);
                    CreateWindows(building.transform, h);
                    CreateStreetLamp(side, z - 3f);
                }
            }
        }

        void CreateWindows(Transform building, float height)
        {
            // Facade texture carries repeating windows; a few lit window panels add depth at street level.
            for (int floor = 1; floor < Mathf.Min(5, Mathf.FloorToInt(height / 3f)); floor++)
            {
                var panel = CreateBox("Lit_Window_Band",
                    building.position + new Vector3(0f, -height * .5f + floor * 3f, -building.localScale.z * .5f - .015f),
                    new Vector3(building.localScale.x * .72f, .75f, .035f), windowMaterial, false);
                panel.transform.SetParent(building, true);
            }
        }

        void CreateStreetLamp(int side, float z)
        {
            var pole = CreateBox("Street_Lamp_Pole", new Vector3(side * 5.7f, 2.1f, z),
                new Vector3(.10f, 4.2f, .10f), sidewalkMaterial, false);
            var head = CreateBox("Street_Lamp_Head", new Vector3(side * 5.7f, 4.2f, z + .5f),
                new Vector3(.45f, .16f, .7f), lampMaterial, false);
            var lightObject = new GameObject("Street_Lamp_Point_Light");
            lightObject.transform.position = new Vector3(side * 5.7f, 4.0f, z + .5f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f,.72f,.42f);
            light.intensity = 1.25f;
            light.range = 9f;
            light.shadows = LightShadows.None;
            cityBlocks.Add(pole.transform);
            cityBlocks.Add(head.transform);
            cityBlocks.Add(lightObject.transform);
        }

        GameObject CreateBox(string name, Vector3 position, Vector3 scale, Material material, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, true);
            go.transform.position = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (renderer) renderer.sharedMaterial = material;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c) Destroy(c);
            }
            return go;
        }

        void SpawnPattern()
        {
            int blockedLane = Random.Range(0, 5);
            float laneX = (blockedLane - 2) * 1.8f;
            SpawnObstacle(new Vector3(laneX, .75f, spawnDistance), new Vector3(1.2f, 1.5f, 1.1f));
            int pickupLane = (blockedLane + Random.Range(1, 5)) % 5;
            float pickupX = (pickupLane - 2) * 1.8f;
            if (patternIndex++ % 3 != 0)
                for (int i = 0; i < 3; i++) SpawnPickup(new Vector3(pickupX, 1.15f, spawnDistance + 3f + i * 2.8f));
            if (Random.value > .68f)
                // Raised beam: standing/jumping collides, the reduced slide capsule clears underneath.
                SpawnObstacle(new Vector3(((blockedLane + 2) % 5 - 2) * 1.8f, 1.28f, spawnDistance + 18f),
                    new Vector3(1.4f, .5f, .9f), true);
        }

        void SpawnObstacle(Vector3 position, Vector3 scale, bool requiresSlide = false)
        {
            var go = CreateBox("Runner_Obstacle", position, scale, obstacleMaterial, true);
            var obstacleCollider = go.GetComponent<Collider>();
            if (obstacleCollider) obstacleCollider.isTrigger = true;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            go.AddComponent<NativeRunnerObstacle>().Configure(false, requiresSlide);
            movingObjects.Add(go.transform);
        }

        void SpawnPickup(Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Crystal_Pickup";
            go.transform.SetParent(transform, true);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * .48f;
            go.GetComponent<Renderer>().sharedMaterial = pickupMaterial;
            var collider = go.GetComponent<SphereCollider>();
            collider.isTrigger = true;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            go.AddComponent<NativeRunnerObstacle>().Configure(true);
            movingObjects.Add(go.transform);
        }

        void MoveWorld(float dt)
        {
            Vector3 movement = Vector3.back * (Speed * dt);
            for (int i = movingObjects.Count - 1; i >= 0; i--)
            {
                Transform item = movingObjects[i];
                if (!item) { movingObjects.RemoveAt(i); continue; }
                var rb = item.GetComponent<Rigidbody>();
                if (rb) rb.MovePosition(item.position + movement);
                else item.position += movement;
                if (item.position.z < -despawnDistance)
                {
                    Destroy(item.gameObject);
                    movingObjects.RemoveAt(i);
                }
            }
            MoveLooping(roadSegments, movement, 5f * segmentLength);
            MoveLooping(cityBlocks, movement, 12f * 22f);
        }

        void MoveLooping(List<Transform> list, Vector3 movement, float loopLength)
        {
            for (int i = 0; i < list.Count; i++)
            {
                Transform item = list[i];
                if (!item) continue;
                item.position += movement;
                if (item.position.z < -20f) item.position += Vector3.forward * loopLength;
            }
        }

        public void SetRunning(bool value) { running = value; }

        public void ResetWorld()
        {
            running = false;
            elapsed = Distance = 0f;
            Speed = startSpeed;
            spawnTimer = .4f;
            patternIndex = 0;
            foreach (Transform item in movingObjects) if (item) Destroy(item.gameObject);
            movingObjects.Clear();
        }
    }
}