using UnityEngine;

namespace NeonSprint
{
    /// <summary>Alternates the runner between city and bamboo forest chapters.</summary>
    public sealed class NeonEnvironmentController : MonoBehaviour
    {
        public Transform cityRoot;
        public Transform forestRoot;
        public int levelsPerTheme = 5;
        int activeTheme = -1;
        NeonWorldVisuals worldVisuals;

        void Awake() { worldVisuals = FindObjectOfType<NeonWorldVisuals>(); }

        public void SetLevel(int level)
        {
            if (!worldVisuals) worldVisuals = FindObjectOfType<NeonWorldVisuals>();
            if (worldVisuals) worldVisuals.SetLevel(level);
            int theme = ((Mathf.Max(1, level) - 1) / Mathf.Max(1, levelsPerTheme)) % 2;
            if (theme == activeTheme) return;
            activeTheme = theme;
            if (cityRoot) cityRoot.gameObject.SetActive(theme == 0);
            if (forestRoot) forestRoot.gameObject.SetActive(theme == 1);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            if (theme == 0)
            {
                RenderSettings.fogColor = new Color(.55f, .65f, .74f);
                RenderSettings.fogStartDistance = 48f;
                RenderSettings.fogEndDistance = 155f;
                Camera camera = Camera.main;
                if (camera) camera.backgroundColor = new Color(.20f, .30f, .40f);
            }
            else
            {
                RenderSettings.fogColor = new Color(.48f, .66f, .46f);
                RenderSettings.fogStartDistance = 32f;
                RenderSettings.fogEndDistance = 125f;
                Camera camera = Camera.main;
                if (camera) camera.backgroundColor = new Color(.28f, .43f, .30f);
            }
        }
    }
}
