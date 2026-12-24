using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    /// <summary>Recycles roadside scenery and lane markings so the runner world visibly moves.</summary>
    public sealed class NeonEnvironmentScroller : MonoBehaviour
    {
        public bool bambooForest;
        public float buildingSpeedFactor = .34f;
        const float FrontLimit = 28f;
        const float RecycleDistance = 162f;
        readonly List<Transform> slowRows = new List<Transform>();
        readonly List<Transform> fastMarks = new List<Transform>();
        NeonGameManager manager;
        float managerLookupTimer;
        const float ManagerLookupInterval = 2f;
        static Material buildingA, buildingB, roadMark, lampMetal, lampGlow, bambooMat, leafMat;

        static Material Mat(ref Material cached, Color color, float emission = 0f)
        {
            if (cached) return cached;
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            cached = new Material(shader) { color = color };
            if (emission > 0f && cached.HasProperty("_EmissionColor"))
            {
                cached.EnableKeyword("_EMISSION");
                cached.SetColor("_EmissionColor", color * emission);
            }
            return cached;
        }

        void Awake()
        {
            manager = FindObjectOfType<NeonGameManager>();
            BuildScenery();
        }

        GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            Renderer renderer = item.GetComponent<Renderer>();
            if (renderer && material) renderer.sharedMaterial = material;
            Collider collider = item.GetComponent<Collider>();
            if (collider) Destroy(collider);
            return item;
        }

        void BuildScenery()
        {
            if (bambooForest)
            {
                bambooMat = Mat(ref bambooMat, new Color(.28f,.48f,.22f));
                leafMat = Mat(ref leafMat, new Color(.18f,.42f,.20f));
            }
            else
            {
                buildingA = Mat(ref buildingA, new Color(.18f,.28f,.38f));
                buildingB = Mat(ref buildingB, new Color(.20f,.37f,.38f));
                lampMetal = Mat(ref lampMetal, new Color(.22f,.25f,.29f));
                lampGlow = Mat(ref lampGlow, new Color(.86f,.78f,.57f), .8f);
            }
            roadMark = Mat(ref roadMark, new Color(.78f,.84f,.81f), .12f);

            for (int i = 0; i < 9; i++)
            {
                float z = -130f + i * 18f;
                var row = new GameObject("MovingSceneryRow_" + i).transform;
                row.SetParent(transform, false);
                row.localPosition = new Vector3(0f,0f,z);
                if (bambooForest) BuildBambooRow(row, i);
                else BuildCityRow(row, i);
                slowRows.Add(row);
            }

            for (int i = 0; i < 16; i++)
            {
                float z = -112f + i * 10f;
                var mark = new GameObject("MovingLaneMarks_" + i).transform;
                mark.SetParent(transform, false);
                mark.localPosition = new Vector3(0f,0f,z);
                Part("LaneMarkLeft", PrimitiveType.Cube, mark, new Vector3(-1.45f,-.055f,0f), new Vector3(.07f,.025f,3.6f), roadMark);
                Part("LaneMarkRight", PrimitiveType.Cube, mark, new Vector3(1.45f,-.055f,0f), new Vector3(.07f,.025f,3.6f), roadMark);
                fastMarks.Add(mark);
            }
        }

        void BuildCityRow(Transform row, int index)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (9.2f + (index % 3) * .55f);
                float height = 7f + (index % 4) * 2f;
                Part("Building", PrimitiveType.Cube, row, new Vector3(x,height * .5f - .2f,0f),
                    new Vector3(4.2f,height,10f), index % 2 == 0 ? buildingA : buildingB);
                Part("StreetLampPole", PrimitiveType.Cylinder, row, new Vector3(side * 6.5f,2.4f,2f),
                    new Vector3(.07f,2.4f,.07f), lampMetal);
                Part("StreetLampArm", PrimitiveType.Cube, row, new Vector3(side * 6.15f,4.65f,2f),
                    new Vector3(.75f,.07f,.07f), lampMetal);
                Part("StreetLamp", PrimitiveType.Sphere, row, new Vector3(side * 5.82f,4.55f,2f),
                    Vector3.one * .22f, lampGlow);
            }
        }

        void BuildBambooRow(Transform row, int index)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int stalk = 0; stalk < 2; stalk++)
                {
                    float x = side * (8.2f + stalk * .8f);
                    float height = 7.5f + ((index + stalk) % 3);
                    Part("BambooStem", PrimitiveType.Cylinder, row, new Vector3(x,height * .5f,stalk * 1.2f),
                        new Vector3(.16f,height * .5f,.16f), bambooMat);
                    Part("BambooCanopy", PrimitiveType.Sphere, row, new Vector3(x,height + .8f,stalk * 1.2f),
                        new Vector3(2.2f,1.1f,1.8f), leafMat);
                }
            }
        }

        void Update()
        {
            if (manager == null)
            {
                managerLookupTimer -= Time.unscaledDeltaTime;
                if (managerLookupTimer > 0f) return;
                managerLookupTimer = ManagerLookupInterval;
                manager = FindObjectOfType<NeonGameManager>();
                if (manager == null) return;
            }

            if (!manager.IsRunning) return;
            float dt = Mathf.Min(Time.deltaTime,.04f);
            float speed = manager.CurrentSpeed;
            for (int i = 0; i < slowRows.Count; i++)
            {
                Transform row = slowRows[i];
                if (!row) continue;
                // Move and recycle in the same coordinate space. This remains
                // correct if a scene designer later positions or rotates the scenery root.
                Vector3 rowPosition = row.localPosition;
                rowPosition.z += speed * buildingSpeedFactor * dt;
                if (rowPosition.z > FrontLimit) rowPosition.z -= RecycleDistance;
                row.localPosition = rowPosition;
            }
            for (int i = 0; i < fastMarks.Count; i++)
            {
                Transform mark = fastMarks[i];
                if (!mark) continue;
                Vector3 markPosition = mark.localPosition;
                markPosition.z += speed * dt;
                if (markPosition.z > FrontLimit) markPosition.z -= 160f;
                mark.localPosition = markPosition;
            }
        }
    }
}
