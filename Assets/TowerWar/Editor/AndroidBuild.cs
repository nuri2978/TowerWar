using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TowerWar.EditorTools
{
    /// <summary>
    /// Menu: Tower War > Android APK Olustur. Cikti: proje klasorunde Builds/TowerWar.apk
    /// Debug anahtariyla imzalanir: telefona kurulur, Google Play'e yuklenmez.
    /// </summary>
    public static class AndroidBuild
    {
        private const string ScenePath = "Assets/TowerWar/Scenes/Game.unity";
        private const string OutputPath = "Builds/TowerWar.apk";
        private const string ApplicationId = "com.towerwar.game";

        [MenuItem("Tower War/Android APK Olustur", false, 1)]
        public static void BuildApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Fail("Android Build Support kurulu degil.\n\nUnity Hub > Installs > disli simgesi > Add modules: " +
                     "Android Build Support, OpenJDK, Android SDK & NDK Tools. Sonra Unity'yi yeniden acin.");
                return;
            }
            if (!File.Exists(ScenePath))
            {
                Fail("Oyun sahnesi yok. Once Tower War > Projeyi Kur menusunu calistirin.");
                return;
            }

            PlayerSettings.productName = "Tower War";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                targetGroup = BuildTargetGroup.Android,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                Fail("APK olusturulamadi. Console penceresindeki ilk kirmizi hataya bakin.");
                return;
            }
            Debug.Log("Tower War: APK hazir -> " + Path.GetFullPath(OutputPath));
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(OutputPath);
        }

        /// <summary>GitHub Actions girisi: bos projeden sahneyi kurar ve APK'yi derler.</summary>
        public static void BuildFromCommandLine()
        {
            TowerWarBuilder.Build();
            BuildApk();
        }

        private static void Fail(string message)
        {
            if (Application.isBatchMode) throw new BuildFailedException(message);
            EditorUtility.DisplayDialog("Tower War", message, "Tamam");
        }
    }
}
