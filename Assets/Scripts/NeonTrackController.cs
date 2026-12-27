using UnityEngine;
namespace NeonSprint
{
    public sealed class NeonTrackController : MonoBehaviour
    {
        public float roadWidth = 10f;
        public int segments = 110;
        public float segmentLength = 2f;
        public float distance { get; private set; }
        Mesh mesh, markingMesh;
        Vector3[] vertices, markingVertices;
        int[] triangles, markingTriangles;
        Camera mainCamera;
        [Header("Camera follow")]
        [Range(2f, 12f)] public float cameraFollowSmoothness = 5.5f;
        public float cameraHeight = 6.3f;
        public float cameraLookAhead = 32f;
        Material roadMaterial;
        int theme;
        const int DynamicLaneCount = 5;
        public int LaneCount => DynamicLaneCount;
        public float LaneSpacing => Mathf.Min(1.72f, roadWidth * .17f);
        public float LaneOffset(int index) => (Mathf.Clamp(index, 0, DynamicLaneCount - 1) - (DynamicLaneCount - 1) * .5f) * LaneSpacing;
        void Awake()
        {
            mainCamera = Camera.main;
            var road = new GameObject("Curved_Ramped_Road");
            road.transform.SetParent(transform, false);
            mesh = new Mesh { name = "NeonCurvedRoadMesh" };
            mesh.MarkDynamic();
            road.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = road.AddComponent<MeshRenderer>();
            Material keepMaterial = Resources.Load<Material>("Keep");
            Shader shader = keepMaterial != null ? keepMaterial.shader : null;
            if (!shader) shader = Shader.Find("Standard");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
            {
                Debug.LogError("[NeonTrack] No included shader found. Track rendering is disabled safely.");
                enabled = false;
                return;
            }
            roadMaterial = new Material(shader);
            roadMaterial.color = new Color(.075f, .09f, .12f);
            renderer.sharedMaterial = roadMaterial;
            var markingObject = new GameObject("Road_Lane_Markings");
            markingObject.transform.SetParent(transform, false);
            markingMesh = new Mesh { name = "NeonLaneMarkings" };
            markingMesh.MarkDynamic();
            markingObject.AddComponent<MeshFilter>().sharedMesh = markingMesh;
            var markingRenderer = markingObject.AddComponent<MeshRenderer>();
            var paint = new Material(shader) { name = "Neon_Lane_Paint", color = new Color(.72f,.82f,.88f) };
            if (paint.HasProperty("_EmissionColor"))
            {
                paint.EnableKeyword("_EMISSION");
                paint.SetColor("_EmissionColor", new Color(.12f,.18f,.22f));
            }
            markingRenderer.sharedMaterial = paint;
            markingVertices = new Vector3[segments * 16];
            markingTriangles = new int[segments * 24];
            for (int segment = 0; segment < segments; segment++)
            {
                for (int divider = 0; divider < 4; divider++)
                {
                    int v = segment * 16 + divider * 4;
                    int t = segment * 24 + divider * 6;
                    markingTriangles[t] = v;
                    markingTriangles[t + 1] = v + 2;
                    markingTriangles[t + 2] = v + 1;
                    markingTriangles[t + 3] = v + 1;
                    markingTriangles[t + 4] = v + 2;
                    markingTriangles[t + 5] = v + 3;
                }
            }
            markingMesh.vertices = markingVertices;
            markingMesh.triangles = markingTriangles;

            vertices = new Vector3[(segments + 1) * 2];
            triangles = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                int v = i * 2, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh.vertices = vertices;
            RefreshRoad();
        }
        public void ResetTrack() { distance = 0f; RefreshRoad(); }
        public void SetTheme(int index)
        {
            theme = Mathf.Abs(index) % 5;
            roadWidth = theme == 1 ? 11.5f : theme == 2 ? 12.5f : theme == 3 ? 9.2f : theme == 4 ? 10.8f : 10f;
            if (roadMaterial)
            {
                Color[] colors = { new Color(.075f,.09f,.12f), new Color(.10f,.16f,.11f), new Color(.13f,.20f,.22f), new Color(.22f,.20f,.18f), new Color(.045f,.055f,.12f) };
                roadMaterial.color = colors[theme];
            }
            RefreshRoad();
        }
        public void Advance(float metres)
        {
            distance += Mathf.Max(0f, metres);
            RefreshRoad();
        }

        void LateUpdate()
        {
            // LateUpdate runs after the runner and scenery have moved, keeping the
            // camera aligned with the actual road curve instead of a stale frame.
            if (!mainCamera) mainCamera = Camera.main;
            UpdateCameraFollow(Time.deltaTime);
        }

