using UnityEngine;

namespace CookieClicker
{
    [RequireComponent(typeof(AudioSource))]
    public class CookieAudioSynth : MonoBehaviour
    {
        private AudioSource _source;
        private AudioClip _tapClip;
        private AudioClip _autoTickClip;
        private AudioClip _buyClip;
        private float _lastAutoSoundTime;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

            _tapClip = CreatePopClip("TapPop", 0.065f, 420f, 680f, 0.35f);
            _autoTickClip = CreatePopClip("AutoTick", 0.035f, 560f, 720f, 0.10f);
            _buyClip = CreateChimeClip("BuyChime", 0.22f);
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
        }

        public void PlayManualTap()
        {
            if (IsMuted || _source == null || _tapClip == null) return;
            _source.pitch = Random.Range(0.92f, 1.12f);
            _source.PlayOneShot(_tapClip, 0.75f);
        }

        public void PlayAutoPulse()
        {
            if (IsMuted || _source == null || _autoTickClip == null) return;
            if (Time.unscaledTime - _lastAutoSoundTime < 0.22f) return;
            _lastAutoSoundTime = Time.unscaledTime;
            _source.pitch = Random.Range(0.96f, 1.08f);
            _source.PlayOneShot(_autoTickClip, 0.28f);
        }

        public void PlayPurchase()
        {
            if (IsMuted || _source == null || _buyClip == null) return;
            _source.pitch = 1f;
            _source.PlayOneShot(_buyClip, 0.7f);
        }

        private static AudioClip CreatePopClip(string name, float duration, float startFreq, float endFreq, float gain)
        {
            const int sampleRate = 44100;
            int samples = Mathf.Max(64, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];

            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t * t);
                phase += 2f * Mathf.PI * freq / sampleRate;

                float env = Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 2.2f);
                float crunch = (Mathf.Sin(phase) + 0.25f * Mathf.Sin(phase * 2.3f)) * env * gain;
                data[i] = crunch;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChimeClip(string name, float duration)
        {
            const int sampleRate = 44100;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            float f1 = 523.25f; // C5
            float f2 = 659.25f; // E5
            float f3 = 783.99f; // G5

            for (int i = 0; i < samples; i++)
            {
                float sec = (float)i / sampleRate;
                float t = (float)i / samples;
                float env = Mathf.Min(1f, t * 20f) * Mathf.Pow(1f - t, 1.8f);

                float s = Mathf.Sin(2f * Mathf.PI * f1 * sec) * 0.45f;
                if (t > 0.16f) s += Mathf.Sin(2f * Mathf.PI * f2 * sec) * 0.4f;
                if (t > 0.34f) s += Mathf.Sin(2f * Mathf.PI * f3 * sec) * 0.45f;

                data[i] = s * env * 0.32f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
