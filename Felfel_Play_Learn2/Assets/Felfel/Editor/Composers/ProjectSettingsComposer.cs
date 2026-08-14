using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Felfel.EditorTools
{
    /// <summary>
    /// Applies the player settings the product contract requires, so a fresh clone builds the
    /// right thing without anyone remembering a checklist.
    ///
    /// The privacy-critical one is the INTERNET permission: Unity adds it automatically unless
    /// it is explicitly forced off, and this build must have no networking of any kind.
    /// </summary>
    public static class ProjectSettingsComposer
    {
        [MenuItem("Felfel/Apply Project Settings", priority = 20)]
        public static void Apply()
        {
            PlayerSettings.companyName = "Felfel Studio";
            PlayerSettings.productName = "Felfel: Move & Learn";

            // Landscape only. A child holds a tablet sideways for this game; portrait would
            // crop the two answer choices.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetApiCompatibilityLevel(android, ApiCompatibilityLevel.NET_Standard_2_1);

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // No networking anywhere in this build. Unity adds INTERNET by default, so it is
            // forced off rather than merely left unused.
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;

            PlayerSettings.bundleVersion = "0.3.0";
            PlayerSettings.Android.bundleVersionCode = 3;
            PlayerSettings.applicationIdentifier = "com.felfelstudio.moveandlearn";

            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.runInBackground = false;

            // 30 FPS is set at runtime in GameBootstrap; vSync must be off for it to be honoured.
            QualitySettings.vSyncCount = 0;

            AssetDatabase.SaveAssets();
            Debug.Log("[Felfel] Project settings applied: landscape-only, IL2CPP/ARM64, no INTERNET permission.");
        }
    }
}
