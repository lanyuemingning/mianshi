#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SixSquareSetup
{
    [MenuItem("六次方/Setup/Create Main Scene")]
    public static void CreateMainScene()
    {
        if (!EditorUtility.DisplayDialog("创建主场景", "创建 MainScene.unity、角色、侧后方相机、UI、天空盒和镜面地面。", "创建", "取消")) return;
        SetupTags();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.15f; lightGo.transform.rotation = Quaternion.Euler(35, -30, 0);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Mirror Ground"; ground.transform.position = new Vector3(40, -2, 0); ground.transform.localScale = new Vector3(16, 1, 4);
        var mirrorShader = Shader.Find("SixSquare/MirrorGround");
        if (mirrorShader != null)
        {
            var mirror = new Material(mirrorShader);
            AssetDatabase.CreateAsset(mirror, "Assets/Materials/MirrorGround.mat");
            ground.GetComponent<Renderer>().sharedMaterial = mirror;
        }
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player"; player.tag = "Player"; player.transform.position = new Vector3(-10, 2, 0);
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
        player.AddComponent<CharacterController>(); player.AddComponent<PlayerController>();
        var cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        var camera = cameraGo.AddComponent<Camera>(); camera.fieldOfView = 55;
        cameraGo.AddComponent<AudioListener>(); cameraGo.transform.position = new Vector3(-15, 5, -8);
        cameraGo.transform.LookAt(player.transform.position); cameraGo.AddComponent<GameLoop>();
        new GameObject("Game UI").AddComponent<GameUIController>();
        new GameObject("Game Entry").AddComponent<GameEntry>();
        CreateSkybox();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainScene.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/MainScene.unity", true) };
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("完成", "主场景已创建。导入 player.unitypackage 后，可将 Player 的 Capsule 替换为角色模型。", "确定");
    }

    private static void SetupTags()
    {
        var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = manager.FindProperty("m_Tags");
        foreach (var name in new[] { "Platform", "Finish" })
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == name) exists = true;
            if (exists) continue;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = name;
        }
        manager.ApplyModifiedProperties();
    }

    private static void CreateSkybox()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder("Assets/Art/Skybox")) AssetDatabase.CreateFolder("Assets/Art", "Skybox");
        var source = "D:/迅雷下载/初级上机题3d/初级上机题3d/素材包/Skybox";
        var names = new[] { "front", "back", "left", "right", "up", "down" };
        foreach (var name in names)
        {
            var from = $"{source}/{name}.jpg"; var to = $"Assets/Art/Skybox/{name}.jpg";
            if (System.IO.File.Exists(from)) System.IO.File.Copy(from, to, true);
        }
        AssetDatabase.Refresh();
        var skyShader = Shader.Find("Skybox/6 Sided");
        if (skyShader == null) return;
        var skybox = new Material(skyShader);
        var properties = new[] { "_FrontTex", "_BackTex", "_LeftTex", "_RightTex", "_UpTex", "_DownTex" };
        for (int i = 0; i < names.Length; i++)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Skybox/{names[i]}.jpg");
            if (texture != null) skybox.SetTexture(properties[i], texture);
        }
        AssetDatabase.CreateAsset(skybox, "Assets/Materials/SixSquareSkybox.mat");
        RenderSettings.skybox = skybox;
    }
}
#endif
