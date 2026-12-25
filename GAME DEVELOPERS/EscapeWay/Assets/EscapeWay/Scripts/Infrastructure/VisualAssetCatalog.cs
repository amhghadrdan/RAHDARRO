using UnityEngine;

namespace EscapeWay.Infrastructure
{
    [CreateAssetMenu(menuName="Escape Way/Visual Assets V04")]
    public sealed class VisualAssetCatalog : ScriptableObject
    {
        public GameCatalog ui;
        public BoardPresentationSettings presentation;
        public GameObject arena;
        public GameObject[] walls,bombs,characters;
        [Tooltip("Optional costume textures in character order. RGB is cloth color and alpha controls the surface finish.")]
        public Texture2D[] costumeOverrides = new Texture2D[4];
        public AnimationClip[] clips;
        public Sprite[] characterPortraits,wallIcons,bombIcons;
        public string[] wallNames={"معمولی","آهنی","جادویی","الماسی"};
        public string[] bombNames={"معمولی","آجری","گیاهی","جادویی","طلایی","خیبرشکن"};
        public Material cyan,gold,damage,smoke;
        public Cubemap environment;
        public AnimationClip Clip(int character,string action)
        {
            string prefix=new[]{"Engineer","Warrior","Wizard","King"}[character];
            foreach(var clip in clips) if(clip!=null&&clip.name.Contains(prefix)&&clip.name.EndsWith(action)) return clip;
            return null;
        }
    }
}
