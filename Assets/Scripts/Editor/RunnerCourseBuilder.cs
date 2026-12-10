using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SixSquare.Editor
{
    public static class RunnerCourseBuilder
    {
        const string LevelOnePath = "Assets/Resources/Levels/Level_1.prefab";
        const string LevelTwoPath = "Assets/Resources/Levels/Level_2.prefab";
        const string CourseWaterPrefabPath = "Assets/Resources/Levels/CourseWater.prefab";
        const string FinishFlagPrefabPath = "Assets/Resources/Levels/FinishFlag.prefab";
        const string ManagerPath = "Assets/Resources/Levels/RunnerCourseManager.prefab";
        const string FlowPath = "Assets/Scenes/MainScene.unity";

        const string PlatformMaterialPath = "Assets/Resources/Materials/LevelBlockReflection.mat";
        const string CourseWaterMaterialPath = "Assets/Resources/Materials/CourseWater.mat";
        const string SkyboxMaterialPath = "Assets/Resources/Skybox/LevelSkybox.mat";
        const string DecorMaterialFolder = "Assets/Resources/Materials/SceneDecor";

        [MenuItem("SixSquare/Generate Levels, Decor And Course Manager")]
        public static void Generate()
        {
            var palette = EnsureDecorMaterials(out var hurdleMaterial);
            TuneAtmosphereMaterials();
            DecorateLevelOne(palette);
            CreateLevelTwo(palette, hurdleMaterial);
            CreateManagerPrefab(palette, hurdleMaterial);
            RunnerPanelBuilder.Generate();
            UpdateScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("SixSquare courses, UI-matched scene decor, RunnerPanel, and MainScene updated.");
        }

        static CourseDecorBuilder.Palette EnsureDecorMaterials(out Material hurdleMaterial)
        {
            EnsureFolder("Assets/Resources", "Materials");
            EnsureFolder("Assets/Resources/Materials", "SceneDecor");

            var standard = Shader.Find("Standard");
            var unlitColor = Shader.Find("Unlit/Color");
            var lightShaftShader = Shader.Find("SixSquare/Underwater Light Shaft");
            var blockShader = Shader.Find("SixSquare/Level Block Reflection") ?? standard;

            var monolith = UpsertMaterial(DecorMaterialFolder + "/DecorMonolith.mat", standard, m =>
            {
                m.SetColor("_Color", new Color32(10, 26, 43, 255));
                m.SetFloat("_Metallic", 0.38f);
                m.SetFloat("_Glossiness", 0.48f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.015f, 0.055f, 0.095f, 1f));
            });

            var ruinStone = UpsertMaterial(DecorMaterialFolder + "/DecorRuinStone.mat", standard, m =>
            {
                m.SetColor("_Color", new Color32(18, 43, 66, 255));
                m.SetFloat("_Metallic", 0.2f);
                m.SetFloat("_Glossiness", 0.34f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.02f, 0.065f, 0.11f, 1f));
            });

            var glowMint = UpsertMaterial(DecorMaterialFolder + "/DecorGlowMint.mat", unlitColor, m =>
            {
                m.SetColor("_Color", new Color32(90, 245, 207, 255));
            });

            var glowBlue = UpsertMaterial(DecorMaterialFolder + "/DecorGlowBlue.mat", unlitColor, m =>
            {
                m.SetColor("_Color", new Color32(111, 201, 255, 255));
            });

            var glowCoral = UpsertMaterial(DecorMaterialFolder + "/DecorGlowCoral.mat", unlitColor, m =>
            {
                m.SetColor("_Color", new Color32(255, 138, 114, 255));
            });

            hurdleMaterial = UpsertMaterial(DecorMaterialFolder + "/DecorHurdleDark.mat", blockShader, m =>
            {
                m.SetColor("_Color", new Color32(20, 27, 40, 255));
                if (m.HasProperty("_Reflectivity")) m.SetFloat("_Reflectivity", 0.25f);
                if (m.HasProperty("_Roughness")) m.SetFloat("_Roughness", 0.18f);
            });

            Material lightShaft = null;
            Material portalVeil = null;
            if (lightShaftShader)
            {
                lightShaft = UpsertMaterial(DecorMaterialFolder + "/DecorLightShaft.mat", lightShaftShader, m =>
                {
                    m.SetColor("_Color", new Color(0.36f, 0.88f, 1.0f, 0.16f));
                    m.SetFloat("_EdgeSoftness", 2.3f);
                    m.SetFloat("_VerticalFade", 1.45f);
                    m.SetFloat("_PulseSpeed", 0.55f);
                    m.SetFloat("_PulseAmount", 0.12f);
                });

                portalVeil = UpsertMaterial(DecorMaterialFolder + "/DecorPortalVeil.mat", lightShaftShader, m =>
                {
                    m.SetColor("_Color", new Color(0.35f, 0.96f, 0.85f, 0.34f));
                    m.SetFloat("_EdgeSoftness", 1.35f);
                    m.SetFloat("_VerticalFade", 0.65f);
                    m.SetFloat("_PulseSpeed", 1.1f);
                    m.SetFloat("_PulseAmount", 0.16f);
                });
            }

            return new CourseDecorBuilder.Palette
            {
                monolith = monolith,
                ruinStone = ruinStone,
                glowMint = glowMint,
                glowBlue = glowBlue,
                glowCoral = glowCoral,
                lightShaft = lightShaft,
                portalVeil = portalVeil
            };
        }

        static void TuneAtmosphereMaterials()
        {
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>(CourseWaterMaterialPath);
            if (waterMat)
            {
                if (waterMat.HasProperty("_WaterColor"))
                    waterMat.SetColor("_WaterColor", new Color(0.045f, 0.13f, 0.205f, 1f));
                if (waterMat.HasProperty("_ReflectionStrength"))
                    waterMat.SetFloat("_ReflectionStrength", 0.82f);
                if (waterMat.HasProperty("_Clarity"))
                    waterMat.SetFloat("_Clarity", 0.94f);
                EditorUtility.SetDirty(waterMat);
            }

            var skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMaterialPath);
            if (skyMat)
            {
                if (skyMat.HasProperty("_Tint"))
                    skyMat.SetColor("_Tint", new Color(0.32f, 0.54f, 0.68f, 0.5f));
                if (skyMat.HasProperty("_Exposure"))
                    skyMat.SetFloat("_Exposure", 0.92f);
                EditorUtility.SetDirty(skyMat);
            }
        }

        static void DecorateLevelOne(CourseDecorBuilder.Palette palette)
        {
            var platformMaterial = AssetDatabase.LoadAssetAtPath<Material>(PlatformMaterialPath);
            var root = PrefabUtility.LoadPrefabContents(LevelOnePath);
            if (!root) throw new InvalidOperationException("Level_1 prefab is missing.");
            try
            {
                // Upgrade platform blocks to reflective material & sleek glowing side trims.
                foreach (var block in root.GetComponentsInChildren<LevelBlock>(true))
                {
                    var mr = block.GetComponent<MeshRenderer>();
                    if (mr && platformMaterial) mr.sharedMaterial = platformMaterial;
                    CourseDecorBuilder.DecorateRunwayBlock(block.transform, palette, block.Color);
                }

                // Replace or create clean SceneDecor container.
                var existingDecor = root.transform.Find("SceneDecor");
                if (existingDecor) UnityEngine.Object.DestroyImmediate(existingDecor.gameObject);

                var decor = new GameObject("SceneDecor").transform;
                decor.SetParent(root.transform, false);

                CourseDecorBuilder.PopulateSpan(decor, palette, startZ: -92f, endZ: 34f, waterlineY: -1.5f, seed: 101, coralHeavy: false);

                var finish = root.GetComponentInChildren<LevelFinish>(true);
                float finishZ = finish ? finish.transform.localPosition.z + 0.4f : 22.4f;
                CourseDecorBuilder.CreatePortalArch(decor, palette, new Vector3(0f, -1.5f, finishZ),
                    palette.glowMint, palette.glowCoral, withVeil: true, name: "FinishPortalArch");

                PrefabUtility.SaveAsPrefabAsset(root, LevelOnePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void CreateLevelTwo(CourseDecorBuilder.Palette palette, Material hurdleMaterial)
        {
            var platformMaterial = AssetDatabase.LoadAssetAtPath<Material>(PlatformMaterialPath);
            var waterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CourseWaterPrefabPath);
            var finishPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FinishFlagPrefabPath);
            if (!platformMaterial || !waterPrefab || !finishPrefab)
                throw new InvalidOperationException("Missing LevelBlockReflection, CourseWater, or FinishFlag asset.");

            var root = new GameObject("Level_2");
            try
            {
                root.transform.position = new Vector3(0f, -0.5f, 54.39f);

                // Route coordinates are Level_2 root-local (player spawns at world z = -28.95 -> local z = -83.34).
                var route = new (string name, Vector3 pos, float length, BlockColor color, float? hurdleLocalZ)[]
                {
                    ("01 Red - Start", new Vector3(0f, 0f, -69.6f), 30.4f, BlockColor.Red, null),
                    ("02 Blue - Air Switch", new Vector3(0f, 0f, -42.0f), 12f, BlockColor.Blue, null),
                    ("03 Red - Hurdle Deck", new Vector3(0f, 0.9f, -22.0f), 15f, BlockColor.Red, -21.0f),
                    ("04 Rainbow - Prism Bridge", new Vector3(0f, 1.8f, -2.2f), 11f, BlockColor.Rainbow, null),
                    ("05 Blue - Twin Leap", new Vector3(0f, 1.2f, 18.0f), 15f, BlockColor.Blue, 18.5f),
                    ("06 Red - Ascent", new Vector3(0f, 2.2f, 38.5f), 12f, BlockColor.Red, null),
                    ("07 Blue - Finish Ledge", new Vector3(0f, 2.6f, 60.0f), 18f, BlockColor.Blue, null)
                };

                for (int i = 0; i < route.Length; i++)
                {
                    var seg = route[i];
                    var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    block.name = seg.name;
                    block.transform.SetParent(root.transform, false);
                    block.transform.localPosition = seg.pos;
                    block.transform.localScale = new Vector3(5f, 1f, seg.length);
                    block.GetComponent<Renderer>().sharedMaterial = platformMaterial;
                    var logic = block.AddComponent<LevelBlock>();
                    logic.SetColor(seg.color);
                    CourseDecorBuilder.DecorateRunwayBlock(block.transform, palette, seg.color);

                    if (seg.hurdleLocalZ.HasValue)
                    {
                        float hurdleY = seg.pos.y + 0.5f + 0.55f;
                        CreateHurdle(root.transform, "Black Jump Hurdle " + (i + 1),
                            new Vector3(0f, hurdleY, seg.hurdleLocalZ.Value), hurdleMaterial);
                    }
                }

                // FinishFlag flush on top of final platform (localY = 2.6 + 0.5 = 3.1).
                var finishInstance = PrefabUtility.InstantiatePrefab(finishPrefab, root.transform) as GameObject;
                if (!finishInstance) throw new InvalidOperationException("Could not instantiate FinishFlag prefab.");
                finishInstance.name = "FinishFlag";
                finishInstance.transform.localPosition = new Vector3(0f, 3.1f, 65.5f);
                var finishComp = finishInstance.GetComponent<LevelFinish>();
                if (finishComp) finishComp.SetCourseId("Level_2");

                // Reflective CourseWater plane covering the full span of Level 2.
                var waterInstance = PrefabUtility.InstantiatePrefab(waterPrefab, root.transform) as GameObject;
                if (!waterInstance) throw new InvalidOperationException("Could not instantiate CourseWater prefab.");
                waterInstance.name = "CourseWater";
                waterInstance.transform.localPosition = new Vector3(0f, -1.5f, 0f);
                waterInstance.transform.localScale = new Vector3(60f, 1f, 60f);

                // UI-matched underwater cyber-monolith scenery (warmer Coral/Blue rhythm for Level 2).
                var decor = new GameObject("SceneDecor").transform;
                decor.SetParent(root.transform, false);
                CourseDecorBuilder.PopulateSpan(decor, palette, startZ: -92f, endZ: 80f, waterlineY: -1.5f, seed: 202, coralHeavy: true);
                CourseDecorBuilder.CreatePortalArch(decor, palette, new Vector3(0f, -1.5f, 9.5f),
                    palette.glowBlue, palette.glowCoral, withVeil: false, name: "MidCoursePortal");
                CourseDecorBuilder.CreatePortalArch(decor, palette, new Vector3(0f, -1.5f, 66.0f),
                    palette.glowBlue, palette.glowCoral, withVeil: true, name: "FinishPortalArch");

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, LevelTwoPath);
                if (!prefab) throw new InvalidOperationException("Could not save Level_2 prefab.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static void CreateHurdle(Transform parent, string name, Vector3 localPosition, Material hurdleMaterial)
        {
            var hurdle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hurdle.name = name;
            hurdle.transform.SetParent(parent, false);
            hurdle.transform.localPosition = localPosition;
            hurdle.transform.localScale = new Vector3(4.6f, 1.1f, 0.85f);
            if (hurdleMaterial) hurdle.GetComponent<Renderer>().sharedMaterial = hurdleMaterial;
            var logic = hurdle.AddComponent<LevelBlock>();
            logic.SetColor(BlockColor.Black);
        }

        static void CreateManagerPrefab(CourseDecorBuilder.Palette palette, Material hurdleMaterial)
        {
            var platform = AssetDatabase.LoadAssetAtPath<Material>(PlatformMaterialPath);
            var waterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CourseWaterPrefabPath);
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>(CourseWaterMaterialPath);

            var root = new GameObject("RunnerCourseManager");
            try
            {
                var manager = root.AddComponent<RunnerCourseManager>();
                var endless = root.AddComponent<EndlessCourseGenerator>();

                var managerObject = new SerializedObject(manager);
                managerObject.FindProperty("levelOne").objectReferenceValue = null;
                managerObject.FindProperty("levelTwo").objectReferenceValue = null;
                managerObject.FindProperty("endlessCourse").objectReferenceValue = endless;
                managerObject.ApplyModifiedPropertiesWithoutUndo();

                var endlessObject = new SerializedObject(endless);
                endlessObject.FindProperty("platformMaterial").objectReferenceValue = platform;
                endlessObject.FindProperty("hurdleMaterial").objectReferenceValue = hurdleMaterial;
                endlessObject.FindProperty("courseWaterPrefab").objectReferenceValue = waterPrefab;
                endlessObject.FindProperty("waterFallbackMaterial").objectReferenceValue = waterMat;
                endlessObject.FindProperty("speedByDistance").animationCurveValue = EndlessCourseGenerator.CreateDefaultSpeedCurve();

                var paletteProp = endlessObject.FindProperty("decorPalette");
                paletteProp.FindPropertyRelative("monolith").objectReferenceValue = palette.monolith;
                paletteProp.FindPropertyRelative("ruinStone").objectReferenceValue = palette.ruinStone;
                paletteProp.FindPropertyRelative("glowMint").objectReferenceValue = palette.glowMint;
                paletteProp.FindPropertyRelative("glowBlue").objectReferenceValue = palette.glowBlue;
                paletteProp.FindPropertyRelative("glowCoral").objectReferenceValue = palette.glowCoral;
                paletteProp.FindPropertyRelative("lightShaft").objectReferenceValue = palette.lightShaft;
                paletteProp.FindPropertyRelative("portalVeil").objectReferenceValue = palette.portalVeil;
                endlessObject.ApplyModifiedPropertiesWithoutUndo();

                if (!PrefabUtility.SaveAsPrefabAsset(root, ManagerPath))
                    throw new InvalidOperationException("Could not save RunnerCourseManager prefab.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static void UpdateScene()
        {
            var scene = EditorSceneManager.OpenScene(FlowPath, OpenSceneMode.Single);
            var levelOne = GameObject.Find("Level_1");
            if (!levelOne) throw new InvalidOperationException("Scene Level_1 instance is missing.");

            var managerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ManagerPath);
            var existingManager = GameObject.Find("RunnerCourseManager") ?? GameObject.Find("Runner Course Manager");
            if (existingManager) UnityEngine.Object.DestroyImmediate(existingManager);
            var manager = PrefabUtility.InstantiatePrefab(managerPrefab, scene) as GameObject;
            if (!manager) throw new InvalidOperationException("Could not add RunnerCourseManager to MainScene.");
            manager.name = "RunnerCourseManager";

            var flowObject = GameObject.Find("Runner Game Flow");
            if (!flowObject) throw new InvalidOperationException("Runner Game Flow is missing.");
            var serialized = new SerializedObject(flowObject.GetComponent<RunnerGameFlow>());
            serialized.FindProperty("courseManager").objectReferenceValue = manager.GetComponent<RunnerCourseManager>();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Add ambient bioluminescent particle motes controller.
            var atmosphere = GameObject.Find("Scene Atmosphere");
            if (!atmosphere)
            {
                atmosphere = new GameObject("Scene Atmosphere");
                atmosphere.AddComponent<RunnerSceneAtmosphere>();
            }
            else if (!atmosphere.GetComponent<RunnerSceneAtmosphere>())
            {
                atmosphere.AddComponent<RunnerSceneAtmosphere>();
            }

            // Harmonize scene lighting & fog with RunnerPanel Ink/Mint/Blue underwater aesthetic.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.027f, 0.086f, 0.145f, 1f);
            RenderSettings.fogDensity = 0.0052f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.44f, 0.58f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.09f, 0.22f, 0.33f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.03f, 0.08f, 0.13f, 1f);

            var lightObj = GameObject.Find("Directional Light");
            if (lightObj)
            {
                var light = lightObj.GetComponent<Light>();
                if (light)
                {
                    light.color = new Color(0.76f, 0.94f, 1.0f, 1f);
                    light.intensity = 1.2f;
                }
                lightObj.transform.rotation = Quaternion.Euler(52f, -26f, 0f);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save MainScene.");
        }

        static void EnsureFolder(string parent, string name)
        {
            string full = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, name);
        }

        static Material UpsertMaterial(string path, Shader shader, Action<Material> configure)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader);
                configure?.Invoke(mat);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                if (shader && mat.shader != shader) mat.shader = shader;
                configure?.Invoke(mat);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }
    }
}
