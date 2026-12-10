using System;
using UnityEngine;

namespace SixSquare
{
    /// <summary>
    /// Side-view underwater cyber-monolith decoration builder matching RunnerPanel UI and track-hero.png.
    /// Gameplay camera sits on the +X side looking toward -X, so all environmental props are layered exclusively
    /// on the -X background side for rich parallax depth with zero foreground camera obstruction.
    /// </summary>
    public static class CourseDecorBuilder
    {
        [Serializable]
        public struct Palette
        {
            public Material monolith;
            public Material ruinStone;
            public Material glowMint;
            public Material glowBlue;
            public Material glowCoral;
            public Material lightShaft;
            public Material portalVeil;

            public bool IsValid => monolith && ruinStone && glowMint && glowBlue && glowCoral;
        }

        public static Palette LoadFromResources()
        {
            return new Palette
            {
                monolith = Resources.Load<Material>("Materials/SceneDecor/DecorMonolith"),
                ruinStone = Resources.Load<Material>("Materials/SceneDecor/DecorRuinStone"),
                glowMint = Resources.Load<Material>("Materials/SceneDecor/DecorGlowMint"),
                glowBlue = Resources.Load<Material>("Materials/SceneDecor/DecorGlowBlue"),
                glowCoral = Resources.Load<Material>("Materials/SceneDecor/DecorGlowCoral"),
                lightShaft = Resources.Load<Material>("Materials/SceneDecor/DecorLightShaft"),
                portalVeil = Resources.Load<Material>("Materials/SceneDecor/DecorPortalVeil")
            };
        }

        /// <summary>
        /// Populates a course span [startZ, endZ] in local coordinates exclusively on the -X background side
        /// with multi-depth monoliths, reefs, trackside beacons, bridges, and slanted underwater light shafts.
        /// </summary>
        public static void PopulateSpan(Transform parent, Palette palette, float startZ, float endZ, float waterlineY, int seed, bool coralHeavy = false)
        {
            if (!parent || !palette.IsValid) return;

            int step = 0;
            for (float z = startZ; z <= endZ; z += 11f)
            {
                int h = seed * 31 + step * 17;

                // Layer 1 (Near background, x = -4.3): sleek low trackside neon beacon facing +X camera.
                CreateGuidePylon(parent, palette, waterlineY + 1.0f, z,
                    coralHeavy && step % 2 == 1 ? palette.glowCoral : (step % 2 == 0 ? palette.glowMint : palette.glowBlue),
                    "GuidePylon_" + step);

                // Layer 2 (Near-mid reef, x = -7.5 .. -11.5): stepped stone ruins with glowing coral crystal clusters.
                if (step % 2 == 0 || Hash01(h + 1) > 0.35f)
                {
                    float reefX = -(7.6f + Hash01(h + 2) * 3.8f);
                    CreateRuinCluster(parent, palette, new Vector3(reefX, waterlineY, z + (Hash01(h + 3) - 0.5f) * 3.2f),
                        h + 4, coralHeavy, "ReefRuin_" + step);
                }

                // Layer 3 (Mid monolith row, x = -13 .. -22): primary glowing monolith towers facing +X camera.
                float midX = -(13.5f + Hash01(h + 5) * 8.5f);
                float midH = 11f + Hash01(h + 6) * 14f;
                float midW = 2.6f + Hash01(h + 7) * 2.0f;
                Material midAccent = PickAccent(palette, h + 8, coralHeavy);
                CreateMonolith(parent, palette, new Vector3(midX, waterlineY, z + (Hash01(h + 9) - 0.5f) * 3.5f),
                    midW, midH, midAccent, "MidMonolith_" + step);

                // Layer 4 (Far silhouette skyline, x = -28 .. -44): giant deep-sea sanctuary towers for side-scroll parallax.
                if (step % 2 == 0)
                {
                    float farX = -(28f + Hash01(h + 10) * 15f);
                    float farH = 22f + Hash01(h + 11) * 18f;
                    float farW = 4.4f + Hash01(h + 12) * 2.8f;
                    CreateMonolith(parent, palette, new Vector3(farX, waterlineY - 0.8f, z + 4f),
                        farW, farH, PickAccent(palette, h + 13, coralHeavy), "FarMonolith_" + step);

                    // Occasional high connecting aqueduct/ruin beam between distant towers.
                    if (step % 4 == 0)
                    {
                        float beamY = waterlineY + 11f + Hash01(h + 14) * 7f;
                        MakePart(parent, "FarBridge_" + step,
                            new Vector3(farX + 1.2f, beamY, z + 10f),
                            new Vector3(1.8f, 1.3f, 16f),
                            palette.ruinStone);
                        MakePart(parent, "FarBridgeGlow_" + step,
                            new Vector3(farX + 2.15f, beamY, z + 10f),
                            new Vector3(0.14f, 0.22f, 14.5f),
                            PickAccent(palette, h + 15, coralHeavy));
                    }
                }

                // Slanted volumetric underwater light shafts descending behind the track, oriented toward +X camera.
                if (palette.lightShaft && step % 2 == 0)
                {
                    float shaftX = -(10.5f + Hash01(h + 16) * 12f);
                    CreateLightShaft(parent, palette.lightShaft,
                        new Vector3(shaftX, waterlineY + 16f, z + 3f),
                        new Vector3(6.5f + Hash01(h + 17) * 4.5f, 30f, 1f),
                        Quaternion.Euler(14f, -84f, 6f),
                        "LightShaft_" + step);
                }

                step++;
            }
        }

