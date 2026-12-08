// Builds the Week 11 VR Puzzle Room by following the teacher's slides.
//   BuildPuzzle.ImportSamples -> XRI "Starter Assets" + "XR Device Simulator" samples (own run)
//   BuildPuzzle.Run           -> URP, OpenXR, scene, events, checks, .unitypackage export
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.PackageManager.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
#if UNITY_6000_0_OR_NEWER
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
#endif
using Object = UnityEngine.Object;

public static class BuildPuzzle
{
    const string ScenePath = "Assets/Scenes/PuzzleRoom.unity";
    const string Mat = "Assets/Materials/";
    const string StudentId = "1132036";

    // ---------- phase: samples (1.6) ----------
    public static void ImportSamples()
    {
        var samples = Sample.FindByPackage("com.unity.xr.interaction.toolkit", null).ToList();
        foreach (var s in samples) Debug.Log("[PZL] sample: " + s.displayName + " imported=" + s.isImported);
        foreach (var s in samples)
        {
            bool want = s.displayName == "Starter Assets" || s.displayName.Contains("Simulator");
            if (want && !s.isImported)
            {
                bool ok = s.Import(Sample.ImportOptions.OverridePreviousImports | Sample.ImportOptions.HideImportWindow);
                Debug.Log("[PZL] import " + s.displayName + " -> " + ok);
            }
        }
        AssetDatabase.Refresh();
    }

    // ---------- phase: everything else ----------
    public static void Run()
    {
        SetActiveInputBoth();
        Directory.CreateDirectory(Mat);
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Settings");
        SetupURP();
        SetupOpenXR();
        BuildScene();
        AssetDatabase.SaveAssets();
        CheckLeverDirection();
        Export();
        Debug.Log("[PZL] DONE");
    }

    public static void SetActiveInputBoth()
    {
        var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
        var so = new SerializedObject(ps);
        var p = so.FindProperty("activeInputHandler");
        if (p != null && p.intValue != 2) { p.intValue = 2; so.ApplyModifiedProperties(); Debug.Log("[PZL] activeInputHandler=Both"); }
    }

