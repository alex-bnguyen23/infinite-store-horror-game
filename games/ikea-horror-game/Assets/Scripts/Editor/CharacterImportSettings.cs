using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Import rules for character models in Assets/Models/Characters:
/// - Humanoid rig with an avatar built from the model, no animation import (the FBX files have none).
/// - Embedded textures are extracted once to Assets/Textures/Characters/&lt;Model&gt;/ so they get real
///   texture importers, then capped at 1024 px (normal maps flagged as normal maps).
/// - Unity names extracted FBX textures without a file extension ("x_basecolor_jpg"), which makes them
///   unknown files instead of textures. They are renamed to "x_basecolor.jpg" after extraction.
/// - The model's materials get the extracted base color and normal textures assigned on import.
/// </summary>
public class CharacterImportSettings : AssetPostprocessor
{
    const string ModelFolder = "Assets/Models/Characters/";
    const string TextureFolder = "Assets/Textures/Characters/";
    const int MaxTextureSize = 1024;
    static readonly string[] ImageExtensions = { "jpg", "jpeg", "png", "tga" };

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(ModelFolder)) return;

        var importer = (ModelImporter)assetImporter;
        importer.useFileScale = true;
        importer.globalScale = 1f;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        // Textures are assigned in OnPostprocessMaterial. Keep Unity's own texture-by-name search local
        // so it doesn't scan parent folders and register changing dependencies.
        importer.materialSearch = ModelImporterMaterialSearch.Local;
    }

    void OnPostprocessMaterial(Material material)
    {
        if (!assetPath.StartsWith(ModelFolder)) return;

        string folder = TextureFolder + Path.GetFileNameWithoutExtension(assetPath);
        if (!Directory.Exists(folder)) return;

        // A sorted file listing keeps the registered dependencies identical on every import.
        string[] files = Directory.GetFiles(folder);
        System.Array.Sort(files, System.StringComparer.Ordinal);
        foreach (string file in files)
        {
            string texPath = file.Replace('\\', '/');
            string ext = Path.GetExtension(texPath).TrimStart('.').ToLowerInvariant();
            if (System.Array.IndexOf(ImageExtensions, ext) < 0) continue;

            context.DependsOnSourceAsset(texPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (texture == null) continue;

            string name = Path.GetFileNameWithoutExtension(texPath).ToLowerInvariant();
            if (name.Contains("normal"))
            {
                material.SetTexture("_BumpMap", texture);
                material.SetFloat("_BumpScale", 1f);
                material.EnableKeyword("_NORMALMAP");
            }
            else if (name.Contains("basecolor") || name.Contains("albedo") || name.Contains("diffuse"))
            {
                material.SetTexture("_BaseMap", texture);
                material.SetTexture("_MainTex", texture);
                material.SetColor("_BaseColor", Color.white);
                material.SetColor("_Color", Color.white);
            }
        }
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(TextureFolder)) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureShape = TextureImporterShape.Texture2D;
        importer.maxTextureSize = MaxTextureSize;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.Compressed;

        string fileName = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
        if (fileName.Contains("normal"))
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.sRGBTexture = false;
        }
        else
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
        }
    }

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        foreach (string path in imported)
        {
            if (!path.StartsWith(ModelFolder)) continue;
            if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;

            string modelPath = path;
            string target = TextureFolder + Path.GetFileNameWithoutExtension(path);

            // Extracting and renaming re-import assets, so they must run after the current import finishes.
            if (AssetDatabase.IsValidFolder(target))
                EditorApplication.delayCall += () => FixExtensions(target, modelPath);
            else
                EditorApplication.delayCall += () => ExtractTextures(modelPath, target);
        }
    }

    static void ExtractTextures(string modelPath, string target)
    {
        if (AssetDatabase.IsValidFolder(target)) return;
        if (AssetImporter.GetAtPath(modelPath) is not ModelImporter importer) return;

        CreateFolder(target);
        if (importer.ExtractTextures(target))
        {
            AssetDatabase.Refresh();
            Debug.Log($"[CharacterImportSettings] Extracted textures of {modelPath} to {target}");
            FixExtensions(target, modelPath);
        }
        else
        {
            Debug.LogWarning($"[CharacterImportSettings] No embedded textures found in {modelPath}");
        }
    }

    /// <summary>Renames "name_jpg" to "name.jpg" (and png, tga) so Unity imports them as textures.</summary>
    static void FixExtensions(string folder, string modelPath)
    {
        bool renamed = false;
        foreach (string guid in AssetDatabase.FindAssets("", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(path) || Path.HasExtension(path)) continue;

            foreach (string ext in ImageExtensions)
            {
                string suffix = "_" + ext;
                if (!path.EndsWith(suffix, System.StringComparison.OrdinalIgnoreCase)) continue;

                string newPath = path.Substring(0, path.Length - suffix.Length) + "." + ext;
                string error = AssetDatabase.MoveAsset(path, newPath);
                if (string.IsNullOrEmpty(error))
                {
                    renamed = true;
                    Debug.Log($"[CharacterImportSettings] Renamed {path} to {newPath}");
                }
                else
                {
                    Debug.LogWarning($"[CharacterImportSettings] Could not rename {path}: {error}");
                }
                break;
            }
        }

        if (!renamed) return;
        AssetDatabase.Refresh();
        // Re-import the model so OnPostprocessMaterial can assign the now-valid textures.
        AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceUpdate);
    }

    static void CreateFolder(string path)
    {
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) CreateFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
