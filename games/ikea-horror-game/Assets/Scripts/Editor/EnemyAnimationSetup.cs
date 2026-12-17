using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EnemyAnimationSetup
{
    const string Folder = "Assets/Animations/Enemy/";
    const string ControllerPath = Folder + "Enemy.controller";
    const string ModelPath = "Assets/Models/Characters/Employee.fbx";
    const string PrefabPath = "Assets/Prefabs/Enemy/Employee.prefab";

    [MenuItem("Tools/Infinite Store/Set Up Enemy Animation")]
    public static void Setup()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var avatar = model.GetComponent<Animator>().avatar;
        if (!avatar || !avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException("Enemy needs a valid Humanoid avatar.");

        AnimationClip Clip(string name, bool loop = true, float volume = 0f) =>
            HumanoidClipImport.Import(Folder + name + ".fbx", avatar, loop, volume);

        var idle = Clip("Idle");
        var patrol = Clip("PatrolWalk", volume: 0.55f);
        var run = Clip("ChaseRun", volume: 1f);
        var notice = Clip("Notice", false);
        var search = Clip("Search");
        var grab = Clip("Catch", false);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (!controller)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Noticed", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Chasing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Searching", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Catch", AnimatorControllerParameterType.Trigger);

            var machine = controller.layers[0].stateMachine;
            AnimatorState State(string name, Motion motion, int x, int y)
            {
                var state = machine.AddState(name, new Vector3(x, y));
                state.motion = motion;
                return state;
            }

            var tree = new BlendTree { name = "Patrol speed", blendParameter = "Speed",
                blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(idle, 0);
            tree.AddChild(patrol, 1.5f);
            EditorUtility.SetDirty(tree);

            var roam = State("Patrol", tree, 300, 80);
            var alert = State("Notice", notice, 560, 80);
            var chase = State("ChaseRun", run, 560, 260);
            var scan = State("Search", search, 300, 260);
            var final = State("Catch", grab, 300, -80);
            machine.defaultState = roam;
            // The stride was authored at 5 m/s. Speed scales it to 0.8–1.2x during pursuit.
            chase.speed = 1f / 5f;
            chase.speedParameter = "Speed";
            chase.speedParameterActive = true;

            void When(AnimatorStateTransition transition, string parameter, bool value = true)
            {
                transition.hasExitTime = false;
                transition.hasFixedDuration = true;
                transition.duration = 0.08f;
                transition.canTransitionToSelf = false;
                transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, parameter);
            }

            When(machine.AddAnyStateTransition(final), "Catch");
            When(roam.AddTransition(alert), "Noticed");
            When(roam.AddTransition(scan), "Searching");
            When(scan.AddTransition(alert), "Noticed");
            var resume = scan.AddTransition(roam);
            When(resume, "Searching", false);
            When(resume, "Chasing", false);
            When(alert.AddTransition(scan), "Searching");
            var pursue = alert.AddTransition(chase);
            pursue.hasExitTime = true;
            pursue.exitTime = 1f;
            pursue.hasFixedDuration = true;
            pursue.duration = 0.05f;
            When(chase.AddTransition(scan), "Searching");
            var stop = chase.AddTransition(roam);
            When(stop, "Chasing", false);
            When(stop, "Searching", false);
            AssetDatabase.SaveAssetIfDirty(controller);
        }

        if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Enemy"))
                AssetDatabase.CreateFolder("Assets/Prefabs", "Enemy");
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var enemy = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                var animator = enemy.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                enemy.AddComponent<EnemyAnimation>();
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
                PrefabUtility.SaveAsPrefabAsset(enemy, PrefabPath);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        Verify();
    }

    [MenuItem("Tools/Infinite Store/Verify Enemy Animation")]
    public static void Verify()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var animator = instance.GetComponent<Animator>();
            if (animator.applyRootMotion || !animator.isHuman || !instance.GetComponent<EnemyAnimation>() ||
                animator.cullingMode != AnimatorCullingMode.CullUpdateTransforms)
                throw new InvalidOperationException("Invalid employee prefab.");
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.fireEvents = false;

            void Check(string clip, int frames = 12)
            {
                for (int i = 0; i < frames; i++) animator.Update(1f / 60f);
                if (!animator.GetCurrentAnimatorClipInfo(0).Any(c => c.clip.name == clip && c.weight > 0.99f))
                    throw new InvalidOperationException("Expected enemy clip: " + clip);
            }

            animator.Rebind();
            animator.Update(0);
            Check("Idle");
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            float rest = hand.position.y;
            animator.SetFloat("Speed", 1.5f);
            Check("PatrolWalk");
            animator.SetBool("Chasing", true);
            animator.SetTrigger("Noticed");
            animator.SetFloat("Speed", 4);
            Check("Notice");
            Check("ChaseRun", 24);
            foreach (float speed in new[] { 4f, 6f })
            {
                animator.SetFloat("Speed", speed);
                animator.Update(0);
                var before = animator.GetCurrentAnimatorStateInfo(0);
                Check("ChaseRun");
                float rate = (animator.GetCurrentAnimatorStateInfo(0).normalizedTime - before.normalizedTime) * 0.6f / 0.2f;
                if (Mathf.Abs(rate - speed / 5f) > 0.05f)
                    throw new InvalidOperationException("Incorrect chase rate: " + rate);
            }
            animator.SetBool("Chasing", false);
            animator.SetBool("Searching", true);
            Check("Search");
            animator.SetBool("Searching", false);
            animator.SetFloat("Speed", 0);
            Check("Idle");
            animator.SetBool("Searching", true);
            Check("Search");
            animator.SetBool("Searching", false);
            animator.SetBool("Chasing", true);
            animator.SetTrigger("Noticed");
            animator.SetFloat("Speed", 5);
            Check("Notice");
            Check("ChaseRun", 24);
            animator.SetTrigger("Catch");
            Check("Catch", 30);
            if (hand.position.y < rest + 0.3f)
                throw new InvalidOperationException("Employee did not reach forward.");
            animator.SetTrigger("Noticed");
            Check("Catch", 60);
            animator.Rebind();
            animator.Update(0);
            Check("Idle");
            Debug.Log("Enemy animation verified: six clips, both chase rates, search, catch and reset.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