    // Template "3D (URP)": create a URP asset and make it the active pipeline.
    static void SetupURP()
    {
        const string rendererPath = "Assets/Settings/URP_Renderer.asset";
        const string assetPath = "Assets/Settings/URP_Asset.asset";
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
        if (asset == null)
        {
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data, rendererPath);
            asset = UniversalRenderPipelineAsset.Create(data);
            AssetDatabase.CreateAsset(asset, assetPath);
        }
        GraphicsSettings.defaultRenderPipeline = asset;
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = asset;
        }
        Debug.Log("[PZL] URP active: " + (GraphicsSettings.currentRenderPipeline != null));
    }

    // 1.3 tick OpenXR (PC tab) + 1.4 Oculus Touch Controller Profile + 1.7 simulator.
    // Uses reflection so a missing/renamed API only logs a warning.
    static void SetupOpenXR()
    {
        try
        {
            var mgmtEditor = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Unity.XR.Management.Editor");
            var mgmtRuntime = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Unity.XR.Management");
            var perBTType = mgmtEditor.GetType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
            var gsType = mgmtRuntime.GetType("UnityEngine.XR.Management.XRGeneralSettings");
            var mgrType = mgmtRuntime.GetType("UnityEngine.XR.Management.XRManagerSettings");
            string key = (string)gsType.GetField("k_SettingsKey").GetValue(null);

            EditorBuildSettings.TryGetConfigObject(key, out Object perBT);
            if (perBT == null)
            {
                Directory.CreateDirectory("Assets/XR");
                perBT = ScriptableObject.CreateInstance(perBTType);
                AssetDatabase.CreateAsset(perBT, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(key, perBT, true);
            }
            var gs = perBTType.GetMethod("SettingsForBuildTarget").Invoke(perBT, new object[] { BuildTargetGroup.Standalone }) as ScriptableObject;
            if (gs == null)
            {
                gs = ScriptableObject.CreateInstance(gsType);
                gs.name = "Standalone Settings";
                var mgr = ScriptableObject.CreateInstance(mgrType);
                mgr.name = "Standalone Providers";
                gsType.GetProperty("Manager").SetValue(gs, mgr);
                AssetDatabase.AddObjectToAsset(gs, perBT);
                AssetDatabase.AddObjectToAsset(mgr, perBT);
                perBTType.GetMethod("SetSettingsForBuildTarget").Invoke(perBT, new object[] { BuildTargetGroup.Standalone, gs });
            }
            var manager = gsType.GetProperty("Manager").GetValue(gs);
            var store = mgmtEditor.GetType("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore");
            bool assigned = (bool)store.GetMethod("AssignLoader", BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, new object[] { manager, "UnityEngine.XR.OpenXR.OpenXRLoader", BuildTargetGroup.Standalone });
            EditorUtility.SetDirty(perBT);
            Debug.Log("[PZL] OpenXR loader assigned: " + assigned);

            var oxr = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Unity.XR.OpenXR");
            var settingsType = oxr.GetType("UnityEngine.XR.OpenXR.OpenXRSettings");
            var settings = settingsType.GetMethod("GetSettingsForBuildTargetGroup").Invoke(null, new object[] { BuildTargetGroup.Standalone });
            var touchType = oxr.GetType("UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile");
            var feature = settingsType.GetMethods().First(m => m.Name == "GetFeature" && !m.IsGenericMethod && m.GetParameters().Length == 1)
                .Invoke(settings, new object[] { touchType }) as ScriptableObject;
            if (feature != null)
            {
                feature.GetType().GetProperty("enabled").SetValue(feature, true);
                EditorUtility.SetDirty(feature);
                Debug.Log("[PZL] Oculus Touch Controller Profile enabled");
            }
        }
        catch (Exception e) { Debug.LogWarning("[PZL] OpenXR setup skipped: " + e.Message); }
    }

    static Material ColorMat(string name, Color c)
    {
        string path = Mat + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        m.color = c;
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Prim(PrimitiveType t, string name, Vector3 pos, Vector3 scale, Material m, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static T FindAsset<T>(string filter, string nameContains) where T : Object
    {
        foreach (var guid in AssetDatabase.FindAssets(filter))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p) == nameContains) return AssetDatabase.LoadAssetAtPath<T>(p);
        }
        return null;
    }

    static void BuildScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // 2.1 XR Origin at (0, 0, -1), delete the old Main Camera
        var oldCam = GameObject.Find("Main Camera");
        if (oldCam != null) Object.DestroyImmediate(oldCam);
        var originPrefab = FindAsset<GameObject>("t:Prefab", "XR Origin (XR Rig)");
        if (originPrefab == null) throw new Exception("XR Origin (XR Rig) prefab not found - run ImportSamples first");
        var origin = (GameObject)PrefabUtility.InstantiatePrefab(originPrefab);
        origin.transform.position = new Vector3(0, 0, -1);

        // XR Interaction Manager (Hierarchy on slide 2.1)
        if (Object.FindAnyObjectByType<XRInteractionManager>() == null)
            new GameObject("XR Interaction Manager", typeof(XRInteractionManager));

        // 2.2 Input Action Manager with XRI Default Input Actions
        var iam = origin.GetComponent<InputActionManager>();
        if (iam == null) iam = origin.AddComponent<InputActionManager>();
        var actions = FindAsset<InputActionAsset>("t:InputActionAsset", "XRI Default Input Actions");
        if (actions != null && (iam.actionAssets == null || !iam.actionAssets.Contains(actions)))
            iam.actionAssets = new System.Collections.Generic.List<InputActionAsset> { actions };

        // 1.7 simulator in the scene
        // Newer XRI calls it "XR Interaction Simulator" (slide 1.6); fall back to the legacy one.
        var simPrefab = FindAsset<GameObject>("t:Prefab", "XR Interaction Simulator");
        if (simPrefab == null) simPrefab = FindAsset<GameObject>("t:Prefab", "XR Device Simulator");
        if (simPrefab != null) PrefabUtility.InstantiatePrefab(simPrefab);
        else Debug.LogWarning("[PZL] simulator prefab not found");

        var floorMat = ColorMat("Floor_Mat", new Color(0.55f, 0.55f, 0.58f));
        var wallMat = ColorMat("Wall_Mat", new Color(0.85f, 0.82f, 0.76f));
        var doorMat = ColorMat("Door_Mat", new Color(0.45f, 0.28f, 0.16f));
        var leverMat = ColorMat("Lever_Mat", new Color(0.8f, 0.1f, 0.1f));
        var keyMat = ColorMat("Key_Mat", new Color(1f, 0.85f, 0.1f));
        var standMat = ColorMat("KeyStand_Mat", new Color(0.3f, 0.3f, 0.35f));

        // 2.3 Floor and walls (gap of 1.2 m for the door, centred on x = 0)
        Prim(PrimitiveType.Plane, "Floor", Vector3.zero, Vector3.one, floorMat);
        Prim(PrimitiveType.Cube, "WallLeft", new Vector3(-2.6f, 1f, 2f), new Vector3(4f, 2f, 0.2f), wallMat);
        Prim(PrimitiveType.Cube, "WallRight", new Vector3(2.6f, 1f, 2f), new Vector3(4f, 2f, 0.2f), wallMat);

        var sounds = "Assets/Sounds/";
        var doorOpen = AssetDatabase.LoadAssetAtPath<AudioClip>(sounds + "door_open.ogg");
        var doorClose = AssetDatabase.LoadAssetAtPath<AudioClip>(sounds + "door_close.ogg");
        var leverMove = AssetDatabase.LoadAssetAtPath<AudioClip>(sounds + "lever_move.wav");

        // 2.5 + 3.8 Door inside DoorHinge (pivot on its right edge), Audio Source on DoorHinge
        var hinge = new GameObject("DoorHinge");
        hinge.transform.position = new Vector3(0.6f, 1f, 2f);
        Prim(PrimitiveType.Cube, "Door", new Vector3(-0.6f, 0f, 0f), new Vector3(1.2f, 2f, 0.1f), doorMat, hinge.transform);
        var doorAudio = hinge.AddComponent<AudioSource>();
        doorAudio.playOnAwake = false;
        doorAudio.loop = false;
        doorAudio.spatialBlend = 1f;

        // 3.1 Lever: cylinder lying sideways to the left of the door
        var lever = Prim(PrimitiveType.Cylinder, "Lever", new Vector3(-1.25f, 1.1f, 1.75f), new Vector3(0.05f, 0.25f, 0.05f), leverMat);
        lever.transform.rotation = Quaternion.Euler(0, 0, 90);
        // 3.2 Rigidbody + Hinge Joint, only between 0 and -45 degrees, spring back up
        var rb = lever.AddComponent<Rigidbody>();
        rb.useGravity = false;
