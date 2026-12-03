using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

/// <summary>
/// Menu: Tower Defense > Setup AR + AI. One-time project setup for the barem features:
/// ARCore loader, a Universal renderer for the AR camera (the game itself keeps the 2D renderer),
/// AR board/plane assets, and Android settings. Safe to run again.
/// </summary>
public static class BaremSetup
{
    const string ArDir = "Assets/Resources/AR";

    [MenuItem("Tower Defense/Setup AR + AI")]
    public static void Run()
    {
        Directory.CreateDirectory(ArDir);
        CreateArAssets();
        AddArRenderer();
        ConfigureXR();
        ConfigureAndroid();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Barem] Setup complete: ARCore loader, AR renderer, AR assets, Android settings.");
    }

    static Material MakeMat(string name, Color color, bool transparent)
    {
        var path = $"{ArDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color);
        if (transparent)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static void CreateArAssets()
    {
        MakeMat("BoardMat", Color.white, false);
        var planeMat = MakeMat("PlaneMat", new Color(1f, 1f, 1f, 0.25f), true);

        const string prefabPath = ArDir + "/ARPlane.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)) return;
        var go = new GameObject("ARPlane") { layer = TowerDefense.Gameplay.TDArMode.BoardLayer };
        go.AddComponent<ARPlane>();
        go.AddComponent<MeshFilter>();
        go.AddComponent<MeshRenderer>().sharedMaterial = planeMat;
        var line = go.AddComponent<LineRenderer>();
        line.widthMultiplier = 0.005f;
        line.useWorldSpace = false;
        line.sharedMaterial = planeMat;
        go.AddComponent<ARPlaneMeshVisualizer>();
        PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);
    }

    /// <summary>The game uses the 2D Renderer; the AR camera needs a Universal Renderer with the AR background feature.</summary>
    static void AddArRenderer()
    {
        const string rendererPath = "Assets/Settings/AR_UniversalRenderer.asset";
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
        if (!data)
        {
            data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data, rendererPath);
            var feature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
            feature.name = "ARBackgroundRendererFeature";
            AssetDatabase.AddObjectToAsset(feature, data);
            data.rendererFeatures.Add(feature);
            data.SetDirty();
            EditorUtility.SetDirty(data);
        }

        int index = -1;
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
            var so = new SerializedObject(asset);
            var list = so.FindProperty("m_RendererDataList");
            int found = -1;
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == data) found = i;
            if (found < 0)
            {
                list.InsertArrayElementAtIndex(list.arraySize);
                found = list.arraySize - 1;
                list.GetArrayElementAtIndex(found).objectReferenceValue = data;
                so.ApplyModifiedProperties();
            }
            if (index >= 0 && index != found) Debug.LogWarning("[Barem] AR renderer index differs between pipeline assets");
            index = found;
        }
        File.WriteAllText($"{ArDir}/ar_renderer_index.txt", index.ToString());
    }

    static void ConfigureXR()
    {
        Directory.CreateDirectory("Assets/XR");
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget))
        {
            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
        }
        if (!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.Android))
            perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);
        if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
            perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);
        XRPackageMetadataStore.AssignLoader(perTarget.ManagerSettingsForBuildTarget(BuildTargetGroup.Android),
            "UnityEngine.XR.ARCore.ARCoreLoader", BuildTargetGroup.Android);
        perTarget.SettingsForBuildTarget(BuildTargetGroup.Android).InitManagerOnStart = true;

        // Optional: phones without ARCore still install and play the normal 2D game.
        var arcore = UnityEditor.XR.ARCore.ARCoreSettings.GetOrCreateSettings();
        arcore.requirement = UnityEditor.XR.ARCore.ARCoreSettings.Requirement.Optional;
        EditorUtility.SetDirty(arcore);
    }

    static void ConfigureAndroid()
    {
        if ((int)PlayerSettings.Android.minSdkVersion < 24)
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed; // http:// backend on the LAN
    }
}
