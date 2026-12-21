using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEngine;

// Fixes AGP 9.0 (Unity 6.3) duplicate namespace collision between
// :googlemobileads-unity: and :unityLibrary:GoogleMobileAdsPlugin.androidlib.
// Intentionally NOT wrapped in #if UNITY_ANDROID so it still runs when
// BuildPipeline.BuildPlayer(BuildTarget.Android) is invoked before an Android
// script recompile (matching GoogleMobileAds' own GradleProcessor).
public class FixAdMobNamespacePostProcessor : IPostGenerateGradleAndroidProject
{
    private const string TargetNamespace = "com.google.unity.ads.plugin";
    private const string AppIdMetaName = "com.google.android.gms.ads.APPLICATION_ID";

    public int callbackOrder => 999;

    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        string libDir = Path.Combine(unityLibraryPath, "GoogleMobileAdsPlugin.androidlib");
        if (!Directory.Exists(libDir)) return;

        string gradlePath = Path.Combine(libDir, "build.gradle");
        if (File.Exists(gradlePath))
        {
            string txt = File.ReadAllText(gradlePath);
            string updated = Regex.Replace(
                txt,
                @"namespace\s+[""']com\.google\.unity\.ads[""']",
                $"namespace \"{TargetNamespace}\"");
            if (updated != txt)
            {
                File.WriteAllText(gradlePath, updated);
                Debug.Log($"[FixAdMobNamespacePostProcessor] Updated namespace in {gradlePath} to {TargetNamespace}");
            }
        }

        string manifestPath = Path.Combine(libDir, "AndroidManifest.xml");
        if (File.Exists(manifestPath))
        {
            XDocument doc = XDocument.Load(manifestPath);
            XElement manifest = doc.Element("manifest");
            if (manifest != null)
            {
                XAttribute pkgAttr = manifest.Attribute("package");
                if (pkgAttr != null) pkgAttr.Remove();

                // Remove legacy <uses-sdk> which AGP 9 warns is overridden by DSL minSdk.
                manifest.Elements("uses-sdk").Remove();

                // Ensure AdMob APPLICATION_ID metadata is present even if ManifestProcessor
                // was skipped during a cross-target BuildPlayer call.
                XElement application = manifest.Element("application");
                if (application != null)
                {
                    XNamespace androidNs = "http://schemas.android.com/apk/res/android";
                    bool hasAppId = application.Elements("meta-data")
                        .Any(e => (string)e.Attribute(androidNs + "name") == AppIdMetaName);

                    if (!hasAppId)
                    {
                        string appId = ReadConfiguredAndroidAppId();
                        if (!string.IsNullOrEmpty(appId))
                        {
                            application.Add(new XElement("meta-data",
                                new XAttribute(androidNs + "name", AppIdMetaName),
                                new XAttribute(androidNs + "value", appId)));
                            Debug.Log($"[FixAdMobNamespacePostProcessor] Injected {AppIdMetaName} into {manifestPath}");
                        }
                    }
                }

                doc.Save(manifestPath);
            }
        }
    }

    private static string ReadConfiguredAndroidAppId()
    {
        string settingsPath = Path.Combine(Application.dataPath, "GoogleMobileAds", "Resources", "GoogleMobileAdsSettings.asset");
        if (!File.Exists(settingsPath)) return null;

        foreach (string line in File.ReadLines(settingsPath))
        {
            int idx = line.IndexOf("adMobAndroidAppId:");
            if (idx >= 0)
            {
                string val = line.Substring(idx + "adMobAndroidAppId:".Length).Trim();
                if (!string.IsNullOrEmpty(val)) return val;
            }
        }

        return null;
    }
}
