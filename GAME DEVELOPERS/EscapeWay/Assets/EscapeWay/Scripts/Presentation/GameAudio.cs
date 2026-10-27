using EscapeWay.Infrastructure;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }
        public bool Muted => PlayerPrefs.GetInt("muted", 0) == 1;
        public const float DefaultMusicVolume = .55f, DefaultEffectsVolume = .9f;
        public float MusicVolume => PlayerPrefs.GetFloat("musicVolume", DefaultMusicVolume);
        public float EffectsVolume => PlayerPrefs.GetFloat("effectsVolume", DefaultEffectsVolume);
        private AudioSource music, effects, footsteps;
        private float stepRemaining;
        private float duckRemaining;
        private bool effectsPaused;
        private GameCatalog catalog;
        public static void Ensure(GameCatalog data)
        {
            if (Instance != null) return;
            var o = new GameObject("GameAudio"); var a = o.AddComponent<GameAudio>(); a.catalog = data;
            Instance = a; DontDestroyOnLoad(o);
            a.music = o.AddComponent<AudioSource>(); a.music.loop = true; a.music.clip = data.music;
            a.effects = o.AddComponent<AudioSource>();a.footsteps=o.AddComponent<AudioSource>();
            a.music.spatialBlend=a.effects.spatialBlend=a.footsteps.spatialBlend=0;
            a.music.priority=128;a.effects.priority=32;a.footsteps.priority=64;
            a.Apply(); a.music.Play();
        }
        public void Toggle() { PlayerPrefs.SetInt("muted", Muted ? 0 : 1); PlayerPrefs.Save(); Apply(); }
        public void SetVolumes(float musicValue, float effectsValue)
        { PlayerPrefs.SetFloat("musicVolume", Mathf.Clamp01(musicValue)); PlayerPrefs.SetFloat("effectsVolume", Mathf.Clamp01(effectsValue)); PlayerPrefs.Save(); Apply(); }
        private void Apply() { music.volume = Muted ? 0 : MusicVolume*(duckRemaining>0?.25f:1f); effects.volume = Muted ? 0 : EffectsVolume; footsteps.volume=Muted?0:EffectsVolume; }
        public void Play(string kind)
        {
            if(kind=="move")
            {
                if(catalog.move!=null){effects.Stop();footsteps.clip=catalog.move;footsteps.Stop();footsteps.Play();stepRemaining=MatchPacing.Move;Duck(stepRemaining);}return;
            }
            AudioClip clip;
            switch (kind) { case "roll": clip = catalog.roll; break; case "move": clip = catalog.move; break;
                case "wall": clip = catalog.wall; break; case "bomb": clip = catalog.bomb; break;
                case "repair": clip = catalog.repair; break; case "turn": clip = catalog.turn; break;
                case "finish": clip = catalog.win; break; case "lose":clip=catalog.lose;break;case "impact":clip=catalog.impact;break;case "start":clip=catalog.start;break; default: clip = catalog.error; break; }
            if (clip != null)
            {
                // One foreground cue prevents long tails stacking as turns get faster.
                footsteps.Stop();stepRemaining=0;effects.Stop();effects.clip=clip;effects.Play();
                Duck(Mathf.Min(clip.length,.8f));
            }
        }
        private void Duck(float duration)
        {
            duckRemaining=Mathf.Max(duckRemaining,duration);
            music.volume=Mathf.Min(music.volume,Muted?0:MusicVolume*.25f);
        }
        private void Update()
        {
            bool paused=EscapeWay.Application.GameSession.Instance!=null&&EscapeWay.Application.GameSession.Instance.Paused;
            if(paused!=effectsPaused)
            {
                effectsPaused=paused;
                if(paused){effects.Pause();footsteps.Pause();}else{effects.UnPause();footsteps.UnPause();}
            }
            if(!paused&&stepRemaining>0){stepRemaining-=Time.unscaledDeltaTime;if(stepRemaining<=0)footsteps.Stop();}
            if(!paused)duckRemaining=Mathf.Max(0,duckRemaining-Time.unscaledDeltaTime);
            float target=Muted?0:MusicVolume*(duckRemaining>0?.25f:1f);
            music.volume=Mathf.MoveTowards(music.volume,target,Time.unscaledDeltaTime*4f);
        }
        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
