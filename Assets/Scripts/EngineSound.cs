using UnityEngine;

/// <summary>
/// EngineSound.cs — procedural engine hum. No audio files: a silent looping
/// AudioClip feeds OnAudioFilterRead, which synthesises a saw+sine oscillator
/// whose pitch and volume track the car's speed. Also generates tiny UI
/// blips procedurally for button clicks.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class EngineSound : MonoBehaviour
{
    public static EngineSound Instance { get; private set; }

    AudioSource _src;
    bool _racing;

    // Audio-thread state (written from Update, read in OnAudioFilterRead).
    float _targetFreq = 45f;
    float _targetGain = 0.05f;
    float _freq = 45f;
    float _gain = 0.05f;
    float _phase;

    // Cached procedural UI click.
    static AudioClip _click;

    void Awake()
    {
        Instance = this;
        _src = GetComponent<AudioSource>();
        _src.playOnAwake = false;
        _src.loop = true;
        _src.spatialBlend = 0f; // 2D

        // Silent looping clip — OnAudioFilterRead writes the actual waveform.
        int rate = AudioSettings.outputSampleRate;
        float[] silence = new float[rate]; // 1 second of silence
        AudioClip clip = AudioClip.Create("engine_silence", silence.Length, 1, rate, false);
        clip.SetData(silence, 0);
        _src.clip = clip;
        _src.volume = 1f;
        _src.Play();
    }

    public void SetRacing(bool racing) { _racing = racing; }

    /// <summary>Call once per frame from CarController.</summary>
    public void UpdateEngine(float speedKmh, float topSpeed)
    {
        float ratio = Mathf.Clamp01(speedKmh / Mathf.Max(1f, topSpeed));
        _targetFreq = 40f + ratio * 110f;              // 40 Hz idle → 150 Hz redline
        _targetGain = _racing ? 0.10f + ratio * 0.14f  // louder while racing
                              : 0.04f;                 // soft idle in menus
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        if (channels < 1) channels = 1;

        // Smooth toward targets (audio thread — plain float math only).
        _freq += (_targetFreq - _freq) * 0.02f;
        _gain += (_targetGain - _gain) * 0.05f;

        float step = _freq / AudioSettings.outputSampleRate;
        int frames = data.Length / channels;

        // Process frame-by-frame so every channel of a frame gets the same sample.
        for (int f = 0; f < frames; f++)
        {
            _phase += step;
            if (_phase > 1f) _phase -= 1f;

            // Saw (raw engine edge) + sine (body).
            float saw = _phase * 2f - 1f;
            float sine = Mathf.Sin(_phase * Mathf.PI * 2f);
            float sample = (saw * 0.35f + sine * 0.65f) * _gain;

            int baseIndex = f * channels;
            for (int ch = 0; ch < channels; ch++)
                data[baseIndex + ch] = sample;
        }
    }

    // ───────────────────────── UI blips ─────────────────────────

    /// <summary>Play a short procedural click (no audio files).</summary>
    public static void PlayClick()
    {
        if (Instance == null) return;
        if (SaveGameManager.Instance != null && !SaveGameManager.Instance.Data.soundOn) return;

        if (_click == null) _click = BuildClickClip();
        Instance._src.PlayOneShot(_click, 0.5f);
    }

    static AudioClip BuildClickClip()
    {
        int rate = 44100;
        int samples = (int)(rate * 0.05f); // 50 ms
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float envelope = 1f - t / 0.05f;
            data[i] = Mathf.Sin(t * Mathf.PI * 2f * 880f) * envelope * 0.4f;
        }
        AudioClip clip = AudioClip.Create("ui_click", samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
