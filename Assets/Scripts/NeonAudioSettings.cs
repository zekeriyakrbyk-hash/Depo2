using System.Collections;
using UnityEngine;

namespace NeonSprint
{
    public sealed class NeonAudioSettings : MonoBehaviour
    {
        const string SoundKey = "neon-sprint-3d-sound";
        const string VibrationKey = "neon-sprint-3d-vibration";
        const string VolumeKey = "neon-sprint-3d-volume";
        const float VolumeSaveDelay = .6f;

        Coroutine volumeSaveRoutine;
        bool volumeDirty;

        public bool SoundEnabled { get; private set; }
        public bool VibrationEnabled { get; private set; }
        public int Volume { get; private set; }

        void Awake()
        {
            SoundEnabled = PlayerPrefs.GetString(SoundKey, "on") != "off";
            VibrationEnabled = PlayerPrefs.GetString(VibrationKey, "on") != "off";
            Volume = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, 70), 0, 100);
            Apply();
        }

        public void SetSound(bool enabled)
        {
            if (SoundEnabled == enabled) return;
            SoundEnabled = enabled;
            PlayerPrefs.SetString(SoundKey, enabled ? "on" : "off");
            PlayerPrefs.Save();
            Apply();
        }

        public void SetVibration(bool enabled)
        {
            if (VibrationEnabled == enabled) return;
            VibrationEnabled = enabled;
            PlayerPrefs.SetString(VibrationKey, enabled ? "on" : "off");
            PlayerPrefs.Save();
        }

        public void SetVolume(int value)
        {
            int nextVolume = Mathf.Clamp(value, 0, 100);
            if (Volume == nextVolume) return;

            Volume = nextVolume;
            PlayerPrefs.SetInt(VolumeKey, Volume);
            volumeDirty = true;
            Apply();

            if (volumeSaveRoutine != null) StopCoroutine(volumeSaveRoutine);
            volumeSaveRoutine = StartCoroutine(SaveVolumeAfterIdle());
        }

        IEnumerator SaveVolumeAfterIdle()
        {
            yield return new WaitForSecondsRealtime(VolumeSaveDelay);
            SavePendingVolume();
        }

        void SavePendingVolume()
        {
            if (volumeSaveRoutine != null)
            {
                StopCoroutine(volumeSaveRoutine);
                volumeSaveRoutine = null;
            }

            if (!volumeDirty) return;
            PlayerPrefs.Save();
            volumeDirty = false;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SavePendingVolume();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) SavePendingVolume();
        }

        void OnApplicationQuit()
        {
            SavePendingVolume();
        }

        void OnDisable()
        {
            SavePendingVolume();
        }

        public void Vibrate()
        {
            if (VibrationEnabled) Handheld.Vibrate();
        }

        void Apply()
        {
            AudioListener.volume = SoundEnabled ? Volume / 100f : 0f;
        }
    }
}