using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class VistaBuild : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (File.Exists("Assets/Resources/VistaConfig.txt") || File.Exists("Assets/Resources/vista_config.json"))
            throw new BuildFailedException("Move the legacy config out of Assets to UserSettings/VistaConfig.txt before building. Resources are packaged into the app.");
    }

    public static void Android()
    {
        Directory.CreateDirectory("Builds");
        EditorUserBuildSettings.buildAppBundle = false;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Builds/VISTA.apk",
            target = BuildTarget.Android,
            options = BuildOptions.CompressWithLz4
        });
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Android build failed");
        Debug.Log("VISTA APK built successfully.");
    }
}
