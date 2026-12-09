// Verification only: enters Play (needs a real editor window, not -batchmode), runs the Week 13 checklist
// by clicking the UI buttons through their onClick events, and saves Game view screenshots to ../Submissions/screens.
// Usage: Unity.exe -projectPath <p> -executeMethod Week13PlayCheck.Run
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

[InitializeOnLoad]
public static class Week13PlayCheck
{
    const string Flag = "W13_PLAYCHECK";
    static double t0; static int step; static int fails;

    static Week13PlayCheck()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredPlayMode) { t0 = EditorApplication.timeSinceStartup; step = 0; fails = 0; EditorApplication.update += Tick; }
        };
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/PuzzleRoom.unity");
        SessionState.SetBool(Flag, true);
        EditorApplication.EnterPlaymode();
    }

    static void Check(string what, bool ok) { Debug.Log($"[W13CHECK] {(ok ? "PASS" : "FAIL")} {what}"); if (!ok) fails++; }
    static GameObject Find(string n) { foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) if (t.name == n && t.gameObject.scene.IsValid()) return t.gameObject; return null; }
    static bool Typing(DialogueManager dm) =>
        (bool)typeof(DialogueManager).GetField("typing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(dm);
    static void Click(string n) => Find(n).GetComponent<Button>().onClick.Invoke();
    static void Shot(string name)
    {
        string dir = Path.GetFullPath("../Submissions/screens"); Directory.CreateDirectory(dir);
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, name));
    }

    static void Tick()
    {
        double t = EditorApplication.timeSinceStartup - t0;
        var dm = Find("DialogueCanvas").GetComponent<DialogueManager>();
        var text = dm.dialogueText;
        switch (step)
        {
            case 0 when t > 0.6:
                Check("Welcome panel is shown on Play", Find("WelcomeCanvas").activeInHierarchy);
                Check("dialogue opens on Play", dm.dialoguePanel.activeInHierarchy);
                Check("Talk to the Guide is hidden while talking", !dm.talkButton.activeInHierarchy);
                Check($"text types itself (visible {text.maxVisibleCharacters} of {text.text.Length})", text.maxVisibleCharacters < text.text.Length);
                foreach (var c in new[] { "WelcomeCanvas", "DialogueCanvas" })
                {
                    var go = Find(c);
                    Check($"{c} is world-space with a Tracked Device Graphic Raycaster (ray can click it)",
                          go.GetComponent<Canvas>().renderMode == RenderMode.WorldSpace && go.GetComponent<TrackedDeviceGraphicRaycaster>() != null);
                }
                var es = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
                Check("EventSystem has only the XR UI Input Module", es.GetComponents<UnityEngine.EventSystems.BaseInputModule>().Length == 1 && es.GetComponent<XRUIInputModule>() != null);
                var npc = Find("NPC");
                if (npc != null)
                {
                    var a = npc.GetComponent<Animator>();
                    Check("NPC stands on the floor and plays its animation", Mathf.Abs(npc.transform.position.y) < 0.01f && a.runtimeAnimatorController != null && a.isHuman);
                }
                else Debug.Log("[W13CHECK] (NPC not in the scene yet)");
                step++; break;
            case 1 when (!Typing(dm) && text.maxVisibleCharacters >= text.text.Length) || t > 15:
                Check($"line 1 finished typing ({t:F1}s)", text.maxVisibleCharacters >= text.text.Length);
                Shot("W13_1_start.png");
                // line 2: click Next right after it starts typing
                Click("NextButton");
                t0 = EditorApplication.timeSinceStartup - 4.4;
                step++; break;
            case 2 when Typing(dm) && text.maxVisibleCharacters > 3:
                Debug.Log($"[W13CHECK] (line 2 typing: visible {text.maxVisibleCharacters} of {text.text.Length})");
                Click("NextButton");
                Debug.Log($"[W13CHECK] (after Next: visible {text.maxVisibleCharacters}, text '{text.text}')");
                step++; break;
            case 3 when t > 4.6:
                Check("clicking Next while typing shows the whole line", text.maxVisibleCharacters >= text.text.Length);
                for (int i = 0; i < 10 && dm.nextButtonText.text != "Close"; i++) Click("NextButton");
                Click("NextButton"); // show the whole last line
                Check($"last line: button says Close, panel still open ({dm.nextButtonText.text})", dm.nextButtonText.text == "Close" && dm.dialoguePanel.activeInHierarchy);
                Shot("W13_2_lastline.png");
                step++; break;
            case 4 when t > 5.6:
                Click("NextButton");
                Check("Close hides the dialogue", !dm.dialoguePanel.activeInHierarchy);
                Check("Talk to the Guide comes back", dm.talkButton.activeInHierarchy);
                Click("CloseButton");
                Check("Got it! closes the Welcome panel", !Find("WelcomeCanvas").activeInHierarchy);
                step++; break;
            case 5 when t > 6.2:
                Shot("W13_3_closed.png");
                Click("TalkButton");
                Check("Talk to the Guide starts the dialogue again", dm.dialoguePanel.activeInHierarchy && !dm.talkButton.activeInHierarchy);
                step++; break;
            case 6 when t > 7.5:
                Debug.Log($"[W13CHECK] finished, fails={fails}");
                EditorApplication.update -= Tick;
                SessionState.SetBool(Flag, false);
                EditorApplication.Exit(fails == 0 ? 0 : 2);
                break;
        }
    }
}