        void UpdateCameraFollow(float dt)
        {
            if (!mainCamera || dt <= 0f) return;

            const float cameraZ = 14.5f;
            Vector3 cameraTarget = new Vector3(
                CenterAt(cameraZ),
                cameraHeight + HeightAt(cameraZ),
                cameraZ);

            float follow = 1f - Mathf.Exp(-cameraFollowSmoothness * dt);
            mainCamera.transform.position = Vector3.Lerp(
                mainCamera.transform.position, cameraTarget, follow);

            Vector3 lookTarget = new Vector3(
                CenterAt(-cameraLookAhead),
                1.05f + HeightAt(-cameraLookAhead),
                -cameraLookAhead);
            Quaternion targetRotation = Quaternion.LookRotation(
                lookTarget - mainCamera.transform.position, Vector3.up);
            mainCamera.transform.rotation = Quaternion.Slerp(
                mainCamera.transform.rotation, targetRotation, 1f - Mathf.Exp(-7f * dt));
        }
        public float CenterAt(float z)
        {
            float d = distance - z;
            float strength = theme == 3 ? 3.1f : theme == 1 ? 1.45f : theme == 2 ? 2.8f : theme == 4 ? 3.4f : 2.25f;
            float primary = theme == 4 ? Mathf.Sin(d * .009f) : Mathf.Sin(d * .0135f);
            float secondary = theme == 2 ? Mathf.Sin(d * .024f + 1.4f) : Mathf.Sin(d * .031f + .8f);
            return strength * primary + .85f * secondary;
        }
        // Road-local right direction follows the curve and ramp. Input uses this
        // instead of global world X so screen-left/right remains consistent on bends.
        public Vector3 RoadRightAt(float z)
        {
            float curve = (CenterAt(z + .5f) - CenterAt(z)) * 2f;
            float slope = (HeightAt(z + .5f) - HeightAt(z)) * 2f;
            return new Vector3(1f, -slope, -curve).normalized;
        }

        public float HeightAt(float z)
        {
            float d = distance - z;
            float ramp = theme == 3 ? 1.5f : theme == 2 ? 1.05f : .72f;
            float wave = theme == 4 ? Mathf.Sin(d * .012f + .4f) : Mathf.Sin(d * .018f + .4f);
            return ramp * wave + .38f * Mathf.Sin(d * .043f);
        }
        void RefreshRoad()
        {
            if (mesh == null || vertices == null) return;
            float startZ = -segments * segmentLength * .72f;
            for (int i = 0; i <= segments; i++)
            {
                float z = startZ + i * segmentLength;
                float center = CenterAt(z), height = HeightAt(z);
                float curve = (CenterAt(z + .5f) - center) * 2f;
                float slope = (HeightAt(z + .5f) - height) * 2f;
                Vector3 right = new Vector3(1f, -slope, -curve).normalized;
                Vector3 middle = new Vector3(center, height, z);
                vertices[i * 2] = middle - right * (roadWidth * .5f);
                vertices[i * 2 + 1] = middle + right * (roadWidth * .5f);
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (markingMesh != null && markingVertices != null)
            {
                for (int segment = 0; segment < segments; segment++)
                {
                    float z0 = startZ + segment * segmentLength;
                    bool showDash = Mathf.Repeat(distance - z0, 5.2f) <= 3.0f;
                    float z1 = z0 + segmentLength * .62f;
                    for (int divider = 1; divider < DynamicLaneCount; divider++)
                    {
                        int v = segment * 16 + (divider - 1) * 4;
                        if (!showDash)
                        {
                            Vector3 hidden = new Vector3(0f, -1000f, 0f);
                            markingVertices[v] = hidden;
                            markingVertices[v + 1] = hidden;
                            markingVertices[v + 2] = hidden;
                            markingVertices[v + 3] = hidden;
                            continue;
                        }
                        float offset = (divider - DynamicLaneCount * .5f) * LaneSpacing;
                        Vector3 a = new Vector3(CenterAt(z0) + offset, HeightAt(z0) + .025f, z0);
                        Vector3 b = new Vector3(CenterAt(z1) + offset, HeightAt(z1) + .025f, z1);
                        markingVertices[v] = a + Vector3.left * .035f;
                        markingVertices[v + 1] = a + Vector3.right * .035f;
                        markingVertices[v + 2] = b + Vector3.left * .035f;
                        markingVertices[v + 3] = b + Vector3.right * .035f;
                    }
                }
                // Reuse fixed-size buffers; avoid allocating vertex/index arrays every frame.
                markingMesh.vertices = markingVertices;
                markingMesh.RecalculateNormals();
                markingMesh.RecalculateBounds();
            }
        }
    }
}