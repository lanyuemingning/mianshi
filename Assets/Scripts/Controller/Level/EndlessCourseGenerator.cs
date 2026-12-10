using System.Collections.Generic;
using UnityEngine;

namespace SixSquare
{
    public sealed class EndlessCourseGenerator : MonoBehaviour
    {
        [SerializeField] float startZ;
        [SerializeField] float laneWidth = 5f;
        [SerializeField] float segmentLength = 42f;
        [SerializeField] int keepAhead = 4;
        [SerializeField] int keepBehind = 2;
        [SerializeField] Material platformMaterial;
        [SerializeField] Material hurdleMaterial;
        [SerializeField] GameObject courseWaterPrefab;
        [SerializeField] Material waterFallbackMaterial;
        [SerializeField] CourseDecorBuilder.Palette decorPalette;
        [SerializeField] Transform player;
        [Header("无尽加速")]
        [Tooltip("横轴是已奔跑距离（米），纵轴是速度倍率。改关键帧即可配置加速，末尾之后保持最后一个倍率。")]
        [SerializeField] AnimationCurve speedByDistance;

        readonly Queue<Transform> segments = new Queue<Transform>();
        Transform waterInstance;
        float nextEdgeZ;
        float currentElevation;
        BlockColor lastColor = BlockColor.Red;
        int segmentIndex;
        bool initialized;

        public void SetPlayer(Transform target, float spawnZ)
        {
            player = target;
            startZ = spawnZ;
            if (isActiveAndEnabled && enabled) ResetCourse();
        }

        void OnEnable()
        {
            initialized = false;
            EnsureSpeedCurve();
            EnsurePalette();
        }

        void OnDisable()
        {
            if (player)
            {
                var runner = player.GetComponent<PlayerController>();
                if (runner) runner.SetRunSpeedMultiplier(1f);
            }
            ClearCourse();
        }

        void OnValidate()
        {
            if (speedByDistance == null || speedByDistance.length == 0)
                speedByDistance = CreateDefaultSpeedCurve();
        }

        public static AnimationCurve CreateDefaultSpeedCurve()
        {
            const float riseToMid = (1.4f - 1f) / (400f - 70f);
            const float riseToEnd = (1.9f - 1.4f) / (780f - 400f);
            return new AnimationCurve(
                new Keyframe(0f, 1f, 0f, 0f),
                new Keyframe(70f, 1f, 0f, riseToMid),
                new Keyframe(400f, 1.4f, riseToMid, riseToEnd),
                new Keyframe(780f, 1.9f, riseToEnd, 0f))
            {
                preWrapMode = WrapMode.ClampForever,
                postWrapMode = WrapMode.ClampForever
            };
        }

        void EnsureSpeedCurve()
        {
            if (speedByDistance == null || speedByDistance.length == 0)
                speedByDistance = CreateDefaultSpeedCurve();
        }

        public float SpeedMultiplierAt(float distance)
        {
            EnsureSpeedCurve();
            return Mathf.Max(0.1f, speedByDistance.Evaluate(Mathf.Max(0f, distance)));
        }

        float PaceAlongCurve(float distance)
        {
            EnsureSpeedCurve();
            float min = float.MaxValue;
            float max = float.MinValue;
            var keys = speedByDistance.keys;
            for (int i = 0; i < keys.Length; i++)
            {
                min = Mathf.Min(min, keys[i].value);
                max = Mathf.Max(max, keys[i].value);
            }
            float span = max - min;
            if (span < 0.001f) return 0f;
            return Mathf.Clamp01((SpeedMultiplierAt(distance) - min) / span);
        }

        public void ClearCourse()
        {
            while (segments.Count > 0)
            {
                var old = segments.Dequeue();
                if (old) Destroy(old.gameObject);
            }
            if (waterInstance)
            {
                Destroy(waterInstance.gameObject);
                waterInstance = null;
            }
            initialized = false;
        }

        public void ResetCourse()
        {
            ClearCourse();
            EnsurePalette();

            segmentIndex = 0;
            currentElevation = 0f;
            lastColor = BlockColor.Red;
            initialized = true;

            EnsureWater();
            UpdateWaterPosition(startZ);

            // Safe starting runway directly underneath player spawn (world y = -0.5, top surface at y = 0).
            var starting = new GameObject("Endless_StartRunway");
            starting.transform.SetParent(transform, false);
            starting.transform.position = new Vector3(0f, 0f, startZ + 4f);
            segments.Enqueue(starting.transform);

            CreateBlock(starting.transform, "Start Runway", new Vector3(0f, -0.5f, 0f), new Vector3(laneWidth, 1f, 24f), BlockColor.Red);
            if (decorPalette.IsValid)
                CourseDecorBuilder.PopulateSpan(starting.transform, decorPalette, -12f, 12f, -2f, 3, coralHeavy: false);

            // End of starting runway is at startZ + 16f.
            nextEdgeZ = startZ + 16f;
            GenerateTo(startZ + segmentLength * keepAhead);
        }

