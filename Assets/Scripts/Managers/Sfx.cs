using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One-shot SFX player. Boots itself on game start and loads clips from Resources/Sfx by name,
/// so no scene setup is needed. Usage: Sfx.Play("pop", pitch).
/// </summary>
public class Sfx : MonoBehaviour {
    private const string MutedKey = "SfxMuted";
    private const int Voices = 8;

    private static Sfx instance;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private AudioSource[] sources;
    private int nextSource;

    public static bool Muted {
        get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
        set { PlayerPrefs.SetInt(MutedKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot() {
        GameObject go = new GameObject("Sfx");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Sfx>();
    }

    private void Awake() {
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Sfx")) clips[clip.name] = clip;
        // A small pool so overlapping pops don't cut each other off
        sources = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++) {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
        }
    }

    public static void Play(string name, float pitch = 1f, float volume = 1f) {
        if (instance == null || Muted) return;
        if (!instance.clips.TryGetValue(name, out AudioClip clip)) {
            Debug.LogWarning($"[Sfx] missing clip '{name}'");
            return;
        }
        AudioSource src = instance.sources[instance.nextSource];
        instance.nextSource = (instance.nextSource + 1) % Voices;
        src.pitch = pitch;
        src.volume = volume;
        src.clip = clip;
        src.Play();
    }
}
