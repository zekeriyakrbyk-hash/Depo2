using UnityEngine;

namespace NeonSprint
{
    /// <summary>
    /// Keyboard and mobile swipe input for the Unity runner.
    /// Left/right changes lanes, up jumps, down slides.
    /// </summary>
    public sealed class NeonInputController : MonoBehaviour
    {
        public NeonGameManager manager;
        public NeonRunnerController runner;
        public NeonRunnerAbilities abilities;
        [Min(10f)] public float swipeThreshold = 55f;
        [Range(0.15f, 0.6f)] public float tiltThreshold = 0.32f;
        [Range(0.05f, 0.25f)] public float tiltReleaseThreshold = 0.14f;
        public float tiltFilterSpeed = 7f;
        float filteredTilt;
        bool tiltArmed = true;
        float lastTiltMove;

#if ENABLE_LEGACY_INPUT_MANAGER
        int activeFingerId = -1;
        Vector2 touchStart;
#endif

        void Awake()
        {
            if (!manager) manager = FindObjectOfType<NeonGameManager>();
            if (!runner) runner = FindObjectOfType<NeonRunnerController>();
            if (runner && !abilities) abilities = runner.GetComponent<NeonRunnerAbilities>();
        }

        void Update()
        {
            if (!manager || !runner) return;

            if (manager.CanStartRun)
            {
#if ENABLE_LEGACY_INPUT_MANAGER
                if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
                    manager.StartRun();
                else if (Input.GetMouseButtonDown(0))
                    manager.StartRun();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
                activeFingerId = -1;
#endif
                return;
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!manager.IsRunning) { activeFingerId = -1; return; }
#else
            if (!manager.IsRunning) return;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
                MoveOnScreen(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
                MoveOnScreen(1);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) ||
                Input.GetKeyDown(KeyCode.Space))
                runner.Jump();
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
                Slide();

            HandleTouch();
            HandleTilt();
#endif
        }

        void HandleTilt()
        {
            float raw = Input.acceleration.x;
            filteredTilt = Mathf.Lerp(filteredTilt, raw, 1f - Mathf.Exp(-tiltFilterSpeed * Time.deltaTime));
            if (Mathf.Abs(filteredTilt) <= tiltReleaseThreshold) tiltArmed = true;
            if (!tiltArmed || Time.unscaledTime - lastTiltMove < 0.24f) return;
            if (filteredTilt >= tiltThreshold)
            {
                MoveOnScreen(1);
                tiltArmed = false;
                lastTiltMove = Time.unscaledTime;
            }
            else if (filteredTilt <= -tiltThreshold)
            {
                MoveOnScreen(-1);
                tiltArmed = false;
                lastTiltMove = Time.unscaledTime;
            }
        }

        // Map screen-left/right to world lanes using the active camera orientation.
        void MoveOnScreen(int screenDirection)
        {
            if (screenDirection == 0) return;
            Camera cam = Camera.main;
            Vector3 roadRight = runner.track ? runner.track.RoadRightAt(3f) : Vector3.right;
            float screenRightOnRoad = cam ? Vector3.Dot(cam.transform.right, roadRight) : 1f;
            int laneDirection = screenDirection * (screenRightOnRoad < 0f ? -1 : 1);
            runner.MoveLane(laneDirection);
        }

        void Slide()
        {
            if (abilities) abilities.BeginSlide();
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        void HandleTouch()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && activeFingerId == -1)
                {
                    activeFingerId = touch.fingerId;
                    touchStart = touch.position;
                    continue;
                }

                if (touch.fingerId != activeFingerId) continue;

                if (touch.phase == TouchPhase.Ended)
                {
                    Vector2 delta = touch.position - touchStart;
                    if (Mathf.Abs(delta.x) >= swipeThreshold && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                        MoveOnScreen(delta.x < 0f ? -1 : 1);
                    else if (delta.y >= swipeThreshold)
                        runner.Jump();
                    else if (delta.y <= -swipeThreshold)
                        Slide();
                    // A plain tap is intentionally ignored. On-screen GUI buttons
                    // already handle SOL/SAĞ/ZIPLA/KAY; treating every short tap
                    // as a jump caused accidental jumps after pressing a lane button.
                    activeFingerId = -1;
                    break;
                }

                if (touch.phase == TouchPhase.Canceled)
                {
                    activeFingerId = -1;
                    break;
                }
            }
        }
#endif

        void OnGUI()
        {
            if (manager == null) return;

            if (manager.CanStartRun)
            {
                float width = Mathf.Min(Screen.width * 0.72f, 360f);
                float height = Mathf.Clamp(Screen.height * 0.075f, 48f, 68f);
                float safeBottom = Screen.safeArea.yMin;
                float startY = Mathf.Min(Screen.height * 0.70f,
                    Screen.height - safeBottom - height - 12f);
                var startRect = new Rect((Screen.width - width) * 0.5f,
                    startY, width, height);
                if (GUI.Button(startRect, "OYUNA BASLA / YENIDEN BASLA"))
                    manager.StartRun();
                return;
            }

            if (!manager.IsRunning) return;

            // Four large touch buttons stay inside the phone's safe area.
            float gap = Mathf.Clamp(Screen.width * 0.018f, 5f, 12f);
            float buttonWidth = Mathf.Min(112f, (Screen.width - gap * 5f) / 4f);
            float buttonHeight = Mathf.Clamp(Screen.height * 0.075f, 48f, 70f);
            float totalWidth = buttonWidth * 4f + gap * 3f;
            float startX = (Screen.width - totalWidth) * 0.5f;
            float y = Screen.height - Screen.safeArea.yMin - buttonHeight - 12f;
            int oldFontSize = GUI.skin.button.fontSize;
            GUI.skin.button.fontSize = Mathf.Clamp(Mathf.RoundToInt(buttonHeight * 0.28f), 12, 22);

            if (GUI.Button(new Rect(startX, y, buttonWidth, buttonHeight), "SOL"))
                MoveOnScreen(-1);
            if (GUI.Button(new Rect(startX + buttonWidth + gap, y, buttonWidth, buttonHeight), "SAĞ"))
                MoveOnScreen(1);
            if (GUI.Button(new Rect(startX + (buttonWidth + gap) * 2f, y, buttonWidth, buttonHeight), "ZIPLA"))
                runner.Jump();
            if (GUI.Button(new Rect(startX + (buttonWidth + gap) * 3f, y, buttonWidth, buttonHeight), "KAY"))
                Slide();

            GUI.skin.button.fontSize = oldFontSize;
        }
    }
}