        void Update()
        {
            if (!initialized || !player) return;

            var runner = player.GetComponent<PlayerController>();
            if (runner) runner.SetRunSpeedMultiplier(SpeedMultiplierAt(player.position.z - startZ));
            UpdateWaterPosition(player.position.z);
            GenerateTo(player.position.z + segmentLength * keepAhead);

            float recycleBeforeZ = player.position.z - segmentLength * keepBehind;
            while (segments.Count > keepBehind + 1)
            {
                var oldest = segments.Peek();
                if (!oldest) { segments.Dequeue(); continue; }
                if (oldest.position.z + segmentLength * 0.6f < recycleBeforeZ)
                    Destroy(segments.Dequeue().gameObject);
                else
                    break;
            }
        }

        void EnsurePalette()
        {
            if (!decorPalette.IsValid) decorPalette = CourseDecorBuilder.LoadFromResources();
            if (!platformMaterial) platformMaterial = Resources.Load<Material>("Materials/LevelBlockReflection");
            if (!hurdleMaterial) hurdleMaterial = Resources.Load<Material>("Materials/SceneDecor/DecorHurdleDark");
            if (!courseWaterPrefab) courseWaterPrefab = Resources.Load<GameObject>("Levels/CourseWater");
            if (!waterFallbackMaterial) waterFallbackMaterial = Resources.Load<Material>("Materials/CourseWater");
        }

        void EnsureWater()
        {
            if (waterInstance) return;
            if (courseWaterPrefab)
            {
                var water = Instantiate(courseWaterPrefab, transform);
                water.name = "Endless_CourseWater";
                water.transform.localScale = new Vector3(60f, 1f, 60f);
                waterInstance = water.transform;
            }
            else
            {
                var water = GameObject.CreatePrimitive(PrimitiveType.Cube);
                water.name = "Endless_CourseWater";
                water.transform.SetParent(transform, false);
                water.transform.localScale = new Vector3(320f, 0.2f, 320f);
                water.layer = 4; // Built-in Water layer.
                var mr = water.GetComponent<Renderer>();
                if (waterFallbackMaterial) mr.sharedMaterial = waterFallbackMaterial;
                waterInstance = water.transform;
            }
        }

        void UpdateWaterPosition(float centerZ)
        {
            if (!waterInstance) return;
            waterInstance.position = new Vector3(0f, -2f, centerZ + 40f);
        }

        void GenerateTo(float targetZ)
        {
            int guard = 0;
            while (nextEdgeZ < targetZ && guard++ < 12)
                BuildSegment(segmentIndex++);
        }

