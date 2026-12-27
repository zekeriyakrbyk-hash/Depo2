using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    public sealed class NeonGameManager : MonoBehaviour
    {
        public enum State { Menu, Running, Paused, Over }
        public event Action<int,int,int> HudChanged;
        public event Action<State> StateChanged;

        public NeonRunnerController runner;
        public NeonRunnerAbilities abilities;
        public NeonCosmeticStore store;
        public NeonTrackController track;
        public NeonStageEnvironment stageEnvironment;
        NeonDynamicMusicController dynamicMusic;
        NeonDailyChallengeManager dailyChallenges;
        float dailyDistanceRemainder;
                public event Action<int,string> StageChanged;
        public int CurrentStageNumber => stageIndex + 1;
        public int UnlockedStage => PlayerPrefs.GetInt("neon-unlocked-stage", 1);
        public string CurrentStageName => NeonStageEnvironment.GetStageName(stageIndex);
        [Min(1f)] public float startSpeed = 16f;
        [Min(1f)] public float maxSpeed = 35f;
        [Min(1)] public int startingLives = 2;

        sealed class Item
        {
            public GameObject go;
            public string kind;
            public bool used;
            public float laneOffset;
            public float heightOffset;
            public float previousZ;
            public float previousX;
        }

        readonly List<Item> items = new List<Item>();
        float LaneOffset(int index) { return track ? track.LaneOffset(index) : (index - 2) * 1.65f; }
        int LaneCount => track ? track.LaneCount : 5;
        // Reuse pickup/obstacle materials instead of allocating a new GPU material on every spawn.
        static readonly Dictionary<string, Material> SharedMaterials = new Dictionary<string, Material>();
        State state = State.Menu;
        public bool IsRunning => state == State.Running;
        public State CurrentState => state;
        public bool CanStartRun => state == State.Menu || state == State.Over;
        public int BestScore => best;
        public int CurrentScore => Mathf.FloorToInt(score);
        public const int StageCoreTarget = 5;
        public int StageCoresCollected => stageCores;
        public string StoryObjective => "Sinyal çekirdeği: "+stageCores+"/"+StageCoreTarget;

        float score, elapsed, stageElapsed, speed, spawn, invulnerable, slowTimer;
        float previousRunnerX;
        int lives, gems, level = 1, best, stageIndex, stageCores, bankedRunScore;
        bool rewardedContinueUsed;
        const float StageAcceleration = 0.38f;

        void Awake()
        {
            if (!runner) runner = FindFirstObjectByType<NeonRunnerController>();
            if (!store) store = FindFirstObjectByType<NeonCosmeticStore>();
            if (store) store.AppearanceChanged += OnAppearanceChanged;
            if (!track) track = FindFirstObjectByType<NeonTrackController>();
            if (!stageEnvironment) stageEnvironment = FindFirstObjectByType<NeonStageEnvironment>();
            dynamicMusic = GetComponent<NeonDynamicMusicController>();
            if (!dynamicMusic) dynamicMusic = gameObject.AddComponent<NeonDynamicMusicController>();
            dailyChallenges = FindFirstObjectByType<NeonDailyChallengeManager>();
            if (!dailyChallenges) dailyChallenges = gameObject.AddComponent<NeonDailyChallengeManager>();
            if (stageEnvironment) stageEnvironment.Initialize(track);
            if (runner && !abilities) abilities = runner.GetComponent<NeonRunnerAbilities>();
            if (runner && !abilities) abilities = runner.gameObject.AddComponent<NeonRunnerAbilities>();
            best = PlayerPrefs.GetInt("neon-sprint-3d-best", 0);
        }

        void Start()
        {
            if (runner && store) runner.ApplyAppearance(store.Appearance);
        }

        void OnDestroy()
        {
            if (store) store.AppearanceChanged -= OnAppearanceChanged;
        }

        void OnAppearanceChanged(RunnerAppearance appearance)
        {
            if (runner && appearance != null) runner.ApplyAppearance(appearance);
        }

        public void StartRun()
        {
            if (dailyChallenges) dailyChallenges.RecordActiveDay();
            Clear();
            if (track) track.ResetTrack();
            score = elapsed = stageElapsed = 0f;
            dailyDistanceRemainder = 0f;
                        if (dynamicMusic) { dynamicMusic.SetStage(0); dynamicMusic.SetSpeed(startSpeed, maxSpeed); }
            gems = 0;
            stageCores = 0;
            bankedRunScore = 0;
            level = 1;
            stageIndex = 0;
            if (stageEnvironment) stageEnvironment.SetStage(stageIndex);
            if (dynamicMusic) { dynamicMusic.SetStage(stageIndex); dynamicMusic.SetSpeed(startSpeed, maxSpeed); }
            lives = startingLives;
            rewardedContinueUsed = false;
            speed = startSpeed;
            spawn = 0.7f;
            invulnerable = 0f;
            slowTimer = 0f;
            if (abilities) abilities.ResetAbilities();
            if (runner)
            {
                runner.track = track;
                runner.transform.position = new Vector3(track ? track.CenterAt(3f) : 0f, track ? track.HeightAt(3f) : 0f, 3f);
                runner.ResetToCenter();
                previousRunnerX = runner.transform.position.x;
            }
            else previousRunnerX = 0f;
            SetState(State.Running);
            Publish();
        }

        public bool CanRewardedContinue => state == State.Over && !rewardedContinueUsed;

        public bool ContinueAfterRewardedAd()
        {
            if (!CanRewardedContinue) return false;
            rewardedContinueUsed = true;
            lives = 1;
            invulnerable = 3f;
            slowTimer = 1.5f;
            spawn = 1.2f;
            Clear();
            SetState(State.Running);
            Publish();
            return true;
        }

        public void Pause() { if (state == State.Running) SetState(State.Paused); }
        public void Resume() { if (state == State.Paused) SetState(State.Running); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.04f);
            if (state != State.Running)
            {
                if (runner) runner.Tick(dt, false);
                return;
            }

            elapsed += dt;
            stageElapsed += dt;
            invulnerable = Mathf.Max(0f, invulnerable - dt);
            if (abilities) abilities.Tick(dt);
            slowTimer = Mathf.Max(0f, slowTimer - dt);
            float stageStartSpeed = Mathf.Min(startSpeed + stageIndex * 0.7f, 23f);
            float stageTargetSpeed = Mathf.Min(maxSpeed + stageIndex * 1.5f, 50f);
            float normalSpeed = Mathf.Min(stageTargetSpeed, stageStartSpeed + stageElapsed * StageAcceleration);
            speed = normalSpeed * (slowTimer > 0f ? 0.68f : 1f);
            score += dt * speed * 1.35f;
            dailyDistanceRemainder += speed * dt;
            int wholeMetres = Mathf.FloorToInt(dailyDistanceRemainder);
            if (wholeMetres > 0 && dailyChallenges) { dailyChallenges.RecordDistance(wholeMetres); dailyDistanceRemainder -= wholeMetres; }
            if (dynamicMusic) dynamicMusic.SetSpeed(speed, stageTargetSpeed);
            if (track) track.Advance(speed * dt);
            if (normalSpeed >= stageTargetSpeed && slowTimer <= 0f && stageCores >= StageCoreTarget)
            {
                CompleteStage();
                stageStartSpeed = Mathf.Min(startSpeed + stageIndex * 0.7f, 23f);
                stageTargetSpeed = Mathf.Min(maxSpeed + stageIndex * 1.5f, 50f);
                normalSpeed = stageStartSpeed;
                speed = normalSpeed;
            }
            if (stageEnvironment) stageEnvironment.Tick(speed, dt);

            level = stageIndex + 1;

            if (runner) runner.Tick(dt, true);
            spawn -= dt;
            if (spawn <= 0f)
            {
                SpawnPattern();
                spawn = Mathf.Clamp(26f / Mathf.Max(12f, speed), 0.62f, 1.55f) + UnityEngine.Random.Range(0f, 0.18f);
            }

            TickItems(dt);
            Publish();
        }

        void CompleteStage()
        {
            // Remove pickups and hazards from the previous environment before building the next stage.
            // Otherwise old-stage objects can remain visible and collide after the scenery changes.
            Clear();
            spawn = 1.0f;
            BankRunScore();
            stageIndex++;
            level = stageIndex + 1;
            stageElapsed = 0f;
            stageCores = 0;
            if (dailyChallenges) dailyChallenges.RecordStages(1);
            int unlocked = Mathf.Max(UnlockedStage, level);
            PlayerPrefs.SetInt("neon-unlocked-stage", unlocked);
            PlayerPrefs.Save();
            if (store) store.UpdateHighestLevel(level);
            if (stageEnvironment) stageEnvironment.SetStage(stageIndex);
            if (dynamicMusic) dynamicMusic.SetStage(stageIndex);
            StageChanged?.Invoke(level, CurrentStageName);
        }

        void SpawnPattern()
        {
            int laneCount = LaneCount;
            int blockedLane = UnityEngine.Random.Range(0, laneCount);
            float z = -48f;

            // Two separated hazards make each wave feel fuller while leaving at least
            // one clear route for the player and a guaranteed crystal line.
            int secondBlockedLane = laneCount > 2
                ? (blockedLane + UnityEngine.Random.Range(1, laneCount)) % laneCount
                : blockedLane;
            Spawn("block", LaneOffset(blockedLane), z, 0.7f);
            if (secondBlockedLane != blockedLane)
                Spawn("block", LaneOffset(secondBlockedLane), z - 8f, 0.7f);

            List<int> safeLanes = new List<int>();
            for (int lane = 0; lane < laneCount; lane++)
                if (lane != blockedLane && lane != secondBlockedLane)
                    safeLanes.Add(lane);

            int gemLane = safeLanes.Count > 0
                ? safeLanes[UnityEngine.Random.Range(0, safeLanes.Count)]
                : (blockedLane + 1) % laneCount;

            // Every wave includes a reachable crystal line so stage progression
            // cannot stall when the player avoids optional hazards.
            for (int i = 0; i < 3; i++)
                Spawn("gem", LaneOffset(gemLane), z - 1f - i * 3.2f, 1.15f);

            if (UnityEngine.Random.value > 0.58f)
            {
                int barrierLane = safeLanes.Count > 1
                    ? safeLanes[UnityEngine.Random.Range(0, safeLanes.Count)]
                    : gemLane;
                Spawn("barrier", LaneOffset(barrierLane), z - 19f, 0.45f);
            }

            float specialRoll = UnityEngine.Random.value;
            int specialLane = UnityEngine.Random.Range(0, laneCount);
            if (specialRoll > 0.975f) Spawn("flight", LaneOffset(specialLane), z - 38f, 1.15f);
            else if (specialRoll > 0.94f) Spawn("longjump", LaneOffset(specialLane), z - 32f, 1.05f);
            else if (specialRoll > 0.87f) Spawn(UnityEngine.Random.value > 0.5f ? "magnet" : "shoes", LaneOffset(specialLane), z - 24f, 1.05f);
        }

        void Spawn(string kind, float x, float z, float y)
        {
            bool orb = kind == "gem" || kind == "magnet" || kind == "flight" || kind == "longjump";
            GameObject go = GameObject.CreatePrimitive(orb ? PrimitiveType.Sphere : PrimitiveType.Cube);
            go.name = kind;
            go.transform.position = new Vector3((track ? track.CenterAt(z) : 0f) + x, (track ? track.HeightAt(z) : 0f) + y, z);

            if (kind == "gem") go.transform.localScale = Vector3.one * 0.38f;
            else if (kind == "magnet" || kind == "flight" || kind == "longjump") go.transform.localScale = Vector3.one * 0.62f;
            else if (kind == "shoes") go.transform.localScale = new Vector3(0.72f, 0.42f, 0.85f);
            else if (kind == "block") go.transform.localScale = new Vector3(1.1f, 1.36f, 0.93f);
            else go.transform.localScale = new Vector3(1.37f, 0.65f, 0.73f);

            var renderer = go.GetComponent<Renderer>();
            if (renderer)
                renderer.sharedMaterial = GetSharedMaterial(kind);

            var collider = go.GetComponent<Collider>();
            if (collider) Destroy(collider);
            var stageVisual = go.AddComponent<NeonStageObstacleVisual>();
            stageVisual.Configure(kind, stageIndex);
            items.Add(new Item { go = go, kind = kind, laneOffset = x, heightOffset = y,
                previousZ = z, previousX = go.transform.position.x });
        }

        Material GetSharedMaterial(string kind)
        {
            if (SharedMaterials.TryGetValue(kind, out Material cached) && cached)
                return cached;

            Material keepMaterial = Resources.Load<Material>("Keep");
            Shader shader = keepMaterial != null ? keepMaterial.shader : null;
            if (!shader) shader = Shader.Find("Standard");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
            {
                Debug.LogError("[NeonGame] No included shader found; obstacle uses Unity's default material.");
                return null;
            }

            var material = new Material(shader);
            material.name = "Neon_" + kind;
            material.color = kind == "gem" ? new Color(1f, 0.75f, 0.2f)
                : kind == "magnet" ? new Color(0.2f, 0.85f, 1f)
                : kind == "flight" ? new Color(0.65f, 0.45f, 1f)
                : kind == "longjump" ? new Color(1f, 0.45f, 0.15f)
                : kind == "shoes" ? new Color(0.3f, 1f, 0.55f)
                : new Color(0.9f, 0.15f, 0.5f);
            SharedMaterials[kind] = material;
            return material;
        }

        void TickItems(float dt)
        {
            float playerX = runner ? runner.transform.position.x : 0f;
            float playerY = runner ? runner.transform.position.y : 0f;
            float playerGround = track ? track.HeightAt(3f) : 0f;
            float playerJumpHeight = playerY - playerGround;

            for (int i = items.Count - 1; i >= 0; i--)
            {
                Item item = items[i];
                if (!item.go) { items.RemoveAt(i); continue; }

                Transform itemTransform = item.go.transform;
                float previousZ = item.previousZ;
                float previousX = item.previousX;
                itemTransform.position += Vector3.forward * speed * dt;
                if (track)
                {
                    Vector3 itemPosition = itemTransform.position;
                    itemPosition.x = track.CenterAt(itemPosition.z) + item.laneOffset;
                    itemPosition.y = track.HeightAt(itemPosition.z) + item.heightOffset;
                    itemTransform.position = itemPosition;
                }
                float currentZ = itemTransform.position.z;
                float currentX = itemTransform.position.x;
                float dz = Mathf.Abs(currentZ - 3f);
                float dx = Mathf.Abs(currentX - playerX);
                bool crossedPlayer = previousZ <= 3f && currentZ >= 3f;
                float crossingX = currentX;
                if (crossedPlayer && currentZ > previousZ)
                {
                    float crossingT = Mathf.Clamp01((3f - previousZ) / (currentZ - previousZ));
                    crossingX = Mathf.Lerp(previousX, currentX, crossingT);
                }
                float crossingTForPlayer = crossedPlayer && currentZ > previousZ
                    ? Mathf.Clamp01((3f - previousZ) / (currentZ - previousZ)) : 1f;
                float crossingPlayerX = Mathf.Lerp(previousRunnerX, playerX, crossingTForPlayer);
                float crossingDx = Mathf.Abs(crossingX - crossingPlayerX);
                bool magnetPull = item.kind == "gem" && abilities && abilities.MagnetActive
                    && dz < 10f && dx < 6f;
                // Test the interpolated position at the exact player-depth crossing. This avoids
                // missing pickups or hazards when a fast item travels several metres per frame.
                bool contact = (crossedPlayer && crossingDx < 1.05f) || magnetPull;

                if (!item.used && contact)
                {
                    if (item.kind == "gem" && (magnetPull || Mathf.Abs(item.heightOffset - (playerJumpHeight + 1.05f)) < 1f))
                    {
                        CollectGem(i);
                        continue;
                    }

                    if (item.kind == "magnet")
                    {
                        if (abilities) abilities.ActivateMagnet();
                        Remove(i);
                        continue;
                    }

                    if (item.kind == "shoes")
                    {
                        if (abilities) abilities.ActivateShoeShield();
                        invulnerable = Mathf.Max(invulnerable, 5f);
                        Remove(i);
                        continue;
                    }

                    if (item.kind == "longjump")
                    {
                        if (abilities) abilities.ActivateLongJump();
                        Remove(i);
                        continue;
                    }

                    if (item.kind == "flight")
                    {
                        if (abilities) abilities.ActivateFlight();
                        Remove(i);
                        continue;
                    }

                    if (item.kind == "block" && playerJumpHeight < 1.45f && invulnerable <= 0f)
                    {
                        item.used = true;
                        Hit();
                    }
                    else if (item.kind == "barrier" && playerJumpHeight < 0.82f
                        && !(abilities && abilities.IsSliding) && invulnerable <= 0f)
                    {
                        item.used = true;
                        Hit();
                    }
                }

                item.previousZ = itemTransform.position.z;
                item.previousX = itemTransform.position.x;
                if (itemTransform.position.z > 5f) Remove(i);
            }

            // Keep the previous player position for swept collision checks on the next frame.
            previousRunnerX = playerX;
        }

        void CollectGem(int index)
        {
            gems++;
            stageCores++;
            score += 50f;
            if (store) store.AddEarnedCrystals(1);
            if (dailyChallenges) dailyChallenges.RecordGems(1);
            Remove(index);
        }

        void Hit()
        {
            lives = Mathf.Max(0, lives - 1);
            invulnerable = 1.35f;
            score = Mathf.Max(0f, score - 100f);
            // First collision slows the runner briefly; the second ends the run.
            slowTimer = lives > 0 ? 2.8f : 0f;
            if (lives <= 0)
            {
                BankRunScore();
                int completedScore = Mathf.FloorToInt(score);
                int previousBest = best;
                best = Mathf.Max(best, completedScore);
                if (best > previousBest)
                {
#if UNITY_ANDROID && !UNITY_EDITOR
                    var notificationManager = FindFirstObjectByType<NeonNotificationManager>();
                    if (notificationManager != null) notificationManager.NotifyNewRecord(best);
#endif
                }
                if (dailyChallenges) dailyChallenges.SubmitRun(completedScore);
                PlayerPrefs.SetInt("neon-sprint-3d-best", best);
                PlayerPrefs.Save();
                SetState(State.Over);
            }
        }

        void BankRunScore()
        {
            int current=Mathf.Max(0,Mathf.FloorToInt(score));
            int earned=Mathf.Max(0,current-bankedRunScore);
            if(earned>0&&store)store.RecordRunScore(earned);
            bankedRunScore=current;
        }

        void Remove(int index)
        {
            if (items[index].go) Destroy(items[index].go);
            items.RemoveAt(index);
        }

        void Clear()
        {
            foreach (Item item in items)
                if (item.go) Destroy(item.go);
            items.Clear();
        }

        void SetState(State next)
        {
            if (state == next) return;
            state = next;
            if (dynamicMusic) dynamicMusic.SetRunState(state == State.Running);
            StateChanged?.Invoke(state);
        }

        void Publish() { HudChanged?.Invoke(Mathf.FloorToInt(score), gems, lives); }
    }
}
