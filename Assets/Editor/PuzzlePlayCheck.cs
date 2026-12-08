// Verification only: enters Play Mode and runs the Week 11 checklist automatically.
// Usage: Unity.exe -batchmode -projectPath <p> -executeMethod PuzzlePlayCheck.Run
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[InitializeOnLoad]
public static class PuzzlePlayCheck
{
    const string Flag = "PZL_PLAYCHECK";
    static float t0;
    static int step;
    static int fails;
    static float doorClosedY;

    static PuzzlePlayCheck()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredPlayMode) { t0 = Time.realtimeSinceStartup; step = 0; EditorApplication.update += Tick; }
        };
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/PuzzleRoom.unity");
        SessionState.SetBool(Flag, true);
        EditorApplication.EnterPlaymode();
    }

    static void Check(string what, bool ok)
    {
        Debug.Log($"[CHECK] {(ok ? "PASS" : "FAIL")} {what}");
        if (!ok) fails++;
    }

    static float DoorY() => GameObject.Find("DoorHinge").transform.localEulerAngles.y;
    static HingeJoint Hinge() => GameObject.Find("Lever").GetComponent<HingeJoint>();

    static void PushLever(bool down)
    {
        var lever = GameObject.Find("Lever");
        if (!down) return;
        // like Velocity Tracking: the hand drives the lever's angular velocity (free end goes down)
        var rb = lever.GetComponent<Rigidbody>();
        rb.angularVelocity = new Vector3(0f, 0f, -2f);
    }

    static void Tick()
    {
        float t = Time.realtimeSinceStartup - t0;
        var lever = GameObject.Find("Lever");
        var leverGrab = lever.GetComponent<XRGrabInteractable>();

        switch (step)
        {
            case 0 when t > 1f:
                Check("lever can't be grabbed before the key is in the socket", !leverGrab.enabled);
                doorClosedY = DoorY();
                var socket = GameObject.Find("KeySocket").GetComponent<XRSocketInteractor>();
                var key = GameObject.Find("Key").GetComponent<XRGrabInteractable>();
                socket.interactionManager.SelectEnter((IXRSelectInteractor)socket, (IXRSelectInteractable)key);
                step++; break;
            case 1 when t > 1.5f:
                Check("key snaps into the socket", GameObject.Find("KeySocket").GetComponent<XRSocketInteractor>().hasSelection);
                Check("lever is unlocked after the key is inserted", leverGrab.enabled);
                step++; break;
            case 2: // pull the lever down for ~1.5 s
                PushLever(true);
                if (t > 3f) { Check($"pulling the lever opens the door (hinge {Hinge().angle:F1}, door y {DoorY():F0})", Mathf.Abs(Mathf.DeltaAngle(DoorY(), doorClosedY + 120f)) < 1f); step++; }
                break;
            case 3 when t > 6f: // released, spring brings it back up
                Check($"lever springs back up (hinge {Hinge().angle:F1})", Hinge().angle > -2f);
                Check("door stays open while the lever is up (no open/close loop)", Mathf.Abs(Mathf.DeltaAngle(DoorY(), doorClosedY + 120f)) < 1f);
                step++; break;
            case 4: // pull again
                PushLever(true);
                if (t > 8f) { Check($"pulling again closes the door (door y {DoorY():F0})", Mathf.Abs(Mathf.DeltaAngle(DoorY(), doorClosedY)) < 1f); step++; }
                break;
            case 5:
                var sock = GameObject.Find("KeySocket").GetComponent<XRSocketInteractor>();
                var k = GameObject.Find("Key").GetComponent<XRGrabInteractable>();
                sock.interactionManager.SelectExit((IXRSelectInteractor)sock, (IXRSelectInteractable)k);
                var krb = k.GetComponent<Rigidbody>();
                krb.isKinematic = true;
                krb.position = k.transform.position = new Vector3(1.2f, 0.9f, 0.6f); // put it back on the stand
                step++; break;
            case 6 when t > 8.5f:
                Check("taking the key out locks the lever again", !leverGrab.enabled);
                Debug.Log($"[CHECK] finished, fails={fails}");
                EditorApplication.update -= Tick;
                SessionState.SetBool(Flag, false);
                EditorApplication.Exit(fails == 0 ? 0 : 2);
                break;
        }
    }
}
