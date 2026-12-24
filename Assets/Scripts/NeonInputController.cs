using System.Collections;
using UnityEngine;

namespace NeonSprint
{
    /// <summary>Touch, keyboard and optional tilt controls for the runner.</summary>
    public sealed class NeonInputController : MonoBehaviour
    {
        const string ModeKey = "neon-sprint-3d-control-mode";
        const string SensitivityKey = "neon-sprint-3d-tilt-sensitivity";
        public NeonGameManager manager;
        public NeonRunnerController runner;
        public float swipeThreshold = 55f;
        public float uiIgnoreTopPixels = 190f;
        public float tiltDeadZone = .18f;
        public float tiltCooldown = .28f;

        int activeFingerId = -1;
        Vector2 touchStart;
        string controlMode = "touch";
        float lastTiltMove;
        bool tiltArmed = true;
        float tiltSensitivity = 16f;
        Coroutine sensitivitySaveRoutine;
        bool sensitivityDirty;
        const float SensitivitySaveDelay = .6f;

        public string ControlMode => controlMode;
        public float TiltSensitivity => tiltSensitivity;

        void Awake()
        {
            if (!manager) manager = FindObjectOfType<NeonGameManager>();
            if (!runner) runner = FindObjectOfType<NeonRunnerController>();
            controlMode = PlayerPrefs.GetString(ModeKey, "touch");
            if (controlMode != "touch" && controlMode != "tilt" && controlMode != "both") controlMode = "touch";
            tiltSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 16f), 10f, 30f);
        }

        public void SetControlMode(string mode)
        {
            if (mode != "touch" && mode != "tilt" && mode != "both") return;
            controlMode = mode;
            tiltArmed = true;
            PlayerPrefs.SetString(ModeKey, mode);
            PlayerPrefs.Save();
        }

        public void SetTiltSensitivity(float value)
        {
            float next = Mathf.Clamp(value, 10f, 30f);
            if (Mathf.Abs(tiltSensitivity - next) < .05f) return;
            tiltSensitivity = next;
            PlayerPrefs.SetFloat(SensitivityKey, tiltSensitivity);
            sensitivityDirty = true;
            if (sensitivitySaveRoutine != null) StopCoroutine(sensitivitySaveRoutine);
            sensitivitySaveRoutine = StartCoroutine(SaveSensitivityAfterIdle());
        }

        IEnumerator SaveSensitivityAfterIdle()
        {
            yield return new WaitForSecondsRealtime(SensitivitySaveDelay);
            FlushSensitivitySave();
        }

        void FlushSensitivitySave()
        {
            if (sensitivitySaveRoutine != null)
            {
                StopCoroutine(sensitivitySaveRoutine);
                sensitivitySaveRoutine = null;
            }
            if (!sensitivityDirty) return;
            PlayerPrefs.SetFloat(SensitivityKey, tiltSensitivity);
            PlayerPrefs.Save();
            sensitivityDirty = false;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) FlushSensitivitySave();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) FlushSensitivitySave();
        }

        void OnApplicationQuit()
        {
            FlushSensitivitySave();
        }

        void OnDisable()
        {
            FlushSensitivitySave();
        }

        void Update()
        {
            if (manager == null || runner == null || !manager.IsRunning)
            {
                activeFingerId = -1;
                return;
            }

#if ENABLE_LEGACY_INPUT_MANAGER
            if (controlMode != "tilt")
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) runner.MoveLane(-1);
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) runner.MoveLane(1);
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) runner.Jump();
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) runner.Slide();
                HandleTouch();
            }
            if (controlMode == "tilt" || controlMode == "both") HandleTilt();
#endif
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        void HandleTilt()
        {
            Vector3 acceleration = Input.acceleration;
            float tilt = acceleration.x;
            // A higher UI value means greater sensitivity: less device tilt is needed.
            float threshold = Mathf.Lerp(.42f, .12f, (tiltSensitivity - 10f) / 20f);
            if (Mathf.Abs(tilt) < threshold * .45f) tiltArmed = true;
            if (!tiltArmed || Mathf.Abs(tilt) < threshold || Time.unscaledTime - lastTiltMove < tiltCooldown) return;
            runner.MoveLane(tilt > 0f ? 1 : -1);
            lastTiltMove = Time.unscaledTime;
            tiltArmed = false;
        }

        float GetSwipeThreshold()
        {
            // Keep the minimum inspector setting, but scale the gesture distance
            // with physical screen density so high-DPI phones do not feel too sensitive.
            float dpi = Screen.dpi;
            if (dpi <= 0f) return swipeThreshold;
            return Mathf.Max(swipeThreshold, Mathf.Clamp(dpi * .22f, 55f, 120f));
        }

        void HandleTouch()
        {
            float gestureThreshold = GetSwipeThreshold();
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && activeFingerId == -1)
                {
                    // Top HUD buttons must not also trigger a jump or lane swipe.
                    if (touch.position.y >= Screen.height - uiIgnoreTopPixels) continue;
                    activeFingerId = touch.fingerId;
                    touchStart = touch.position;
                    continue;
                }
                if (touch.fingerId != activeFingerId) continue;
                if (touch.phase == TouchPhase.Ended)
                {
                    Vector2 delta = touch.position - touchStart;
                    if (Mathf.Abs(delta.x) >= gestureThreshold && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                        runner.MoveLane(delta.x < 0f ? -1 : 1);
                    else if (delta.y >= gestureThreshold) runner.Jump();
                    else if (delta.y <= -gestureThreshold) runner.Slide();
                    else if (delta.sqrMagnitude < gestureThreshold * gestureThreshold) runner.Jump();
                    activeFingerId = -1;
                    break;
                }
                if (touch.phase == TouchPhase.Canceled) { activeFingerId = -1; break; }
            }
        }
#endif
    }
}
