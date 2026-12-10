using System;
using UnityEditor;
using UnityEngine;

namespace SixSquare.Editor
{
    public static class RainbowBlockBuilder
    {
        const string PrefabPath = "Assets/Resources/Levels/RainbowBlock.prefab";
        const string MaterialPath = "Assets/Resources/Materials/LevelBlockReflection.mat";

        [MenuItem("SixSquare/Create Rainbow Block Prefab")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath))
                throw new InvalidOperationException("Rainbow block prefab already exists; refusing to overwrite it.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material) throw new InvalidOperationException("Missing LevelBlockReflection material.");
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                block.name = "RainbowBlock";
                block.GetComponent<Renderer>().sharedMaterial = material;
                block.AddComponent<LevelBlock>().SetColor(BlockColor.Rainbow);
                var prefab = PrefabUtility.SaveAsPrefabAsset(block, PrefabPath);
                if (!prefab) throw new InvalidOperationException("Could not save rainbow block prefab.");
                AssetDatabase.SaveAssets();
                Debug.Log("Rainbow block prefab created: " + PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(block); }
        }
    }
}
