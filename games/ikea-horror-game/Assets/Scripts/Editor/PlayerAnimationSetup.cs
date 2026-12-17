using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlayerAnimationSetup
{
    const string Folder = "Assets/Animations/Player/";
    const string ControllerPath = Folder + "Player.controller";
    const string ModelPath = "Assets/Models/Characters/Player.fbx";
    const string PrefabPath = "Assets/Prefabs/Player/Player.prefab";

    [MenuItem("Tools/Infinite Store/Set Up Player Animation")]
    public static void Setup()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var avatar = model.GetComponent<Animator>().avatar;
        if (!avatar || !avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException("Player needs a valid Humanoid avatar.");

        var idle = Import("Idle", avatar);
        var walk = Import("Walk", avatar, 0.45f);
        var sprint = Import("Sprint", avatar, 1f);
        var lowIdle = Import("CrouchIdle", avatar);
        var lowWalk = Import("CrouchWalk", avatar, 0.08f);
        var caught = Import("Caught", avatar);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (!controller)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Caught", AnimatorControllerParameterType.Trigger);
            var machine = controller.layers[0].stateMachine;
            var standing = machine.AddState("Locomotion", new Vector3(300, 80));
            var crouching = machine.AddState("Crouch", new Vector3(300, 220));
            var caughtState = machine.AddState("Caught", new Vector3(300, -60));
            machine.defaultState = standing;
            standing.motion = Tree(controller, "Standing speed", (idle, 0), (walk, 3), (sprint, 6));
            crouching.motion = Tree(controller, "Crouched speed", (lowIdle, 0), (lowWalk, 1.5f));
            caughtState.motion = caught;

            Transition(standing.AddTransition(crouching), "Crouch", AnimatorConditionMode.If, 0.15f);
            Transition(crouching.AddTransition(standing), "Crouch", AnimatorConditionMode.IfNot, 0.15f);
            Transition(machine.AddAnyStateTransition(caughtState), "Caught", AnimatorConditionMode.If, 0.04f);
            AssetDatabase.SaveAssetIfDirty(controller);
        }

        if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Player"))
                AssetDatabase.CreateFolder("Assets/Prefabs", "Player");
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var player = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                var animator = player.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                player.AddComponent<PlayerAnimation>();
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
                PrefabUtility.SaveAsPrefabAsset(player, PrefabPath);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        Verify();
    }

    static AnimationClip Import(string name, Avatar avatar, float volume = 0f) =>
        HumanoidClipImport.Import(Folder + name + ".fbx", avatar, name != "Caught", volume);

    static BlendTree Tree(AnimatorController owner, string name, params (AnimationClip clip, float speed)[] clips)
    {
        var tree = new BlendTree { name = name, blendType = BlendTreeType.Simple1D,
            blendParameter = "Speed", useAutomaticThresholds = false };
        AssetDatabase.AddObjectToAsset(tree, owner);
        foreach (var child in clips) tree.AddChild(child.clip, child.speed);
        EditorUtility.SetDirty(tree);
        return tree;
    }

    static void Transition(AnimatorStateTransition transition, string parameter, AnimatorConditionMode mode, float seconds)
    {
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = seconds;
        transition.canTransitionToSelf = false;
        transition.AddCondition(mode, 0, parameter);
    }

    [MenuItem("Tools/Infinite Store/Verify Player Animation")]
    public static void Verify()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var animator = instance.GetComponent<Animator>();
            if (animator.applyRootMotion || !animator.isHuman || !instance.GetComponent<PlayerAnimation>())
                throw new InvalidOperationException("Invalid player prefab.");
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.fireEvents = false;
            animator.Rebind();
            animator.Update(0);
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            float standingHeight = hips.position.y;
            void Check(string expected, float speed, bool crouch)
            {
                animator.SetFloat("Speed", speed);
                animator.SetBool("Crouch", crouch);
                for (int i = 0; i < 15; ++i) animator.Update(1f / 60);
                var active = animator.GetCurrentAnimatorClipInfo(0);
                if (!active.Any(c => c.clip.name == expected && c.weight > 0.99f))
                    throw new InvalidOperationException("Expected clip: " + expected);
            }
            Check("Idle", 0, false);
            Check("Walk", 3, false);
            Check("Sprint", 6, false);
            Check("CrouchIdle", 0, true);
            if (hips.position.y >= standingHeight - 0.1f)
                throw new InvalidOperationException("Crouch did not lower the hips.");
            Check("CrouchWalk", 1.5f, true);
            Check("Idle", 0, false);
            animator.SetTrigger("Caught");
            Check("Caught", 0, false);
            animator.Update(1f);
            Check("Caught", 3, true);
            if (hips.position.y >= standingHeight - 0.2f)
                throw new InvalidOperationException("Caught pose did not drop.");
            Debug.Log("Player animation verified: six clips, crouch, recovery and terminal catch.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
