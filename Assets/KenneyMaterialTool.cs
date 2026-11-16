// Put this file in any folder named "Editor" (e.g. Assets/Editor/KenneyMaterialTool.cs).
// Open via: Tools > Kenney Material Tool
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class KenneyMaterialTool : EditorWindow
{
    private Material targetMaterial;
    private const string ToonShaderName = "Custom/ToonLitTextured";

    [MenuItem("Tools/Kenney Material Tool")]
    private static void Open() => GetWindow<KenneyMaterialTool>("Kenney Materials");

    private void OnGUI()
    {
        targetMaterial = (Material)EditorGUILayout.ObjectField(
            "Toon Material", targetMaterial, typeof(Material), false);

        EditorGUILayout.Space();

        using (new EditorGUI.DisabledScope(targetMaterial == null))
        {
            EditorGUILayout.HelpBox(
                "Select model files or whole folders in the Project window. " +
                "Every embedded material on those models is remapped to the Toon Material. " +
                "Prefabs and scene objects using the models update automatically.",
                MessageType.Info);
            if (GUILayout.Button("1. Remap selected models (recommended)"))
                RemapSelectedModels();

            EditorGUILayout.Space();

            EditorGUILayout.HelpBox(
                "Select GameObjects in the Hierarchy (or prefabs in the Project window). " +
                "Replaces every material on their Renderers, children included.",
                MessageType.None);
            if (GUILayout.Button("2. Replace on selected GameObjects / prefabs"))
                ReplaceOnSelectedObjects();
        }

        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "Select .mat files or folders. Switches them to " + ToonShaderName +
            " and keeps their texture. Useful if each object already has its own material asset.",
            MessageType.None);
        if (GUILayout.Button("3. Switch selected .mat files to ToonLitTextured"))
            ConvertSelectedMaterials();
    }

    // ---------------------------------------------------------------- 1. Importer remap

    private void RemapSelectedModels()
    {
        var paths = SelectedAssetPaths()
            .Where(p => AssetImporter.GetAtPath(p) is ModelImporter
                        || p.EndsWith(".glb") || p.EndsWith(".gltf"))
            .ToList();

        int count = 0;
        try
        {
            AssetDatabase.StartAssetEditing();
            foreach (var path in paths)
            {
                var importer = AssetImporter.GetAtPath(path);
                var embedded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().ToList();
                if (embedded.Count == 0) continue;

                foreach (var mat in embedded)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), targetMaterial);

                importer.SaveAndReimport();
                count++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        Debug.Log($"[KenneyMaterialTool] Remapped {count} model(s) to '{targetMaterial.name}'.");
    }

    // ---------------------------------------------------------------- 2. Renderer swap

    private void ReplaceOnSelectedObjects()
    {
        int count = 0;

        // Scene objects.
        foreach (var go in Selection.gameObjects.Where(g => !EditorUtility.IsPersistent(g)))
            count += ReplaceOnRenderers(go.GetComponentsInChildren<Renderer>(true));

        // Prefab assets.
        foreach (var path in SelectedAssetPaths().Where(p => p.EndsWith(".prefab")))
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            count += ReplaceOnRenderers(root.GetComponentsInChildren<Renderer>(true));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        Debug.Log($"[KenneyMaterialTool] Replaced materials on {count} renderer(s).");
    }

    private int ReplaceOnRenderers(Renderer[] renderers)
    {
        foreach (var r in renderers)
        {
            Undo.RecordObject(r, "Replace Kenney Materials");
            r.sharedMaterials = Enumerable.Repeat(targetMaterial, r.sharedMaterials.Length).ToArray();
            EditorUtility.SetDirty(r);
        }
        return renderers.Length;
    }

    // ---------------------------------------------------------------- 3. Shader swap on .mat files

    private void ConvertSelectedMaterials()
    {
        var shader = Shader.Find(ToonShaderName);
        if (shader == null)
        {
            Debug.LogError($"[KenneyMaterialTool] Shader '{ToonShaderName}' not found.");
            return;
        }

        int count = 0;
        foreach (var path in SelectedAssetPaths().Where(p => p.EndsWith(".mat")))
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null || mat.shader == shader) continue;

            Undo.RecordObject(mat, "Convert to ToonLitTextured");
            var tex = mat.mainTexture;            // Grab before the switch.
            mat.shader = shader;
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            count++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[KenneyMaterialTool] Converted {count} material(s).");
    }

    // ---------------------------------------------------------------- Helpers

    // Selected assets, with folders expanded to everything inside them.
    private static IEnumerable<string> SelectedAssetPaths()
    {
        return Selection.GetFiltered<Object>(SelectionMode.DeepAssets)
            .Select(AssetDatabase.GetAssetPath)
            .Where(p => !string.IsNullOrEmpty(p) && !AssetDatabase.IsValidFolder(p))
            .Distinct();
    }
}
