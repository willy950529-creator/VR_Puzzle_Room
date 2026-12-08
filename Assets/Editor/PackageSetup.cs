// Batch-mode helper: installs packages through Package Manager (lets Unity pick
// the version that matches this editor), then quits.
// Usage: Unity.exe -batchmode -projectPath <p> -executeMethod PackageSetup.Run -packages a,b,c
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

[InitializeOnLoad]
public static class PackageSetup
{
    const string Key = "PKGSETUP_PACKAGES";
    static AddAndRemoveRequest req;

    static PackageSetup()
    {
        // After the domain reload that follows a package install, finish here.
        string wanted = SessionState.GetString(Key, "");
        if (string.IsNullOrEmpty(wanted)) return;
        EditorApplication.delayCall += () => CheckAndExit(wanted.Split(','));
    }

    public static void Run()
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-packages");
        string[] pk = args[i + 1].Split(',');
        SessionState.SetString(Key, string.Join(",", pk));
        req = Client.AddAndRemove(pk, null);
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (req == null || !req.IsCompleted) return;
        EditorApplication.update -= Tick;
        if (req.Status == StatusCode.Success)
        {
            foreach (var p in req.Result) Debug.Log("[PKG] " + p.name + "@" + p.version);
            CheckAndExit(SessionState.GetString(Key, "").Split(','));
        }
        else
        {
            Debug.LogError("[PKG] FAIL " + req.Error.message);
            EditorApplication.Exit(1);
        }
    }

    static void CheckAndExit(string[] wanted)
    {
        string manifest = File.ReadAllText("Packages/manifest.json");
        var missing = wanted.Where(w => !manifest.Contains("\"" + w + "\"")).ToArray();
        if (missing.Length > 0)
        {
            Debug.LogError("[PKG] still missing: " + string.Join(",", missing));
            EditorApplication.Exit(1);
            return;
        }
        Debug.Log("[PKG] OK " + string.Join(",", wanted));
        SessionState.EraseString(Key);
        EditorApplication.Exit(0);
    }
}
