using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    /// <summary>Unity-native endless-runner loop ported from the Three.js gameplay.</summary>
    public sealed class NeonGameManager : MonoBehaviour
    {
        public enum State { Menu, Running, Paused, Over }
        public event Action<int,int,int> HudChanged;
        public event Action<State> StateChanged;
        public NeonRunnerController runner;
        public NeonCosmeticStore store;
        public NeonAudioSettings audioSettings;
        public NeonAudioManager audioManager;
        public NeonEnvironmentController environment;
        public int CurrentLevel => level;
        public float CurrentSpeed => speed;
        public float startSpeed = 16f, maxSpeed = 35f;
        public int startingLives = 3;

        sealed class Item { public GameObject go; public string kind; public bool used; }
        readonly List<Item> items = new List<Item>();
        readonly Dictionary<string, Stack<GameObject>> itemPools = new Dictionary<string, Stack<GameObject>>();
        readonly float[] lanes = { -2.9f, 0f, 2.9f };
        static Material gemMaterial, blockMaterial, barrierMaterial, bootMaterial, magnetMaterial, guardMaterial, hazardAccentMaterial;
        State state = State.Menu;
        public bool IsRunning => state == State.Running;
        public bool IsPaused => state == State.Paused;
        public bool IsGameOver => state == State.Over;
        public int BestScore => best;
        public bool CanStartRun => state == State.Menu || state == State.Over;
        float score, elapsed, speed, spawn, invulnerable, bootTimer, magnetTimer, magnetDuration;
        int lives, gems, level = 1, best, collisionCount;
        int publishedScore = int.MinValue, publishedGems = int.MinValue, publishedLives = int.MinValue;
        GameObject pursuer;
        Transform pursuerVisual, pursuerGuard, pursuerDog;
        float pursuerDistance = 19f;
        bool magnetActive;
        bool pausedBySystem;

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (!runner) runner = FindObjectOfType<NeonRunnerController>();
            if (!store) store = FindObjectOfType<NeonCosmeticStore>();
            if (!audioSettings) audioSettings = FindObjectOfType<NeonAudioSettings>();
            if (!audioManager) audioManager = FindObjectOfType<NeonAudioManager>();
            if (!environment) environment = FindObjectOfType<NeonEnvironmentController>();
            best = PlayerPrefs.GetInt("neon-sprint-3d-best", 0);
        }
        void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                if (IsRunning)
                {
                    Pause();
                    pausedBySystem = true;
                }
                return;
            }

            if (pausedBySystem && IsPaused)
            {
                pausedBySystem = false;
                Resume();
            }
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && IsRunning)
            {
                Pause();
                pausedBySystem = true;
            }
            else if (focused && pausedBySystem && IsPaused)
            {
                pausedBySystem = false;
                Resume();
            }
        }

        void OnEnable() { if (store) store.AppearanceChanged += ApplyAppearance; }
        void OnDisable() { if (store) store.AppearanceChanged -= ApplyAppearance; }
        void ApplyAppearance(RunnerAppearance appearance) { if (runner) runner.ApplyAppearance(appearance); }
        void Start() { if (runner && store) runner.ApplyAppearance(store.Appearance); if (environment) environment.SetLevel(level); }

        public void StartRun()
        {
            Clear();
            if (pursuer) Destroy(pursuer);
            pursuer = null; pursuerVisual = null; pursuerGuard = null; pursuerDog = null; pursuerDistance = 19f;
            score = elapsed = 0f; gems = collisionCount = 0; level = 1;
            lives = startingLives; speed = startSpeed; spawn = .7f;
            invulnerable = 0f; bootTimer = UnityEngine.Random.Range(180f, 300f);
            magnetTimer = UnityEngine.Random.Range(95f, 150f); magnetDuration = 0f; magnetActive = false;
            if (runner) { runner.transform.position = new Vector3(0,0,3); runner.ResetToCenter(); }
            SetState(State.Running); Publish(true);
        }
        public void Pause() { if (state == State.Running) SetState(State.Paused); }
        public void Resume() { if (state == State.Paused) SetState(State.Running); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .04f);
            if (state != State.Running) { if (runner) runner.Tick(dt, false); return; }
            elapsed += dt;
            invulnerable = Mathf.Max(0f, invulnerable - dt);
            if (runner) runner.SetDamageFlash(invulnerable > 0f);
            speed = Mathf.Min(maxSpeed, startSpeed + elapsed * .22f + (level - 1) * .05f);
            score += dt * speed * 1.35f;
            int nextLevel = Mathf.FloorToInt(score / 1200f) + 1;
            if (nextLevel > level)
            {
                level = nextLevel;
                if (store) store.UpdateHighestLevel(level);
                if (environment) environment.SetLevel(level);
                if (audioManager) audioManager.Play("level");
            }
            if (runner) runner.Tick(dt, true);
            spawn -= dt;
            if (spawn <= 0f)
            {
                SpawnPattern();
                spawn = Mathf.Max(.95f, 1.55f - elapsed * .007f) + UnityEngine.Random.Range(0f,.48f);
            }
            bootTimer -= dt;
            if (bootTimer <= 0f) { Spawn("boot", lanes[UnityEngine.Random.Range(0,3)], -58f, 1.08f); bootTimer = UnityEngine.Random.Range(180f,300f); }
            magnetTimer -= dt;
            if (magnetTimer <= 0f) { Spawn("magnet", lanes[UnityEngine.Random.Range(0,3)], -54f, 1.12f); magnetTimer = UnityEngine.Random.Range(95f,150f); }
            if (magnetActive) { magnetDuration -= dt; if (magnetDuration <= 0f) magnetActive = false; }
            TickItems(dt);
            TickPursuer(dt);
            Publish();
        }

        void SpawnPattern()
        {
            int pattern = Mathf.FloorToInt(elapsed / 1.75f);
            int blocked = pattern == 0 ? 0 : pattern == 1 ? 2 : UnityEngine.Random.Range(0,3);
            string kind = pattern == 0 ? "block" : pattern == 1 ? "barrier" : (UnityEngine.Random.value > .5f ? "block" : "barrier");
            float z = -62f;
            Spawn(kind, lanes[blocked], z, 0f);
            // Occasionally add a second, staggered hazard after the opening section.
            // It occupies a different lane and leaves the third lane available.
            bool staggeredPair = elapsed > 12f && UnityEngine.Random.value > .78f;
            int secondBlocked = (blocked + 1) % 3;
            int gemLane = staggeredPair ? (blocked + 2) % 3 : (blocked + 1 + UnityEngine.Random.Range(0,2)) % 3;
            if (staggeredPair)
            {
                string secondKind = kind == "block" ? "barrier" : "block";
                Spawn(secondKind, lanes[secondBlocked], z - 10.5f, 0f);
            }
            if (UnityEngine.Random.value > .22f)
            {
                Spawn("gem", lanes[gemLane], z - 1f, 1.15f);
                if (UnityEngine.Random.value > .48f) Spawn("gem", lanes[gemLane], z - 4.2f, 1.15f);
                if (UnityEngine.Random.value > .65f) Spawn("gem", lanes[gemLane], z - 7.4f, 1.15f);
                if (staggeredPair && UnityEngine.Random.value > .45f)
                    Spawn("gem", lanes[gemLane], z - 11.8f, 1.15f);
            }
            if (!staggeredPair && UnityEngine.Random.value > .82f)
            {
                int sideLane = (blocked + 2) % 3;
                Spawn("gem", lanes[sideLane], z - 2.5f, 1.15f);
                Spawn("gem", lanes[sideLane], z - 5.5f, 1.15f);
            }
        }

        void Spawn(string kind, float x, float z, float y)
        {
            GameObject item = GetPooledItem(kind);
            item.name = kind;
            item.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.identity);
            item.SetActive(true);
            items.Add(new Item { go = item, kind = kind });
        }

        GameObject GetPooledItem(string kind)
        {
            if (itemPools.TryGetValue(kind, out Stack<GameObject> pool))
            {
                while (pool.Count > 0)
                {
                    GameObject pooled = pool.Pop();
                    if (pooled) return pooled;
                }
            }

            return CreateItemVisual(kind);
        }

        GameObject CreateItemVisual(string kind)
        {
            PrimitiveType type = kind == "gem" || kind == "magnet" ? PrimitiveType.Sphere : PrimitiveType.Cube;
            GameObject item = GameObject.CreatePrimitive(type);
            item.name = kind;
            item.transform.localScale =
                kind == "gem" ? Vector3.one * .38f :
                kind == "block" ? new Vector3(1.1f,1.36f,.93f) :
                kind == "barrier" ? new Vector3(1.37f,.65f,.73f) :
                kind == "boot" ? new Vector3(.55f,.32f,.72f) : Vector3.one * .58f;

            Material material =
                kind == "gem" ? SharedMaterial(ref gemMaterial,new Color(1f,.75f,.2f),.35f) :
                kind == "block" ? SharedMaterial(ref blockMaterial,new Color(.9f,.15f,.5f),.25f) :
                kind == "barrier" ? SharedMaterial(ref barrierMaterial,new Color(.2f,.8f,1f),.35f) :
                kind == "boot" ? SharedMaterial(ref bootMaterial,new Color(.25f,.75f,.55f),.4f) :
                SharedMaterial(ref magnetMaterial,new Color(.7f,.3f,1f),.55f);
            Renderer renderer = item.GetComponent<Renderer>();
            if (renderer && material) renderer.sharedMaterial = material;
            Collider collider = item.GetComponent<Collider>();
            if (collider) Destroy(collider);

            if (kind == "block")
            {
                Material accent = SharedMaterial(ref hazardAccentMaterial, new Color(1f,.78f,.24f), .45f);
                AddObstacleDetail(item.transform, "HazardWarningBand", new Vector3(0f,.12f,.49f), new Vector3(.82f,.16f,.035f), accent);
                AddObstacleDetail(item.transform, "HazardSideLightL", new Vector3(-.43f,0f,.49f), new Vector3(.07f,.92f,.035f), accent);
                AddObstacleDetail(item.transform, "HazardSideLightR", new Vector3(.43f,0f,.49f), new Vector3(.07f,.92f,.035f), accent);
            }
            else if (kind == "barrier")
            {
                Material accent = SharedMaterial(ref hazardAccentMaterial, new Color(1f,.78f,.24f), .45f);
                AddObstacleDetail(item.transform, "BarrierSupportL", new Vector3(-.53f,-.57f,0f), new Vector3(.13f,.62f,.16f), barrierMaterial);
                AddObstacleDetail(item.transform, "BarrierSupportR", new Vector3(.53f,-.57f,0f), new Vector3(.13f,.62f,.16f), barrierMaterial);
                AddObstacleDetail(item.transform, "BarrierReflector", new Vector3(0f,.02f,.38f), new Vector3(.92f,.13f,.035f), accent);
            }
            return item;
        }

        void AddObstacleDetail(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject detail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            detail.name = name;
            detail.transform.SetParent(parent, false);
            detail.transform.localPosition = position;
            detail.transform.localScale = scale;
            Renderer renderer = detail.GetComponent<Renderer>();
            if (renderer && material) renderer.sharedMaterial = material;
            Collider collider = detail.GetComponent<Collider>();
            if (collider) Destroy(collider);
        }

        static Material SharedMaterial(ref Material cached, Color color, float glow)
        {
            if (cached) return cached;
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            cached = new Material(shader); cached.color = color;
            if (cached.HasProperty("_EmissionColor"))
            {
                cached.EnableKeyword("_EMISSION");
                cached.SetColor("_EmissionColor", color * glow);
            }
            return cached;
        }

        void TickItems(float dt)
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                Item item = items[i];
                if (!item.go) { items.RemoveAt(i); continue; }
                Transform t = item.go.transform;
                t.position += Vector3.forward * speed * dt;
                if (item.kind == "gem" || item.kind == "boot" || item.kind == "magnet")
                    t.Rotate(Vector3.up, 150f * dt, Space.World);
                float px = runner ? runner.transform.position.x : 0f;
                float py = runner ? runner.transform.position.y : 0f;
                float zDistance = Mathf.Abs(t.position.z - 3f);
                bool laneMatch = Mathf.Abs(t.position.x - px) < .9f;
                if (!item.used && item.kind == "gem" && magnetActive && t.position.z < 3.7f && t.position.z > -22f)
                    laneMatch = true;
                if (!item.used && zDistance < (magnetActive && item.kind == "gem" ? 22f : .75f) && laneMatch)
                {
                    if (item.kind == "gem" && (magnetActive || Mathf.Abs(t.position.y - (py + 1.05f)) < 1f))
                    {
                        item.used = true; gems++; score += 50f;
                        if (store) store.AddEarnedCrystals(1);
                        if (audioManager) audioManager.Play("gem");
                        Remove(i); continue;
                    }
                    if (item.kind == "boot" && Mathf.Abs(t.position.y - (py + 1.05f)) < 1.2f)
                    {
                        item.used = true;
                        if (runner) runner.BoostJump();
                        if (audioManager) audioManager.Play("pickup");
                        score += 100f; Remove(i); continue;
                    }
                    if (item.kind == "magnet" && Mathf.Abs(t.position.y - (py + 1.05f)) < 1.2f)
                    {
                        item.used = true; magnetActive = true; magnetDuration = 12f;
                        if (audioManager) audioManager.Play("pickup");
                        Remove(i); continue;
                    }
                    if (item.kind == "block" || item.kind == "barrier")
                    {
                        item.used = true;
                        bool obstacleHit = item.kind == "block" ? py < .88f : !runner || !runner.IsSliding;
                        if (obstacleHit && invulnerable <= 0f) Hit();
                    }
                }
                if (t.position.z > 5f) Remove(i);
            }
        }

        void CreatePursuer()
        {
            if (pursuer) return;
            pursuer = new GameObject("GuardAndDogChase");
            pursuerVisual = pursuer.transform;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Guard"; body.transform.SetParent(pursuerVisual,false);
            pursuerGuard = body.transform;
            body.transform.localPosition = new Vector3(0,.85f,-.4f);
            body.transform.localScale = new Vector3(.65f,.9f,.55f);
            var renderer = body.GetComponent<Renderer>();
            if (renderer) renderer.sharedMaterial = SharedMaterial(ref guardMaterial,new Color(.16f,.2f,.27f),.12f);
            var dog = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            dog.name = "Dog"; dog.transform.SetParent(pursuerVisual,false);
            pursuerDog = dog.transform;
            dog.transform.localPosition = new Vector3(.72f,.32f,.2f);
            dog.transform.localScale = new Vector3(.42f,.38f,.62f);
            if (renderer && dog.GetComponent<Renderer>()) dog.GetComponent<Renderer>().sharedMaterial = renderer.sharedMaterial;
            foreach (Collider c in pursuer.GetComponentsInChildren<Collider>()) Destroy(c);
        }

        void TickPursuer(float dt)
        {
            if (!pursuer) return;
            pursuerDistance = Mathf.MoveTowards(pursuerDistance, 5.5f, dt * (.16f + collisionCount * .16f));
            Vector3 target = runner ? runner.transform.position + new Vector3(0,0,-pursuerDistance) : new Vector3(0,0,-pursuerDistance);
            pursuer.transform.position = Vector3.Lerp(pursuer.transform.position,target,1f-Mathf.Exp(-3f*dt));
            if (pursuerVisual) pursuerVisual.localRotation = Quaternion.Euler(0,Mathf.Sin(elapsed*7f)*2f,0);
            // Lightweight chase animation: keep the pursuers visibly running without
            // creating per-frame objects or requiring a heavyweight animation rig.
            if (pursuerGuard)
            {
                Vector3 guardPose = pursuerGuard.localPosition;
                guardPose.y = .85f + Mathf.Abs(Mathf.Sin(elapsed * 11f)) * .09f;
                pursuerGuard.localPosition = guardPose;
                pursuerGuard.localRotation = Quaternion.Euler(Mathf.Sin(elapsed * 11f) * 5f, 0f, 0f);
            }
            if (pursuerDog)
            {
                Vector3 dogPose = pursuerDog.localPosition;
                dogPose.y = .32f + Mathf.Abs(Mathf.Sin(elapsed * 15f + .7f)) * .13f;
                pursuerDog.localPosition = dogPose;
                pursuerDog.localRotation = Quaternion.Euler(Mathf.Sin(elapsed * 15f) * 8f, Mathf.Sin(elapsed * 5f) * 9f, 0f);
            }
        }

        void Hit()
        {
            if (audioSettings) audioSettings.Vibrate();
            lives--; collisionCount++; invulnerable = 1.25f;
            if (audioManager) audioManager.Play(lives <= 0 ? "over" : "hit");
            score = Mathf.Max(0f,score-100f);
            CreatePursuer();
            if (lives <= 0)
            {
                best = Mathf.Max(best,Mathf.FloorToInt(score));
                PlayerPrefs.SetInt("neon-sprint-3d-best",best); PlayerPrefs.Save();
                SetState(State.Over);
            }
        }
        void ReleaseItem(GameObject item, string kind)
        {
            if (!item) return;
            item.SetActive(false);
            item.transform.rotation = Quaternion.identity;
            if (!itemPools.TryGetValue(kind, out Stack<GameObject> pool))
            {
                pool = new Stack<GameObject>();
                itemPools.Add(kind, pool);
            }
            pool.Push(item);
        }

        void Remove(int index)
        {
            Item item = items[index];
            ReleaseItem(item.go, item.kind);
            items.RemoveAt(index);
        }

        void Clear()
        {
            foreach (Item item in items) ReleaseItem(item.go, item.kind);
            items.Clear();
        }
        void SetState(State value) { state = value; StateChanged?.Invoke(value); }
        void Publish(bool force = false)
        {
            int currentScore = Mathf.FloorToInt(score);
            if (!force && currentScore == publishedScore && gems == publishedGems && lives == publishedLives) return;
            publishedScore = currentScore;
            publishedGems = gems;
            publishedLives = lives;
            HudChanged?.Invoke(currentScore, gems, lives);
        }
    }
}