        void BuildSegment(int index)
        {
            // Each segment builds 2-3 non-overlapping platforms with playable jump gaps (5.5m - 8.2m).
            int pattern = index % 4;
            float segStartZ = nextEdgeZ;
            var root = new GameObject("Endless_Segment_" + index);
            root.transform.SetParent(transform, false);
            float cursorZ = segStartZ;
            bool lateCourse = PaceAlongCurve(segStartZ - startZ) > 0.35f;

            // Place root roughly at segment midpoint after computing layout.
            var blocks = new List<(string name, float centerZ, float y, float length, BlockColor color, bool hasHurdle)>(3);

            if (pattern == 0)
            {
                // Classic color-switch rhythm: 3 crisp platforms. Far stretches add a hurdle.
                AddPlatform(blocks, ref cursorZ, gap: 6.2f, length: 11f, targetY: 0f, NextAlternatingColor(), false, "Runway_A");
                AddPlatform(blocks, ref cursorZ, gap: 6.8f, length: 12f, targetY: 0.8f, NextAlternatingColor(), lateCourse, "Runway_B");
                AddPlatform(blocks, ref cursorZ, gap: 6.4f, length: 11f, targetY: 0f, NextAlternatingColor(), false, "Runway_C");
            }
            else if (pattern == 1)
            {
                // Hurdle sprint: long landing runway with a Black jump hurdle in the middle.
                AddPlatform(blocks, ref cursorZ, gap: 6.5f, length: 16f, targetY: 0f, NextAlternatingColor(), true, "HurdleRunway");
                AddPlatform(blocks, ref cursorZ, gap: 7.4f, length: 12f, targetY: 1.4f, NextAlternatingColor(), false, "HighLanding");
            }
            else if (pattern == 2)
            {
                // Rainbow boost bridge + stepped ascent.
                AddPlatform(blocks, ref cursorZ, gap: 6.4f, length: 10f, targetY: 0.9f, BlockColor.Rainbow, false, "RainbowBridge");
                AddPlatform(blocks, ref cursorZ, gap: 7.2f, length: 12f, targetY: 1.9f, NextAlternatingColor(), false, "UpperDeck");
                AddPlatform(blocks, ref cursorZ, gap: 7.8f, length: 12f, targetY: 0.4f, NextAlternatingColor(), false, "DropDeck");
            }
            else
            {
                // Escalating twin-hurdle gauntlet with safe gaps.
                AddPlatform(blocks, ref cursorZ, gap: 6.0f, length: 15f, targetY: 0f, NextAlternatingColor(), true, "Gauntlet_A");
                AddPlatform(blocks, ref cursorZ, gap: 7.6f, length: 14f, targetY: 1.0f, NextAlternatingColor(), false, "Gauntlet_B");
            }

            float segEndZ = cursorZ;
            float midZ = (segStartZ + segEndZ) * 0.5f;
            root.transform.position = new Vector3(0f, 0f, midZ);
            segments.Enqueue(root.transform);

            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                float localZ = b.centerZ - midZ;
                CreateBlock(root.transform, b.name, new Vector3(0f, b.y - 0.5f, localZ),
                    new Vector3(laneWidth, 1f, b.length), b.color);

                if (b.hasHurdle)
                    CreateHurdle(root.transform, "Black_Hurdle_" + i, new Vector3(0f, b.y + 0.55f, localZ + 0.5f));
            }

            if (decorPalette.IsValid)
                CourseDecorBuilder.PopulateEndlessSegment(root.transform, decorPalette, segEndZ - segStartZ, -2f, index);

            nextEdgeZ = segEndZ;
        }

        void AddPlatform(List<(string, float, float, float, BlockColor, bool)> list, ref float cursorZ,
            float gap, float length, float targetY, BlockColor color, bool hasHurdle, string name)
        {
            // Speed rises faster than the gaps, so later sections come at you quicker
            // without opening pits the current jump can no longer clear.
            float pace = PaceAlongCurve(cursorZ - startZ);
            float gapScale = Mathf.Lerp(1f, 1.42f, pace);
            float lengthScale = Mathf.Lerp(1f, 0.78f, pace);
            gap *= gapScale;
            length *= lengthScale;
            float clampedY = Mathf.Clamp(targetY, Mathf.Max(0f, currentElevation - 1.8f), Mathf.Min(2.4f, currentElevation + 1.6f));
            float centerZ = cursorZ + gap + length * 0.5f;
            cursorZ = centerZ + length * 0.5f;
            currentElevation = clampedY;
            list.Add((name, centerZ, clampedY, length, color, hasHurdle));
        }

        BlockColor NextAlternatingColor()
        {
            lastColor = lastColor == BlockColor.Red ? BlockColor.Blue : BlockColor.Red;
            return lastColor;
        }

        void CreateBlock(Transform parent, string name, Vector3 localPosition, Vector3 scale, BlockColor color)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = localPosition;
            block.transform.localScale = scale;
            if (platformMaterial) block.GetComponent<Renderer>().sharedMaterial = platformMaterial;
            var logic = block.AddComponent<LevelBlock>();
            logic.SetColor(color);
            if (decorPalette.IsValid) CourseDecorBuilder.DecorateRunwayBlock(block.transform, decorPalette, color);
        }

        void CreateHurdle(Transform parent, string name, Vector3 localPosition)
        {
            var hurdle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hurdle.name = name;
            hurdle.transform.SetParent(parent, false);
            hurdle.transform.localPosition = localPosition;
            hurdle.transform.localScale = new Vector3(laneWidth * 0.92f, 1.1f, 0.85f);
            var mr = hurdle.GetComponent<Renderer>();
            if (hurdleMaterial) mr.sharedMaterial = hurdleMaterial;
            else if (platformMaterial) mr.sharedMaterial = platformMaterial;
            var logic = hurdle.AddComponent<LevelBlock>();
            logic.SetColor(BlockColor.Black);
        }
    }
}
