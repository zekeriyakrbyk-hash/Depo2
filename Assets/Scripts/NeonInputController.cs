using UnityEngine;

namespace NeonSprint
{
    /// <summary>
    /// Minimal keyboard and touch controls for the generated runner scene.
    /// Horizontal swipes change lanes; upward swipes and taps jump.
    /// </summary>
    public sealed class NeonInputController : MonoBehaviour
    {
        public NeonGameManager manager;
        public NeonRunnerController runner;
        public float swipeThreshold = 55f;

        int activeFingerId = -1;
        Vector2 touchStart;

        void Awake()
        {
            if (!manager) manager = FindObjectOfType<NeonGameManager>();
            if (!runner) runner = FindObjectOfType<NeonRunnerController>();
        }

        void Update()
        {
            if (manager == null || runner == null)
            {
                activeFingerId = -1;
                return;
            }

            if (!manager.IsRunning)
            {
                activeFingerId = -1;
                return;
            }

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
                runner.MoveLane(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
                runner.MoveLane(1);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) ||
                Input.GetKeyDown(KeyCode.Space))
                runner.Jump();
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
                runner.Slide();

            HandleTouch();
#endif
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

                if (touch.fingerId != activeFingerId)
                    continue;

                if (touch.phase == TouchPhase.Ended)
                {
                    Vector2 delta = touch.position - touchStart;
                    if (Mathf.Abs(delta.x) >= swipeThreshold &&
                        Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                        runner.MoveLane(delta.x < 0f ? -1 : 1);
                    else if (delta.y >= swipeThreshold)
                        runner.Jump();
                    else if (delta.y <= -swipeThreshold)
                        runner.Slide();
                    else if (delta.sqrMagnitude < swipeThreshold * swipeThreshold)
                        runner.Jump();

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
            if (manager == null || !manager.CanStartRun)
                return;

            float width = Mathf.Min(Screen.width * 0.72f, 360f);
            const float height = 64f;
            var rect = new Rect((Screen.width - width) * 0.5f,
                                Screen.height * 0.70f, width, height);
            if (GUI.Button(rect, "OYUNA BASLA / YENIDEN BASLA"))
                manager.StartRun();
        }
    }
}
