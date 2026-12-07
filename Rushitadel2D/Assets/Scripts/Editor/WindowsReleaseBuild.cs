#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WindowsReleaseBuild
{
    public static void Run()
    {
        string folder=Environment.GetEnvironmentVariable("RUSHITADEL_RELEASE_OUTPUT");
        if(string.IsNullOrWhiteSpace(folder))throw new InvalidOperationException("Set RUSHITADEL_RELEASE_OUTPUT to the release folder.");
        Directory.CreateDirectory(folder);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{"Assets/Scenes/Title.unity","Assets/Scenes/inGame.unity"},
            locationPathName=Path.Combine(folder,"Rushitadel.exe"),
            target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.CompressWithLz4HC
        });
        var s=report.summary;
        File.WriteAllText(Path.Combine(folder,"build-report.txt"),
            $"Result: {s.result}\nUnity: {Application.unityVersion}\nTarget: {s.platform}\nSize: {s.totalSize}\nErrors: {s.totalErrors}\nWarnings: {s.totalWarnings}\nDuration: {s.totalTime}\nScenes: Title, inGame\nDevelopment: false\n");
        Debug.Log($"RUSHITADEL_RELEASE {s.result} errors={s.totalErrors} bytes={s.totalSize}");
        EditorApplication.Exit(s.result==BuildResult.Succeeded?0:1);
    }
}
#endif
