// Verification only: renders the puzzle room from a viewpoint behind the XR Origin.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SnapPuzzle
{
    public static void Run()
    {
        EditorSettings.asyncShaderCompilation = false;
        UnityEngine.Rendering.GraphicsSettings.useScriptableRenderPipelineBatching = false; // snapshot only
        EditorSceneManager.OpenScene("Assets/Scenes/PuzzleRoom.unity");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            Debug.Log($"[SNAP] {r.name} mat={r.sharedMaterial?.name} shader={r.sharedMaterial?.shader.name} supported={r.sharedMaterial?.shader.isSupported} base={(r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor") ? r.sharedMaterial.GetColor("_BaseColor").ToString() : "-")}");
        Debug.Log("[SNAP] pipeline=" + UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name + " ambient=" + RenderSettings.ambientLight + " fog=" + RenderSettings.fog);
        var go = new GameObject("SnapCam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 60;
        go.transform.position = new Vector3(0f, 1.6f, -1.2f);
        go.transform.LookAt(new Vector3(0f, 1.0f, 2f));
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        string dir = Path.GetFullPath("../Submissions/screens");
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, "PuzzleRoom.png"), tex.EncodeToPNG());
        Debug.Log("[SNAP] PuzzleRoom.png");
    }
}
