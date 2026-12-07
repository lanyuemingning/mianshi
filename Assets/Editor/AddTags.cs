// 添加 Tags 到 Unity 项目
using UnityEditor;
using UnityEngine;

public class AddTags
{
    [MenuItem("Tools/Setup/Add Tags")]
    static void AddTagsToProject()
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        
        SerializedProperty tagsProp = tagManager.FindProperty("m_Tags");
        
        // 添加 Player Tag
        bool hasPlayerTag = false;
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == "Player")
            {
                hasPlayerTag = true;
                break;
            }
        }
        if (!hasPlayerTag)
        {
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = "Player";
        }
        
        // 添加 Platform Tag
        bool hasPlatformTag = false;
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == "Platform")
            {
                hasPlatformTag = true;
                break;
            }
        }
        if (!hasPlatformTag)
        {
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = "Platform";
        }
        
        // 添加 Finish Tag
        bool hasFinishTag = false;
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == "Finish")
            {
                hasFinishTag = true;
                break;
            }
        }
        if (!hasFinishTag)
        {
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = "Finish";
        }
        
        tagManager.ApplyModifiedProperties();
        Debug.Log("Tags added: Player, Platform, Finish");
    }
}