        /// <summary>Populates a single endless-mode segment around local z=0 exclusively on the -X background side.</summary>
        public static void PopulateEndlessSegment(Transform parent, Palette palette, float segmentLength, float waterlineY, int segmentIndex)
        {
            if (!parent || !palette.IsValid) return;

            var decor = new GameObject("SegmentDecor").transform;
            decor.SetParent(parent, false);

            bool coralTheme = segmentIndex % 3 == 2;
            float half = segmentLength * 0.5f;
            PopulateSpan(decor, palette, -half + 3f, half - 3f, waterlineY, segmentIndex * 13 + 7, coralTheme);

            // Milestone glowing portal monument on the -X background every 3rd segment.
            if (segmentIndex > 0 && segmentIndex % 3 == 0)
            {
                Material frameGlow = segmentIndex % 6 == 0 ? palette.glowMint : palette.glowBlue;
                CreatePortalArch(decor, palette, new Vector3(0f, waterlineY, 0f), frameGlow, palette.glowCoral,
                    withVeil: false, name: "MilestonePortal_" + segmentIndex);
            }
        }

        /// <summary>Creates a dark basalt monolith tower with vertical neon strips facing +X (camera side) and -Z.</summary>
        public static Transform CreateMonolith(Transform parent, Palette palette, Vector3 basePos, float width, float height,
            Material accentMat, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = basePos;

            float depth = width * 0.94f;
            MakePart(root, "SubBase", new Vector3(0f, -1.2f, 0f), new Vector3(width * 1.72f, 3.2f, depth * 1.72f), palette.monolith);
            MakePart(root, "Plinth", new Vector3(0f, 0.75f, 0f), new Vector3(width * 1.48f, 2.6f, depth * 1.48f), palette.ruinStone);
            MakePart(root, "Shaft", new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, depth), palette.monolith);
            MakePart(root, "Crown", new Vector3(0f, height + 0.55f, 0f), new Vector3(width * 1.18f, 1.1f, depth * 1.18f), palette.ruinStone);

            // Primary vertical glowing neon strip on the +X face (facing the side gameplay camera).
            float stripHeight = height * 0.62f;
            float stripY = height * 0.52f;
            MakePart(root, "GlowStrip_CameraFace",
                new Vector3(width * 0.5f + 0.06f, stripY, 0f),
                new Vector3(0.12f, stripHeight, Mathf.Max(0.22f, depth * 0.14f)),
                accentMat);

            // Secondary subtle vertical strip on the -Z face for angled depth.
            MakePart(root, "GlowStrip_ApproachFace",
                new Vector3(0f, stripY, -(depth * 0.5f + 0.05f)),
                new Vector3(Mathf.Max(0.16f, width * 0.12f), stripHeight * 0.8f, 0.11f),
                accentMat);

            return root;
        }

