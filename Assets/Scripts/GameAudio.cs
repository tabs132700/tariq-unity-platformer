using System.Collections.Generic;
using UnityEngine;

public class GameAudio : MonoBehaviour
{
    static GameAudio instance;

    const int SampleRate = 44100;

    AudioSource musicSource;
    AudioSource sfxSource;
    Dictionary<string, AudioClip> clips;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null)
            return;

        var audioObject = new GameObject("GameAudio");
        DontDestroyOnLoad(audioObject);
        instance = audioObject.AddComponent<GameAudio>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        SetupSources();
        BuildClips();
        PlayMusic();
    }

    public static void PlayJump()
    {
        Instance.PlayClip("jump", 0.65f);
    }

    public static void PlayPlayerShoot()
    {
        Instance.PlayClip("playerShoot", 0.55f);
    }

    public static void PlayEnemyShoot()
    {
        Instance.PlayClip("enemyShoot", 0.5f);
    }

    public static void PlayPickup()
    {
        Instance.PlayClip("pickup", 0.7f);
    }

    public static void PlayPlayerHit()
    {
        Instance.PlayClip("playerHit", 0.75f);
    }

    public static void PlayEnemyHit()
    {
        Instance.PlayClip("enemyHit", 0.6f);
    }

    public static void PlayEnemyDefeat()
    {
        Instance.PlayClip("enemyDefeat", 0.7f);
    }

    public static void PlayPlayerDeath()
    {
        Instance.PlayClip("playerDeath", 0.85f);
    }

    public static void PlayVictory()
    {
        Instance.PlayClip("victory", 0.8f);
    }

    static GameAudio Instance
    {
        get
        {
            if (instance == null)
                Bootstrap();

            return instance;
        }
    }

    void SetupSources()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.volume = 0.2f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.volume = 1f;
    }

    void BuildClips()
    {
        clips = new Dictionary<string, AudioClip>();
        clips.Add("music", CreateMusicLoop());
        clips.Add("jump", CreateChirpClip("Jump", 0.16f, 380f, 760f, 0.18f, 3));
        clips.Add("playerShoot", CreateChirpClip("PlayerShoot", 0.12f, 980f, 480f, 0.16f, 5));
        clips.Add("enemyShoot", CreateChirpClip("EnemyShoot", 0.12f, 420f, 210f, 0.16f, 4));
        clips.Add("pickup", CreatePickupClip());
        clips.Add("playerHit", CreateChirpClip("PlayerHit", 0.18f, 240f, 150f, 0.22f, 5));
        clips.Add("enemyHit", CreateChirpClip("EnemyHit", 0.1f, 320f, 220f, 0.18f, 4));
        clips.Add("enemyDefeat", CreateEnemyDefeatClip());
        clips.Add("playerDeath", CreateDeathClip());
        clips.Add("victory", CreateVictoryClip());
    }

    void PlayMusic()
    {
        if (musicSource.isPlaying)
            return;

        musicSource.clip = clips["music"];
        musicSource.Play();
    }

    void PlayClip(string clipName, float volume)
    {
        AudioClip clip;
        if (clips == null || !clips.TryGetValue(clipName, out clip))
            return;

        sfxSource.PlayOneShot(clip, volume);
    }

    AudioClip CreatePickupClip()
    {
        float duration = 0.26f;
        float[] data = new float[Mathf.CeilToInt(duration * SampleRate)];

        AddTone(data, 0f, 0.08f, MidiToFrequency(79), MidiToFrequency(79), 0.18f, 0.08f, 0.3f, 3);
        AddTone(data, 0.08f, 0.08f, MidiToFrequency(83), MidiToFrequency(83), 0.18f, 0.08f, 0.3f, 3);
        AddTone(data, 0.16f, 0.1f, MidiToFrequency(86), MidiToFrequency(86), 0.2f, 0.08f, 0.35f, 3);

        LimitAmplitude(data, 0.8f);
        return CreateClip("Pickup", data);
    }

    AudioClip CreateEnemyDefeatClip()
    {
        float duration = 0.24f;
        float[] data = new float[Mathf.CeilToInt(duration * SampleRate)];

        AddTone(data, 0f, 0.12f, 280f, 210f, 0.18f, 0.05f, 0.35f, 4);
        AddTone(data, 0.1f, 0.14f, 220f, 120f, 0.22f, 0.05f, 0.45f, 5);

        LimitAmplitude(data, 0.8f);
        return CreateClip("EnemyDefeat", data);
    }

    AudioClip CreateDeathClip()
    {
        float duration = 0.5f;
        float[] data = new float[Mathf.CeilToInt(duration * SampleRate)];

        AddTone(data, 0f, 0.5f, 440f, 110f, 0.22f, 0.02f, 0.3f, 5);
        AddTone(data, 0.04f, 0.45f, 220f, 70f, 0.14f, 0.02f, 0.4f, 3);

        LimitAmplitude(data, 0.8f);
        return CreateClip("PlayerDeath", data);
    }

    AudioClip CreateVictoryClip()
    {
        float duration = 0.52f;
        float[] data = new float[Mathf.CeilToInt(duration * SampleRate)];

        AddTone(data, 0f, 0.1f, MidiToFrequency(72), MidiToFrequency(72), 0.16f, 0.08f, 0.35f, 3);
        AddTone(data, 0.11f, 0.1f, MidiToFrequency(76), MidiToFrequency(76), 0.16f, 0.08f, 0.35f, 3);
        AddTone(data, 0.22f, 0.12f, MidiToFrequency(79), MidiToFrequency(79), 0.18f, 0.08f, 0.35f, 3);
        AddTone(data, 0.34f, 0.18f, MidiToFrequency(84), MidiToFrequency(84), 0.2f, 0.08f, 0.4f, 4);

        LimitAmplitude(data, 0.8f);
        return CreateClip("Victory", data);
    }

    AudioClip CreateMusicLoop()
    {
        float bpm = 112f;
        float secondsPerBeat = 60f / bpm;
        float totalBeats = 16f;
        float[] data = new float[Mathf.CeilToInt(totalBeats * secondsPerBeat * SampleRate)];

        int[] melody = new int[]
        {
            72, 76, 79, 83, 79, 76, 72, 76,
            69, 72, 76, 81, 76, 72, 69, 72,
            65, 69, 72, 77, 72, 69, 65, 69,
            67, 71, 74, 79, 74, 71, 67, 71
        };

        int[] bass = new int[]
        {
            48, 45, 41, 43, 48, 45, 41, 43
        };

        for (int i = 0; i < melody.Length; i++)
        {
            float startTime = i * secondsPerBeat * 0.5f;
            AddTone(data, startTime, secondsPerBeat * 0.44f, MidiToFrequency(melody[i]), MidiToFrequency(melody[i]), 0.09f, 0.06f, 0.25f, 4);
        }

        for (int i = 0; i < bass.Length; i++)
        {
            float startTime = i * secondsPerBeat * 2f;
            AddTone(data, startTime, secondsPerBeat * 1.8f, MidiToFrequency(bass[i]), MidiToFrequency(bass[i]), 0.11f, 0.04f, 0.2f, 2);
            AddTone(data, startTime + secondsPerBeat, secondsPerBeat * 0.75f, MidiToFrequency(bass[i] + 7), MidiToFrequency(bass[i] + 7), 0.045f, 0.04f, 0.2f, 2);
        }

        FadeEdges(data, Mathf.CeilToInt(0.03f * SampleRate));
        LimitAmplitude(data, 0.75f);
        return CreateClip("MusicLoop", data);
    }

    void AddTone(float[] data, float startTime, float duration, float startFrequency, float endFrequency, float amplitude, float attackFraction, float releaseFraction, int harmonics)
    {
        int startSample = Mathf.Max(0, Mathf.FloorToInt(startTime * SampleRate));
        int toneSamples = Mathf.Min(data.Length - startSample, Mathf.CeilToInt(duration * SampleRate));
        if (toneSamples <= 0)
            return;

        float phase = 0f;
        for (int i = 0; i < toneSamples; i++)
        {
            float progress = toneSamples == 1 ? 1f : i / (float)(toneSamples - 1);
            float frequency = Mathf.Lerp(startFrequency, endFrequency, progress);
            phase += 2f * Mathf.PI * frequency / SampleRate;

            float envelope = BuildEnvelope(progress, attackFraction, releaseFraction);
            data[startSample + i] += SampleWave(phase, harmonics) * amplitude * envelope;
        }
    }

    float BuildEnvelope(float progress, float attackFraction, float releaseFraction)
    {
        float attack = attackFraction <= 0f ? 1f : Mathf.Clamp01(progress / attackFraction);
        float release = releaseFraction <= 0f ? 1f : Mathf.Clamp01((1f - progress) / releaseFraction);
        return Mathf.Min(attack, release);
    }

    float SampleWave(float phase, int harmonics)
    {
        float sample = 0f;
        float weight = 1f;
        float totalWeight = 0f;

        for (int i = 1; i <= harmonics; i++)
        {
            sample += Mathf.Sin(phase * i) * weight;
            totalWeight += weight;
            weight *= 0.5f;
        }

        return sample / totalWeight;
    }

    void FadeEdges(float[] data, int fadeSamples)
    {
        fadeSamples = Mathf.Min(fadeSamples, data.Length / 2);
        for (int i = 0; i < fadeSamples; i++)
        {
            float volume = i / (float)fadeSamples;
            data[i] *= volume;
            data[data.Length - 1 - i] *= volume;
        }
    }

    void LimitAmplitude(float[] data, float maxAmplitude)
    {
        float peak = 0f;
        for (int i = 0; i < data.Length; i++)
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));

        if (peak <= maxAmplitude || peak <= 0f)
            return;

        float multiplier = maxAmplitude / peak;
        for (int i = 0; i < data.Length; i++)
            data[i] *= multiplier;
    }

    AudioClip CreateClip(string clipName, float[] data)
    {
        AudioClip clip = AudioClip.Create(clipName, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip CreateChirpClip(string clipName, float duration, float startFrequency, float endFrequency, float amplitude, int harmonics)
    {
        float[] data = new float[Mathf.CeilToInt(duration * SampleRate)];
        AddTone(data, 0f, duration, startFrequency, endFrequency, amplitude, 0.04f, 0.3f, harmonics);
        LimitAmplitude(data, 0.85f);
        return CreateClip(clipName, data);
    }

    float MidiToFrequency(int note)
    {
        return 440f * Mathf.Pow(2f, (note - 69) / 12f);
    }
}
