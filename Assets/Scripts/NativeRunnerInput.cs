using UnityEngine;

namespace NeonSprint.Native
{
    public sealed class NativeRunnerInput : MonoBehaviour
    {
        public NativeRunnerGame game;
        public NativeRunnerMotor runner;
        public float swipeThreshold = 55f;
        int fingerId = -1;
        Vector2 touchStart;

        void Awake()
        {
            if (!game) game = FindObjectOfType<NativeRunnerGame>();
            if (!runner) runner = FindObjectOfType<NativeRunnerMotor>();
        }

        void Update()
        {
            if (!game || !runner || !game.IsRunning) return;

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) runner.MoveLane(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) runner.MoveLane(1);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) runner.Jump();
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) runner.Slide();

            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began && fingerId < 0)
                {
                    fingerId = t.fingerId;
                    touchStart = t.position;
                }
                else if (t.fingerId == fingerId && t.phase == TouchPhase.Ended)
                {
                    Vector2 delta = t.position - touchStart;
                    if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y) && Mathf.Abs(delta.x) >= swipeThreshold)
                        runner.MoveLane(delta.x < 0f ? -1 : 1);
                    else if (delta.y >= swipeThreshold) runner.Jump();
                    else if (delta.y <= -swipeThreshold) runner.Slide();
                    fingerId = -1;
                }
                else if (t.fingerId == fingerId && t.phase == TouchPhase.Canceled) fingerId = -1;
            }
        }

        void OnGUI()
        {
            if (!game || !game.IsRunning) return;
            float gap = 8f;
            float w = Mathf.Min(100f, (Screen.width - 5f * gap) / 4f);
            float h = Mathf.Clamp(Screen.height * .075f, 48f, 68f);
            float x = (Screen.width - (w * 4f + gap * 3f)) * .5f;
            float y = Screen.height - h - 24f;
            if (GUI.Button(new Rect(x, y, w, h), "SOL")) runner.MoveLane(-1);
            if (GUI.Button(new Rect(x + w + gap, y, w, h), "SAG")) runner.MoveLane(1);
            if (GUI.Button(new Rect(x + (w + gap) * 2f, y, w, h), "ZIPLA")) runner.Jump();
            if (GUI.Button(new Rect(x + (w + gap) * 3f, y, w, h), "KAY")) runner.Slide();
        }
    }
}