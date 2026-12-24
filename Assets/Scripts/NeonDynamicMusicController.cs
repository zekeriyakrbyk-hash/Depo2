using UnityEngine;

namespace NeonSprint
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class NeonDynamicMusicController : MonoBehaviour
    {
        AudioSource source;
        AudioSource secondary;
        bool transitioning;
        float transitionProgress;
        float targetVolume;
        float fade;
        float currentSpeed;
        float speedLimit = 35f;
        int stage;
        const int SampleRate = 22050;
        const float BaseBpm = 108f;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            secondary = gameObject.AddComponent<AudioSource>();
            secondary.playOnAwake = false;
            secondary.loop = true;
            secondary.spatialBlend = 0f;
            secondary.volume = 0f;
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.clip = BuildOriginalLoop(0);
            source.Play();
            targetVolume = 0.34f;
        }

        public void SetRunState(bool running)
        {
            targetVolume = running ? 0.42f : 0.18f;
        }

        public void SetSpeed(float speed, float maximum)
        {
            currentSpeed = Mathf.Max(0f, speed);
            speedLimit = Mathf.Max(1f, maximum);
        }

        public void SetStage(int index)
        {
            int next = Mathf.Abs(index) % 5;
            if (next == stage) return;
            stage = next;
            if (transitioning)
            {
                secondary.Stop();
                if (secondary.clip) Destroy(secondary.clip);
                transitioning = false;
            }
            secondary.clip = BuildOriginalLoop(stage);
            secondary.pitch = source.pitch;
            secondary.volume = 0f;
            secondary.Play();
            transitionProgress = 0f;
            transitioning = true;
        }

        void Update()
        {
            if (!source) return;
            float normalized = Mathf.Clamp01(currentSpeed / speedLimit);
            // Tempo and harmonic density rise with the runner's actual speed.
            float targetPitch = Mathf.Lerp(0.88f, 1.34f, normalized);
            source.pitch = Mathf.Lerp(source.pitch, targetPitch, 1f - Mathf.Exp(-2.4f * Time.unscaledDeltaTime));
            fade = Mathf.MoveTowards(fade, targetVolume, Time.unscaledDeltaTime * 0.45f);
            if (transitioning)
            {
                secondary.pitch = source.pitch;
                transitionProgress = Mathf.Min(1f, transitionProgress + Time.unscaledDeltaTime / 1.8f);
                source.volume = fade * (1f - transitionProgress);
                secondary.volume = fade * transitionProgress;
                if (transitionProgress >= 1f)
                {
                    AudioClip previous = source.clip;
                    source.Stop();
                    source.clip = secondary.clip;
                    source.pitch = secondary.pitch;
                    source.volume = fade;
                    secondary.Stop();
                    secondary.clip = null;
                    if (previous) Destroy(previous);
                    transitioning = false;
                }
            }
            else source.volume = fade;
        }

        AudioClip BuildOriginalLoop(int theme)
        {
            const int bars = 4;
            float bpm = BaseBpm + theme * 3f;
            float beat = 60f / bpm;
            int length = Mathf.CeilToInt(bars * 4f * beat * SampleRate);
            float[] samples = new float[length];
            int[] scale = { 0, 3, 5, 7, 10, 12, 15, 17 };
            float root = 55f * Mathf.Pow(2f, theme / 12f);
            uint noise = 0x1234567u + (uint)(theme * 991);
            for (int i = 0; i < length; i++)
            {
                float time = i / (float)SampleRate;
                float beatPosition = time / beat;
                int beatIndex = Mathf.FloorToInt(beatPosition);
                float beatPhase = beatPosition - beatIndex;
                float barPhase = (beatIndex % 16) / 16f;
                float value = 0f;

                // Soft electronic kick on each beat, with a lighter backbeat.
                if (beatPhase < 0.22f)
                {
                    float env = Mathf.Exp(-beatPhase * 19f);
                    float freq = 48f + 75f * Mathf.Exp(-beatPhase * 28f);
                    value += Mathf.Sin(2f * Mathf.PI * freq * beatPhase * beat) * env * 0.24f;
                }
                if ((beatIndex % 4 == 2) && beatPhase < 0.12f)
                {
                    noise = noise * 1664525u + 1013904223u;
                    float n = ((noise >> 8) & 65535) / 32767.5f - 1f;
                    value += n * Mathf.Exp(-beatPhase * 35f) * 0.055f;
                }

                // Warm bass pulse and a restrained pentatonic lead.
                int note = scale[(beatIndex / 2 + theme) % scale.Length];
                float bassHz = root * Mathf.Pow(2f, (note - 12) / 12f);
                value += Mathf.Sin(2f * Mathf.PI * bassHz * time) * 0.105f;
                if (beatIndex % 2 == 0)
                {
                    int leadNote = scale[(beatIndex / 2 + theme * 2) % scale.Length] + 12;
                    float leadHz = root * Mathf.Pow(2f, leadNote / 12f);
                    float pluck = Mathf.Exp(-beatPhase * 5.5f);
                    value += (Mathf.Sin(2f * Mathf.PI * leadHz * time)
                        + 0.35f * Mathf.Sin(4f * Mathf.PI * leadHz * time)) * pluck * 0.075f;
                }
                float fadeEdge = Mathf.Min(1f, Mathf.Min(i / 500f, (length - 1 - i) / 500f));
                samples[i] = Mathf.Clamp(value * fadeEdge, -0.85f, 0.85f);
            }
            AudioClip clip = AudioClip.Create("Neon_Original_Dynamic_Score_" + theme, length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}