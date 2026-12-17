using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Sample the retargeted Humanoid clips, including compression and bind pose offsets.
public static class AnimationMotionChecks
{
    [MenuItem("Tools/Infinite Store/Check Character Motion")]
    public static void Run()
    {
        Check("Player", "Player");
        Check("Enemy", "Employee");
    }

    static void Check(string folder, string model)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var mesh = new Mesh();
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{folder}/{model}.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var animator = instance.GetComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.fireEvents = false;
            var skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
            var clips = prefab.GetComponent<Animator>().runtimeAnimatorController.animationClips.Distinct().ToArray();
            if (clips.Length != 6 || skins.Length == 0)
                throw new InvalidOperationException($"Incomplete {model} animation setup.");
            foreach (var clip in clips) Sample(animator, clip, skins, mesh);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mesh);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void Sample(Animator animator, AnimationClip clip, SkinnedMeshRenderer[] skins, Mesh mesh)
    {
        var graph = PlayableGraph.Create("Motion preview");
        try
        {
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(false);
            AnimationPlayableOutput.Create(graph, "Pose", animator).SetSourcePlayable(playable);
            graph.Play();
            graph.Evaluate(0);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            Vector3 initial = animator.transform.position;
            float low = float.PositiveInfinity, high = float.NegativeInfinity;
            float minHead = float.PositiveInfinity, maxHead = float.NegativeInfinity;
            int frames = Mathf.RoundToInt(clip.length * clip.frameRate);
            if (frames < 2 || !clip.humanMotion)
                throw new InvalidOperationException($"Invalid humanoid motion: {clip.name}.");
            // Authored stance windows at 30 fps. Exclude the flight phase of running.
            var (speed, contactFrames) = clip.name switch
            {
                "Walk" => (3f, 8),
                "Sprint" => (6f, 4),
                "CrouchWalk" => (1.5f, 13),
                "ChaseRun" => (5f, 4),
                "PatrolWalk" => (1.5f, 15),
                _ => (0f, 0)
            };
            var points = new List<Vector3>();
            float drift = 0, contactError = 0;
            Vector3 plant = default;
            for (int i = 0; i < frames; i++)
            {
                playable.SetTime(i / clip.frameRate);
                graph.Evaluate(0);
                if (!float.IsFinite(left.position.y + right.position.y + head.position.y) ||
                    Vector3.Distance(initial, animator.transform.position) > 0.001f)
                    throw new InvalidOperationException($"Invalid pose or root drift in {clip.name}, frame {i}.");
                minHead = Mathf.Min(minHead, head.position.y);
                maxHead = Mathf.Max(maxHead, head.position.y);
                int half = frames / 2;
                int phase = i % half;
                bool grounded = speed > 0 && phase <= contactFrames;
                if (grounded)
                {
                    var foot = i < half ? left : right;
                    var position = foot.position + animator.transform.forward * (speed * phase / clip.frameRate);
                    if (phase == 0) plant = position;
                    drift = Mathf.Max(drift, Vector3.Distance(position, plant));
                }
                if (i % Mathf.Max(1, frames / 30) != 0) continue;
                float bottom = float.PositiveInfinity;
                foreach (var skin in skins)
                {
                    skin.BakeMesh(mesh);
                    var matrix = skin.transform.localToWorldMatrix;
                    mesh.GetVertices(points);
                    foreach (var point in points)
                        bottom = Mathf.Min(bottom, matrix.MultiplyPoint3x4(point).y);
                }
                if (grounded) contactError = Mathf.Max(contactError, Mathf.Abs(bottom));
                low = Mathf.Min(low, bottom);
                high = Mathf.Max(high, bottom);
            }
            string contacts = speed > 0 ? $", planted drift {drift:F3} m, floor error {contactError:F3} m" : "";
            Debug.Log($"[Motion] {animator.name} {clip.name} floor {low:F3}..{high:F3} m, head {minHead:F3}..{maxHead:F3} m{contacts}");
            // Allow for Humanoid compression. Running may lift both feet between contacts.
            if (low < -0.015f || drift > 0.02f || contactError > 0.015f || (speed == 0 && high > 0.015f))
                throw new InvalidOperationException($"Check ground contact on {animator.name} / {clip.name}.");
        }
        finally { graph.Destroy(); }
    }
}
