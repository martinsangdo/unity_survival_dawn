using System;
using Torchlight;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public sealed class IosSubmission : IPreprocessBuildWithReport
{
    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.iOS ||
            (report.summary.options & BuildOptions.Development) != 0) return;

        if (!Uri.TryCreate(AdManager.PrivacyPolicyUrl, UriKind.Absolute, out var policy) ||
            policy.Scheme != Uri.UriSchemeHttps || policy.IsLoopback)
            throw new BuildFailedException("Set AdManager.PrivacyPolicyUrl to the public HTTPS policy before iOS release.");

        var settings = AssetDatabase.LoadMainAssetAtPath("Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset");
        if (!settings) throw new BuildFailedException("Missing Google Mobile Ads settings.");
        var appId = new SerializedObject(settings).FindProperty("adMobIOSAppId")?.stringValue ?? "";
        if (appId != "ca-app-pub-8762959223087619~3576903330" ||
            AdManager.IosRewardedUnit != "ca-app-pub-8762959223087619/8904417480")
            throw new BuildFailedException("Check Heroes by Fire iOS production AdMob IDs.");
    }

    public static void ExportDevelopment() => Export(BuildOptions.Development);
    public static void ExportRelease() => Export(BuildOptions.None);

    static void Export(BuildOptions options)
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
            throw new BuildFailedException("Launch Unity with -buildTarget iOS.");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/Relay.unity" },
            target = BuildTarget.iOS,
            locationPathName = options == BuildOptions.Development ? "Builds/iOS-Dev" : "Builds/iOS-Release",
            options = options
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("iOS export failed. Check the Unity build log.");
    }
}

#if UNITY_IOS
// The static Swift packages link into UnityFramework, leaving their manifests
// in BUILT_PRODUCTS_DIR. Give each SDK a separate resource bundle in the app.
static class IosPrivacyBundles
{
    [UnityEditor.Callbacks.PostProcessBuild(9999)]
    public static void IncludeManifests(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;
        var file = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(path);
        var project = new UnityEditor.iOS.Xcode.PBXProject();
        project.ReadFromFile(file);
        project.AddShellScriptBuildPhase(project.GetUnityMainTargetGuid(),
            "Include Google SDK privacy manifests", "/bin/sh", @"set -eu
for sdk in GoogleMobileAds UserMessagingPlatform; do
    src=""$BUILT_PRODUCTS_DIR/$sdk.framework/PrivacyInfo.xcprivacy""
    dst=""$TARGET_BUILD_DIR/$UNLOCALIZED_RESOURCES_FOLDER_PATH/$sdk.bundle""
    /usr/bin/plutil -lint ""$src""
    mkdir -p ""$dst""
    cp ""$src"" ""$dst/PrivacyInfo.xcprivacy""
done");
        project.WriteToFile(file);
    }
}
#endif