        /// <summary>Creates a stepped dark stone ruin cluster topped with glowing coral/crystal shards facing +X camera.</summary>
        public static Transform CreateRuinCluster(Transform parent, Palette palette, Vector3 basePos, int seed, bool coralHeavy, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = basePos;

            MakePart(root, "SubTier", new Vector3(0f, -0.9f, 0f), new Vector3(5.0f, 2.4f, 5.4f), palette.monolith);
            MakePart(root, "Tier1", new Vector3(0f, 0.55f, 0f), new Vector3(4.2f, 1.5f, 4.6f), palette.ruinStone);
            MakePart(root, "Tier2", new Vector3(-0.2f, 1.45f, 0.1f), new Vector3(2.8f, 1.0f, 3.1f), palette.monolith);
            // Horizontal glowing accent rim on the +X (camera-facing) side of the ruin ledge.
            MakePart(root, "GlowRim", new Vector3(2.14f, 0.95f, 0f), new Vector3(0.1f, 0.14f, 2.6f),
                coralHeavy ? palette.glowCoral : palette.glowMint);

            MakePart(root, "CrystalCore", new Vector3(-0.1f, 2.15f, 0f), new Vector3(1.1f, 0.8f, 1.1f), palette.ruinStone);
            for (int i = 0; i < 5; i++)
            {
                float angle = (i * 72f) + Hash01(seed + i) * 28f;
                float tilt = 12f + Hash01(seed + i + 10) * 22f;
                float h = 0.75f + Hash01(seed + i + 20) * 1.2f;
                float thickness = 0.18f + Hash01(seed + i + 25) * 0.14f;
                float r = 0.45f + Hash01(seed + i + 30) * 0.65f;
                float rad = angle * Mathf.Deg2Rad;
                var shard = MakePart(root, "CoralShard_" + i,
                    new Vector3(Mathf.Cos(rad) * r, 1.95f + h * 0.32f, Mathf.Sin(rad) * r),
                    new Vector3(thickness, h, thickness),
                    (i % 2 == 0 || coralHeavy) ? palette.glowCoral : palette.glowMint);
                shard.localRotation = Quaternion.Euler(tilt, angle, 0f);
            }

            return root;
        }

        /// <summary>Creates a low trackside neon beacon strictly on the -X background edge of the runway.</summary>
        public static void CreateGuidePylon(Transform parent, Palette palette, float baseY, float z, Material glowMat, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(-4.35f, baseY, z);

            MakePart(root, "Post", new Vector3(0f, -0.55f, 0f), new Vector3(0.45f, 2.0f, 0.55f), palette.monolith);
            MakePart(root, "Beacon", new Vector3(0.25f, 0.18f, 0f), new Vector3(0.08f, 0.62f, 0.22f), glowMat);
        }

        /// <summary>
        /// Creates the signature glowing octagonal underwater portal monument from track-hero.png on the -X background side,
        /// oriented to face +X toward the side gameplay camera so it frames the finish/milestone dramatically with zero camera obstruction.
        /// </summary>
        public static Transform CreatePortalArch(Transform parent, Palette palette, Vector3 basePos,
            Material innerGlow, Material outerAccent, bool withVeil, string name = "FinishPortalArch")
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            // Position entirely on the -X background side behind the finish/milestone Z, rotated to face +X camera.
            root.localPosition = new Vector3(-11.5f, basePos.y, basePos.z);
            root.localRotation = Quaternion.Euler(0f, -90f, 0f);

            float halfSpan = 5.6f;
            float towerHeight = 16.5f;

            for (int s = -1; s <= 1; s += 2)
            {
                string tag = s < 0 ? "L" : "R";
                float x = s * halfSpan;
                MakePart(root, "TowerSubBase_" + tag, new Vector3(x, -1.0f, 0f), new Vector3(4.0f, 3.0f, 4.4f), palette.monolith);
                MakePart(root, "TowerBase_" + tag, new Vector3(x, 1.4f, 0f), new Vector3(3.4f, 3.4f, 3.8f), palette.ruinStone);
                MakePart(root, "TowerMain_" + tag, new Vector3(x, towerHeight * 0.5f, 0f), new Vector3(2.8f, towerHeight, 3.2f), palette.monolith);
                MakePart(root, "TowerSpire_" + tag, new Vector3(x + s * 0.7f, towerHeight + 1.5f, 0f), new Vector3(1.2f, 3.4f, 1.8f), palette.ruinStone);

                // Inner glowing vertical neon beam.
                MakePart(root, "InnerGlow_Vert_" + tag, new Vector3(x - s * 1.45f, 6.4f, -0.35f), new Vector3(0.28f, 11.8f, 0.45f), innerGlow);
                // Outer vertical warm accent strip facing the camera (-Z in rotated local space = +X world).
                MakePart(root, "OuterAccent_" + tag, new Vector3(x + s * 0.15f, 7.8f, -1.66f), new Vector3(0.20f, 10.8f, 0.12f), outerAccent);

                // Chamfered 45-degree upper inner bevel (octagonal gate silhouette).
                var bevel = MakePart(root, "Chamfer_" + tag, new Vector3(s * (halfSpan - 2.0f), 13.05f, 0f), new Vector3(2.6f, 0.9f, 2.4f), palette.monolith);
                bevel.localRotation = Quaternion.Euler(0f, 0f, s * 45f);
                var bevelGlow = MakePart(root, "ChamferGlow_" + tag, new Vector3(s * (halfSpan - 2.2f), 12.75f, -0.35f), new Vector3(2.55f, 0.28f, 0.45f), innerGlow);
                bevelGlow.localRotation = Quaternion.Euler(0f, 0f, s * 45f);
            }

