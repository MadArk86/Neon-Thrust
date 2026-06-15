using UnityEngine;

/// <summary>
/// Centralny metronom gry. Generuje beat i synchronizuje spadanie nut.
/// Jeden obiekt na scenę. RhythmLane subskrybuje OnBeat.
/// </summary>
public class BeatClock : MonoBehaviour
{
    public static BeatClock Instance;

    [Header("Tempo")]
    public int bpm = 128;

    // Wydarzenie wywoływane co uderzenie (beat index 0,1,2,3...)
    public System.Action<int> OnBeat;

    AudioSource src;
    AudioClip loopClip;

    float secondsPerBeat;
    float nextBeatTime;
    int beatIndex = 0;
    bool running = false;

    void Awake()
    {
        Instance = this;
        src = gameObject.AddComponent<AudioSource>();
        src.spatialBlend = 0f;
        src.loop = true;
        src.volume = 0.55f;
    }

    void Start()
    {
        secondsPerBeat = 60f / bpm;
        loopClip = GenerateBeat();
        src.clip = loopClip;
    }

    public void StartClock()
    {
        beatIndex = 0;
        nextBeatTime = Time.time + secondsPerBeat;
        running = true;
        src.Play();
    }

    public void StopClock()
    {
        running = false;
        src.Stop();
    }

    void Update()
    {
        if (!running) return;
        if (Time.time >= nextBeatTime)
        {
            OnBeat?.Invoke(beatIndex);
            beatIndex++;
            nextBeatTime += secondsPerBeat;
        }
    }

    public float SecondsPerBeat => secondsPerBeat;

    // ── Generowanie muzyki ────────────────────────

    AudioClip GenerateBeat()
    {
        int sr = 44100;
        int beatsPerLoop = 16;
        float loopDur = beatsPerLoop * (60f / bpm);
        int total = (int)(sr * loopDur);
        float[] mix = new float[total];
        float spb = 60f / bpm;

        // Kick: beat 0, 4, 8, 12
        int[] kicks = { 0, 4, 8, 12 };
        foreach (int b in kicks) AddKick(mix, (int)(b * spb * sr), sr);

        // Snare: beat 2, 6, 10, 14 + ghost snare (ciszej) na 3, 7, 11, 15
        int[] snares = { 2, 6, 10, 14 };
        int[] ghosts = { 3, 7, 11, 15 };
        foreach (int b in snares) AddSnare(mix, (int)(b * spb * sr), sr, 0.6f);
        foreach (int b in ghosts) AddSnare(mix, (int)(b * spb * sr), sr, 0.2f);

        // Hi-hat: co ósemkę (co pół beatu)
        for (int h = 0; h < beatsPerLoop * 2; h++)
        {
            int s = (int)(h * 0.5f * spb * sr);
            if (s < total) AddHihat(mix, s, sr, h % 2 == 0 ? 0.45f : 0.22f);
        }

        // Bas: prosta linia groove
        float[] bassFreqs = { 55f, 55f, 69.3f, 55f, 46.2f, 55f, 61.7f, 55f,
                               55f, 55f, 73.4f, 55f, 49f,   55f, 65.4f, 55f };
        for (int b = 0; b < beatsPerLoop; b++)
            AddSynth(mix, (int)(b * spb * sr), sr, bassFreqs[b], spb * 0.75f, 0.2f, false, total);

        // Lead melodia: co 2 beaty
        float[] lead = { 440f, 523.3f, 493.9f, 392f, 440f, 349.2f, 392f, 523.3f };
        for (int i = 0; i < 8; i++)
            AddSynth(mix, (int)(i * 2 * spb * sr), sr, lead[i], spb * 1.8f, 0.1f, true, total);

        // Normalize
        float peak = 0f;
        foreach (float s in mix) if (Mathf.Abs(s) > peak) peak = Mathf.Abs(s);
        if (peak > 0.88f) for (int i = 0; i < mix.Length; i++) mix[i] *= 0.88f / peak;

        AudioClip clip = AudioClip.Create("Beat", total, 1, sr, false);
        clip.SetData(mix, 0);
        return clip;
    }

    void AddKick(float[] buf, int start, int sr)
    {
        int n = Mathf.Min((int)(sr * 0.28f), buf.Length - start);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float freq = Mathf.Lerp(200f, 38f, t / 0.28f);
            float env = Mathf.Exp(-t * 16f);
            buf[start + i] += Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.9f;
        }
    }

    void AddSnare(float[] buf, int start, int sr, float vol)
    {
        int n = Mathf.Min((int)(sr * 0.2f), buf.Length - start);
        System.Random rng = new System.Random(start);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float env = Mathf.Exp(-t * 20f);
            float noise = (float)(rng.NextDouble() * 2 - 1);
            float tone = Mathf.Sin(2f * Mathf.PI * 185f * t);
            buf[start + i] += (noise * 0.55f + tone * 0.45f) * env * vol;
        }
    }

    void AddHihat(float[] buf, int start, int sr, float vol)
    {
        int n = Mathf.Min((int)(sr * 0.055f), buf.Length - start);
        System.Random rng = new System.Random(start + 7);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float env = Mathf.Exp(-t * 70f);
            buf[start + i] += (float)(rng.NextDouble() * 2 - 1) * env * vol * 0.35f;
        }
    }

    void AddSynth(float[] buf, int start, int sr, float freq, float dur, float vol, bool lead, int total)
    {
        int n = Mathf.Min((int)(sr * dur), total - start);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float atk = 0.015f, rel = dur * 0.25f;
            float env = t < atk ? t / atk : t > dur - rel ? (dur - t) / rel : 1f;
            env = Mathf.Clamp01(env);
            float wave = lead
                ? (Mathf.Sin(2f * Mathf.PI * freq * t)
                 + 0.4f * Mathf.Sin(4f * Mathf.PI * freq * t)
                 + 0.15f * Mathf.Sin(6f * Mathf.PI * freq * t)) * 0.35f
                : Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f;
            buf[start + i] += wave * env * vol;
        }
    }
}
