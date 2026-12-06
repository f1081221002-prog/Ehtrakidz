using UnityEditor;
using UnityEngine;
public static class Live2DReimportTextures
{
    public static void Run()
    {
        foreach (var g in AssetDatabase.FindAssets("texture_ t:Texture2D", new[] { "Assets/Live2D/Models" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            Debug.Log("[L2DTex] " + p + " -> " + t.width + "x" + t.height + " fmt=" + t.format);
        }
        AssetDatabase.SaveAssets();
    }
}
