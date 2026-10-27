#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace EscapeWay.Editor
{
    public sealed class AndroidRepositories : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var settings = Path.Combine(Directory.GetParent(path).FullName, "settings.gradle");
            string text = File.ReadAllText(settings);
            // Google's official CDN serves the same Maven artifacts where the
            // dl.google.com endpoint responds with regional HTTP 404 errors.
            const string cdn = "maven { url 'https://redirector.gvt1.com/edgedl/android/maven2/' }";
            if (!text.Contains("redirector.gvt1.com")) text = text.Replace("google()", cdn + "\n        google()");
            File.WriteAllText(settings, text);
        }
    }
}
#endif
