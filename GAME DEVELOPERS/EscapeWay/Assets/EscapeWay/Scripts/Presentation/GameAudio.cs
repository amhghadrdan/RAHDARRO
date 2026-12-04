using System.Collections.Generic;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeWay.Presentation
{
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }
        public const float DefaultMusicVolume = .55f, DefaultEffectsVolume = .9f;
        public bool Muted => PlayerPrefs.GetInt("muted", 0) == 1;
        public float MusicVolume => PlayerPrefs.GetFloat("musicVolume", DefaultMusicVolume);
        public float EffectsVolume => PlayerPrefs.GetFloat("effectsVolume", DefaultEffectsVolume);
        public float LastMusicVolume => PlayerPrefs.GetFloat("lastMusicVolume", DefaultMusicVolume);
        public float LastEffectsVolume => PlayerPrefs.GetFloat("lastEffectsVolume", DefaultEffectsVolume);

        private AudioSource music, effects, footsteps, ui, ambience;
        private GameCatalog catalog;
        private readonly Dictionary<string, AudioClip> matchClips = new Dictionary<string, AudioClip>();
        private readonly AudioClip[,] surfaces = new AudioClip[3, 3];
        private readonly AudioClip[] environments = new AudioClip[5];
        private bool effectsPaused, muted;
        private int stepVariant;
        private float musicLevel, effectsLevel, duck, duckTime, duckGain = 1;

        public static void Ensure(GameCatalog data)
        {
            if (Instance != null) return;
            var root = new GameObject("GameAudio");
            var audio = root.AddComponent<GameAudio>();
            Instance = audio;
            DontDestroyOnLoad(root);
            audio.Initialize(data);
        }

        private void Initialize(GameCatalog data)
        {
            catalog = data;
            music = AddSource(128, true);
            effects = AddSource(32);
            footsteps = AddSource(64);
            ui = AddSource(48);
            ambience = AddSource(192, true);
            music.clip = catalog.music;
            RefreshVolumes();
            if (music.clip != null) music.Play();
            SceneManager.activeSceneChanged += ChangedScene;
        }

        private AudioSource AddSource(int priority, bool loop = false)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.priority = priority;
            source.loop = loop;
            return source;
        }

        private void LoadMatchClips()
        {
            if (matchClips.Count != 0) return;
            foreach (var clip in Resources.LoadAll<AudioClip>("MatchAudio")) matchClips.Add(clip.name, clip);
            string[] names = { "stone", "snow", "neon" };
            for (int surface = 0; surface < names.Length; surface++)
                for (int variant = 0; variant < 3; variant++)
                    matchClips.TryGetValue($"step-{names[surface]}-{variant + 1}", out surfaces[surface, variant]);
            string[] worlds = { "forest", "volcano", "ice", "shadow", "neon" };
            for (int world = 0; world < worlds.Length; world++)
                matchClips.TryGetValue("ambient-" + worlds[world], out environments[world]);
        }

        public void SetArenaAmbience(CampaignEnvironment world)
        {
            LoadMatchClips();
            var clip = environments[(int)world];
            if (ambience.clip == clip) return;
            ambience.Stop();
            ambience.clip = clip;
            if (clip != null)
            {
                ambience.Play();
                if (effectsPaused) ambience.Pause();
            }
        }

        public void Step(CampaignEnvironment world)
        {
            if (muted || effectsPaused) return;
            LoadMatchClips();
            int surface = world == CampaignEnvironment.Ice ? 1 : world == CampaignEnvironment.Neon ? 2 : 0;
            var clip = surfaces[surface, stepVariant];
            stepVariant = (stepVariant + 1) % 3;
            footsteps.Stop();
            if (clip != null) footsteps.PlayOneShot(clip, .76f);
        }

        public void Toggle()
        {
            PlayerPrefs.SetInt("muted", Muted ? 0 : 1);
            PlayerPrefs.Save();
            RefreshVolumes();
        }

        public void SetVolumes(float musicValue, float effectsValue)
        {
            musicValue = Mathf.Clamp01(musicValue);
            effectsValue = Mathf.Clamp01(effectsValue);
            float previousMusic = MusicVolume, previousEffects = EffectsVolume;
            if (musicValue > 0 || previousMusic > 0) PlayerPrefs.SetFloat("lastMusicVolume", musicValue > 0 ? musicValue : previousMusic);
            if (effectsValue > 0 || previousEffects > 0) PlayerPrefs.SetFloat("lastEffectsVolume", effectsValue > 0 ? effectsValue : previousEffects);
            PlayerPrefs.SetFloat("musicVolume", musicValue);
            PlayerPrefs.SetFloat("effectsVolume", effectsValue);
            PlayerPrefs.Save();
            RefreshVolumes();
        }

        private void RefreshVolumes()
        {
            muted = Muted;
            musicLevel = muted ? 0 : MusicVolume;
            effectsLevel = muted ? 0 : EffectsVolume;
            music.volume = musicLevel * duckGain;
            effects.volume = footsteps.volume = ui.volume = effectsLevel;
            ambience.volume = effectsLevel * .36f;
        }

        public void Play(string kind)
        {
            if (muted) return;
            if (kind == "move")
            {
                Step(CampaignEnvironment.Forest);
                return;
            }

            bool interfaceCue = kind == "ui" || kind == "error" || kind == "turn";
            if (!interfaceCue && effectsPaused) return;
            LoadMatchClips();
            if (!matchClips.TryGetValue(kind, out var clip))
            {
                switch (kind)
                {
                    case "roll": clip = catalog.roll; break;
                    case "wall": clip = catalog.wall; break;
                    case "bomb": clip = catalog.bomb; break;
                    case "repair": clip = catalog.repair; break;
                    case "turn": clip = catalog.turn; break;
                    case "finish": clip = catalog.win; break;
                    case "lose": clip = catalog.lose; break;
                    case "impact": clip = catalog.impact; break;
                    case "start": clip = catalog.start; break;
                    default: clip = catalog.error; break;
                }
            }

            if (clip == null) return;
            if (interfaceCue)
            {
                ui.Stop();
                ui.PlayOneShot(clip, kind == "turn" ? .55f : .65f);
                return;
            }

            if (kind == "dice-contact" || kind == "dice-settle" || kind == "shield-end")
            {
                effects.PlayOneShot(clip, .66f);
                return;
            }

            effects.Stop();
            effects.clip = clip;
            effects.Play();
            if (kind == "bomb" || kind.StartsWith("impact", System.StringComparison.Ordinal))
            {
                duck = .58f;
                duckTime = .22f;
            }
            else if (kind == "portal-in" || kind == "shock" || kind == "trap")
            {
                duck = Mathf.Max(duck, .24f);
                duckTime = Mathf.Max(duckTime, .14f);
            }
        }

        private void Update()
        {
            bool paused = GameSession.Instance != null && GameSession.Instance.Paused;
            if (paused != effectsPaused)
            {
                effectsPaused = paused;
                if (paused)
                {
                    effects.Pause();
                    footsteps.Pause();
                    ambience.Pause();
                }
                else
                {
                    effects.UnPause();
                    footsteps.UnPause();
                    ambience.UnPause();
                }
            }

            float dt = Time.unscaledDeltaTime;
            float target = paused || duckTime <= 0 ? 1 : 1 - duck;
            duckGain = Mathf.MoveTowards(duckGain, target, dt * (target < duckGain ? 8f : 2.2f));
            music.volume = musicLevel * duckGain;
            if (duckTime > 0) duckTime -= dt;
            if (duckTime <= 0) duck = 0;
        }

        private void ChangedScene(Scene previous, Scene next)
        {
            effects.Stop();
            footsteps.Stop();
            ui.Stop();
            ambience.Stop();
            ambience.clip = null;
            effectsPaused = false;
            duckTime = duck = 0;
            duckGain = 1;
            music.volume = musicLevel;
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= ChangedScene;
            if (Instance == this) Instance = null;
        }
    }
}