            // Heavy top lintel & glowing inner crown beam.
            MakePart(root, "LintelMain", new Vector3(0f, 14.8f, 0f), new Vector3(halfSpan * 2f + 3.4f, 2.5f, 3.4f), palette.monolith);
            MakePart(root, "LintelCrown", new Vector3(0f, 16.4f, 0f), new Vector3(halfSpan * 1.55f, 1.0f, 2.5f), palette.ruinStone);
            MakePart(root, "InnerGlow_Top", new Vector3(0f, 13.52f, -0.35f), new Vector3(5.6f, 0.28f, 0.45f), innerGlow);

            // Translucent glowing cyan energy veil inside the portal.
            if (withVeil && palette.portalVeil)
            {
                CreateLightShaft(root, palette.portalVeil,
                    new Vector3(0f, 6.8f, 0f),
                    new Vector3(9.2f, 13.2f, 1f),
                    Quaternion.identity,
                    "PortalVeil");
            }

            return root;
        }

        /// <summary>Creates a soft additive volumetric underwater light shaft quad.</summary>
        public static Transform CreateLightShaft(Transform parent, Material shaftMaterial, Vector3 localPos, Vector3 scale, Quaternion localRot, string name)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            StripCollider(quad);
            var tr = quad.transform;
            tr.SetParent(parent, false);
            tr.localPosition = localPos;
            tr.localRotation = localRot;
            tr.localScale = scale;
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = shaftMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return tr;
        }

        /// <summary>Attaches a sleek glowing edge strip on the camera-facing (+X) side and dark architectural chassis under each runway block.</summary>
        public static void DecorateRunwayBlock(Transform blockTransform, Palette palette, BlockColor color)
        {
            if (!blockTransform || !palette.IsValid) return;

            var existing = blockTransform.Find("NeonTrim");
            if (existing)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(existing.gameObject);
                else UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }

            if (color == BlockColor.Black) return;

            var trimRoot = new GameObject("NeonTrim").transform;
            trimRoot.SetParent(blockTransform, false);
            trimRoot.localPosition = Vector3.zero;
            trimRoot.localRotation = Quaternion.identity;
            trimRoot.localScale = Vector3.one;

            Material glow = color == BlockColor.Red ? palette.glowCoral
                : color == BlockColor.Blue ? palette.glowBlue
                : palette.glowMint;

            // Glowing edge trim on the +X (camera-facing) side and subtle back trim on -X.
            MakePart(trimRoot, "Rail_Front", new Vector3(0.508f, -0.16f, 0f), new Vector3(0.024f, 0.22f, 1.002f), glow);
            MakePart(trimRoot, "Rail_Back", new Vector3(-0.508f, -0.16f, 0f), new Vector3(0.024f, 0.22f, 1.002f), glow);
            MakePart(trimRoot, "UnderChassis", new Vector3(0f, -0.56f, 0f), new Vector3(1.03f, 0.22f, 1.005f), palette.monolith);
        }

        static Transform MakePart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            StripCollider(go);
            var tr = go.transform;
            tr.SetParent(parent, false);
            tr.localPosition = localPos;
            tr.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            if (material) mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return tr;
        }

        static void StripCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (!col) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(col);
            else UnityEngine.Object.DestroyImmediate(col);
        }

        static Material PickAccent(Palette palette, int hash, bool coralHeavy)
        {
            int mod = Mathf.Abs(hash) % 5;
            if (coralHeavy)
            {
                if (mod <= 2) return palette.glowCoral;
                return mod == 3 ? palette.glowBlue : palette.glowMint;
            }
            if (mod <= 1) return palette.glowMint;
            if (mod <= 3) return palette.glowBlue;
            return palette.glowCoral;
        }

        static float Hash01(int n)
        {
            uint x = (uint)(n * 747796405 + 2891336453);
            x = ((x >> ((int)((x >> 28) + 4))) ^ x) * 277803737u;
            x = (x >> 22) ^ x;
            return (x & 0x00FFFFFFu) / 16777215f;
        }
    }
}
