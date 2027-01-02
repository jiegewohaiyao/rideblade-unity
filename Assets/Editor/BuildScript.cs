using System.IO;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildScript
{
    static void AddAlwaysIncludedShader(string name)
    {
        Shader sh = Shader.Find(name);
        if (sh == null) { Debug.LogWarning("SHADER NOT FOUND: " + name); return; }
        Object gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
        SerializedObject so = new SerializedObject(gs);
        SerializedProperty arr = so.FindProperty("m_AlwaysIncludedShaders");
        for (int i = 0; i < arr.arraySize; i++)
        {
            if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) return;
        }
        arr.InsertArrayElementAtIndex(arr.arraySize);
        arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        Debug.Log("SHADER INCLUDED: " + name);
    }

    static void SetupModels()
    {
        string dir = "Assets/Resources/Models";
        if (!Directory.Exists(dir)) { Debug.Log("NO MODEL DIR"); return; }
        foreach (string f in Directory.GetFiles(dir, "*.fbx"))
        {
            string path = f.Replace("\\", "/");
            ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) continue;
            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.importAnimation = true;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.SaveAndReimport();
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            AnimationClip[] clips = modelAsset != null ? AnimationUtility.GetAnimationClips(modelAsset) : new AnimationClip[0];
            string cn = "";
            foreach (AnimationClip c in clips) cn += c.name + ",";
            Debug.Log("MODEL " + path + " clips=" + clips.Length + " : " + cn);
        }
    }

    static void SetupURP()
    {
        Directory.CreateDirectory("Assets/Settings");
        UniversalRenderPipelineAsset urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/URPAsset.asset");
        if (urp == null)
        {
            urp = UniversalRenderPipelineAsset.Create();
            AssetDatabase.CreateAsset(urp, "Assets/Settings/URPAsset.asset");
        }
        urp.msaaSampleCount = 4;
        urp.shadowDistance = 100f;
        urp.shadowCascadeCount = 2;
        urp.supportsHDR = true;
        EditorUtility.SetDirty(urp);
        GraphicsSettings.defaultRenderPipeline = urp;
        QualitySettings.renderPipeline = urp;
        AssetDatabase.SaveAssets();
        Debug.Log("URP CONFIGURED " + (urp != null));
    }

    public static void Build()
    {
        SetupModels();
        SetupURP();
        Directory.CreateDirectory("Assets/Scenes");
        const string scenePath = "Assets/Scenes/Main.unity";

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

        AddAlwaysIncludedShader("Standard");
        AddAlwaysIncludedShader("Sprites/Default");
        AddAlwaysIncludedShader("Skybox/Procedural");
        AddAlwaysIncludedShader("Universal Render Pipeline/Lit");
        AddAlwaysIncludedShader("Universal Render Pipeline/Unlit");

        PlayerSettings.productName = "RideBlade";
        PlayerSettings.companyName = "Kovak";
        PlayerSettings.bundleVersion = "0.2.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.kovak.rideblade");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.forceInternetPermission = false;
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = "keystore.jks";
        PlayerSettings.Android.keystorePass = "android123";
        PlayerSettings.Android.keyaliasName = "rb";
        PlayerSettings.Android.keyaliasPass = "android123";

        Directory.CreateDirectory("build");
        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = "build/RideBlade.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("BUILD RESULT: " + report.summary.result + " size " + report.summary.totalSize);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
        }
    }
}
