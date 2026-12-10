using UnityEditor;
using UnityEngine;

namespace SixSquare.Editor
{
    [CustomEditor(typeof(PlayerConfig))]
    [CanEditMultipleObjects]
    public sealed class PlayerConfigEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawField("airAbility", "空中能力");
            DrawField("glideFallSpeed", "滑翔最大下落速度（米/秒）");
            DrawField("longJumpHoldTime", "大跳最大按住时间（秒）");
            DrawField("longJumpLift", "大跳上升加速度（米/秒²）");
            DrawField("moveSpeed", "移动速度（米/秒）");
            DrawField("gravity", "重力加速度（米/秒²）");
            DrawField("coyoteTime", "土狼时间（秒）");
            DrawField("jumpHeight", "第一跳高度（米）");
            DrawField("jumpDistance", "第一跳距离（米）");
            DrawField("canDoubleJump", "允许二段跳");
            DrawField("doubleJumpHeight", "二段跳高度（米）");
            DrawField("doubleJumpDistance", "二段跳距离（米）");

            serializedObject.ApplyModifiedProperties();
        }

        void DrawField(string fieldName, string label)
        {
            var property = serializedObject.FindProperty(fieldName);
            EditorGUILayout.PropertyField(property, new GUIContent(label, property.tooltip));
        }
    }
}