#if UNITY_6000_0_OR_NEWER
        rb.angularDamping = 2f;
#else
        rb.angularDrag = 2f;
#endif
        var hj = lever.AddComponent<HingeJoint>();
        hj.anchor = new Vector3(0, 1, 0);   // end next to the wall-side (x = -1.5)
        hj.axis = new Vector3(0, 0, 1);
        hj.useLimits = true;
        hj.limits = new JointLimits { min = -45f, max = 0f };
        hj.useSpring = true;
        hj.spring = new JointSpring { spring = 20f, damper = 2f, targetPosition = 0f };
        // 3.3 grabbable (Velocity Tracking) + lever sound
        var leverGrab = lever.AddComponent<XRGrabInteractable>();
        leverGrab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        leverGrab.throwOnDetach = false;
        var leverAudio = lever.AddComponent<AudioSource>();
        leverAudio.clip = leverMove;
        leverAudio.playOnAwake = false;
        leverAudio.loop = false;
        leverAudio.spatialBlend = 1f;
        // 3.7 LeverDoorTrigger fields
        var trig = lever.AddComponent<LeverDoorTrigger>();
        trig.leverHinge = hj;
        trig.leverAudioSource = leverAudio;
        trig.doorTransform = hinge.transform;
        trig.doorOpenClip = doorOpen;
        trig.doorCloseClip = doorClose;

        // 4.1 KeyStand + Key
        Prim(PrimitiveType.Cube, "KeyStand", new Vector3(1.2f, 0.4f, 0.6f), new Vector3(0.4f, 0.8f, 0.4f), standMat);
        var key = Prim(PrimitiveType.Cube, "Key", new Vector3(1.2f, 0.85f, 0.6f), new Vector3(0.08f, 0.04f, 0.2f), keyMat);
        key.AddComponent<Rigidbody>();
        key.AddComponent<XRGrabInteractable>();

        // 4.2 KeySocket (the lock) on the right wall + 4.3 visible sphere
        var socketGo = new GameObject("KeySocket");
        socketGo.transform.position = new Vector3(1.2f, 1.2f, 1.75f);
        var socket = socketGo.AddComponent<XRSocketInteractor>();
        var sc = socketGo.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 0.1f;
        var marker = Prim(PrimitiveType.Sphere, "Sphere", Vector3.zero, Vector3.one * 0.1f, keyMat, socketGo.transform);
        Object.DestroyImmediate(marker.GetComponent<SphereCollider>());

        // 4.4 key unlocks the lever: untick XR Grab Interactable, socket events set enabled
        leverGrab.enabled = false;
        var setter = typeof(Behaviour).GetProperty("enabled").GetSetMethod();
        var call = (UnityAction<bool>)Delegate.CreateDelegate(typeof(UnityAction<bool>), leverGrab, setter);
        UnityEventTools.AddBoolPersistentListener(socket.selectEntered, call, true);
        UnityEventTools.AddBoolPersistentListener(socket.selectExited, call, false);

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("[PZL] scene saved");
    }

    // Pushes the lever's free end down in a physics step and logs the hinge angle:
    // LeverDoorTrigger expects "down" to be a negative angle.
    static void CheckLeverDirection()
    {
        var lever = GameObject.Find("Lever");
        var rb = lever.GetComponent<Rigidbody>();
        var hj = lever.GetComponent<HingeJoint>();
        var prev = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        Vector3 freeEnd = lever.transform.TransformPoint(new Vector3(0, -1, 0));
        for (int i = 0; i < 50; i++)
        {
            rb.AddForceAtPosition(Vector3.down * 20f, freeEnd, ForceMode.Force);
            Physics.Simulate(0.02f);
        }
        Debug.Log($"[PZL] lever pushed down -> hinge.angle = {hj.angle:F1} (want about -45)");
        Physics.simulationMode = prev;
        EditorSceneManager.OpenScene(ScenePath); // reload the unsimulated scene
    }

    public static void Export()
    {
        string outDir = Path.GetFullPath("../Submissions");
        Directory.CreateDirectory(outDir);
        var roots = new System.Collections.Generic.List<string> { ScenePath };
        foreach (var folder in new[] { "Assets/Scripts", "Assets/Sounds" })
            foreach (var g in AssetDatabase.FindAssets("", new[] { folder })) roots.Add(AssetDatabase.GUIDToAssetPath(g));
        // Dependencies under Assets/ only (incl. the XRI samples); Packages/ come from Package Manager.
        var list = AssetDatabase.GetDependencies(roots.ToArray(), true).Where(p => p.StartsWith("Assets/")).Distinct().ToArray();
        AssetDatabase.ExportPackage(list, Path.Combine(outDir, StudentId + "_VR_Puzzle_Room.unitypackage"), ExportPackageOptions.Default);
        Debug.Log($"[PZL] exported {list.Length} assets to " + outDir);
    }
}
