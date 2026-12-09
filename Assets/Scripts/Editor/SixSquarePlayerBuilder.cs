using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SixSquare.Editor
{
    public static class SixSquarePlayerBuilder
    {
        const string Model = "Assets/Resources/Prefabs/Player/Fbx/player1.FBX";
        const string Folder = "Assets/SixSquarePlayer";
        const string PlayerFolder = "Assets/Resources/Prefabs/Player";
        const string ControllerPath = PlayerFolder + "/Player.controller";
        const string PrefabPath = PlayerFolder + "/Player.prefab";
        const string ScenePath = Folder + "/PlayerTest.unity";
        static readonly string[] States = { "Run", "JumpStart", "JumpHolding", "JumpTumble", "ChangeColor" };
        static readonly string[] Clips = { "run", "jump_start", "jump_holding", "jump_tumble", "change_color" };

        [MenuItem("SixSquare/Build Player Test")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build the test in Edit mode.");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (!model) throw new InvalidOperationException("Missing model: " + Model);
            var imported = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().ToArray();
            var motions = new AnimationClip[Clips.Length];
            for (int i = 0; i < Clips.Length; i++)
            {
                motions[i] = imported.SingleOrDefault(c => c.name == Clips[i]);
                if (!motions[i] || motions[i].legacy || motions[i].isLooping != (i == 0 || i == 2))
                    throw new InvalidOperationException("Missing or incompatible Mecanim clip: " + Clips[i]);
            }
            if (!AssetDatabase.IsValidFolder(Folder) && string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets", "SixSquarePlayer")))
                throw new IOException("Cannot create " + Folder);
            // Fill missing outputs, never replace someone's existing controller, prefab or scene.
            var controller = Existing<AnimatorController>(ControllerPath);
            var prefab = Existing<GameObject>(PrefabPath);
            var test = Existing<SceneAsset>(ScenePath);
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                if (!controller) throw new IOException("Cannot create " + ControllerPath);
                var machine = controller.layers[0].stateMachine;
                for (int i = 0; i < States.Length; i++)
                {
                    var state = machine.AddState(States[i], new Vector3(280, 40 + 65 * i, 0));
                    state.motion = motions[i];
                    if (i == 0) machine.defaultState = state;
                    EditorUtility.SetDirty(state);
                }
                EditorUtility.SetDirty(machine);
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssetIfDirty(controller);
            }
            if (!prefab || !test)
            {
                var previous = SceneManager.GetActiveScene();
                bool isolatedBatch = Application.isBatchMode && string.IsNullOrEmpty(previous.path) && !previous.isDirty;
                var temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, isolatedBatch ? NewSceneMode.Single : NewSceneMode.Additive);
                try
                {
                    if (SceneManager.GetActiveScene() != temp && !SceneManager.SetActiveScene(temp))
                        throw new InvalidOperationException("Cannot activate temporary scene.");
                    if (!prefab) prefab = CreatePrefab(model, controller, temp);
                    if (!test) CreateTest(prefab, temp);
                }
                finally
                {
                    if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                    if (!isolatedBatch) EditorSceneManager.CloseScene(temp, true);
                }
            }
            Debug.Log("SixSquare player test ready: " + ScenePath + " (existing assets preserved)");
        }

        static T Existing<T>(string path) where T : UnityEngine.Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!value && (File.Exists(path) || Directory.Exists(path) || File.Exists(path + ".meta")))
                throw new IOException("Refusing to overwrite incompatible asset: " + path);
            return value;
        }

        static GameObject CreatePrefab(GameObject source, AnimatorController controller, Scene scene)
        {
            var root = new GameObject("Player");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
                model.transform.SetParent(root.transform, false);
                var animator = model.GetComponentInChildren<Animator>(true);
                if (!animator) throw new InvalidOperationException("Imported model has no Animator.");
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
                var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var body = renderers.SingleOrDefault(r => r.name == "player1_body");
                if (!body) throw new InvalidOperationException("Missing player1_body renderer.");
                var visuals = animator.gameObject.AddComponent<PlayerVisuals>();
                visuals.colorTargets = new Renderer[] { body };

                // Imported skinned renderer bounds may include the whole animation range.
                // Fit against the rest-pose vertices instead, without changing the FBX.
                var bounds = PoseBounds(renderers);
                if (!(bounds.size.y > 0.0001f)) throw new InvalidOperationException("Empty model bounds.");
                const float height = 1.8f;
                float scale = height / bounds.size.y;
                Vector3 foot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                model.transform.localPosition = (model.transform.localPosition - foot) * scale;
                model.transform.localScale *= scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
                var capsule = root.AddComponent<CharacterController>();
                capsule.height = height;
                capsule.radius = .32f;
                capsule.center = Vector3.up * (height * .5f);
                var config = AssetDatabase.LoadAssetAtPath<PlayerConfig>("Assets/Settings/PlayerConfig.asset");
                if (!config) throw new InvalidOperationException("Missing default PlayerConfig asset.");
                var player = new SerializedObject(root.AddComponent<PlayerController>());
                player.FindProperty("config").objectReferenceValue = config;
                player.ApplyModifiedPropertiesWithoutUndo();
                var result = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                if (!result) throw new IOException("Cannot save " + PrefabPath);
                return result;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static Bounds PoseBounds(SkinnedMeshRenderer[] renderers)
        {
            var baked = new Mesh();
            var bounds = new Bounds();
            bool first = true;
            try
            {
                foreach (var skin in renderers)
                {
                    skin.BakeMesh(baked, false);
                    foreach (var vertex in baked.vertices)
                    {
                        Vector3 p = skin.transform.TransformPoint(vertex);
                        if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
                        else bounds.Encapsulate(p);
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(baked); }
            return bounds;
        }

        static void CreateTest(GameObject prefab, Scene scene)
        {
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            // Separate coloured platforms with open air so the player can switch mid-jump.
            void Platform(string label, float start, float end, BlockColor color)
            {
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = label;
                block.transform.position = new Vector3(0, -.5f, (start + end) * .5f);
                block.transform.localScale = new Vector3(5, 1, end - start);
                block.AddComponent<LevelBlock>().SetColor(color);
            }
            Platform("01 Red - Start", -4, 16, BlockColor.Red);
            Platform("02 Blue - Switch in air", 18, 32, BlockColor.Blue);
            Platform("03 Black - Jump over", 32, 34, BlockColor.Black);
            Platform("04 Blue - Landing", 34, 45, BlockColor.Blue);
            Platform("05 Red - Final ledge", 47, 62, BlockColor.Red);
            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(48, -32, 0);
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 3.4f, -6);
            camera.transform.LookAt(player.transform.position + Vector3.up);
            camera.gameObject.AddComponent<AudioListener>();
            camera.gameObject.AddComponent<RunnerCamera>().target = player.transform;
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Cannot save " + ScenePath);
        }
    }
}
