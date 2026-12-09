// Week 13: Welcome panel, dialogue system (teacher's DialogueManager.cs) and a talking Mixamo NPC,
// added to the Week 11/12 PuzzleRoom scene. Run: Unity -batchmode -projectPath <p> -executeMethod BuildWeek13.Run -quit
// Re-running is safe: the Week 13 objects are rebuilt from scratch every time.
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class BuildWeek13
{
    const string ScenePath = "Assets/Scenes/PuzzleRoom.unity";
    const string NpcFbx = "Assets/NPC/NPC.fbx";
    const string NpcAnimator = "Assets/NPC/NPC_Animator.controller";

    static readonly Color SkyBlue = new Color(0.53f, 0.81f, 0.98f);
    static readonly Color DarkBlue = new Color(0.05f, 0.11f, 0.26f, 0.96f);
    static readonly Color PressedGreen = new Color(0.35f, 0.85f, 0.45f);

    static Sprite uiSprite;

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        foreach (var n in new[] { "WelcomeCanvas", "DialogueCanvas", "NPC" })
        {
            var old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        SetupEventSystem();
        BuildWelcome();
        BuildDialogue();
        BuildNpc();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[W13] scene saved");
    }

    // Scene + scripts + sounds + NPC and everything they use under Assets/ (packages come from Package Manager)
    public static void Export()
    {
        string outDir = Path.GetFullPath("../Submissions");
        Directory.CreateDirectory(outDir);
        var roots = new System.Collections.Generic.List<string> { ScenePath };
        foreach (var folder in new[] { "Assets/Scripts", "Assets/Sounds", "Assets/NPC" })
            if (AssetDatabase.IsValidFolder(folder))
                foreach (var g in AssetDatabase.FindAssets("", new[] { folder })) roots.Add(AssetDatabase.GUIDToAssetPath(g));
        var list = AssetDatabase.GetDependencies(roots.ToArray(), true).Where(p => p.StartsWith("Assets/")).Distinct().ToArray();
        AssetDatabase.ExportPackage(list, Path.Combine(outDir, "1132036_VR_Puzzle_Room_Week13.unitypackage"), ExportPackageOptions.Default);
        Debug.Log($"[W13] exported {list.Length} assets");
    }

    // 1.1 step 2: EventSystem keeps only Event System + XR UI Input Module
    static void SetupEventSystem()
    {
        var es = Object.FindAnyObjectByType<EventSystem>();
        if (es == null) es = new GameObject("EventSystem").AddComponent<EventSystem>();
        es.gameObject.name = "EventSystem";
        foreach (var m in es.GetComponents<BaseInputModule>())
            if (!(m is XRUIInputModule)) Object.DestroyImmediate(m);
        if (es.GetComponent<XRUIInputModule>() == null) es.gameObject.AddComponent<XRUIInputModule>();
    }

    // XR -> UI Canvas: world-space canvas the controller ray can click (Tracked Device Graphic Raycaster)
    static RectTransform XRCanvas(string name, Vector3 pos, Vector3 euler, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
        go.layer = LayerMask.NameToLayer("UI");
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 4;
        var rt = (RectTransform)go.transform;
        rt.position = pos;
        rt.eulerAngles = euler;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one * 0.001f;
        return rt;
    }

    static RectTransform Child(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // UISprite, Sliced, colour, optional sky-blue Outline
    static Image Panel(RectTransform rt, Color color, float ppuMultiplier, bool outline)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = uiSprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = ppuMultiplier;
        img.color = color;
        if (outline)
        {
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = SkyBlue;
            o.effectDistance = new Vector2(20, -20);
        }
        return img;
    }

    static TextMeshProUGUI Text(string name, Transform parent, Vector2 pos, Vector2 size, string text, float fontSize,
                                bool bold, TextAlignmentOptions align, Color color)
    {
        var rt = Child(name, parent, pos, size);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.alignment = align;
        t.color = color;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    // Button - TextMeshPro: Normal white, Highlighted sky blue, Pressed green
    static Button MakeButton(string name, Transform parent, Vector2 pos, Vector2 size, string label, float fontSize, bool bold,
                             out TextMeshProUGUI labelText)
    {
        var rt = Child(name, parent, pos, size);
        var img = Panel(rt, Color.white, 1f, false);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var c = b.colors;
        c.normalColor = Color.white;
        c.highlightedColor = SkyBlue;
        c.selectedColor = Color.white;   // so the button doesn't stay blue after a click
        c.pressedColor = PressedGreen;
        b.colors = c;
        labelText = Text("Text (TMP)", rt, Vector2.zero, Vector2.zero, label, fontSize, bold, TextAlignmentOptions.Center, new Color(0.1f, 0.1f, 0.1f));
        Stretch((RectTransform)labelText.transform);
        return b;
    }

    // Part 1: Welcome panel on the free part of the left wall, front side facing the room
    static void BuildWelcome()
    {
        // left wall, above-left of the lever (lever top is y 1.125, x -1.5..-1.0), inside the player's start view
        var canvas = XRCanvas("WelcomeCanvas", new Vector3(-1.95f, 1.56f, 1.87f), Vector3.zero, new Vector2(1200, 900));
        canvas.localScale = Vector3.one * 0.0008f;
        var bg = Child("Background", canvas, Vector2.zero, Vector2.zero);
        Stretch(bg);
        Panel(bg, DarkBlue, 1f, true);

        Text("Title", canvas, new Vector2(0, 340), new Vector2(1100, 110), "Welcome to the VR Puzzle Room!", 64, true,
             TextAlignmentOptions.Center, SkyBlue);
        Text("Body", canvas, new Vector2(0, 20), new Vector2(1060, 500),
             "Here's how to play:\n" +
             "• Tab: switch between head and hands\n" +
             "• W, A, S, D: walk around\n" +
             "• G: grab the key or the lever\n" +
             "• Put the key in the yellow lock, then pull the lever to open the door.",
             40, false, TextAlignmentOptions.TopLeft, Color.white);

        var close = MakeButton("CloseButton", canvas, new Vector2(0, -340), new Vector2(300, 100), "Got it!", 40, true, out _);
        // On Click () -> WelcomeCanvas -> GameObject.SetActive (unticked)
        UnityEventTools.AddBoolPersistentListener(close.onClick, canvas.gameObject.SetActive, false);
    }

    // Part 2: dialogue box in front of the player start, driven by the teacher's DialogueManager
    static void BuildDialogue()
    {
        var canvas = XRCanvas("DialogueCanvas", new Vector3(0f, 1.0f, 0.6f), Vector3.zero, new Vector2(1400, 420));

        var panel = Child("DialoguePanel", canvas, Vector2.zero, Vector2.zero);
        Stretch(panel);
        Panel(panel, DarkBlue, 0.25f, true);

        var tag = Child("SpeakerTag", panel, new Vector2(-480, 150), new Vector2(360, 80));
        Panel(tag, SkyBlue, 1f, false);
        var speaker = Text("SpeakerText", tag, Vector2.zero, Vector2.zero, "Guide", 36, true, TextAlignmentOptions.Center, Color.black);
        Stretch((RectTransform)speaker.transform);

        var dialogue = Text("DialogueText", panel, new Vector2(0, -5), new Vector2(1300, 190),
                            "Hi! Welcome to the VR Puzzle Room.", 40, false, TextAlignmentOptions.TopLeft, Color.white);

        var next = MakeButton("NextButton", panel, new Vector2(540, -150), new Vector2(260, 80), "Next", 36, false, out var nextLabel);
        // TalkButton is on the canvas, not the panel: it shows only while the panel is closed
        var talk = MakeButton("TalkButton", canvas, new Vector2(0, 260), new Vector2(420, 60), "Talk to the Guide", 40, false, out _);

        var dm = canvas.gameObject.AddComponent<DialogueManager>();
        dm.typingSpeed = 0.03f;
        dm.startOnPlay = true;
        dm.dialoguePanel = panel.gameObject;
        dm.speakerText = speaker;
        dm.dialogueText = dialogue;
        dm.nextButtonText = nextLabel;
        dm.talkButton = talk.gameObject;
        dm.lines = new[]
        {
            new DialogueLine { speaker = "Guide", text = "Hi! Welcome to the VR Puzzle Room." },
            new DialogueLine { speaker = "Guide", text = "The door is locked. To open it, you need the lever." },
            new DialogueLine { speaker = "Guide", text = "But the lever only works when the key is in the yellow lock." },
            new DialogueLine { speaker = "Guide", text = "The key is on the stand to your right. Good luck!" },
        };

        UnityEventTools.AddPersistentListener(next.onClick, dm.Next);
        UnityEventTools.AddPersistentListener(talk.onClick, dm.StartDialogue);
        talk.gameObject.SetActive(false); // DialogueManager shows it after Close
    }

    // Part 3: Mixamo NPC (character + Talking animation, "With Skin") right behind the dialogue box
    static void BuildNpc()
    {
        if (!File.Exists(NpcFbx))
        {
            Debug.LogWarning("[W13] " + NpcFbx + " not found: NPC skipped (download it from Mixamo and run again)");
            return;
        }

        // 3.3 Rig: Humanoid, Animation: Loop Time, Materials: extract textures
        var importer = (ModelImporter)AssetImporter.GetAtPath(NpcFbx);
        bool reimport = false;
        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            reimport = true;
        }
        var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
        if (clips.Any(c => !c.loopTime))
        {
            foreach (var c in clips) c.loopTime = true;
            importer.clipAnimations = clips;
            reimport = true;
        }
        if (reimport) importer.SaveAndReimport();
        const string texDir = "Assets/NPC/Textures";
        if (!AssetDatabase.IsValidFolder(texDir))
        {
            AssetDatabase.CreateFolder("Assets/NPC", "Textures");
            importer.ExtractTextures(texDir);
            AssetDatabase.Refresh();
            // "Fix now": extracted normal maps must be imported as normal maps
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.ToLower().Contains("normal")) continue;
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
            }
            importer.SaveAndReimport();
        }

        // 3.4 Animator Controller with the mixamo.com clip as the default state
        var clip = AssetDatabase.LoadAllAssetsAtPath(NpcFbx).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
        AssetDatabase.DeleteAsset(NpcAnimator);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPathWithClip(NpcAnimator, clip);
        ctrl.layers[0].stateMachine.states[0].state.name = "mixamo_com";

        // 3.5 NPC on the floor behind the dialogue box, facing the player start
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NpcFbx);
        var npc = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        npc.name = "NPC";
        npc.transform.position = new Vector3(0f, 0f, 1.15f);
        npc.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        npc.transform.localScale = Vector3.one * 0.9f;
        var anim = npc.GetComponent<Animator>();
        if (anim == null) anim = npc.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false; // talking in place, don't let the clip walk it into the dialogue box

        // URP: Mixamo materials come in with the Built-in Standard shader -> switch to URP Lit
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var r in npc.GetComponentsInChildren<Renderer>())
            foreach (var m in r.sharedMaterials)
                if (m != null && !AssetDatabase.IsSubAsset(m) && AssetDatabase.GetAssetPath(m).StartsWith("Assets/") && m.shader.name == "Standard")
                {
                    var tex = m.mainTexture; var col = m.color;
                    m.shader = lit;
                    m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", col);
                }
        Debug.Log("[W13] NPC placed, clip=" + clip.name);
    }
}
