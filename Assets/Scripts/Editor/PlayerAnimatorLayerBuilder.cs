using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SixSquare.Editor
{
    public static class PlayerAnimatorLayerBuilder
    {
        const string ControllerPath = "Assets/Resources/Prefabs/Player/Player.controller";
        const string ModelPath = "Assets/Resources/Prefabs/Player/Fbx/player1.FBX";
        const string LayerName = "ColorOverlay";

        [MenuItem("SixSquare/Build Player Color Overlay")]
        public static void Build()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var clip = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .SingleOrDefault(c => c.name == "change_color");
            if (!controller || !clip || clip.legacy || clip.isLooping)
                throw new InvalidOperationException("Expected Player.controller and a non-looping Mecanim change_color clip.");

            if (controller.layers.Length == 1) controller.AddLayer(LayerName);
            var layers = controller.layers;
            if (layers[1].name != LayerName)
                throw new InvalidOperationException("The second Player controller layer is already in use.");
            var overlay = layers[1];
            overlay.blendingMode = AnimatorLayerBlendingMode.Override;
            overlay.defaultWeight = 0f;
            controller.layers = layers;

            var machine = overlay.stateMachine;
            var state = machine.states.Select(child => child.state).SingleOrDefault(s => s.name == "ChangeColor");
            if (!state) state = machine.AddState("ChangeColor", new Vector3(280f, 120f));
            state.motion = clip;
            state.writeDefaultValues = false;
            machine.defaultState = state;
            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
            Debug.Log("Player ColorOverlay.ChangeColor is ready.", controller);
        }
    }
}
