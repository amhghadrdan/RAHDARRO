using EscapeWay.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeWay.Tests
{
    public sealed class PresentationAssetTests
    {
        private const string Root="Assets/EscapeWay";
        [Test] public void CameraAndArtCatalogContainApprovedPresentationAssets()
        {
            var c=AssetDatabase.LoadAssetAtPath<GameCatalog>(Root+"/Settings/GameCatalog.asset");
            Assert.That(c.presentation,Is.Not.Null); Assert.That(c.presentation.elevation,Is.EqualTo(78)); Assert.That(c.presentation.immersiveCamera,Is.True); Assert.That(c.presentation.orbitSeconds,Is.EqualTo(.8f));
            Assert.That(c.presentation.wallSize.y,Is.EqualTo(.85f)); Assert.That(c.bombModel,Is.Not.Null);
            Assert.That(c.moveIcon,Is.Not.Null); Assert.That(c.wallIcon,Is.Not.Null); Assert.That(c.bombIcon,Is.Not.Null);
        }
        [TestCase("Character_Engineer",2048)] [TestCase("Character_Warrior",2048)] [TestCase("Character_Wizard",2048)] [TestCase("Character_King",2048)]
        [TestCase("Arena_Neon",2048)] [TestCase("Wall_Neon_A",1024)] [TestCase("Wall_Neon_B",1024)]
        public void MobileMaterialsReferenceAllFourCorrectlyImportedMaps(string name,int size)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Art/Materials/"+name+".mat");
            foreach(var property in new[]{"_MainTex","_BumpMap","_MetallicGlossMap","_OcclusionMap"}) Assert.That(material.GetTexture(property),Is.Not.Null,name+property);
            foreach(var suffix in new[]{"BaseColor","Normal","MetallicSmoothness","Occlusion"})
            {
                string path=Root+"/Art/Textures/"+name+"_"+suffix+".png"; var t=AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.That(t.maxTextureSize,Is.EqualTo(size)); Assert.That(t.sRGBTexture,Is.EqualTo(suffix=="BaseColor"));
                Assert.That(t.GetPlatformTextureSettings("Android").format,Is.EqualTo(TextureImporterFormat.ASTC_6x6));
            }
        }
    }
}
