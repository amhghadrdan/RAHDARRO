using System.Collections;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace EscapeWay.Tests
{
    public sealed class GameAudioMixTests
    {
#if UNITY_EDITOR
        [UnityTest] public IEnumerator StrongerDefaultsDuckMusicAndRespectSavedMuteAndVolumes()
        {
            var keys=new[]{"musicVolume","effectsVolume","muted","lastMusicVolume","lastEffectsVolume"};
            var existed=new bool[keys.Length];var values=new float[keys.Length];
            for(int i=0;i<keys.Length;i++){existed[i]=PlayerPrefs.HasKey(keys[i]);values[i]=i==2?PlayerPrefs.GetInt(keys[i]):PlayerPrefs.GetFloat(keys[i]);PlayerPrefs.DeleteKey(keys[i]);}
            if(GameAudio.Instance!=null)UnityEngine.Object.Destroy(GameAudio.Instance.gameObject);
            yield return null;
            try {
                var catalog=AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
                GameAudio.Ensure(catalog);var audio=GameAudio.Instance;var sources=audio.GetComponents<AudioSource>();
                Assert.AreEqual(.55f,audio.MusicVolume);Assert.AreEqual(.9f,audio.EffectsVolume);
                Assert.AreEqual(.55f,sources[0].volume);
                audio.Play("bomb");
                Assert.AreSame(catalog.bomb,sources[1].clip);
                Assert.AreEqual(.55f,sources[0].volume,"Music should ramp into the effect");
                yield return new WaitForSecondsRealtime(.12f);
                Assert.LessOrEqual(sources[0].volume,.35f);
                audio.SetVolumes(.7f,.8f);Assert.AreEqual(.7f,audio.MusicVolume);Assert.AreEqual(.8f,sources[1].volume);
                Assert.LessOrEqual(sources[0].volume,.45f,"Changing volume must preserve foreground headroom");
                audio.Toggle();foreach(var source in sources)Assert.AreEqual(0,source.volume);
                audio.Toggle();Assert.AreEqual(.8f,sources[1].volume);
                yield return new WaitForSecondsRealtime(.44f);
                Assert.AreEqual(.7f,sources[0].volume,.015f);
                var cues=new System.Collections.Generic.HashSet<AudioClip>();
                foreach (string cue in new[]{"portal-in","portal-out","shield","shock","repair"})
                {
                    audio.Play(cue);
                    Assert.That(sources[1].clip.name, Is.EqualTo(cue));
                    Assert.True(cues.Add(sources[1].clip));
                }
                UnityEngine.Object.Destroy(audio.gameObject);yield return null;
                GameAudio.Ensure(catalog);Assert.AreEqual(.7f,GameAudio.Instance.MusicVolume);Assert.AreEqual(.8f,GameAudio.Instance.EffectsVolume);
            } finally {
                if(GameAudio.Instance!=null)UnityEngine.Object.Destroy(GameAudio.Instance.gameObject);
                for(int i=0;i<keys.Length;i++) {
                    if(!existed[i])PlayerPrefs.DeleteKey(keys[i]);
                    else if(i==2)PlayerPrefs.SetInt(keys[i],(int)values[i]);else PlayerPrefs.SetFloat(keys[i],values[i]);
                }
                PlayerPrefs.Save();
            }
            yield return null;
        }
#endif
    }
}
