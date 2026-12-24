using System;
using System.Collections.Generic;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using GanimiKava.Services;
using UnityEngine;

namespace GanimiKava.Player
{
    /// <summary>Plays music and sound effects across menus and levels. A recording registered as audio/{id}
    /// replaces the made-up placeholder.</summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        private const int Voices = 8;

        private readonly Dictionary<SoundId, AudioClip> clips = new Dictionary<SoundId, AudioClip>();
        private readonly Dictionary<SoundId, float> lastPlayed = new Dictionary<SoundId, float>();
        private readonly AudioSource[] voices = new AudioSource[Voices];
        private GameServices services;
        private AudioSource music;
        private SoundId wanted = SoundId.MusicCalm;
        private int next;

        public static AudioDirector Instance { get; private set; }

        public static void Create(GameServices ready)
        {
            if (Instance != null) return;
            var host = new GameObject("Audio");
            DontDestroyOnLoad(host);
            Instance = host.AddComponent<AudioDirector>();
            Instance.Init(ready);
        }

        private void Init(GameServices ready)
        {
            services = ready;
            if (FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            for (var i = 0; i < Voices; i++) voices[i] = gameObject.AddComponent<AudioSource>();

            var feedback = services.Content.Feedback;
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                var name = Name(id);
                var sound = feedback.sounds.Find(s => s.id == name);
                var samples = Synth.Render(sound, feedback.sampleRate);
                var clip = AudioClip.Create(name, samples.Length, 1, feedback.sampleRate, false);
                clip.SetData(samples, 0);
                clips[id] = clip;
                LoadRecording(id, "audio/" + name);
            }
            Music(wanted);
        }

        private static string Name(SoundId id) =>
            id == SoundId.MusicCalm ? "music_calm" : id == SoundId.MusicBattle ? "music_battle" : id.ToString().ToLowerInvariant();

        private async void LoadRecording(SoundId id, string key)
        {
            try
            {
                if (!await services.Assets.ExistsAsync(key)) return;
                clips[id] = await services.Assets.LoadAsync<AudioClip>(key);
                if (id == wanted) Music(id);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Ganimi Kava] {e.Message}");
            }
        }

        public void Music(SoundId id)
        {
            wanted = id;
            if (music.clip != clips[id])
            {
                music.clip = clips[id];
                music.Play();
            }
        }

        /// <param name="loudness">0..1 before the player's volume setting.</param>
        public void Play(SoundId id, float loudness = 1f)
        {
            // Many blows in one instant would only be noise.
            if (lastPlayed.TryGetValue(id, out var last) && Time.unscaledTime - last < 0.05f) return;
            lastPlayed[id] = Time.unscaledTime;

            var voice = voices[next];
            next = (next + 1) % Voices;
            voice.PlayOneShot(clips[id], Mathf.Clamp01(loudness) * services.Save.Data.settings.sfxVolume);
        }

        /// <summary>A sound somewhere in the level, quieter the further it is from the listener's place.</summary>
        public void PlayAt(SoundId id, Vector3 position, Vector3 ear) =>
            Play(id, 1f - Vector3.Distance(position, ear) / services.Content.Feedback.hearingMetres);

        private void Update() => music.volume = services.Save.Data.settings.musicVolume;
    }
}
