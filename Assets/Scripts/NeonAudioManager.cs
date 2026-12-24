using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    /// <summary>Small procedural sound effects replacing the Three.js WebAudio tones.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class NeonAudioManager : MonoBehaviour
    {
        AudioSource source;
        readonly Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            clips["jump"] = Tone("Jump", 440f, 760f, .13f, .22f);
            clips["gem"] = Tone("Crystal", 660f, 990f, .11f, .18f);
            clips["hit"] = Tone("Impact", 180f, 75f, .19f, .25f);
            clips["level"] = Tone("LevelUp", 520f, 1040f, .24f, .2f);
            clips["pickup"] = Tone("Pickup", 390f, 780f, .18f, .18f);
            clips["over"] = Tone("RunOver", 260f, 95f, .32f, .22f);
        }

        AudioClip Tone(string name, float startHz, float endHz, float seconds, float volume)
        {
            const int rate = 22050;
            int count = Mathf.CeilToInt(rate * seconds);
            float[] samples = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float frequency = Mathf.Lerp(startHz, endHz, t);
                phase += 2f * Mathf.PI * frequency / rate;
                float envelope = Mathf.Pow(1f - t, 2f);
                samples[i] = Mathf.Sin(phase) * envelope * volume;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Play(string effect)
        {
            if (source != null && clips.TryGetValue(effect, out AudioClip clip) && clip != null)
                source.PlayOneShot(clip);
        }

        void OnDestroy()
        {
            foreach (AudioClip clip in clips.Values) if (clip != null) Destroy(clip);
            clips.Clear();
        }
    }
}
