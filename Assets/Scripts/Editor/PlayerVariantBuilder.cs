using System;
using UnityEditor;
using UnityEngine;

namespace SixSquare.Editor
{
    public static class PlayerVariantBuilder
    {
        const string BasePrefab = "Assets/Resources/Prefabs/Player/Player.prefab";
        const string OutputFolder = "Assets/Resources/Prefabs/Player/Variants";
        const string IkScriptPath = "Assets/Scripts/Controller/Player/PlayerFootIK.cs";
        const string ConfigFolder = "Assets/Settings";

        [MenuItem("SixSquare/Build Glide And Long Jump Players")]
        public static void Build()
        {
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefab);
            var ikScript = AssetDatabase.LoadAssetAtPath<MonoScript>(IkScriptPath);
            if (!template || !ikScript || ikScript.GetClass() == null)
                throw new InvalidOperationException("Missing player prefab or PlayerFootIK script.");
            var ikType = ikScript.GetClass();
            EnsureFolder(OutputFolder);
            BuildOne(template, ikType, "GlidePlayer", "GlidePlayerConfig");
            BuildOne(template, ikType, "LongJumpPlayer", "LongJumpPlayerConfig");
            AssetDatabase.SaveAssets();
            Debug.Log("GlidePlayer and LongJumpPlayer prefabs created.");
        }

        static void BuildOne(GameObject template, Type ikType, string prefabName, string configName)
        {
            string output = OutputFolder + "/" + prefabName + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(output)) return;
            var config = AssetDatabase.LoadAssetAtPath<PlayerConfig>(ConfigFolder + "/" + configName + ".asset");
            if (!config) throw new InvalidOperationException("Missing config: " + configName);
            var root = (GameObject)PrefabUtility.InstantiatePrefab(template);
            try
            {
                root.name = prefabName;
                var player = root.GetComponent<PlayerController>();
                if (!player) throw new InvalidOperationException("Template has no PlayerController.");
                var serialized = new SerializedObject(player);
                serialized.FindProperty("config").objectReferenceValue = config;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                if (!root.GetComponent(ikType)) root.AddComponent(ikType);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, output);
                if (!prefab) throw new InvalidOperationException("Could not create " + output);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            var leaf = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, leaf)))
                throw new InvalidOperationException("Could not create folder " + path);
        }
    }
}
