#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

// Fixes AGP 9.0 (Unity 6.3) duplicate namespace collision between
// :googlemobileads-unity: and :unityLibrary:GoogleMobileAdsPlugin.androidlib.
public class FixAdMobNamespacePostProcessor : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 999;

    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        string libDir = Path.Combine(unityLibraryPath, "GoogleMobileAdsPlugin.androidlib");
        if (!Directory.Exists(libDir)) return;

        string gradlePath = Path.Combine(libDir, "build.gradle");
        if (File.Exists(gradlePath))
        {
            string txt = File.ReadAllText(gradlePath);
            txt = txt.Replace("namespace \"com.google.unity.ads\"", "namespace \"com.google.unity.ads.plugin\"");
            File.WriteAllText(gradlePath, txt);
        }

        string manifestPath = Path.Combine(libDir, "AndroidManifest.xml");
        if (File.Exists(manifestPath))
        {
            string txt = File.ReadAllText(manifestPath);
            txt = txt.Replace("package=\"com.google.unity.ads.plugin\"", "");
            txt = txt.Replace("package=\"com.google.unity.ads\"", "");
            File.WriteAllText(manifestPath, txt);
        }
    }
}
#endif
