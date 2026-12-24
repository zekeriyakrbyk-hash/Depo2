using UnityEngine;
namespace NeonSprint
{
    public sealed class NeonAudioSettings : MonoBehaviour
    {
        const string SoundKey="neon-sprint-3d-sound",VibrationKey="neon-sprint-3d-vibration",VolumeKey="neon-sprint-3d-volume";
        public bool SoundEnabled {get;private set;}
        public bool VibrationEnabled {get;private set;}
        public int Volume {get;private set;}
        void Awake()
        {
            SoundEnabled=PlayerPrefs.GetString(SoundKey,"on")!="off";
            VibrationEnabled=PlayerPrefs.GetString(VibrationKey,"on")!="off";
            Volume=Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey,70),0,100);Apply();
        }
        public void SetSound(bool v){SoundEnabled=v;PlayerPrefs.SetString(SoundKey,v?"on":"off");PlayerPrefs.Save();Apply();}
        public void SetVibration(bool v){VibrationEnabled=v;PlayerPrefs.SetString(VibrationKey,v?"on":"off");PlayerPrefs.Save();}
        public void SetVolume(int v){Volume=Mathf.Clamp(v,0,100);PlayerPrefs.SetInt(VolumeKey,Volume);PlayerPrefs.Save();Apply();}
        public void Vibrate(){if(VibrationEnabled)Handheld.Vibrate();}
        void Apply(){AudioListener.volume=SoundEnabled?Volume/100f:0f;}
    }
}
