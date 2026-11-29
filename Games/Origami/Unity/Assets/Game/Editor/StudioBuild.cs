using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/// <summary>
/// CI build entry point (GameCI buildMethod: StudioBuild.Build).
/// <para>
/// ORIGAMI-022 (render spike, Docs/research/2026-11-29-artdir-plan.md D2 + -critique.md A3/A4/A7):
/// <list type="number">
/// <item>Colour space: logs <c>PlayerSettings.colorSpace</c>, switches to <see cref="TargetColorSpace"/> (Linear) here only —
/// never from an <c>[InitializeOnLoad]</c> class (critique A3: no mid-session texture reimport during the test run) — and logs it again.</item>
/// <item>Generates the single bootstrap scene with a <b>Main Camera</b> (<see cref="CreateMainCamera"/>): HDR on, Forward path,
/// <c>PostProcessLayer</c> with SMAA, volume layer <see cref="PostVolumeLayer"/>, initialised with the package's
/// <c>PostProcessResources</c> loaded through the AssetDatabase. The serialized reference in the scene is what puts the PPv2
/// shaders into the player (plan R1). Runtime code (<c>CameraRig</c>, <c>ShotTour</c>, later <c>PostVolume</c>) reuses
/// <c>Camera.main</c> and its layer instead of creating its own (critique A7).</item>
/// <item>No fog: <c>RenderSettings.fog</c> stays false (ARCHITECTURE §14.5 kept, critique A4).</item>
/// <item>ORIGAMI-023 (critique A1): generates the Standard template materials (<see cref="Origami.EditorTools.TemplateMaterials"/>) into
/// their Resources folder before the build, so the player keeps their shader variants (<see cref="PrepareGeneratedAssets"/>).</item>
/// <item>Builds StandaloneWindows64.</item>
/// </list>
/// Every step prints a <c>[StudioBuild]</c> line so the CI log proves what the player got.
/// </para>
/// </summary>
public static class StudioBuild
{
    public const string ScenePath = "Assets/Game/Scenes/Generated/Bootstrap.unity";

    /// <summary>The package's resource asset (references every PPv2 shader, SMAA LUTs, blue noise).</summary>
    public const string PostProcessResourcesPath = "Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset";

    /// <summary>
    /// Built-in layer used for post-process volumes (0 = Default). TagManager is not committed, so only built-in layers exist
    /// (critique A7). The camera's <c>PostProcessLayer.volumeLayer</c> is <c>1 &lt;&lt; PostVolumeLayer</c>.
    /// </summary>
    public const int PostVolumeLayer = 0;

    public const string MainCameraName = "Main Camera";

    /// <summary>Colour space the player is built with.</summary>
    public static ColorSpace TargetColorSpace => ColorSpace.Linear;

    public static void Build()
    {
        ConfigureColorSpace();
        PrepareGeneratedAssets();

        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.fog = false;
        var cam = CreateMainCamera();
        Debug.Log("[StudioBuild] scene camera: " + DescribeCamera(cam) + $" fog={RenderSettings.fog}");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        var output = GetArg("-customBuildPath") ?? "Build/Windows/Origami.exe";
        var started = DateTime.UtcNow;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });

        var summary = report.summary;
        Debug.Log($"[StudioBuild] result={summary.result} errors={summary.totalErrors} size={summary.totalSize} " +
                  $"buildSeconds={(DateTime.UtcNow - started).TotalSeconds:F0} colorSpace={PlayerSettings.colorSpace} output={output}");
        if (summary.result != BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
        }
    }

    /// <summary>
    /// Generated assets the player needs that are not committed (ORIGAMI-023): the template materials. Returns the number of
    /// templates written. Also run before every test run by the ArtImport test assembly's <c>[PrebuildSetup]</c>.
    /// </summary>
    public static int PrepareGeneratedAssets()
    {
        var n = Origami.EditorTools.TemplateMaterials.EnsureGenerated();
        Debug.Log($"[StudioBuild] template materials: {n} in {Origami.EditorTools.TemplateMaterials.Folder}");
        return n;
    }

    /// <summary>Logs the colour space before/after and switches to <see cref="TargetColorSpace"/> when it differs.</summary>
    public static void ConfigureColorSpace()
    {
        var before = PlayerSettings.colorSpace;
        if (before != TargetColorSpace) PlayerSettings.colorSpace = TargetColorSpace;
        Debug.Log($"[StudioBuild] colorSpace before={before} after={PlayerSettings.colorSpace} " +
                  $"(changed={before != PlayerSettings.colorSpace})");
    }

    /// <summary>
    /// Creates the build scene's main camera in the active scene (see the class remarks). Also used by the EditMode render
    /// tests, which destroy the returned object.
    /// </summary>
    public static Camera CreateMainCamera()
    {
        var go = new GameObject(MainCameraName) { tag = "MainCamera" };
        var cam = go.AddComponent<Camera>();
        cam.allowHDR = true;
        cam.allowMSAA = false;   // SMAA on the layer instead (MSAA + PPv2 costs a resolve and does not smooth specular)
        cam.renderingPath = RenderingPath.Forward;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;

        var layer = go.AddComponent<PostProcessLayer>();
        layer.Init(LoadPostProcessResources());
        layer.volumeTrigger = go.transform;
        layer.volumeLayer = 1 << PostVolumeLayer;
        layer.antialiasingMode = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
        layer.stopNaNPropagation = true;
        return cam;
    }

    /// <summary>The package resources (null and an error log if the package is missing).</summary>
    public static PostProcessResources LoadPostProcessResources()
    {
        var res = AssetDatabase.LoadAssetAtPath<PostProcessResources>(PostProcessResourcesPath);
        if (res == null) Debug.LogError("[StudioBuild] PostProcessResources not found at " + PostProcessResourcesPath);
        return res;
    }

    /// <summary>The serialized <c>m_Resources</c> of a layer (no public getter in PPv2 3.5.4).</summary>
    public static PostProcessResources SerializedResources(PostProcessLayer layer)
    {
        if (layer == null) return null;
        var so = new SerializedObject(layer);
        var prop = so.FindProperty("m_Resources");
        return prop != null ? prop.objectReferenceValue as PostProcessResources : null;
    }

    private static string DescribeCamera(Camera cam)
    {
        var layer = cam.GetComponent<PostProcessLayer>();
        var res = SerializedResources(layer);
        return $"tag={cam.tag} hdr={cam.allowHDR} msaa={cam.allowMSAA} path={cam.renderingPath} " +
               $"ppLayer={(layer != null)} aa={(layer != null ? layer.antialiasingMode.ToString() : "-")} " +
               $"volumeLayer={(layer != null ? layer.volumeLayer.value : 0)} resources={(res != null ? AssetDatabase.GetAssetPath(res) : "null")} " +
               $"uber={(res != null && res.shaders != null && res.shaders.uber != null ? res.shaders.uber.name : "null")}";
    }

    private static string GetArg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == name) return args[i + 1];
        }
        return null;
    }
}
