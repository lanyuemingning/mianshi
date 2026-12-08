#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 角色模型是 Legacy 授权的资产（rootBone 带负缩放，切 Generic 后蒙皮会散开），
/// 这里确保模型以 Legacy 方式导入，并补齐循环设置。
/// </summary>
public static class PlayerAnimationSetup
{
    private const string ModelPath = "Assets/Resources/Player/player1.FBX";

    [MenuItem("Tools/角色/按 Legacy 重新导入角色模型")]
    public static void ReimportLegacy()
    {
        var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("[PlayerAnimationSetup] 找不到模型：" + ModelPath);
            return;
        }

        importer.animationType = ModelImporterAnimationType.Legacy;
        importer.importAnimation = true;

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
        foreach (var clip in clips)
        {
            if (clip == null) continue;
            clip.loopTime = clip.name == "run" || clip.name == "jump_holding" || clip.name == "rush";
        }
        if (clips != null && clips.Length > 0) importer.clipAnimations = clips;

        importer.SaveAndReimport();
        AssetDatabase.Refresh();

        var legacy = new List<string>();
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                legacy.Add(clip.name + (clip.legacy ? "(legacy)" : "(non-legacy)"));
        }
        Debug.Log("[PlayerAnimationSetup] 已按 Legacy 导入，剪辑：" + string.Join(", ", legacy));
    }
}
#endif
