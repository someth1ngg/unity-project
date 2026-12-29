using UnityEditor;
using UnityEngine;
using System;
using System.IO;
using System.Reflection;
using System.Text;

[InitializeOnLoad]
public static class SceneViewLmFix
{
    private const string Key = "ForestDecor.SceneViewLmFix.v1";
    private const string OutFile = "C:/Users/Lenovo/Desktop/sceneview_lmfix.txt";

    static SceneViewLmFix()
    {
        if (EditorPrefs.GetBool(Key, false)) return;
        EditorApplication.delayCall += Run;
    }

    private static void Run()
    {
        EditorPrefs.SetBool(Key, true);
        StringBuilder sb = new StringBuilder();
        try
        {
            Assembly asm = typeof(SceneView).Assembly;
            foreach (Type t in asm.GetTypes())
            {
                foreach (FieldInfo f in t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (f.Name.IndexOf("LightmapResolution", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        f.Name.IndexOf("ShowLightmap", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        try { sb.AppendLine("STATIC " + t.FullName + "." + f.Name + " = " + f.GetValue(null)); }
                        catch (Exception e) { sb.AppendLine("STATIC " + f.Name + " ERR " + e.Message); }
                    }
                }
            }
            SceneView sv = SceneView.currentDrawingSceneView;
            if (sv == null) sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                Type svt = sv.GetType();
                foreach (FieldInfo f in svt.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    try
                    {
                        object val = f.GetValue(sv);
                        if (val is string) sb.AppendLine("SVSTR " + f.Name + " = " + val);
                        else if (val is bool && (bool)val) sb.AppendLine("SVTRUE " + f.Name);
                    }
                    catch { }
                }
                // Try known prefs / layout reset
                sb.AppendLine("Trying ExecuteMenuItem Window/Layouts/Default");
                bool ok = EditorApplication.ExecuteMenuItem("Window/Layouts/Default");
                sb.AppendLine("ExecuteMenuItem result: " + ok);
                sv.Repaint();
            }
        }
        catch (Exception e) { sb.AppendLine("FATAL " + e); }
        File.WriteAllText(OutFile, sb.ToString(), Encoding.UTF8);
        Debug.Log("[SceneViewLmFix] Wrote " + OutFile);
    }
}
