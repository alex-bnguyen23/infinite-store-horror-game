using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal static class HumanoidClipImport
{
    public static AnimationClip Import(string path, Avatar avatar, bool loop, float volume)
    {
        string name = System.IO.Path.GetFileNameWithoutExtension(path);
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        // Keep the armature above the hips even though animation-only FBXs have no sibling mesh.
        importer.preserveHierarchy = true;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = avatar;
        importer.animationCompression = ModelImporterAnimationCompression.Optimal;
        var clip = importer.clipAnimations.SingleOrDefault() ?? importer.defaultClipAnimations.Single();
        clip.name = name;
        clip.loopTime = loop;
        clip.loopPose = false;
        clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
        clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
        if (volume > 0)
        {
            // ModelImporter event times are normalized. Each stride starts at left contact.
            clip.events = new[] {
                new AnimationEvent { functionName = "OnFootstep", time = 0f, floatParameter = volume },
                new AnimationEvent { functionName = "OnFootstep", time = 0.5f, floatParameter = volume }
            };
        }
        importer.clipAnimations = new[] { clip };
        importer.SaveAndReimport();
        var result = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(c => c.name == name);
        if (!result.humanMotion || result.length <= 0 || result.isLooping != clip.loopTime)
            throw new InvalidOperationException("Invalid humanoid animation: " + path);
        if (volume > 0 && (result.events.Length != 2 ||
            Mathf.Abs(result.events[1].time - result.length / 2) > 0.01f))
            throw new InvalidOperationException("Incorrect footfall timing: " + name);
        return result;
    }
}
