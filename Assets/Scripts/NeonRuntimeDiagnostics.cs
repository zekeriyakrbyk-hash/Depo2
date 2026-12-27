using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    /// <summary>
    /// Startup diagnostics for the generated Unity scene.
    /// Reports missing runtime wiring without changing gameplay, signing, or player data.
    /// </summary>
    public sealed class NeonRuntimeDiagnostics : MonoBehaviour
    {
        [Tooltip("When enabled, write a concise scene health report to the Unity Console at startup.")]
        public bool reportOnAwake = true;

        void Awake()
        {
            if (reportOnAwake) Report();
        }

        [ContextMenu("Run Neon Runtime Diagnostics")]
        public void Report()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var passed = new List<string>();

            Check<NeonGameManager>("Game manager", errors, passed);
            Check<NeonRunnerController>("Runner controller", errors, passed);
            Check<NeonTrackController>("Track controller", errors, passed);
            Check<NeonStageEnvironment>("Stage environment", errors, passed);
            Check<NeonCosmeticStore>("Cosmetic store", errors, passed);
            Check<NeonInputController>("Input controller", errors, passed);
            Check<NeonMenuController>("Menu controller", errors, passed);
            Check<NeonRadioManager>("Radio manager", errors, passed);
            Check<NeonAudioSettings>("Audio settings", errors, passed);
            Check<NeonNotificationManager>("Notification manager", errors, passed);
            Check<NeonMonetizationBridge>("Monetization bridge", errors, passed);

            Material runtimeShader = Resources.Load<Material>("Keep");
            if (runtimeShader != null && runtimeShader.shader != null)
                passed.Add("Runtime shader resource is present.");
            else
                errors.Add("Runtime shader resource Keep.mat is missing; dynamically created materials may fail in the Android player.");

            var game = FindObjectOfType<NeonGameManager>();
            if (game != null)
            {
                if (game.runner != null) passed.Add("Game manager runner reference is assigned.");
                else errors.Add("Game manager runner reference is missing.");
                if (game.track != null) passed.Add("Game manager track reference is assigned.");
                else errors.Add("Game manager track reference is missing.");
                if (game.stageEnvironment != null) passed.Add("Game manager stage environment reference is assigned.");
                else errors.Add("Game manager stage environment reference is missing.");
                if (game.store != null) passed.Add("Game manager store reference is assigned.");
                else warnings.Add("Game manager store reference is missing; cosmetics and earned currency may not save.");
            }

            var input = FindObjectOfType<NeonInputController>();
            if (input != null)
            {
                if (input.manager != null && input.runner != null)
                    passed.Add("Input controller references are assigned.");
                else errors.Add("Input controller is missing its manager or runner reference.");
            }

            var runner = FindObjectOfType<NeonRunnerController>();
            if (runner != null && runner.GetComponent<NeonRunnerAbilities>() != null)
                passed.Add("Runner abilities are attached.");
            else
                errors.Add("Runner abilities are missing.");

            var camera = Camera.main;
            if (camera == null)
                errors.Add("Main Camera is missing or not tagged MainCamera.");
            else if (camera.GetComponent<AudioListener>() == null)
                warnings.Add("Main Camera has no AudioListener; radio/music may be inaudible.");

            AudioListener[] listeners = FindObjectsOfType<AudioListener>();
            if (listeners.Length > 1)
                warnings.Add("More than one AudioListener exists (" + listeners.Length + "). Keep one active listener.");

            var bridge = FindObjectOfType<NeonMonetizationBridge>();
            if (bridge != null)
            {
                bool hasAdProvider = false;
                bool hasPurchaseProvider = false;
                foreach (MonoBehaviour component in bridge.GetComponents<MonoBehaviour>())
                {
                    if (component is INeonAdProvider) hasAdProvider = true;
                    if (component is INeonPurchaseProvider) hasPurchaseProvider = true;
                }
                if (hasAdProvider) passed.Add("An ad provider adapter is attached.");
                else warnings.Add("No INeonAdProvider adapter is attached. AdMob calls will safely report unavailable.");
                if (hasPurchaseProvider) passed.Add("A purchase provider adapter is attached.");
                else warnings.Add("No INeonPurchaseProvider adapter is attached. Google Play purchases are not active.");
            }

            Debug.Log("NEON SPRINT RUNTIME DIAGNOSTICS\nPASS (" + passed.Count + ")\n- " +
                (passed.Count == 0 ? "None" : string.Join("\n- ", passed.ToArray())) +
                "\nWARNINGS (" + warnings.Count + ")\n- " +
                (warnings.Count == 0 ? "None" : string.Join("\n- ", warnings.ToArray())) +
                "\nERRORS (" + errors.Count + ")\n- " +
                (errors.Count == 0 ? "None" : string.Join("\n- ", errors.ToArray())));

            if (errors.Count > 0)
                Debug.LogError("Neon runtime scene has " + errors.Count + " blocking wiring issue(s).");
            else if (warnings.Count > 0)
                Debug.LogWarning("Neon runtime scene is wired, with " + warnings.Count + " integration warning(s).");
        }

        static void Check<T>(string label, List<string> errors, List<string> passed) where T : Component
        {
            if (FindObjectOfType<T>() != null) passed.Add(label + " found.");
            else errors.Add(label + " is missing.");
        }
    }
}
