using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PawsAndPanic.EditorTools
{
    /// <summary>
    /// Deterministic Unity 6 Editor builder for PAWS & PANIC.
    /// Configures sprite import settings, builds reusable prefabs, constructs MainMenu + 3 Dungeon Levels,
    /// wires Build Settings, validates scene integrity, and builds the Windows Standalone executable.
    /// </summary>
    public static class PawsAndPanicSceneBuilder
    {
        private const string PrefabsRoot = "Assets/Prefabs";
        private const string ScenesRoot = "Assets/Scenes";

        private static Font _uiFont;
        private static PhysicsMaterial2D _noFrictionMat;

        [MenuItem("Paws & Panic/1. Rebuild All Assets, Prefabs & Scenes")]
        public static void BuildAll()
        {
            Debug.Log("[PawsAndPanic] Starting full project assembly...");
            ConfigureAllSprites();
            EnsureSharedAssets();

            var prefabs = BuildAllPrefabs();
            BuildMainMenuScene();
            BuildIntroCutsceneScene(prefabs);
            BuildArea1ForgottenEntranceScene(prefabs);
            BuildArea2SunkenAqueductScene(prefabs);
            BuildArea3CrystalCatacombsScene(prefabs);
            BuildArea4IronPrisonScene(prefabs);
            BuildArea5CerberusSanctumScene(prefabs);
            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene($"{ScenesRoot}/{GameManager.SceneMainMenu}.unity", OpenSceneMode.Single);
            Debug.Log("[PawsAndPanic] All prefabs and 7 scenes (Menu + Intro + 5 Dungeon Areas) built cleanly!");
        }

        [MenuItem("Paws & Panic/2. Build Windows Player (.exe)")]
        public static void BuildWindowsPlayer()
        {
            BuildAll();

            string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds"));
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "PawsAndPanic.exe");

            var options = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    $"{ScenesRoot}/{GameManager.SceneMainMenu}.unity",
                    $"{ScenesRoot}/{GameManager.SceneIntroCutscene}.unity",
                    $"{ScenesRoot}/{GameManager.SceneArea1}.unity",
                    $"{ScenesRoot}/{GameManager.SceneArea2}.unity",
                    $"{ScenesRoot}/{GameManager.SceneArea3}.unity",
                    $"{ScenesRoot}/{GameManager.SceneArea4}.unity",
                    $"{ScenesRoot}/{GameManager.SceneArea5}.unity"
                },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new Exception($"[PawsAndPanic] Windows build failed: {report.summary.result} (Errors: {report.summary.totalErrors})");
            }

            Debug.Log($"[PawsAndPanic] Windows build succeeded: {exePath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
        }

        private static void ConfigureAllSprites()
        {
            ConfigureSprite("Assets/Sprites/Player/Max_Idle.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_StandIdle.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_WalkBipedal1.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_WalkBipedal2.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_Run1.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_Run2.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_Jump.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_Fall.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_Attack.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_Hurt.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_Death.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_Portrait.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_Dash.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Player/Max_Roll.png", 128f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/Player/Max_Sleep.png", 128f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/Player/Cutscene/MaxReal_Idle.png", 128f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/Player/Cutscene/MaxReal_Run1.png", 128f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/Player/Cutscene/MaxReal_Run2.png", 128f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/Player/Cutscene/MaxReal_Jump.png", 128f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/Player/Cutscene/MaxReal_Hurt.png", 128f, FilterMode.Bilinear, false);

            ConfigureSprite("Assets/Sprites/Enemies/Enemy_Slime.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Enemies/Enemy_RatSmall.png", 110f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Enemies/Enemy_Rat.png", 120f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Enemies/Enemy_Chicken.png", 120f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/Enemies/Enemy_Dog.png", 110f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/Enemies/Enemy_Cerberus.png", 76f, FilterMode.Point, false);

            ConfigureSprite("Assets/Sprites/Environment/Dungeon_Background.png", 80f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/Environment/CozyHouse_Background.png", 80f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/Environment/VFX_MagicPortal.png", 100f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/Environment/VFX_PortalCrack.png", 96f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/Environment/Tile_MossStone.png", 128f, FilterMode.Point, true);
            ConfigureSprite("Assets/Sprites/Environment/Tile_DungeonStone.png", 128f, FilterMode.Point, true);
            ConfigureSprite("Assets/Sprites/Environment/Tile_SanctumStone.png", 128f, FilterMode.Point, true);
            ConfigureSprite("Assets/Sprites/Environment/Platform_Wood.png", 128f, FilterMode.Point, true);
            ConfigureSprite("Assets/Sprites/Environment/Platform_Crumble.png", 128f, FilterMode.Point, true);
            ConfigureSprite("Assets/Sprites/Environment/Hazard_Spikes.png", 128f, FilterMode.Point, true);
            ConfigureSprite("Assets/Sprites/Environment/Prop_SpringMushroom.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Prop_LanternOff.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Prop_LanternLit.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Prop_Torch.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Prop_HangingLantern.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Prop_IronBars.png", 96f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Prop_IronGate.png", 96f, FilterMode.Point, true);
            ConfigureSprite("Assets/Sprites/Environment/Prop_HangingChain.png", 96f, FilterMode.Point, true);
            ConfigureSprite("Assets/Sprites/Environment/Env_UndergroundWater.png", 96f, FilterMode.Point, true);
            ConfigureSprite("Assets/Sprites/Environment/Prop_CrystalCyan.png", 96f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Prop_CrystalAmber.png", 96f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Prop_CrystalViolet.png", 96f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Prop_DungeonDoor.png", 88f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Prop_StonePillar.png", 80f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Prop_RuneObelisk.png", 96f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/Environment/Tile_SecretWall.png", 128f, FilterMode.Point, true);
            ConfigureSprite("Assets/Sprites/Environment/Prop_Portal.png", 80f, FilterMode.Point, false);

            // Crystal Caverns 2D Environment Suite
            ConfigureSprite("Assets/Sprites/CrystalCaverns/CrystalCavern_BG_Far.png", 80f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/CrystalCavern_BG_Mid.png", 80f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Tile_CrystalCavernTop.png", 128f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Tile_CrystalCavernRock.png", 128f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Tile_CrystalBridge.png", 128f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_GiantCrystalCyan.png", 104f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_GiantCrystalMagenta.png", 104f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_GiantCrystalGold.png", 104f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_Stalactite.png", 104f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_TreasureChest.png", 112f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_TreasureChestOpen.png", 112f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_GlowFoliage.png", 112f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_MineSupportBeam.png", 96f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_CrystalArchEntrance.png", 84f, FilterMode.Bilinear, false);

            // Hollow Knight Crystal Peak & Azure Sanctuary Suite
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Hollow_CrystalPeak_BG.png", 80f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Tile_HollowRock.png", 128f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Tile_HollowBlackRock.png", 128f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Tile_OrnatePlatform.png", 128f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_FloatingIsland.png", 112f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/FG_SilhouetteCanopy.png", 96f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_MineScaffold.png", 96f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/VFX_AzureButterfly.png", 96f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/Prop_SanctuaryShrine.png", 96f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/VFX_ShrineBeam.png", 96f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/CrystalCaverns/VFX_CrystalLaser.png", 96f, FilterMode.Bilinear, true);
            ConfigureSprite("Assets/Sprites/Environment/VFX_Fireball.png", 100f, FilterMode.Point, false);

            ConfigureSprite("Assets/Sprites/UI/Item_FishTreat.png", 128f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/UI/UI_HeartFull.png", 64f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/UI/UI_HeartEmpty.png", 64f, FilterMode.Point, false);
            ConfigureSprite("Assets/Sprites/UI/VFX_PawSlash.png", 96f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/UI/VFX_GlowCircle.png", 64f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/UI/Gear_CatCollar.png", 128f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/UI/Gear_ClawCharm.png", 128f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/UI/Gear_SwiftScarf.png", 128f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/UI/Item_CatnipElixir.png", 128f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/UI/VFX_Zzz.png", 96f, FilterMode.Bilinear, false);
            ConfigureSprite("Assets/Sprites/UI/VFX_AlertExclaim.png", 96f, FilterMode.Bilinear, false);

            AssetDatabase.Refresh();
        }

        private static void ConfigureSprite(string path, float ppu, FilterMode filter, bool tiled)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[PawsAndPanic] Texture not found at {path}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = filter;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }

        private static void EnsureSharedAssets()
        {
            Directory.CreateDirectory(PrefabsRoot);
            Directory.CreateDirectory(ScenesRoot);
            Directory.CreateDirectory("Assets/Materials");

            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null) _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 24);

            string matPath = "Assets/Materials/NoFriction2D.physicsMaterial2D";
            _noFrictionMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(matPath);
            if (_noFrictionMat == null)
            {
                _noFrictionMat = new PhysicsMaterial2D("NoFriction2D") { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(_noFrictionMat, matPath);
            }
        }

        private static Sprite LoadSprite(string path)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null) Debug.LogError($"[PawsAndPanic] Missing sprite at {path}");
            return sp;
        }

        private class PrefabSet
        {
            public GameObject PlayerMax;
            public GameObject Slime;
            public GameObject RatSmall;
            public GameObject RatGiant;
            public GameObject Chicken;
            public GameObject Dog;
            public GameObject Cerberus;
            public GameObject Fireball;
            public GameObject FishTreat;
            public GameObject HeartPotion;
            public GameObject GearCatCollar;
            public GameObject GearClawCharm;
            public GameObject GearSwiftScarf;
            public GameObject ItemCatnipElixir;
            public GameObject SpringMushroom;
            public GameObject Checkpoint;
            public GameObject Torch;
            public GameObject HangingLantern;
            public GameObject CrystalCyan;
            public GameObject CrystalAmber;
            public GameObject CrystalViolet;
            public GameObject IronBars;
            public GameObject DungeonDoor;
            public GameObject StonePillar;
            public GameObject RuneObelisk;
            public GameObject GiantCrystalCyan;
            public GameObject GiantCrystalMagenta;
            public GameObject GiantCrystalGold;
            public GameObject Stalactite;
            public GameObject TreasureChest;
            public GameObject GlowFoliage;
            public GameObject MineSupportBeam;
            public GameObject CrystalArchEntrance;
            public GameObject SanctuaryShrine;
            public GameObject FloatingIsland;
            public GameObject Portal;
        }

        private static PrefabSet BuildAllPrefabs()
        {
            var set = new PrefabSet();

            // 1. Player: MAX
            set.PlayerMax = CreateAndSavePrefab("Player_Max", root =>
            {
                root.tag = "Player";
                var rb = root.AddComponent<Rigidbody2D>();
                rb.gravityScale = 3.2f;
                rb.freezeRotation = true;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;

                var col = root.AddComponent<CapsuleCollider2D>();
                col.size = new Vector2(0.85f, 0.96f);
                col.offset = new Vector2(0f, -0.15f);
                col.sharedMaterial = _noFrictionMat;

                root.AddComponent<PlayerInputHandler>();

                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Player/Max_StandIdle.png");
                sr.sortingOrder = 12;

                var anim = root.AddComponent<SpriteAnimator2D>();
                anim.spriteRenderer = sr;
                anim.idleSprite = LoadSprite("Assets/Sprites/Player/Max_StandIdle.png");
                anim.walkSprites = new[]
                {
                    LoadSprite("Assets/Sprites/Player/Max_WalkBipedal1.png"),
                    LoadSprite("Assets/Sprites/Player/Max_WalkBipedal2.png")
                };
                anim.runSprites = new[]
                {
                    LoadSprite("Assets/Sprites/Player/Max_Run1.png"),
                    LoadSprite("Assets/Sprites/Player/Max_Run2.png")
                };
                anim.jumpSprite = LoadSprite("Assets/Sprites/Player/Max_Jump.png");
                anim.fallSprite = LoadSprite("Assets/Sprites/Player/Max_Fall.png");
                anim.attackSprite = LoadSprite("Assets/Sprites/Player/Max_Attack.png");
                anim.hurtSprite = LoadSprite("Assets/Sprites/Player/Max_Hurt.png");
                anim.deathSprite = LoadSprite("Assets/Sprites/Player/Max_Death.png");
                anim.dashSprite = LoadSprite("Assets/Sprites/Player/Max_Dash.png");
                anim.rollSprite = LoadSprite("Assets/Sprites/Player/Max_Roll.png");
                anim.walkFps = 7.5f;
                anim.runFps = 10.5f;

                var gc = new GameObject("GroundCheck");
                gc.transform.SetParent(root.transform, false);
                gc.transform.localPosition = new Vector3(0f, -0.64f, 0f);

                var slashObj = new GameObject("PawSlashHitbox");
                slashObj.transform.SetParent(root.transform, false);
                slashObj.transform.localPosition = new Vector3(0.95f, -0.05f, 0f);
                var slashCol = slashObj.AddComponent<BoxCollider2D>();
                slashCol.isTrigger = true;
                slashCol.size = new Vector2(1.25f, 1.15f);
                var slashSr = slashObj.AddComponent<SpriteRenderer>();
                slashSr.sprite = LoadSprite("Assets/Sprites/UI/VFX_PawSlash.png");
                slashSr.sortingOrder = 15;
                var slashComp = slashObj.AddComponent<PawSlashHitbox>();
                slashComp.slashRenderer = slashSr;
                slashObj.SetActive(false);

                var ctrl = root.AddComponent<MaxPlayerController>();
                ctrl.groundCheck = gc.transform;
                ctrl.visualRenderer = sr;
                ctrl.spriteAnimator = anim;
                ctrl.pawSlashHitbox = slashComp;

                // Subtle personal light around Max so dark dungeon corridors remain readable & atmospheric!
                var playerLightGo = new GameObject("PlayerLight2D");
                playerLightGo.transform.SetParent(root.transform, false);
                var pLight = playerLightGo.AddComponent<Light2D>();
                pLight.lightType = Light2D.LightType.Point;
                pLight.color = new Color(1f, 0.94f, 0.80f, 1f);
                pLight.intensity = 0.72f;
                pLight.pointLightOuterRadius = 5.4f;
                pLight.pointLightInnerRadius = 1.4f;
            });

            // 2. Fireball Projectile
            set.Fireball = CreateAndSavePrefab("VFX_CerberusFireball", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Environment/VFX_Fireball.png");
                sr.sortingOrder = 18;
                var rb = root.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
                var col = root.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.34f;
                root.AddComponent<BossProjectile>();
            });

            // 3. Pink Slime
            set.Slime = CreateAndSavePrefab("Enemy_Slime", root =>
            {
                var rb = root.AddComponent<Rigidbody2D>();
                rb.gravityScale = 2.6f;
                rb.freezeRotation = true;
                var col = root.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.85f, 0.65f);
                col.sharedMaterial = _noFrictionMat;
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Enemies/Enemy_Slime.png");
                sr.sortingOrder = 10;
                root.transform.localScale = Vector3.one * 0.88f;
                var e = root.AddComponent<SlimeEnemy>();
                e.spriteRenderer = sr;
            });

            // 4. Small Rat
            set.RatSmall = CreateAndSavePrefab("Enemy_RatSmall", root =>
            {
                var rb = root.AddComponent<Rigidbody2D>();
                rb.gravityScale = 3.0f;
                rb.freezeRotation = true;
                var col = root.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.9f, 0.85f);
                col.sharedMaterial = _noFrictionMat;
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Enemies/Enemy_RatSmall.png");
                sr.sortingOrder = 10;
                var e = root.AddComponent<RatEnemy>();
                e.spriteRenderer = sr;
                e.maxHp = 2;
                e.scoreValue = 100;
                e.patrolSpeed = 3.6f;
                e.chaseSpeed = 5.6f;
            });

            // 5. Giant Rat
            set.RatGiant = CreateAndSavePrefab("Enemy_RatGiant", root =>
            {
                var rb = root.AddComponent<Rigidbody2D>();
                rb.gravityScale = 3.0f;
                rb.freezeRotation = true;
                var col = root.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.2f, 1.35f);
                col.sharedMaterial = _noFrictionMat;
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Enemies/Enemy_Rat.png");
                sr.sortingOrder = 10;
                var e = root.AddComponent<RatEnemy>();
                e.spriteRenderer = sr;
                e.maxHp = 4;
                e.scoreValue = 175;
                e.catnipDropChance = 0.35f;
                e.patrolSpeed = 3.0f;
                e.chaseSpeed = 5.2f;
            });

            // 6. Angry Rooster / Chicken
            set.Chicken = CreateAndSavePrefab("Enemy_Chicken", root =>
            {
                var rb = root.AddComponent<Rigidbody2D>();
                rb.gravityScale = 2.8f;
                rb.freezeRotation = true;
                var col = root.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.1f, 1.35f);
                col.sharedMaterial = _noFrictionMat;
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Enemies/Enemy_Chicken.png");
                sr.sortingOrder = 10;
                var e = root.AddComponent<ChickenEnemy>();
                e.spriteRenderer = sr;
            });

            // 7. Guard Dog
            set.Dog = CreateAndSavePrefab("Enemy_Dog", root =>
            {
                var rb = root.AddComponent<Rigidbody2D>();
                rb.gravityScale = 3.0f;
                rb.freezeRotation = true;
                var col = root.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.35f, 1.35f);
                col.sharedMaterial = _noFrictionMat;
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Enemies/Enemy_Dog.png");
                sr.sortingOrder = 10;
                var e = root.AddComponent<DogEnemy>();
                e.spriteRenderer = sr;
            });

            // 8. Final Boss: CERBERUS
            set.Cerberus = CreateAndSavePrefab("Boss_Cerberus", root =>
            {
                var rb = root.AddComponent<Rigidbody2D>();
                rb.gravityScale = 3.0f;
                rb.freezeRotation = true;
                var col = root.AddComponent<BoxCollider2D>();
                col.size = new Vector2(2.6f, 2.55f);
                col.sharedMaterial = _noFrictionMat;
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Enemies/Enemy_Cerberus.png");
                sr.sortingOrder = 11;
                var boss = root.AddComponent<CerberusBoss>();
                boss.spriteRenderer = sr;
                boss.fireballPrefab = set.Fireball;
                boss.fireballSprite = LoadSprite("Assets/Sprites/Environment/VFX_Fireball.png");
                boss.minionPrefab = set.Slime;
            });

            // 9. Collectibles & World Props
            set.FishTreat = CreateAndSavePrefab("Item_FishTreat", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/UI/Item_FishTreat.png");
                sr.sortingOrder = 9;
                var col = root.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.42f;
                var c = root.AddComponent<CollectibleItem>();
                c.itemType = CollectibleType.FishTreat;
            });

            set.HeartPotion = CreateAndSavePrefab("Item_HeartPotion", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/UI/UI_HeartFull.png");
                sr.sortingOrder = 9;
                root.transform.localScale = Vector3.one * 0.75f;
                var col = root.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.48f;
                var c = root.AddComponent<CollectibleItem>();
                c.itemType = CollectibleType.HeartPotion;
            });

            set.GearCatCollar = BuildGearPrefab("Pickup_CatCollar", "Assets/Sprites/UI/Gear_CatCollar.png", DungeonGearType.CatCollar, new Color(1f, 0.78f, 0.25f, 0.35f));
            set.GearClawCharm = BuildGearPrefab("Pickup_ClawCharm", "Assets/Sprites/UI/Gear_ClawCharm.png", DungeonGearType.ClawCharm, new Color(1f, 0.65f, 0.18f, 0.38f));
            set.GearSwiftScarf = BuildGearPrefab("Pickup_SwiftScarf", "Assets/Sprites/UI/Gear_SwiftScarf.png", DungeonGearType.SwiftScarf, new Color(0.32f, 0.96f, 0.85f, 0.36f));
            set.ItemCatnipElixir = BuildGearPrefab("Pickup_CatnipElixir", "Assets/Sprites/UI/Item_CatnipElixir.png", DungeonGearType.CatnipElixir, new Color(0.55f, 1f, 0.42f, 0.38f));

            set.SpringMushroom = CreateAndSavePrefab("Prop_SpringMushroom", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Environment/Prop_SpringMushroom.png");
                sr.sortingOrder = 8;
                var col = root.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.9f, 0.55f);
                root.AddComponent<SpringMushroom>();

                var lightGo = new GameObject("MushroomGlowLight2D");
                lightGo.transform.SetParent(root.transform, false);
                var pt = lightGo.AddComponent<Light2D>();
                pt.lightType = Light2D.LightType.Point;
                pt.color = new Color(1f, 0.45f, 0.75f, 1f);
                pt.intensity = 0.95f;
                pt.pointLightOuterRadius = 3.8f;
                pt.pointLightInnerRadius = 0.7f;
            });

            set.Checkpoint = CreateAndSavePrefab("Prop_CheckpointLantern", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Environment/Prop_LanternOff.png");
                sr.sortingOrder = 6;
                root.transform.localScale = Vector3.one * 1.45f;
                var col = root.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.9f, 1.4f);
                var cp = root.AddComponent<CheckpointLantern>();
                cp.lanternRenderer = sr;
                cp.unlitSprite = LoadSprite("Assets/Sprites/Environment/Prop_LanternOff.png");
                cp.litSprite = LoadSprite("Assets/Sprites/Environment/Prop_LanternLit.png");

                AddInteractionPrompt(root.transform, "CHECKPOINT LANTERN — SAVES PROGRESS", new Vector2(2.6f, 2.2f));
            });

            set.Torch = CreateAndSavePrefab("Prop_Torch", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Environment/Prop_Torch.png");
                sr.sortingOrder = 2;
                root.transform.localScale = Vector3.one * 1.35f;

                var glow = new GameObject("TorchGlow");
                glow.transform.SetParent(root.transform, false);
                glow.transform.localPosition = new Vector3(0f, 0.18f, 0f);
                var gsr = glow.AddComponent<SpriteRenderer>();
                gsr.sprite = LoadSprite("Assets/Sprites/UI/VFX_GlowCircle.png");
                gsr.color = new Color(1f, 0.65f, 0.25f, 0.26f);
                gsr.sortingOrder = 1;
                glow.transform.localScale = Vector3.one * 3.4f;

                var tf = root.AddComponent<TorchFlicker>();
                tf.glowRenderer = gsr;

                var lightGo = new GameObject("TorchLight2D");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                var pt = lightGo.AddComponent<Light2D>();
                pt.lightType = Light2D.LightType.Point;
                pt.color = new Color(1f, 0.72f, 0.35f, 1f);
                pt.intensity = 0.95f;
                pt.pointLightOuterRadius = 6.0f;
                pt.pointLightInnerRadius = 1.4f;
            });

            set.HangingLantern = CreateAndSavePrefab("Prop_HangingLantern", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Environment/Prop_HangingLantern.png");
                sr.sortingOrder = 5;
                root.transform.localScale = Vector3.one * 1.45f;
                root.AddComponent<ChainSway>();

                var lightGo = new GameObject("LanternLight2D");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, -0.2f, 0f);
                var pt = lightGo.AddComponent<Light2D>();
                pt.lightType = Light2D.LightType.Point;
                pt.color = new Color(1f, 0.80f, 0.42f, 1f);
                pt.intensity = 1.15f;
                pt.pointLightOuterRadius = 6.8f;
                pt.pointLightInnerRadius = 1.5f;
            });

            set.CrystalCyan = BuildCrystalPrefab("Prop_CrystalCyan", "Assets/Sprites/Environment/Prop_CrystalCyan.png", new Color(0.35f, 0.92f, 1f, 1f));
            set.CrystalAmber = BuildCrystalPrefab("Prop_CrystalAmber", "Assets/Sprites/Environment/Prop_CrystalAmber.png", new Color(1f, 0.74f, 0.25f, 1f));
            set.CrystalViolet = BuildCrystalPrefab("Prop_CrystalViolet", "Assets/Sprites/Environment/Prop_CrystalViolet.png", new Color(0.76f, 0.42f, 1f, 1f));

            set.IronBars = CreateAndSavePrefab("Prop_IronBars", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Environment/Prop_IronBars.png");
                sr.sortingOrder = -2;
                root.transform.localScale = Vector3.one * 1.35f;
            });

            set.DungeonDoor = CreateAndSavePrefab("Prop_DungeonDoor", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Environment/Prop_DungeonDoor.png");
                sr.sortingOrder = -1;
                root.transform.localScale = Vector3.one * 1.35f;
            });

            set.StonePillar = CreateAndSavePrefab("Prop_StonePillar", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Environment/Prop_StonePillar.png");
                sr.sortingOrder = -3;
                root.transform.localScale = new Vector3(1.1f, 3.6f, 1f);
            });

            set.RuneObelisk = CreateAndSavePrefab("Prop_RuneObelisk", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Environment/Prop_RuneObelisk.png");
                sr.sortingOrder = 2;
                root.transform.localScale = Vector3.one * 1.25f;
                var lightGo = new GameObject("ObeliskLight2D");
                lightGo.transform.SetParent(root.transform, false);
                var pt = lightGo.AddComponent<Light2D>();
                pt.lightType = Light2D.LightType.Point;
                pt.color = new Color(0.38f, 0.92f, 1f, 1f);
                pt.intensity = 1.0f;
                pt.pointLightOuterRadius = 5.0f;
                pt.pointLightInnerRadius = 0.8f;
            });

            set.GiantCrystalCyan = BuildCrystalPrefab("Prop_GiantCrystalCyan", "Assets/Sprites/CrystalCaverns/Prop_GiantCrystalCyan.png", new Color(0.28f, 0.94f, 1f, 1f), 1.45f, 7.2f);
            set.GiantCrystalMagenta = BuildCrystalPrefab("Prop_GiantCrystalMagenta", "Assets/Sprites/CrystalCaverns/Prop_GiantCrystalMagenta.png", new Color(0.86f, 0.40f, 1f, 1f), 1.45f, 7.2f);
            set.GiantCrystalGold = BuildCrystalPrefab("Prop_GiantCrystalGold", "Assets/Sprites/CrystalCaverns/Prop_GiantCrystalGold.png", new Color(1f, 0.80f, 0.28f, 1f), 1.35f, 6.8f);

            set.Stalactite = CreateAndSavePrefab("Prop_Stalactite", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/CrystalCaverns/Prop_Stalactite.png");
                sr.sortingOrder = 3;
                root.transform.localScale = Vector3.one * 1.15f;
            });

            set.GlowFoliage = CreateAndSavePrefab("Prop_GlowFoliage", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/CrystalCaverns/Prop_GlowFoliage.png");
                sr.sortingOrder = 6;
                root.transform.localScale = Vector3.one * 0.92f;
            });

            set.MineSupportBeam = CreateAndSavePrefab("Prop_MineSupportBeam", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/CrystalCaverns/Prop_MineSupportBeam.png");
                sr.sortingOrder = -2;
                root.transform.localScale = new Vector3(1.1f, 3.2f, 1f);
            });

            set.CrystalArchEntrance = CreateAndSavePrefab("Prop_CrystalArchEntrance", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/CrystalCaverns/Prop_CrystalArchEntrance.png");
                sr.sortingOrder = -1;
                root.transform.localScale = Vector3.one * 1.15f;
                var lightGo = new GameObject("ArchCrystalLight2D");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                var pt = lightGo.AddComponent<Light2D>();
                pt.lightType = Light2D.LightType.Point;
                pt.color = new Color(0.42f, 0.94f, 1f, 1f);
                pt.intensity = 1.25f;
                pt.pointLightOuterRadius = 6.5f;
                pt.pointLightInnerRadius = 1.2f;
            });

            set.TreasureChest = CreateAndSavePrefab("Prop_TreasureChest", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/CrystalCaverns/Prop_TreasureChest.png");
                sr.sortingOrder = 8;
                root.transform.localScale = Vector3.one * 0.95f;
                var col = root.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.25f, 1.0f);
                var chest = root.AddComponent<DungeonChest>();
                chest.chestRenderer = sr;
                chest.closedSprite = LoadSprite("Assets/Sprites/CrystalCaverns/Prop_TreasureChest.png");
                chest.openSprite = LoadSprite("Assets/Sprites/CrystalCaverns/Prop_TreasureChestOpen.png");
                chest.sparkleSprite = LoadSprite("Assets/Sprites/UI/VFX_GlowCircle.png");

                var lightGo = new GameObject("ChestGlow2D");
                lightGo.transform.SetParent(root.transform, false);
                var pt = lightGo.AddComponent<Light2D>();
                pt.lightType = Light2D.LightType.Point;
                pt.color = new Color(1f, 0.86f, 0.36f, 1f);
                pt.intensity = 0.95f;
                pt.pointLightOuterRadius = 4.0f;
                pt.pointLightInnerRadius = 0.8f;

                AddInteractionPrompt(root.transform, "TREASURE CHEST — TOUCH OR SWIPE [J] TO OPEN", new Vector2(3.2f, 2.2f));
            });

            set.SanctuaryShrine = CreateAndSavePrefab("Prop_SanctuaryShrine", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/CrystalCaverns/Prop_SanctuaryShrine.png");
                sr.sortingOrder = 5;
                root.transform.localScale = Vector3.one * 1.25f;

                var beam = new GameObject("CelestialLightBeam");
                beam.transform.SetParent(root.transform, false);
                beam.transform.localPosition = new Vector3(0f, 3.6f, 0f);
                var bsr = beam.AddComponent<SpriteRenderer>();
                bsr.sprite = LoadSprite("Assets/Sprites/CrystalCaverns/VFX_ShrineBeam.png");
                bsr.color = new Color(0.75f, 0.96f, 1f, 0.72f);
                bsr.sortingOrder = 2;
                beam.transform.localScale = new Vector3(1.5f, 1.55f, 1f);

                var lightGo = new GameObject("ShrineLight2D");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                var pt = lightGo.AddComponent<Light2D>();
                pt.lightType = Light2D.LightType.Point;
                pt.color = new Color(0.45f, 0.88f, 1f, 1f);
                pt.intensity = 1.85f;
                pt.pointLightOuterRadius = 9.5f;
                pt.pointLightInnerRadius = 2.0f;
            });

            set.FloatingIsland = CreateAndSavePrefab("Prop_FloatingIsland", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/CrystalCaverns/Prop_FloatingIsland.png");
                sr.sortingOrder = 5;
                root.transform.localScale = Vector3.one * 1.35f;
                var col = root.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.25f, 0.35f);
                col.offset = new Vector2(0f, 0.08f);
                col.sharedMaterial = _noFrictionMat;
            });

            set.Portal = CreateAndSavePrefab("Prop_ExitPortal", root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/Environment/Prop_Portal.png");
                sr.sortingOrder = 7;
                var col = root.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.4f, 2.3f);
                root.AddComponent<LevelExitPortal>();

                var lightGo = new GameObject("PortalLight2D");
                lightGo.transform.SetParent(root.transform, false);
                var pt = lightGo.AddComponent<Light2D>();
                pt.lightType = Light2D.LightType.Point;
                pt.color = new Color(0.55f, 0.92f, 1f, 1f);
                pt.intensity = 1.15f;
                pt.pointLightOuterRadius = 6.5f;
                pt.pointLightInnerRadius = 1.8f;

                AddInteractionPrompt(root.transform, "DUNGEON PORTAL — WALK INSIDE TO TRAVEL", new Vector2(3.6f, 3.0f));
            });

            return set;
        }

        private static GameObject BuildCrystalPrefab(string prefabName, string spritePath, Color lightColor, float lightIntensity = 1.25f, float lightRadius = 5.8f)
        {
            return CreateAndSavePrefab(prefabName, root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite(spritePath);
                sr.sortingOrder = 3;
                root.transform.localScale = Vector3.one * 1.15f;

                var lightGo = new GameObject("CrystalLight2D");
                lightGo.transform.SetParent(root.transform, false);
                var pt = lightGo.AddComponent<Light2D>();
                pt.lightType = Light2D.LightType.Point;
                pt.color = lightColor;
                pt.intensity = lightIntensity;
                pt.pointLightOuterRadius = lightRadius;
                pt.pointLightInnerRadius = 1.0f;
            });
        }

        private static GameObject BuildGearPrefab(string prefabName, string spritePath, DungeonGearType gearType, Color auraColor)
        {
            return CreateAndSavePrefab(prefabName, root =>
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite(spritePath);
                sr.sortingOrder = 10;

                var aura = new GameObject("AuraGlow");
                aura.transform.SetParent(root.transform, false);
                var asr = aura.AddComponent<SpriteRenderer>();
                asr.sprite = LoadSprite("Assets/Sprites/UI/VFX_GlowCircle.png");
                asr.color = auraColor;
                asr.sortingOrder = 9;
                aura.transform.localScale = Vector3.one * 2.2f;

                var lightGo = new GameObject("ItemLight2D");
                lightGo.transform.SetParent(root.transform, false);
                var pt = lightGo.AddComponent<Light2D>();
                pt.lightType = Light2D.LightType.Point;
                pt.color = new Color(auraColor.r, auraColor.g, auraColor.b, 1f);
                pt.intensity = 0.85f;
                pt.pointLightOuterRadius = 3.2f;
                pt.pointLightInnerRadius = 0.6f;

                var col = root.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.55f;

                var pickup = root.AddComponent<DungeonGearPickup>();
                pickup.gearType = gearType;
                pickup.auraRenderer = asr;
            });
        }

        private static GameObject CreateAndSavePrefab(string name, Action<GameObject> configure)
        {
            var temp = new GameObject(name);
            configure(temp);
            string path = $"{PrefabsRoot}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            UnityEngine.Object.DestroyImmediate(temp);
            return prefab;
        }

        // =========================================================================
        // MAIN MENU SCENE
        // =========================================================================
        private static void BuildMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateGlobalLight2D(1.0f, Color.white);

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.15f);
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();

            EnsureEventSystem();

            var canvas = CreateCanvas("MainMenuCanvas");
            var menuCtrl = canvas.gameObject.AddComponent<MainMenuController>();

            // Full-bleed Dungeon Background
            var bg = CreateUIImage("Background", canvas.transform, LoadSprite("Assets/Sprites/Environment/Dungeon_Background.png"), new Color(0.75f, 0.78f, 0.92f, 1f));
            StretchFull(bg.rectTransform);
            bg.preserveAspect = false;

            // Dark vignette scrim for crisp readability
            var scrim = CreateUIImage("Scrim", canvas.transform, null, new Color(0.05f, 0.06f, 0.12f, 0.56f));
            StretchFull(scrim.rectTransform);

            // Title & Subtitle
            var title = CreateUIText("Title", canvas.transform, "PAWS & PANIC", 72, FontStyle.Bold, new Color(1f, 0.85f, 0.30f));
            SetAnchored(title.rectTransform, new Vector2(0.5f, 0.84f), new Vector2(900f, 100f));
            AddOutline(title.gameObject, new Color(0.18f, 0.08f, 0.04f, 1f), 4f);

            var sub = CreateUIText("Subtitle", canvas.transform, "Help Max escape the ancient dungeon & defeat Cerberus!", 26, FontStyle.Bold, new Color(0.92f, 0.95f, 1f));
            SetAnchored(sub.rectTransform, new Vector2(0.5f, 0.74f), new Vector2(920f, 44f));
            AddOutline(sub.gameObject, Color.black, 2f);

            // Hero Max preview on left
            var maxImg = CreateUIImage("MaxHeroPreview", canvas.transform, LoadSprite("Assets/Sprites/Player/Max_Idle.png"), Color.white);
            maxImg.preserveAspect = true;
            SetAnchored(maxImg.rectTransform, new Vector2(0.20f, 0.44f), new Vector2(280f, 240f));
            menuCtrl.floatingMaxPreview = maxImg.transform;

            var maxTag = CreateUIText("MaxLabel", maxImg.transform, "MAX (HERO)", 20, FontStyle.Bold, new Color(1f, 0.9f, 0.55f));
            SetAnchored(maxTag.rectTransform, new Vector2(0.5f, -0.10f), new Vector2(220f, 32f));
            AddOutline(maxTag.gameObject, Color.black, 2f);

            // Cerberus Boss preview on right
            var bossImg = CreateUIImage("CerberusPreview", canvas.transform, LoadSprite("Assets/Sprites/Enemies/Enemy_Cerberus.png"), Color.white);
            bossImg.preserveAspect = true;
            SetAnchored(bossImg.rectTransform, new Vector2(0.81f, 0.46f), new Vector2(290f, 250f));
            bossImg.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            var bossTag = CreateUIText("BossLabel", canvas.transform, "CERBERUS (FINAL BOSS)", 19, FontStyle.Bold, new Color(1f, 0.45f, 0.42f));
            SetAnchored(bossTag.rectTransform, new Vector2(0.81f, 0.25f), new Vector2(280f, 32f));
            AddOutline(bossTag.gameObject, Color.black, 2f);

            // Central Menu Buttons: NEW GAME, CONTINUE, SETTINGS, HOW TO PLAY, EXIT
            var playBtn = CreateUIButton("NewGameButton", canvas.transform, "NEW GAME", new Color(0.95f, 0.52f, 0.16f), 26);
            SetAnchored(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.62f), new Vector2(340f, 56f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(playBtn.onClick, menuCtrl.OnStartAdventureClicked);

            var contBtn = CreateUIButton("ContinueButton", canvas.transform, "CONTINUE", new Color(0.22f, 0.58f, 0.42f), 22);
            SetAnchored(contBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.525f), new Vector2(340f, 48f));
            menuCtrl.continueButton = contBtn;
            menuCtrl.continueButtonLabel = contBtn.GetComponentInChildren<Text>();
            UnityEditor.Events.UnityEventTools.AddPersistentListener(contBtn.onClick, menuCtrl.OnContinueClicked);

            var settingsBtn = CreateUIButton("SettingsBtn", canvas.transform, "SETTINGS", new Color(0.24f, 0.34f, 0.52f), 20);
            SetAnchored(settingsBtn.GetComponent<RectTransform>(), new Vector2(0.415f, 0.435f), new Vector2(162f, 44f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(settingsBtn.onClick, menuCtrl.OnToggleSettingsClicked);

            var ctrlBtn = CreateUIButton("ControlsBtn", canvas.transform, "HOW TO PLAY", new Color(0.24f, 0.28f, 0.42f), 19);
            SetAnchored(ctrlBtn.GetComponent<RectTransform>(), new Vector2(0.585f, 0.435f), new Vector2(162f, 44f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(ctrlBtn.onClick, menuCtrl.OnToggleControlsClicked);

            var muteBtn = CreateUIButton("MuteBtn", canvas.transform, "AUDIO: ON", new Color(0.22f, 0.26f, 0.38f), 18);
            SetAnchored(muteBtn.GetComponent<RectTransform>(), new Vector2(0.415f, 0.355f), new Vector2(162f, 40f));
            menuCtrl.muteButtonLabel = muteBtn.GetComponentInChildren<Text>();
            UnityEditor.Events.UnityEventTools.AddPersistentListener(muteBtn.onClick, menuCtrl.OnToggleMuteClicked);

            var quitBtn = CreateUIButton("ExitBtn", canvas.transform, "EXIT", new Color(0.50f, 0.18f, 0.22f), 20);
            SetAnchored(quitBtn.GetComponent<RectTransform>(), new Vector2(0.585f, 0.355f), new Vector2(162f, 40f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(quitBtn.onClick, menuCtrl.OnQuitClicked);

            // Quick 5-Area Select Strip (for direct testing of each dungeon area)
            var st1Btn = CreateUIButton("Area1Btn", canvas.transform, "AREA 1", new Color(0.24f, 0.48f, 0.36f), 15);
            SetAnchored(st1Btn.GetComponent<RectTransform>(), new Vector2(0.32f, 0.255f), new Vector2(102f, 34f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(st1Btn.onClick, menuCtrl.OnStage1Clicked);

            var st2Btn = CreateUIButton("Area2Btn", canvas.transform, "AREA 2", new Color(0.22f, 0.45f, 0.56f), 15);
            SetAnchored(st2Btn.GetComponent<RectTransform>(), new Vector2(0.41f, 0.255f), new Vector2(102f, 34f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(st2Btn.onClick, menuCtrl.OnStage2Clicked);

            var st3Btn = CreateUIButton("Area3Btn", canvas.transform, "AREA 3", new Color(0.34f, 0.30f, 0.62f), 15);
            SetAnchored(st3Btn.GetComponent<RectTransform>(), new Vector2(0.50f, 0.255f), new Vector2(102f, 34f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(st3Btn.onClick, menuCtrl.OnStage3Clicked);

            var st4Btn = CreateUIButton("Area4Btn", canvas.transform, "AREA 4", new Color(0.46f, 0.36f, 0.32f), 15);
            SetAnchored(st4Btn.GetComponent<RectTransform>(), new Vector2(0.59f, 0.255f), new Vector2(102f, 34f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(st4Btn.onClick, menuCtrl.OnStage4Clicked);

            var st5Btn = CreateUIButton("Area5Btn", canvas.transform, "BOSS", new Color(0.66f, 0.20f, 0.24f), 15);
            SetAnchored(st5Btn.GetComponent<RectTransform>(), new Vector2(0.68f, 0.255f), new Vector2(102f, 34f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(st5Btn.onClick, menuCtrl.OnStage5Clicked);

            // Enemy Showcase Strip at bottom
            string[] enemySprites =
            {
                "Assets/Sprites/Enemies/Enemy_Slime.png",
                "Assets/Sprites/Enemies/Enemy_Rat.png",
                "Assets/Sprites/Enemies/Enemy_Chicken.png",
                "Assets/Sprites/Enemies/Enemy_Dog.png"
            };
            for (int i = 0; i < enemySprites.Length; i++)
            {
                var img = CreateUIImage($"EnemyThumb_{i}", canvas.transform, LoadSprite(enemySprites[i]), Color.white);
                img.preserveAspect = true;
                SetAnchored(img.rectTransform, new Vector2(0.35f + i * 0.10f, 0.10f), new Vector2(76f, 76f));
            }

            // Settings Modal Panel (Audio & Display Controls)
            var settingsModal = CreateSettingsModal(canvas.transform);
            settingsModal.SetActive(false);
            menuCtrl.settingsPanel = settingsModal;

            // Controls Modal Panel
            var modal = CreateUIImage("ControlsModal", canvas.transform, null, new Color(0.08f, 0.09f, 0.16f, 0.96f));
            SetAnchored(modal.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(680f, 410f));
            var modalTxt = CreateUIText("ControlsText", modal.transform,
                "HOW TO PLAY — PAWS & PANIC\n\n" +
                "Move Max:  A / D  or  Left / Right Arrows\n" +
                "Jump / Double Jump / Wall-Jump:  Space / W / Up\n" +
                "Paw Swipe Attack:  J  /  Z  /  F  /  Left Click\n" +
                "Cat Dash:  Shift  /  K  /  X  /  Right Click\n" +
                "Dodge Roll (i-frames!):  C  /  Ctrl  /  L\n" +
                "Use Catnip Elixir:  E  or  Q    |    Pause: Esc\n\n" +
                "CATNIP FRENZY: Restores +1 Heart, grants a Shield, boosts speed/jump\n" +
                "& empowers your claws to DAZE enemies! Collect 15 Fish for +1 Heart!",
                20, FontStyle.Bold, Color.white);
            SetAnchored(modalTxt.rectTransform, new Vector2(0.5f, 0.56f), new Vector2(640f, 300f));
            var closeModal = CreateUIButton("CloseControlsBtn", modal.transform, "CLOSE", new Color(0.88f, 0.45f, 0.15f), 22);
            SetAnchored(closeModal.GetComponent<RectTransform>(), new Vector2(0.5f, 0.12f), new Vector2(180f, 46f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(closeModal.onClick, menuCtrl.OnToggleControlsClicked);
            modal.gameObject.SetActive(false);
            menuCtrl.controlsPanel = modal.gameObject;

            EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/{GameManager.SceneMainMenu}.unity");
        }

        // =========================================================================
        // INTRO CUTSCENE SCENE (NON-PLAYABLE 5-SCENE OPENING)
        // =========================================================================
        private static void BuildIntroCutsceneScene(PrefabSet p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.10f);
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();

            var globalLightGo = new GameObject("Global Light 2D");
            var globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1.05f;
            globalLight.color = new Color(1f, 0.93f, 0.80f, 1f);

            EnsureEventSystem();

            // 1. Cozy House Environment Group (Scenes 1-4)
            var cozyGroup = new GameObject("CozyHouseGroup");
            var houseSprite = LoadSprite("Assets/Sprites/Environment/CozyHouse_Background.png");
            var houseBg = new GameObject("CozyLivingRoomBG");
            houseBg.transform.SetParent(cozyGroup.transform, false);
            houseBg.transform.position = new Vector3(0f, 0f, 5f);
            var hsr = houseBg.AddComponent<SpriteRenderer>();
            hsr.sprite = houseSprite;
            hsr.sortingOrder = -10;
            if (houseSprite != null)
            {
                float sx = 19.2f / houseSprite.bounds.size.x;
                float sy = 10.8f / houseSprite.bounds.size.y;
                float s = Mathf.Max(sx, sy);
                houseBg.transform.localScale = new Vector3(s, s, 1f);
            }

            // Warm living room lamp point light
            var lampLightGo = new GameObject("LampLight2D");
            lampLightGo.transform.SetParent(cozyGroup.transform, false);
            lampLightGo.transform.position = new Vector3(-5.8f, -0.4f, 0f);
            var lampPt = lampLightGo.AddComponent<Light2D>();
            lampPt.lightType = Light2D.LightType.Point;
            lampPt.color = new Color(1f, 0.82f, 0.45f, 1f);
            lampPt.intensity = 0.7f;
            lampPt.pointLightOuterRadius = 5.0f;
            lampPt.pointLightInnerRadius = 1.0f;

            // 2. Mysterious Magical Portal (Scenes 2-4)
            var portalRoot = new GameObject("MagicPortalRoot");
            portalRoot.transform.position = new Vector3(4.5f, -1.35f, 0f);

            var portalGlowGo = new GameObject("PortalAuraGlow");
            portalGlowGo.transform.SetParent(portalRoot.transform, false);
            var pgsr = portalGlowGo.AddComponent<SpriteRenderer>();
            pgsr.sprite = LoadSprite("Assets/Sprites/UI/VFX_GlowCircle.png");
            pgsr.color = new Color(0.45f, 0.85f, 1f, 0.42f);
            pgsr.sortingOrder = 4;
            portalGlowGo.transform.localScale = Vector3.one * 3.8f;

            var portalCrackGo = new GameObject("PortalCrack");
            portalCrackGo.transform.SetParent(portalRoot.transform, false);
            var pcsr = portalCrackGo.AddComponent<SpriteRenderer>();
            pcsr.sprite = LoadSprite("Assets/Sprites/Environment/VFX_PortalCrack.png");
            pcsr.sortingOrder = 7;
            portalCrackGo.SetActive(false);

            var portalVortexGo = new GameObject("PortalVortex");
            portalVortexGo.transform.SetParent(portalRoot.transform, false);
            var pvsr = portalVortexGo.AddComponent<SpriteRenderer>();
            pvsr.sprite = LoadSprite("Assets/Sprites/Environment/VFX_MagicPortal.png");
            pvsr.sortingOrder = 6;

            var portalLightGo = new GameObject("PortalLight2D");
            portalLightGo.transform.SetParent(portalRoot.transform, false);
            var portalLight = portalLightGo.AddComponent<Light2D>();
            portalLight.lightType = Light2D.LightType.Point;
            portalLight.color = new Color(0.48f, 0.82f, 1f, 1f);
            portalLight.intensity = 0f;
            portalLight.pointLightOuterRadius = 9.0f;
            portalLight.pointLightInnerRadius = 1.5f;

            // 3. Dungeon Arrival Group (Scene 5 — Seamless Crystal Caverns Arrival!)
            var dungeonGroup = new GameObject("DungeonArrivalGroup");
            var dgSprite = LoadSprite("Assets/Sprites/CrystalCaverns/CrystalCavern_BG_Far.png");
            var dgBg = new GameObject("DungeonArrivalBG");
            dgBg.transform.SetParent(dungeonGroup.transform, false);
            dgBg.transform.position = new Vector3(0f, 0.4f, 5f);
            var dsr = dgBg.AddComponent<SpriteRenderer>();
            dsr.sprite = dgSprite;
            dsr.sortingOrder = -10;
            if (dgSprite != null)
            {
                float sx = 19.6f / dgSprite.bounds.size.x;
                float sy = 11.2f / dgSprite.bounds.size.y;
                float s = Mathf.Max(sx, sy);
                dgBg.transform.localScale = new Vector3(s, s, 1f);
            }

            var cavernTopSprite = LoadSprite("Assets/Sprites/CrystalCaverns/Tile_CrystalCavernTop.png");
            CreateSolidBlock("DungeonArrivalFloor", dungeonGroup.transform, cavernTopSprite, 0f, -3.75f, 22f, 2.2f);
            var c1 = PlacePrefab(p.GiantCrystalCyan, new Vector3(-4.6f, -1.55f, 0f));
            c1.transform.SetParent(dungeonGroup.transform, true);
            var c2 = PlacePrefab(p.GiantCrystalMagenta, new Vector3(4.6f, -1.55f, 0f));
            c2.transform.SetParent(dungeonGroup.transform, true);
            dungeonGroup.SetActive(false);

            // 4. Non-Playable Max Cutscene Puppet (NO MaxPlayerController!)
            var maxActor = new GameObject("MaxCutsceneActor");
            maxActor.transform.position = new Vector3(-2.55f, -1.38f, 0f);
            var maxSr = maxActor.AddComponent<SpriteRenderer>();
            maxSr.sprite = LoadSprite("Assets/Sprites/Player/Max_Sleep.png");
            maxSr.sortingOrder = 12;

            var zzzObj = new GameObject("SleepZzzBubble");
            var zzzSr = zzzObj.AddComponent<SpriteRenderer>();
            zzzSr.sprite = LoadSprite("Assets/Sprites/UI/VFX_Zzz.png");
            zzzSr.sortingOrder = 14;
            zzzObj.transform.localScale = Vector3.one * 0.72f;

            var alertObj = new GameObject("AlertExclaimBubble");
            var alertSr = alertObj.AddComponent<SpriteRenderer>();
            alertSr.sprite = LoadSprite("Assets/Sprites/UI/VFX_AlertExclaim.png");
            alertSr.sortingOrder = 14;
            alertObj.transform.localScale = Vector3.one * 0.75f;
            alertObj.SetActive(false);

            // 5. Cutscene Canvas (Letterbox, Captions, Title Card, Flash/Fade, Skip Button)
            var canvas = CreateCanvas("CutsceneCanvas");

            // Subtle cinema letterbox bars
            var topBar = CreateUIImage("LetterboxTop", canvas.transform, null, new Color(0.03f, 0.03f, 0.06f, 0.94f));
            var tbrt = topBar.rectTransform;
            tbrt.anchorMin = new Vector2(0f, 1f); tbrt.anchorMax = new Vector2(1f, 1f);
            tbrt.pivot = new Vector2(0.5f, 1f); tbrt.anchoredPosition = Vector2.zero; tbrt.sizeDelta = new Vector2(0f, 52f);

            var botBar = CreateUIImage("LetterboxBottom", canvas.transform, null, new Color(0.03f, 0.03f, 0.06f, 0.94f));
            var bbrt = botBar.rectTransform;
            bbrt.anchorMin = new Vector2(0f, 0f); bbrt.anchorMax = new Vector2(1f, 0f);
            bbrt.pivot = new Vector2(0.5f, 0f); bbrt.anchoredPosition = Vector2.zero; bbrt.sizeDelta = new Vector2(0f, 64f);

            var caption = CreateUIText("CaptionText", botBar.transform, "A peaceful afternoon at home...", 24, FontStyle.Bold, new Color(1f, 0.96f, 0.86f));
            SetAnchored(caption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(960f, 44f));
            AddOutline(caption.gameObject, Color.black, 2f);

            // Title Card Overlay ("PAWS & PANIC")
            var titleCard = new GameObject("TitleCardRoot");
            titleCard.transform.SetParent(canvas.transform, false);
            var tcrt = titleCard.AddComponent<RectTransform>();
            SetAnchored(tcrt, new Vector2(0.5f, 0.62f), new Vector2(920f, 220f));
            var tcGroup = titleCard.AddComponent<CanvasGroup>();
            tcGroup.alpha = 0f;

            var bigTitle = CreateUIText("TitleText", titleCard.transform, "PAWS & PANIC", 86, FontStyle.Bold, new Color(1f, 0.86f, 0.28f));
            SetAnchored(bigTitle.rectTransform, new Vector2(0.5f, 0.65f), new Vector2(900f, 110f));
            AddOutline(bigTitle.gameObject, new Color(0.16f, 0.06f, 0.03f, 1f), 5f);

            var bigSub = CreateUIText("TitleSubtitle", titleCard.transform, "Find the way back home, Max!", 28, FontStyle.Bold, new Color(0.95f, 0.97f, 1f));
            SetAnchored(bigSub.rectTransform, new Vector2(0.5f, 0.22f), new Vector2(720f, 46f));
            AddOutline(bigSub.gameObject, Color.black, 2.5f);
            titleCard.SetActive(false);

            // Full-screen Flash & Fade Overlays (placed BEFORE Skip button so Skip is always clickable!)
            var whiteFlash = CreateUIImage("WhiteFlashOverlay", canvas.transform, null, new Color(1f, 1f, 1f, 0f));
            StretchFull(whiteFlash.rectTransform);
            whiteFlash.raycastTarget = false;

            var blackFade = CreateUIImage("BlackFadeOverlay", canvas.transform, null, new Color(0f, 0f, 0f, 1f));
            StretchFull(blackFade.rectTransform);
            blackFade.raycastTarget = false;

            // Always-accessible Skip button in top-right corner
            var skipBtn = CreateUIButton("SkipCutsceneBtn", canvas.transform, "SKIP  [ESC / SPACE]", new Color(0.18f, 0.20f, 0.30f, 0.88f), 17);
            var sbrt = skipBtn.GetComponent<RectTransform>();
            sbrt.anchorMin = new Vector2(1f, 1f); sbrt.anchorMax = new Vector2(1f, 1f);
            sbrt.pivot = new Vector2(1f, 1f); sbrt.anchoredPosition = new Vector2(-18f, -8f);
            sbrt.sizeDelta = new Vector2(215f, 36f);

            // 6. Wire IntroCutsceneController
            var directorGo = new GameObject("IntroCutsceneDirector");
            var ctrl = directorGo.AddComponent<IntroCutsceneController>();
            ctrl.cozyHouseGroup = cozyGroup;
            ctrl.dungeonArrivalGroup = dungeonGroup;
            ctrl.mainCamera = cam;
            ctrl.globalLight = globalLight;
            ctrl.portalLight = portalLight;
            ctrl.maxActor = maxActor.transform;
            ctrl.maxRenderer = maxSr;
            ctrl.maxSleepSprite = LoadSprite("Assets/Sprites/Player/Max_Sleep.png");
            ctrl.maxIdleSprite = LoadSprite("Assets/Sprites/Player/Cutscene/MaxReal_Idle.png");
            ctrl.maxRun1Sprite = LoadSprite("Assets/Sprites/Player/Cutscene/MaxReal_Run1.png");
            ctrl.maxRun2Sprite = LoadSprite("Assets/Sprites/Player/Cutscene/MaxReal_Run2.png");
            ctrl.maxJumpSprite = LoadSprite("Assets/Sprites/Player/Cutscene/MaxReal_Jump.png");
            ctrl.maxHurtSprite = LoadSprite("Assets/Sprites/Player/Cutscene/MaxReal_Hurt.png");
            ctrl.maxFallSprite = LoadSprite("Assets/Sprites/Player/Max_Fall.png");
            ctrl.maxDungeonHurtSprite = LoadSprite("Assets/Sprites/Player/Max_Hurt.png");
            ctrl.maxDungeonStandSprite = LoadSprite("Assets/Sprites/Player/Max_StandIdle.png");
            ctrl.portalRoot = portalRoot.transform;
            ctrl.portalCrackRenderer = pcsr;
            ctrl.portalVortexRenderer = pvsr;
            ctrl.portalGlowRenderer = pgsr;
            ctrl.sparkleSprite = LoadSprite("Assets/Sprites/UI/VFX_GlowCircle.png");
            ctrl.alertBubble = alertObj;
            ctrl.zzzRoot = zzzObj;
            ctrl.blackFadeOverlay = blackFade;
            ctrl.whiteFlashOverlay = whiteFlash;
            ctrl.captionText = caption;
            ctrl.titleCardRoot = titleCard;
            ctrl.titleCardGroup = tcGroup;
            ctrl.skipButton = skipBtn;

            UnityEditor.Events.UnityEventTools.AddPersistentListener(skipBtn.onClick, ctrl.SkipCutscene);

            EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/{GameManager.SceneIntroCutscene}.unity");
        }

        // =========================================================================
        // AREA 1: HOLLOW KNIGHT-INSPIRED CRYSTAL PEAK & AZURE SANCTUARY CAVERN
        // Non-linear vertical + branching Metroidvania exploration (4 interconnected tiers!)
        // =========================================================================
        private static void BuildArea1ForgottenEntranceScene(PrefabSet p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupHollowCrystalCameraAndParallax(2f, 64f, -8.2f, 15.6f);
            EnsureEventSystem();
            BuildInGameHUD();

            var envRoot = new GameObject("Environment").transform;
            var hollowRock = LoadSprite("Assets/Sprites/CrystalCaverns/Tile_HollowRock.png");
            var blackRock = LoadSprite("Assets/Sprites/CrystalCaverns/Tile_HollowBlackRock.png");
            var ornatePlat = LoadSprite("Assets/Sprites/CrystalCaverns/Tile_OrnatePlatform.png");
            var canopySprite = LoadSprite("Assets/Sprites/CrystalCaverns/FG_SilhouetteCanopy.png");
            var scaffoldSprite = LoadSprite("Assets/Sprites/CrystalCaverns/Prop_MineScaffold.png");

            // =================================================================
            // 0. OUTER ENCLOSED CAVERN SHELL + FOREGROUND BLACK SILHOUETTE FRAMING
            // =================================================================
            CreateSolidBlock("CavernWall_Left", envRoot, blackRock, -2f, 3f, 4f, 36f);
            CreateSolidBlock("CavernWall_Right", envRoot, blackRock, 70f, 3f, 4f, 36f);
            CreateSolidBlock("CavernCeiling_Top", envRoot, blackRock, 34f, 19.6f, 78f, 4.2f);
            CreateSolidBlock("CavernFloor_Abyss", envRoot, blackRock, 34f, -13.6f, 78f, 4.2f);

            // Foreground pure-black jagged stalactites & hanging vines along top & tier overhangs!
            CreateDecorStrip("FG_Canopy_Top", envRoot, canopySprite, 34f, 16.9f, 72f, 2.0f, 22);
            CreateDecorStrip("FG_Canopy_Mid", envRoot, canopySprite, 10f, 7.8f, 20f, 1.7f, 22);
            CreateDecorStrip("FG_Canopy_Sanctuary", envRoot, canopySprite, 16f, -3.2f, 26f, 1.8f, 22);

            // Background Wooden Mining Scaffolding frames (Hollow Knight Crystal Peak!)
            CreateDecorStrip("BG_MineScaffold_1", envRoot, scaffoldSprite, 12f, 4.2f, 10f, 6.5f, -5);
            CreateDecorStrip("BG_MineScaffold_2", envRoot, scaffoldSprite, 38f, 5.8f, 14f, 8.5f, -5);
            CreateDecorStrip("BG_MineScaffold_3", envRoot, scaffoldSprite, 56f, 13.8f, 12f, 6.5f, -5);

            // =================================================================
            // 1. CHAMBER 1 — ENTRANCE OVERLOOK (Mid-Left Tier: x = 0..19, y = 0)
            // Branches DOWN to Azure Butterfly Sanctuary OR UP to Crystal Peak!
            // =================================================================
            CreateSolidBlock("Tier1_EntranceLedge", envRoot, hollowRock, 9.5f, -1.6f, 19f, 3.2f);
            PlacePrefab(p.CrystalArchEntrance, new Vector3(2.4f, 1.95f, 0f));
            PlacePrefab(p.GiantCrystalMagenta, new Vector3(6.6f, 1.15f, 0f));
            PlacePrefab(p.GiantCrystalCyan, new Vector3(16.8f, 1.15f, 0f));
            PlacePrefab(p.GlowFoliage, new Vector3(4.8f, 0.45f, 0f));
            PlacePrefab(p.GlowFoliage, new Vector3(14.0f, 0.45f, 0f));
            PlacePrefab(p.HangingLantern, new Vector3(11.0f, 6.6f, 0f));

            // Player Max Spawn
            PlacePrefab(p.PlayerMax, new Vector3(3.6f, 1.2f, 0f));

            // Introductory Slime & Stepping Islands leading right/up
            PlaceEnemy(p.Slime, new Vector3(12.2f, 0.8f, 0f), 8.2f, 16.5f);
            PlacePrefab(p.FloatingIsland, new Vector3(22.2f, 1.9f, 0f));
            PlacePrefab(p.FloatingIsland, new Vector3(26.8f, 3.6f, 0f));

            // =================================================================
            // 2. CHAMBER 2 — LOWER AZURE BUTTERFLY SANCTUARY (x = 0..38, y = -10.5)
            // Inspired directly by Hollow Knight Joni's Repose!
            // =================================================================
            CreateSolidBlock("Tier0_SanctuaryFloor", envRoot, hollowRock, 19f, -11.9f, 38f, 2.8f);
            CreateSolidBlock("Tier0_RightDividerWall", envRoot, blackRock, 41f, -6.5f, 6f, 13f);

            // Serene Celestial Shrine Altar + Glowing Light Beam + 16 Azure Butterflies!
            PlacePrefab(p.SanctuaryShrine, new Vector3(10.5f, -9.55f, 0f));
            var butterflyGo = new GameObject("AzureSanctuary_Butterflies");
            butterflyGo.transform.position = new Vector3(18f, -6.8f, 0f);
            var bf = butterflyGo.AddComponent<CavernButterfly>();
            bf.butterflySprite = LoadSprite("Assets/Sprites/CrystalCaverns/VFX_AzureButterfly.png");
            bf.butterflyCount = 16;
            bf.areaHalfSize = new Vector2(14f, 4.4f);

            // Sanctuary Flora, Crystals, Rewards (Golden Cat Collar + Treasure Chest!)
            PlacePrefab(p.GiantCrystalCyan, new Vector3(3.2f, -9.35f, 0f));
            PlacePrefab(p.GiantCrystalCyan, new Vector3(17.5f, -9.35f, 0f));
            PlacePrefab(p.GlowFoliage, new Vector3(6.8f, -10.05f, 0f));
            PlacePrefab(p.GlowFoliage, new Vector3(14.2f, -10.05f, 0f));
            PlacePrefab(p.GearCatCollar, new Vector3(10.5f, -7.8f, 0f)); // Golden Cat Collar at Shrine!
            var shrineChest = PlacePrefab(p.TreasureChest, new Vector3(5.4f, -9.95f, 0f));
            shrineChest.GetComponent<DungeonChest>().fishReward = 3;
            shrineChest.GetComponent<DungeonChest>().healsOneHeart = true;
            shrineChest.GetComponent<DungeonChest>().grantsCatnip = true;

            // Lower Cavern Enemies (Beginner-friendly Slime & First Chicken!)
            PlaceEnemy(p.Slime, new Vector3(20.5f, -9.7f, 0f), 16f, 25f);
            PlaceEnemy(p.Chicken, new Vector3(26.5f, -9.6f, 0f), 21f, 33f);

            // Vertical Climbing Shaft BACK UP via Stepped Floating Rock Islands + Spring Mushroom!
            PlacePrefab(p.SpringMushroom, new Vector3(35.2f, -10.1f, 0f));
            PlacePrefab(p.FloatingIsland, new Vector3(31.2f, -8.0f, 0f));
            PlacePrefab(p.FloatingIsland, new Vector3(35.2f, -5.5f, 0f));
            PlacePrefab(p.FloatingIsland, new Vector3(30.6f, -3.1f, 0f));
            PlacePrefab(p.FloatingIsland, new Vector3(34.6f, -0.7f, 0f));
            PlaceFishArc(p.FishTreat, 30.8f, -6.9f, 3, 1.5f);

            // =================================================================
            // 3. CHAMBER 3 — VERTICAL CRYSTAL PEAK SCAFFOLDING & LASER SHAFT (y = +1.5..+11)
            // Inspired directly by Hollow Knight Crystal Peak!
            // =================================================================
            CreateSolidBlock("Tier2_CrystalPlatform", envRoot, hollowRock, 38.5f, 0.3f, 15f, 2.6f);
            PlacePrefab(p.GiantCrystalMagenta, new Vector3(33.2f, 2.75f, 0f));
            PlacePrefab(p.GiantCrystalMagenta, new Vector3(44.2f, 2.75f, 0f));
            PlacePrefab(p.Checkpoint, new Vector3(33.8f, 2.45f, 0f));

            // Pulsing Pink Crystal Laser Beam (Image 1 Top Panel!)
            CreateCrystalLaser("CrystalLaser_1", envRoot, 38.5f, 5.2f, 6.2f, 0f);
            PlaceEnemy(p.Chicken, new Vector3(42.2f, 2.5f, 0f), 39.2f, 45.2f);

            // Ornate Wrought-Iron Floating Platforms climbing vertically up the peak!
            CreateSolidBlock("OrnatePlat_1", envRoot, ornatePlat, 47.2f, 4.4f, 4.8f, 0.85f);
            CreateMovingPlatform("OrnatePlat_Moving", envRoot, ornatePlat, new Vector2(39.0f, 7.2f), new Vector2(4.2f, 0f), 1.6f, 4.6f);
            CreateSolidBlock("OrnatePlat_LeftStep", envRoot, ornatePlat, 30.5f, 9.5f, 4.6f, 0.85f);
            CreateSolidBlock("OrnatePlat_RightStep", envRoot, ornatePlat, 47.8f, 9.4f, 4.4f, 0.85f);

            // =================================================================
            // 3B. UPPER-LEFT LOOP-BACK SECRET BALCONY (Directly ABOVE Starting Chamber!)
            // =================================================================
            CreateSolidBlock("Tier3_UpperLeftBalcony", envRoot, hollowRock, 13f, 9.6f, 22f, 2.4f);
            CreateSecretChamber("HiddenChamber_PeakBalcony", envRoot, 5.5f, 12.6f, 6.2f, 3.6f, "HIDDEN CRYSTAL PEAK VAULT DISCOVERED!");
            PlacePrefab(p.GiantCrystalGold, new Vector3(3.2f, 11.95f, 0f));
            PlacePrefab(p.ItemCatnipElixir, new Vector3(5.6f, 11.95f, 0f));
            var peakChest = PlacePrefab(p.TreasureChest, new Vector3(8.0f, 11.4f, 0f));
            peakChest.GetComponent<DungeonChest>().fishReward = 3;
            PlaceEnemy(p.Chicken, new Vector3(16.5f, 11.7f, 0f), 11f, 22.5f);
            PlaceFishArc(p.FishTreat, 12f, 12.2f, 4, 1.4f);

            // =================================================================
            // 4. CHAMBER 4 — CRYSTAL PEAK SUMMIT & GUARD DOG OVERLOOK (x = 50..68, y = 10.6)
            // =================================================================
            CreateSolidBlock("Tier3_SummitRidge", envRoot, hollowRock, 59f, 9.3f, 18f, 2.6f);
            PlacePrefab(p.GiantCrystalMagenta, new Vector3(52.0f, 11.75f, 0f));
            PlacePrefab(p.GiantCrystalGold, new Vector3(63.2f, 11.75f, 0f));
            PlacePrefab(p.RuneObelisk, new Vector3(51.2f, 11.65f, 0f));
            PlacePrefab(p.HangingLantern, new Vector3(58.5f, 15.8f, 0f));
            CreateCrystalLaser("CrystalLaser_Summit", envRoot, 55.2f, 13.8f, 5.8f, 1.1f);
            PlaceEnemy(p.Dog, new Vector3(60.5f, 11.7f, 0f), 56.2f, 64.5f); // First Guard Dog!

            // Exit Portal -> Area 2 (Sunken Aqueduct)
            var portal = PlacePrefab(p.Portal, new Vector3(65.8f, 12.0f, 0f));
            portal.GetComponent<LevelExitPortal>().isFinalHomePortal = false;

            // =================================================================
            // DYNAMIC HOLLOW KNIGHT LIGHTING ZONES (Pink Crystal Peak <-> Cobalt Azure Sanctuary!)
            // =================================================================
            CreateLightingZone("Zone_HK_CrystalPeak", envRoot, 34f, 8f, 70f, 20f, 0.66f, new Color(0.95f, 0.80f, 1f, 1f), "");
            CreateLightingZone("Zone_HK_AzureSanctuary", envRoot, 19f, -7.5f, 38f, 10f, 0.42f, new Color(0.46f, 0.76f, 1f, 1f), "THE AZURE BUTTERFLY SANCTUARY");

            // Beginner-friendly Control Tutorials (including Wall-Jump & Vertical Exploration!)
            CreateTutorialHint("Hint_Move", new Vector3(7.5f, 2f, 0f), "A/D: Walk (2-Leg) -> Hold to Run (4-Leg)  |  SPACE: Jump x2!");
            CreateTutorialHint("Hint_Branch", new Vector3(18.5f, 2f, 0f), "EXPLORE: Drop DOWN to the Azure Shrine, or climb UP Crystal Peak!");
            CreateTutorialHint("Hint_WallJump", new Vector3(32.5f, -5.0f, 0f), "CAT CLAWS: Jump onto walls to Wall-Slide & Wall-Jump up shafts!");
            CreateTutorialHint("Hint_Combat", new Vector3(34.5f, 3.0f, 0f), "COMBAT: J: Swipe | SHIFT: Dash | C: Roll | E: Catnip Frenzy (+Heart & Shield)!");

            // Close-Up One-Time Arrival Dialogue + Summit Guard Dog Banter
            CreateStartDialogue("Dialogue_Area1Start", new[]
            {
                new DialogueLine(DialogueSpeaker.Max, "MAX", "Whoa... where am I?! Giant glowing pink crystals... this isn't my living room!"),
                new DialogueLine(DialogueSpeaker.Max, "MAX", "WAIT A SECOND!! Why am I standing on two legs... and why am I wearing this outfit?!"),
                new DialogueLine(DialogueSpeaker.Max, "MAX", "Hold on—DID I JUST TALK?! I can speak!! That weird portal must have been magical!"),
                new DialogueLine(DialogueSpeaker.Max, "MAX", "Look at all these tunnels above and below... I should explore and find my way home!")
            }, true);
            CreateAreaDialogue("Dialogue_Area1FirstDog", new Vector3(56.5f, 12.2f, 0f), new[]
            {
                new DialogueLine(DialogueSpeaker.Dog, "GUARD DOG", "GRRR!! Halt, intruder! How did a house cat climb all the way up Crystal Peak?!"),
                new DialogueLine(DialogueSpeaker.Max, "MAX", "Cat claws, baby! Now move aside, doggy—I'm heading home!")
            });

            EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/{GameManager.SceneArea1}.unity");
        }

        // =========================================================================
        // AREA 2: THE SUNKEN AQUEDUCT (Water, Moving Bridges & Sewer Rats)
        // =========================================================================
        private static void BuildArea2SunkenAqueductScene(PrefabSet p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupGameplayCameraAndParallax(2f, 84f, 1.8f, 10.5f, new Color(0.06f, 0.10f, 0.16f));
            EnsureEventSystem();
            BuildInGameHUD();

            var envRoot = new GameObject("Environment").transform;
            var moss = LoadSprite("Assets/Sprites/Environment/Tile_MossStone.png");
            var stone = LoadSprite("Assets/Sprites/Environment/Tile_DungeonStone.png");
            var wood = LoadSprite("Assets/Sprites/Environment/Platform_Wood.png");

            CreateSolidBlock("Wall_Left", envRoot, stone, -1.5f, 4f, 2f, 16f);
            CreateSolidBlock("Ceiling_Area2", envRoot, stone, 44f, 11.0f, 94f, 2.8f);
            CreateSolidBlock("Wall_Right", envRoot, stone, 87.5f, 4f, 2f, 16f);

            // Flooded Aqueduct Stone Piers & Wide Water Canals
            CreateSolidBlock("Pier_Start", envRoot, moss, 6.5f, -1.5f, 14f, 3f);
            CreateSolidBlock("Pier_Mid1", envRoot, moss, 26f, -1.5f, 12f, 3f);
            CreateSolidBlock("Pier_Mid2", envRoot, moss, 49f, -1.5f, 16f, 3f);
            CreateSolidBlock("Pier_End", envRoot, moss, 76f, -1.5f, 20f, 3f);

            CreateUndergroundWater("AqueductWater_1", envRoot, 16.5f, -2.0f, 9f, 2.6f);
            CreateUndergroundWater("AqueductWater_2", envRoot, 36.5f, -2.0f, 10.5f, 2.6f);
            CreateUndergroundWater("AqueductWater_3", envRoot, 61.5f, -2.0f, 10.5f, 2.6f);

            // Moving Wooden Bridges & Overhead Aqueduct Walkways
            CreateMovingPlatform("AquaBridge_1", envRoot, wood, new Vector2(14.5f, 0.7f), new Vector2(4.2f, 0f), 1.8f, 3.2f);
            CreateMovingPlatform("AquaBridge_2", envRoot, wood, new Vector2(34.0f, 0.9f), new Vector2(4.8f, 1.0f), 1.9f, 3.2f);
            CreateMovingPlatform("AquaBridge_3", envRoot, wood, new Vector2(59.0f, 0.8f), new Vector2(4.6f, 0f), 2.0f, 3.2f);
            CreateSolidBlock("Plat_Upper1", envRoot, wood, 26f, 3.1f, 4.5f, 0.5f);
            CreateSolidBlock("Plat_SecretVault", envRoot, moss, 49f, 4.8f, 6.8f, 0.9f);
            CreateSecretChamber("HiddenChamber_Area2", envRoot, 49f, 7.0f, 5.8f, 3.4f, "SUNKEN VAULT DISCOVERED!");

            // Dungeon Props
            PlacePrefab(p.DungeonDoor, new Vector3(1.5f, 1.45f, 0f));
            PlacePrefab(p.IronBars, new Vector3(7.5f, 2.1f, 0f));
            PlacePrefab(p.IronBars, new Vector3(46f, 2.1f, 0f));
            PlacePrefab(p.IronBars, new Vector3(72f, 2.1f, 0f));
            PlacePrefab(p.RuneObelisk, new Vector3(23f, 1.05f, 0f));
            for (float px = 11f; px <= 82f; px += 14f) PlacePrefab(p.StonePillar, new Vector3(px, 4.6f, 0f));
            CreateHangingChain("Chain_A2_1", envRoot, 16.5f, 7.8f, 3.8f);
            CreateHangingChain("Chain_A2_2", envRoot, 36.5f, 7.8f, 3.8f);
            CreateHangingChain("Chain_A2_3", envRoot, 61.5f, 7.8f, 3.8f);

            // Lighting Zones: Torch Pier -> Cool Aqueduct Mist
            CreateLightingZone("Zone_A2_Start", envRoot, 22f, 4f, 44f, 14f, 0.72f, new Color(0.84f, 0.94f, 1f, 1f), "");
            CreateLightingZone("Zone_A2_Deep", envRoot, 64f, 4f, 46f, 14f, 0.58f, new Color(0.76f, 0.90f, 1f, 1f), "");

            PlacePrefab(p.Torch, new Vector3(5f, 2.7f, 0f));
            PlacePrefab(p.Torch, new Vector3(26f, 5.2f, 0f));
            PlacePrefab(p.Torch, new Vector3(71f, 2.7f, 0f));
            PlacePrefab(p.Torch, new Vector3(81f, 2.7f, 0f));
            PlacePrefab(p.HangingLantern, new Vector3(16.5f, 7.5f, 0f));
            PlacePrefab(p.HangingLantern, new Vector3(36.5f, 7.5f, 0f));
            PlacePrefab(p.HangingLantern, new Vector3(61.5f, 7.5f, 0f));
            PlacePrefab(p.CrystalCyan, new Vector3(44f, 0.65f, 0f));
            PlacePrefab(p.CrystalCyan, new Vector3(53f, 0.65f, 0f));

            PlacePrefab(p.SpringMushroom, new Vector3(45.5f, 0.35f, 0f));
            PlacePrefab(p.Checkpoint, new Vector3(42.5f, 0.85f, 0f));
            CreateTimedSpikes("TimedSpikes_A2", envRoot, 52.5f, 0.25f, 2f, 0.5f);

            PlacePrefab(p.PlayerMax, new Vector3(3f, 1.2f, 0f));

            // Enemies: Sewer Rats, Slimes, Angry Rooster & Giant Rat Guardian!
            PlaceEnemy(p.RatSmall, new Vector3(10.5f, 0.8f, 0f), 6.5f, 12.5f);
            PlaceEnemy(p.Slime, new Vector3(26f, 0.8f, 0f), 21f, 31f);
            PlaceEnemy(p.Chicken, new Vector3(49f, 0.9f, 0f), 43f, 55f);
            PlaceEnemy(p.RatSmall, new Vector3(71f, 0.8f, 0f), 67f, 76f);
            PlaceEnemy(p.RatGiant, new Vector3(78f, 1.1f, 0f), 71f, 82f);

            // Gear & Collectibles
            PlacePrefab(p.GearClawCharm, new Vector3(49f, 6.2f, 0f)); // Sharp Claw Charm (2x attack!)
            PlacePrefab(p.HeartPotion, new Vector3(51.5f, 6.1f, 0f));
            PlacePrefab(p.ItemCatnipElixir, new Vector3(26f, 4.3f, 0f));
            PlaceFishArc(p.FishTreat, 14.5f, 2.4f, 3, 1.4f);
            PlaceFishArc(p.FishTreat, 34.5f, 3.0f, 3, 1.4f);
            PlaceFishArc(p.FishTreat, 59.5f, 2.5f, 3, 1.4f);

            var portal = PlacePrefab(p.Portal, new Vector3(83.5f, 1.4f, 0f));
            portal.GetComponent<LevelExitPortal>().isFinalHomePortal = false;

            CreateStartDialogue("Dialogue_Area2Start", new[]
            {
                new DialogueLine(DialogueSpeaker.Max, "MAX", "Eww, underground water! Cats HATE getting wet..."),
                new DialogueLine(DialogueSpeaker.Max, "MAX", "Better stay on the wooden bridges and watch out for sewer rats!")
            });
            CreateAreaDialogue("Dialogue_Area2GiantRat", new Vector3(72f, 2f, 0f), new[]
            {
                new DialogueLine(DialogueSpeaker.Rat, "GIANT SEWER RAT", "Heh heh... you made it across the Aqueduct, kitty? This tunnel is MY turf!"),
                new DialogueLine(DialogueSpeaker.Max, "MAX", "Watch me! Nothing's stopping me from getting back to my sofa!")
            });

            EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/{GameManager.SceneArea2}.unity");
        }

        // =========================================================================
        // AREA 3: THE CRYSTAL CATACOMBS (Dark Corridors & Glowing Crystals)
        // =========================================================================
        private static void BuildArea3CrystalCatacombsScene(PrefabSet p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupGameplayCameraAndParallax(2f, 88f, 1.8f, 11f, new Color(0.05f, 0.06f, 0.14f));
            EnsureEventSystem();
            BuildInGameHUD();

            var envRoot = new GameObject("Environment").transform;
            var stone = LoadSprite("Assets/Sprites/Environment/Tile_DungeonStone.png");
            var moss = LoadSprite("Assets/Sprites/Environment/Tile_MossStone.png");
            var wood = LoadSprite("Assets/Sprites/Environment/Platform_Wood.png");
            var crumble = LoadSprite("Assets/Sprites/Environment/Platform_Crumble.png");

            CreateSolidBlock("Wall_Left", envRoot, stone, -1.5f, 4f, 2f, 17f);
            CreateSolidBlock("Ceiling_Area3", envRoot, stone, 46f, 11.4f, 98f, 2.8f);
            CreateSolidBlock("Wall_Right", envRoot, stone, 93.5f, 4.5f, 2f, 17f);

            // Dark Crystal Cavern Floors, Crumbling Bridges & Upper Ledges
            CreateSolidBlock("Ground_Start", envRoot, stone, 6.5f, -1.5f, 14f, 3f);
            CreateCrumblingBlock("Crumble_A3_1", envRoot, crumble, 16.5f, 0.2f, 2.6f);
            CreateCrumblingBlock("Crumble_A3_2", envRoot, crumble, 20.5f, 0.8f, 2.6f);
            CreateCrumblingBlock("Crumble_A3_3", envRoot, crumble, 24.5f, 0.3f, 2.6f);
            CreateUndergroundWater("Water_CrystalChasm", envRoot, 20.2f, -2.2f, 14.5f, 2.4f);

            CreateSolidBlock("Ground_CrystalHall", envRoot, stone, 37.5f, -1.5f, 20f, 3f);
            CreateSolidBlock("Plat_CrystalMid", envRoot, wood, 35f, 2.8f, 4.5f, 0.5f);
            CreateSolidBlock("Ground_UpperCatacombs", envRoot, moss, 62f, 1.5f, 24f, 3f);
            CreateSolidBlock("Plat_Rafter1", envRoot, wood, 59f, 5.4f, 4.5f, 0.5f);
            CreateSecretChamber("HiddenChamber_Area3", envRoot, 59f, 7.2f, 5.0f, 3.2f, "HIDDEN CRYSTAL SHRINE DISCOVERED!");

            CreateMovingPlatform("CrystalLift_1", envRoot, wood, new Vector2(76f, 2.8f), new Vector2(4.2f, 1.2f), 1.9f, 3.2f);
            CreateSolidBlock("Ground_End", envRoot, stone, 87f, 1.0f, 12f, 3f);

            // Predominantly DARK CORRIDOR lighting guided by glowing Crystals & Mushrooms!
            CreateLightingZone("Zone_A3_DarkCavern", envRoot, 45f, 4f, 92f, 16f, 0.24f, new Color(0.45f, 0.54f, 0.92f, 1f), "THE DARK CRYSTAL CATACOMBS");

            // Rich Glowing Crystal Clusters lighting Max's path!
            PlacePrefab(p.CrystalCyan, new Vector3(9f, 0.65f, 0f));
            PlacePrefab(p.CrystalViolet, new Vector3(29f, 0.65f, 0f));
            PlacePrefab(p.CrystalAmber, new Vector3(37f, 0.65f, 0f));
            PlacePrefab(p.CrystalCyan, new Vector3(44f, 0.65f, 0f));
            PlacePrefab(p.CrystalViolet, new Vector3(54f, 3.65f, 0f));
            PlacePrefab(p.CrystalAmber, new Vector3(64f, 3.65f, 0f));
            PlacePrefab(p.CrystalCyan, new Vector3(71f, 3.65f, 0f));
            PlacePrefab(p.CrystalViolet, new Vector3(84f, 3.15f, 0f));
            PlacePrefab(p.HangingLantern, new Vector3(20.5f, 7.8f, 0f));
            PlacePrefab(p.HangingLantern, new Vector3(47f, 7.8f, 0f));
            PlacePrefab(p.HangingLantern, new Vector3(78f, 8.2f, 0f));

            // Architecture
            PlacePrefab(p.DungeonDoor, new Vector3(1.5f, 1.45f, 0f));
            PlacePrefab(p.RuneObelisk, new Vector3(32f, 1.05f, 0f));
            PlacePrefab(p.RuneObelisk, new Vector3(86f, 3.55f, 0f));
            for (float px = 12f; px <= 88f; px += 15f) PlacePrefab(p.StonePillar, new Vector3(px, 5.0f, 0f));
            CreateHangingChain("Chain_A3_1", envRoot, 16.5f, 8.2f, 3.8f);
            CreateHangingChain("Chain_A3_2", envRoot, 44f, 8.2f, 3.8f);

            PlacePrefab(p.SpringMushroom, new Vector3(45.5f, 0.35f, 0f));
            PlacePrefab(p.Checkpoint, new Vector3(52f, 3.85f, 0f));
            CreateSpikes("Spikes_A3_1", envRoot, 40.5f, 0.25f, 2f);
            CreateTimedSpikes("TimedSpikes_A3_2", envRoot, 63f, 3.25f, 2f, 0f);

            PlacePrefab(p.PlayerMax, new Vector3(3f, 1.2f, 0f));

            // Enemies
            PlaceEnemy(p.Slime, new Vector3(10f, 0.8f, 0f), 6f, 12.8f);
            PlaceEnemy(p.Chicken, new Vector3(33f, 1.0f, 0f), 28.5f, 39f);
            PlaceEnemy(p.RatGiant, new Vector3(43f, 1.1f, 0f), 41.5f, 46.5f);
            PlaceEnemy(p.Chicken, new Vector3(68f, 4.0f, 0f), 64.5f, 72.5f);
            PlaceEnemy(p.Dog, new Vector3(86f, 3.6f, 0f), 82f, 90f);

            // Gear & Collectibles
            PlacePrefab(p.GearSwiftScarf, new Vector3(59f, 6.8f, 0f)); // Swift Scarf (-40% Dash/Roll CD!)
            PlacePrefab(p.HeartPotion, new Vector3(35f, 4.1f, 0f));
            PlacePrefab(p.ItemCatnipElixir, new Vector3(83f, 3.7f, 0f));
            PlaceFishArc(p.FishTreat, 16f, 2.0f, 5, 2.0f);
            PlaceFishArc(p.FishTreat, 57.5f, 6.6f, 3, 1.3f);

            var portal = PlacePrefab(p.Portal, new Vector3(90.5f, 3.9f, 0f));
            portal.GetComponent<LevelExitPortal>().isFinalHomePortal = false;

            CreateStartDialogue("Dialogue_Area3Start", new[]
            {
                new DialogueLine(DialogueSpeaker.Max, "MAX", "Whoa... it's super dark down here! Good thing these glowing crystals light the way!"),
                new DialogueLine(DialogueSpeaker.Max, "MAX", "My cat night-vision is finally paying off!")
            });
            CreateAreaDialogue("Dialogue_Area3Rooster", new Vector3(29f, 1.5f, 0f), new[]
            {
                new DialogueLine(DialogueSpeaker.Chicken, "ROOSTER CAPTAIN", "BRAWK!! Intruders in the Crystal Catacombs get the beak!"),
                new DialogueLine(DialogueSpeaker.Max, "MAX", "A giant glowing-eyed chicken?! Okay, this dungeon is officially wild!")
            });

            EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/{GameManager.SceneArea3}.unity");
        }

        // =========================================================================
        // AREA 4: THE IRON PRISON (Cellblocks, Traps & Guard Dogs)
        // =========================================================================
        private static void BuildArea4IronPrisonScene(PrefabSet p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupGameplayCameraAndParallax(2f, 86f, 1.8f, 10.5f, new Color(0.10f, 0.08f, 0.14f));
            EnsureEventSystem();
            BuildInGameHUD();

            var envRoot = new GameObject("Environment").transform;
            var stone = LoadSprite("Assets/Sprites/Environment/Tile_DungeonStone.png");
            var sanctum = LoadSprite("Assets/Sprites/Environment/Tile_SanctumStone.png");
            var wood = LoadSprite("Assets/Sprites/Environment/Platform_Wood.png");
            var crumble = LoadSprite("Assets/Sprites/Environment/Platform_Crumble.png");

            CreateSolidBlock("Wall_Left", envRoot, stone, -1.5f, 4f, 2f, 16f);
            CreateSolidBlock("Ceiling_Area4", envRoot, stone, 45f, 10.8f, 96f, 2.8f);
            CreateSolidBlock("Wall_Right", envRoot, stone, 91.5f, 4f, 2f, 16f);

            // Prison Cellblock Corridors
            CreateSolidBlock("Prison_Block1", envRoot, stone, 13f, -1.5f, 27f, 3f);
            CreateSolidBlock("Prison_Block2", envRoot, stone, 43f, -1.5f, 22f, 3f);
            CreateSolidBlock("Prison_Block3", envRoot, sanctum, 75f, -1.5f, 30f, 3f);

            CreateUndergroundWater("PrisonMoat_1", envRoot, 29.2f, -2.2f, 6.2f, 2.4f);
            CreateUndergroundWater("PrisonMoat_2", envRoot, 57.0f, -2.2f, 6.8f, 2.4f);
            CreateCrumblingBlock("PrisonCrumble_1", envRoot, crumble, 29.2f, 0.6f, 2.8f);
            CreateMovingPlatform("PrisonBridge_1", envRoot, wood, new Vector2(55.5f, 0.8f), new Vector2(3.6f, 0.6f), 2.1f, 3.0f);

            // Upper Catwalks & Hidden Prison Vault
            CreateSolidBlock("Catwalk_1", envRoot, wood, 16f, 2.8f, 4.5f, 0.5f);
            CreateSolidBlock("Catwalk_2", envRoot, wood, 43f, 3.0f, 5.2f, 0.5f);
            CreateSolidBlock("Catwalk_Vault", envRoot, stone, 74f, 4.6f, 6.5f, 0.9f);
            CreateSecretChamber("HiddenChamber_Area4", envRoot, 74f, 6.8f, 5.6f, 3.4f, "SECRET PRISON VAULT DISCOVERED!");

            // Dense Prison Bars, Hanging Chains, Torches & Pillars
            PlacePrefab(p.DungeonDoor, new Vector3(1.5f, 1.45f, 0f));
            for (float bx = 7f; bx <= 84f; bx += 9.5f) PlacePrefab(p.IronBars, new Vector3(bx, 2.1f, 0f));
            for (float px = 11f; px <= 83f; px += 14f) PlacePrefab(p.StonePillar, new Vector3(px, 4.4f, 0f));
            for (float cx = 12f; cx <= 82f; cx += 14f) CreateHangingChain($"Chain_A4_{cx}", envRoot, cx, 7.6f, 3.6f);
            PlacePrefab(p.RuneObelisk, new Vector3(84.5f, 1.05f, 0f));

            // Lighting Zones: Torch-Lit Prison -> Darker Gauntlet -> Fiery Sanctum Door
            CreateLightingZone("Zone_A4_Cellblock", envRoot, 25f, 4f, 50f, 14f, 0.78f, new Color(0.96f, 0.90f, 0.86f, 1f), "");
            CreateLightingZone("Zone_A4_SanctumDoor", envRoot, 72f, 4f, 36f, 14f, 0.54f, new Color(1f, 0.78f, 0.74f, 1f), "APPROACHING CERBERUS'S SANCTUM");

            for (float tx = 6f; tx <= 84f; tx += 13f) PlacePrefab(p.Torch, new Vector3(tx, 2.8f, 0f));
            PlacePrefab(p.CrystalAmber, new Vector3(63f, 0.65f, 0f));
            PlacePrefab(p.CrystalAmber, new Vector3(82f, 0.65f, 0f));

            // Traps, Spring Mushroom & Checkpoint
            CreateTimedSpikes("TimedSpikes_A4_1", envRoot, 14f, 0.25f, 2f, 0f);
            CreateTimedSpikes("TimedSpikes_A4_2", envRoot, 40f, 0.25f, 2f, 0.9f);
            CreateSpikes("Spikes_A4_3", envRoot, 68f, 0.25f, 2f);
            PlacePrefab(p.SpringMushroom, new Vector3(71.5f, 0.35f, 0f));
            PlacePrefab(p.Checkpoint, new Vector3(36.5f, 0.85f, 0f));

            PlacePrefab(p.PlayerMax, new Vector3(3f, 1.2f, 0f));

            // Guard Dog & Rooster Prison Patrols
            PlaceEnemy(p.Dog, new Vector3(19f, 1.1f, 0f), 15.5f, 25.5f);
            PlaceEnemy(p.Chicken, new Vector3(45f, 1.0f, 0f), 41.5f, 52.5f);
            PlaceEnemy(p.RatGiant, new Vector3(43f, 4.0f, 0f), 40.6f, 45.4f);
            PlaceEnemy(p.Dog, new Vector3(75f, 1.1f, 0f), 70f, 83f);
            PlaceEnemy(p.Chicken, new Vector3(80f, 1.0f, 0f), 72f, 84f);

            // Rewards & Boss Prep
            PlacePrefab(p.HeartPotion, new Vector3(72.5f, 5.9f, 0f));
            PlacePrefab(p.ItemCatnipElixir, new Vector3(75.5f, 5.9f, 0f));
            PlaceFishArc(p.FishTreat, 14.5f, 3.9f, 3, 1.3f);
            PlaceFishArc(p.FishTreat, 41.5f, 4.1f, 3, 1.3f);
            PlaceFishArc(p.FishTreat, 72.5f, 6.2f, 3, 1.3f);

            var portal = PlacePrefab(p.Portal, new Vector3(87.5f, 1.4f, 0f));
            portal.GetComponent<LevelExitPortal>().isFinalHomePortal = false;

            CreateStartDialogue("Dialogue_Area4Start", new[]
            {
                new DialogueLine(DialogueSpeaker.Max, "MAX", "An underground iron prison... good thing I'm too quick to get locked up!"),
                new DialogueLine(DialogueSpeaker.Max, "MAX", "I can feel heat coming from the far gate — Cerberus must be right beyond here!")
            });

            EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/{GameManager.SceneArea4}.unity");
        }

        // =========================================================================
        // AREA 5: CERBERUS'S SANCTUM (FINAL BOSS & WAY BACK HOME)
        // =========================================================================
        private static void BuildArea5CerberusSanctumScene(PrefabSet p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupGameplayCameraAndParallax(2f, 66f, 1.8f, 10f, new Color(0.14f, 0.06f, 0.09f));
            EnsureEventSystem();
            BuildInGameHUD();

            var envRoot = new GameObject("Environment").transform;
            var sanctum = LoadSprite("Assets/Sprites/Environment/Tile_SanctumStone.png");
            var wood = LoadSprite("Assets/Sprites/Environment/Platform_Wood.png");

            // Boundaries + Enclosed Sanctum Ceiling!
            CreateSolidBlock("Wall_Left", envRoot, sanctum, -1.5f, 4f, 2f, 17f);
            CreateSolidBlock("Wall_Right", envRoot, sanctum, 75.5f, 4.5f, 2f, 17f);
            CreateSolidBlock("Ceiling_Sanctum", envRoot, sanctum, 37f, 10.8f, 80f, 2.8f);

            // Approach Corridor (x=0..43) + Underground water beneath approach gap
            CreateSolidBlock("Ground_Approach1", envRoot, sanctum, 10f, -1.5f, 21f, 3f);
            CreateSolidBlock("Ground_Approach2", envRoot, sanctum, 33f, -1.5f, 20f, 3f);
            CreateSolidBlock("Plat_Approach", envRoot, wood, 22f, 1.6f, 3.5f, 0.5f);
            CreateUndergroundWater("Water_SanctumGap", envRoot, 22f, -2.2f, 5.0f, 2.4f);

            // Sanctum Architecture: Entrance Door, Pillars, Iron Bars, Chains, Glowing Crystals, Obelisks
            PlacePrefab(p.DungeonDoor, new Vector3(1.5f, 1.45f, 0f));
            PlacePrefab(p.IronBars, new Vector3(9.5f, 2.1f, 0f));
            PlacePrefab(p.IronBars, new Vector3(33.5f, 2.1f, 0f));
            PlacePrefab(p.RuneObelisk, new Vector3(41.2f, 1.05f, 0f));
            for (float px = 14f; px <= 70f; px += 14f) PlacePrefab(p.StonePillar, new Vector3(px, 4.6f, 0f));
            CreateHangingChain("Chain_3A", envRoot, 18f, 7.6f, 3.6f);
            CreateHangingChain("Chain_3B", envRoot, 48f, 7.6f, 3.8f);
            CreateHangingChain("Chain_3C", envRoot, 68f, 7.6f, 3.8f);
            PlacePrefab(p.CrystalAmber, new Vector3(14.5f, 0.65f, 0f));
            PlacePrefab(p.CrystalViolet, new Vector3(46.0f, 0.65f, 0f));
            PlacePrefab(p.CrystalAmber, new Vector3(72.5f, 0.65f, 0f));
            PlacePrefab(p.HangingLantern, new Vector3(59f, 8.2f, 0f));

            // Dynamic Lighting Zones: Dark Approach -> Blazing Boss Sanctum!
            CreateLightingZone("Zone_3_Approach", envRoot, 21f, 4f, 42f, 14f, 0.36f, new Color(0.75f, 0.58f, 0.72f, 1f), "");
            CreateLightingZone("Zone_3_BossSanctum", envRoot, 59f, 4f, 32f, 14f, 0.62f, new Color(1f, 0.80f, 0.74f, 1f), "");

            // Grand Cerberus Boss Arena (x=43..74.5)
            CreateSolidBlock("Ground_BossArena", envRoot, sanctum, 59f, -1.5f, 32f, 3f);
            CreateSolidBlock("BossArena_LeftPlat", envRoot, wood, 51.5f, 3.1f, 4.2f, 0.5f);
            CreateSolidBlock("BossArena_RightPlat", envRoot, wood, 66.5f, 3.1f, 4.2f, 0.5f);
            CreateSolidBlock("BossArena_CenterHigh", envRoot, wood, 59f, 5.4f, 3.6f, 0.5f);

            // Sealable Heavy Spiked IRON DUNGEON GATE (slams shut when Cerberus awakens!)
            var ironGateSprite = LoadSprite("Assets/Sprites/Environment/Prop_IronGate.png");
            var gate = CreateSolidBlock("BossArena_Gate", envRoot, ironGateSprite, 43.8f, 4.2f, 1.3f, 8.8f);
            gate.SetActive(false);

            // Checkpoint & Full Health prep right outside arena
            PlacePrefab(p.Checkpoint, new Vector3(38.5f, 0.85f, 0f));
            PlacePrefab(p.HeartPotion, new Vector3(35.5f, 1.2f, 0f));
            PlacePrefab(p.ItemCatnipElixir, new Vector3(37f, 1.3f, 0f));
            PlacePrefab(p.GearClawCharm, new Vector3(22f, 3.0f, 0f));
            PlacePrefab(p.GearSwiftScarf, new Vector3(16.5f, 1.4f, 0f));
            PlacePrefab(p.HeartPotion, new Vector3(59f, 6.5f, 0f));

            // Approach Enemies & Fish
            PlaceEnemy(p.Slime, new Vector3(13f, 0.8f, 0f), 8f, 19f);
            PlaceEnemy(p.Dog, new Vector3(30f, 1.1f, 0f), 24.5f, 35f);
            PlaceFishArc(p.FishTreat, 7f, 1.5f, 3, 1.4f);
            PlaceFishArc(p.FishTreat, 21f, 2.8f, 3, 1.2f);
            PlaceFishArc(p.FishTreat, 50f, 4.2f, 3, 1.3f);
            PlaceFishArc(p.FishTreat, 65f, 4.2f, 3, 1.3f);

            for (float tx = 4f; tx <= 72f; tx += 8.5f) PlacePrefab(p.Torch, new Vector3(tx, 3.2f, 0f));

            PlacePrefab(p.PlayerMax, new Vector3(3f, 1.2f, 0f));

            var homePortal = PlacePrefab(p.Portal, new Vector3(71.5f, 1.4f, 0f));
            homePortal.GetComponent<LevelExitPortal>().isFinalHomePortal = true;
            homePortal.SetActive(false);

            var bossObj = PlacePrefab(p.Cerberus, new Vector3(66.5f, 1.7f, 0f));
            var boss = bossObj.GetComponent<CerberusBoss>();
            boss.arenaMinX = 45.2f;
            boss.arenaMaxX = 73.2f;
            boss.victoryPortalToActivate = homePortal;
            boss.arenaGateToOpen = gate;

            var triggerObj = new GameObject("BossArenaTrigger");
            triggerObj.transform.position = new Vector3(47.2f, 3f, 0f);
            var tCol = triggerObj.AddComponent<BoxCollider2D>();
            tCol.isTrigger = true;
            tCol.size = new Vector2(1.5f, 8f);
            var trigger = triggerObj.AddComponent<BossArenaTrigger>();
            trigger.boss = boss;
            trigger.entranceGate = gate;
            trigger.cameraArenaCenter = new Vector2(59f, 3.2f);

            CreateStartDialogue("Dialogue_Area5Start", new[]
            {
                new DialogueLine(DialogueSpeaker.Max, "MAX", "Whoa... the air feels super hot in here!"),
                new DialogueLine(DialogueSpeaker.Max, "MAX", "The way back home must be right past whoever guards this chamber!")
            });

            EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/{GameManager.SceneArea5}.unity");
        }

        // =========================================================================
        // HELPERS
        // =========================================================================
        private static void SetupHollowCrystalCameraAndParallax(float minX, float maxX, float minY, float maxY)
        {
            CreateGlobalLight2D(0.66f, new Color(0.95f, 0.80f, 1f, 1f));

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.4f;
            cam.backgroundColor = new Color(0.08f, 0.06f, 0.16f);
            camObj.transform.position = new Vector3(minX + 4f, 1.5f, -10f);
            camObj.AddComponent<AudioListener>();

            var follow = camObj.AddComponent<CameraFollow2D>();
            follow.minX = minX;
            follow.maxX = maxX;
            follow.minY = minY;
            follow.maxY = maxY;

            // Layer 1: Luminous Hollow Knight Crystal Peak Abyss (radiant lavender-pink spires!)
            var peakBg = LoadSprite("Assets/Sprites/CrystalCaverns/Hollow_CrystalPeak_BG.png");
            if (peakBg != null)
            {
                CreateParallaxStrip("HK_CrystalPeak_Far", peakBg, 0.18f, 0.18f, 28f, 17.5f, 4.2f, 14f, -24, Color.white);
            }

            // Layer 2: Midground Sculpted Rock Pillars & Crystal Outcrops
            var midSprite = LoadSprite("Assets/Sprites/CrystalCaverns/CrystalCavern_BG_Mid.png");
            if (midSprite != null)
            {
                CreateParallaxStrip("HK_CrystalPeak_Mid", midSprite, 0.42f, 0.28f, 24f, 16.0f, 3.2f, 9f, -16, new Color(0.85f, 0.78f, 0.96f, 0.88f));
            }

            // Layer 3: Drifting Glowing Crystal Dust Spores
            var sporesGo = new GameObject("HK_CrystalSpores");
            var spores = sporesGo.AddComponent<CavernAmbientSpores>();
            spores.sporeSprite = LoadSprite("Assets/Sprites/UI/VFX_GlowCircle.png");
            spores.maxSpores = 30;
        }

        private static void CreateDecorStrip(string name, Transform parent, Sprite sprite, float cx, float cy, float w, float h, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(cx, cy, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, h);
            sr.sortingOrder = sortingOrder;
        }

        private static void CreateCrystalLaser(string name, Transform parent, float cx, float cy, float height, float phaseOffset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(cx, cy, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Assets/Sprites/CrystalCaverns/VFX_CrystalLaser.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(0.72f, height);
            sr.sortingOrder = 14;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.42f, height * 0.92f);

            var lightGo = new GameObject("LaserLight2D");
            lightGo.transform.SetParent(go.transform, false);
            var pt = lightGo.AddComponent<Light2D>();
            pt.lightType = Light2D.LightType.Point;
            pt.color = new Color(1f, 0.48f, 0.92f, 1f);
            pt.intensity = 1.6f;
            pt.pointLightOuterRadius = 5.5f;
            pt.pointLightInnerRadius = 1.0f;

            var beam = go.AddComponent<CrystalLaserBeam>();
            beam.beamRenderer = sr;
            beam.beamLight = pt;
            beam.phaseOffset = phaseOffset;
        }

        private static void SetupCrystalCavernsCameraAndParallax(float minX, float maxX, float minY, float maxY)
        {
            CreateGlobalLight2D(0.72f, new Color(0.86f, 0.94f, 1f, 1f));

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.2f;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.16f);
            camObj.transform.position = new Vector3(minX + 4f, minY + 1f, -10f);
            camObj.AddComponent<AudioListener>();

            var follow = camObj.AddComponent<CameraFollow2D>();
            follow.minX = minX;
            follow.maxX = maxX;
            follow.minY = minY;
            follow.maxY = maxY;

            // Layer 1: Far Crystal Cavern Vaulted Arches & Volumetric Light Rays
            var farSprite = LoadSprite("Assets/Sprites/CrystalCaverns/CrystalCavern_BG_Far.png");
            if (farSprite != null)
            {
                CreateParallaxStrip("CrystalCavern_ParallaxFar", farSprite, 0.20f, 0.06f, 26f, 15.5f, 2.8f, 12f, -24, Color.white);
            }

            // Layer 2: Midground Sculpted Rock Arches, Stalactite Canopy & Embedded Crystals
            var midSprite = LoadSprite("Assets/Sprites/CrystalCaverns/CrystalCavern_BG_Mid.png");
            if (midSprite != null)
            {
                CreateParallaxStrip("CrystalCavern_ParallaxMid", midSprite, 0.44f, 0.12f, 24f, 14.8f, 2.5f, 8f, -16, new Color(0.95f, 0.96f, 1f, 0.92f));
            }

            // Layer 3: Live Floating Bioluminescent Crystal Dust Spores!
            var sporesGo = new GameObject("CrystalCavern_AmbientSpores");
            var spores = sporesGo.AddComponent<CavernAmbientSpores>();
            spores.sporeSprite = LoadSprite("Assets/Sprites/UI/VFX_GlowCircle.png");
            spores.maxSpores = 28;
        }

        private static void CreateParallaxStrip(string name, Sprite sprite, float factorX, float factorY, float panelWidth, float panelHeight, float yOffset, float zOffset, int sortingOrder, Color tint)
        {
            var parent = new GameObject(name);
            var parallax = parent.AddComponent<ParallaxLayer>();
            parallax.parallaxFactorX = factorX;
            parallax.parallaxFactorY = factorY;
            parallax.tileWidth = panelWidth;

            for (int i = -1; i <= 2; i++)
            {
                var panel = new GameObject($"{name}_Panel_{i}");
                panel.transform.SetParent(parent.transform, false);
                panel.transform.localPosition = new Vector3(i * panelWidth, yOffset, zOffset);
                var sr = panel.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = sortingOrder;
                sr.color = tint;
                float sx = panelWidth / sprite.bounds.size.x;
                float sy = panelHeight / sprite.bounds.size.y;
                panel.transform.localScale = new Vector3(sx, sy, 1f);
            }
        }

        private static void SetupGameplayCameraAndParallax(float minX, float maxX, float minY, float maxY, Color bgTint)
        {
            CreateGlobalLight2D(0.95f, new Color(0.96f, 0.95f, 1f, 1f));

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.2f;
            cam.backgroundColor = bgTint;
            camObj.transform.position = new Vector3(minX + 4f, minY + 1f, -10f);
            camObj.AddComponent<AudioListener>();

            var follow = camObj.AddComponent<CameraFollow2D>();
            follow.minX = minX;
            follow.maxX = maxX;
            follow.minY = minY;
            follow.maxY = maxY;

            // Seamless 3-panel parallax dungeon background
            var bgSprite = LoadSprite("Assets/Sprites/Environment/Dungeon_Background.png");
            if (bgSprite != null)
            {
                var bgParent = new GameObject("ParallaxBackground");
                float panelWidth = 26f;
                var parallax = bgParent.AddComponent<ParallaxLayer>();
                parallax.parallaxFactorX = 0.25f;
                parallax.parallaxFactorY = 0.08f;
                parallax.tileWidth = panelWidth;

                for (int i = -1; i <= 2; i++)
                {
                    var panel = new GameObject($"BG_Panel_{i}");
                    panel.transform.SetParent(bgParent.transform, false);
                    panel.transform.localPosition = new Vector3(i * panelWidth, 2.8f, 10f);
                    var sr = panel.AddComponent<SpriteRenderer>();
                    sr.sprite = bgSprite;
                    sr.sortingOrder = -20;
                    sr.color = new Color(0.88f, 0.90f, 0.96f, 1f);
                    // Fit nicely across camera height
                    float sx = panelWidth / bgSprite.bounds.size.x;
                    float sy = 15.5f / bgSprite.bounds.size.y;
                    panel.transform.localScale = new Vector3(sx, sy, 1f);
                }
            }
        }

        private static void CreateGlobalLight2D(float intensity, Color color)
        {
            var go = new GameObject("Global Light 2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = intensity;
            light.color = color;
            go.AddComponent<GlobalLightBlender2D>();
        }

        private static void CreateLightingZone(string name, Transform parent, float cx, float cy, float w, float h, float intensity, Color color, string bannerName)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(cx, cy, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(w, h);
            var lz = go.AddComponent<LightingZone2D>();
            lz.targetIntensity = intensity;
            lz.targetColor = color;
            lz.zoneBannerName = bannerName;
        }

        private static void CreateSecretChamber(string name, Transform parent, float cx, float cy, float w, float h, string msg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(cx, cy, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Assets/Sprites/Environment/Tile_SecretWall.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, h);
            sr.sortingOrder = 16;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(w, h);

            var sw = go.AddComponent<SecretChamberWall>();
            sw.wallRenderer = sr;
            sw.discoveryMessage = msg;
        }

        private static void CreateUndergroundWater(string name, Transform parent, float cx, float cy, float w, float h)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(cx, cy, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Assets/Sprites/Environment/Env_UndergroundWater.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, h);
            sr.sortingOrder = 14;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(w, h * 0.72f);
            go.AddComponent<UndergroundWater>();

            var lightGo = new GameObject("WaterGlowLight2D");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            var pt = lightGo.AddComponent<Light2D>();
            pt.lightType = Light2D.LightType.Point;
            pt.color = new Color(0.28f, 0.85f, 1f, 1f);
            pt.intensity = 0.85f;
            pt.pointLightOuterRadius = Mathf.Max(4.5f, w * 0.65f);
            pt.pointLightInnerRadius = 1.0f;
        }

        private static void CreateHangingChain(string name, Transform parent, float cx, float cy, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(cx, cy, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Assets/Sprites/Environment/Prop_HangingChain.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(0.55f, height);
            sr.sortingOrder = 1;
            go.AddComponent<ChainSway>();
        }

        private static void CreateTimedSpikes(string name, Transform parent, float cx, float cy, float width, float phaseOffset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(cx, cy, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Assets/Sprites/Environment/Hazard_Spikes.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, 0.55f);
            sr.sortingOrder = 8;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width * 0.88f, 0.4f);

            var trap = go.AddComponent<TimedSpikeTrap>();
            trap.spikeRenderer = sr;
            trap.phaseOffset = phaseOffset;
        }

        private static GameObject CreateSolidBlock(string name, Transform parent, Sprite sprite, float cx, float cy, float w, float h)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(cx, cy, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, h);
            sr.sortingOrder = 4;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(w, h);
            col.sharedMaterial = _noFrictionMat;
            return go;
        }

        private static void CreateMovingPlatform(string name, Transform parent, Sprite sprite, Vector2 startPos, Vector2 offset, float speed, float width)
        {
            var go = CreateSolidBlock(name, parent, sprite, startPos.x, startPos.y, width, 0.55f);
            var mp = go.AddComponent<MovingPlatform>();
            mp.moveOffset = offset;
            mp.speed = speed;
        }

        private static void CreateCrumblingBlock(string name, Transform parent, Sprite sprite, float cx, float cy, float width)
        {
            var go = CreateSolidBlock(name, parent, sprite, cx, cy, width, 0.55f);
            go.AddComponent<CrumblingPlatform>();
        }

        private static void CreateSpikes(string name, Transform parent, float cx, float cy, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(cx, cy, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Assets/Sprites/Environment/Hazard_Spikes.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, 0.55f);
            sr.sortingOrder = 8;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width * 0.88f, 0.4f);
            go.AddComponent<HazardSpike>();
        }

        private static GameObject PlacePrefab(GameObject prefab, Vector3 pos)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.position = pos;
            return inst;
        }

        private static void PlaceEnemy(GameObject prefab, Vector3 pos, float minX, float maxX)
        {
            var inst = PlacePrefab(prefab, pos);
            var enemy = inst.GetComponent<EnemyBase>();
            if (enemy != null)
            {
                enemy.patrolMinX = minX;
                enemy.patrolMaxX = maxX;
            }
        }

        private static void CreateTutorialHint(string name, Vector3 pos, string message)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.6f, 6.5f);
            var h = go.AddComponent<TutorialHintTrigger>();
            h.hintId = name;
            h.hintMessage = message;
        }

        private static void CreateStartDialogue(string name, DialogueLine[] lines, bool closeUp = false)
        {
            var go = new GameObject(name);
            var dt = go.AddComponent<DialogueTrigger>();
            dt.dialogueId = name;
            dt.triggerOnStart = true;
            dt.closeUpFocus = closeUp;
            dt.startDelay = 0.45f;
            dt.lines = lines;
        }

        private static void CreateAreaDialogue(string name, Vector3 pos, DialogueLine[] lines)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.6f, 6.5f);
            var dt = go.AddComponent<DialogueTrigger>();
            dt.dialogueId = name;
            dt.triggerOnStart = false;
            dt.lines = lines;
        }

        private static void PlaceFishArc(GameObject fishPrefab, float startX, float baseY, int count, float spacing)
        {
            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? (float)i / (count - 1) : 0.5f;
                float arc = Mathf.Sin(t * Mathf.PI) * 0.9f;
                PlacePrefab(fishPrefab, new Vector3(startX + i * spacing, baseY + arc, 0f));
            }
        }

        private static void BuildInGameHUD()
        {
            var canvas = CreateCanvas("HUDCanvas");
            var hud = canvas.gameObject.AddComponent<GameHUD>();
            hud.heartFullSprite = LoadSprite("Assets/Sprites/UI/UI_HeartFull.png");
            hud.heartEmptySprite = LoadSprite("Assets/Sprites/UI/UI_HeartEmpty.png");
            hud.fishSprite = LoadSprite("Assets/Sprites/UI/Item_FishTreat.png");
            hud.maxPortraitSprite = LoadSprite("Assets/Sprites/Player/Max_Portrait.png");

            // Top-left status bar panel
            var topBar = CreateUIImage("TopLeftBar", canvas.transform, null, new Color(0.06f, 0.07f, 0.13f, 0.72f));
            SetTopLeft(topBar.rectTransform, new Vector2(18f, -16f), new Vector2(455f, 84f));

            var portrait = CreateUIImage("MaxPortrait", topBar.transform, hud.maxPortraitSprite, Color.white);
            portrait.preserveAspect = true;
            SetTopLeft(portrait.rectTransform, new Vector2(10f, -8f), new Vector2(72f, 68f));

            var hearts = new Image[GameManager.MaxPlayerHealthCap];
            for (int i = 0; i < hearts.Length; i++)
            {
                var h = CreateUIImage($"Heart_{i}", topBar.transform, hud.heartFullSprite, Color.white);
                h.preserveAspect = true;
                SetTopLeft(h.rectTransform, new Vector2(92f + i * 42f, -8f), new Vector2(36f, 36f));
                hearts[i] = h;
            }
            hud.heartImages = hearts;

            var fishIcon = CreateUIImage("FishIcon", topBar.transform, hud.fishSprite, Color.white);
            fishIcon.preserveAspect = true;
            SetTopLeft(fishIcon.rectTransform, new Vector2(92f, -46f), new Vector2(34f, 24f));

            var fishTxt = CreateUIText("FishText", topBar.transform, "x 0", 22, FontStyle.Bold, new Color(1f, 0.88f, 0.35f));
            fishTxt.alignment = TextAnchor.MiddleLeft;
            SetTopLeft(fishTxt.rectTransform, new Vector2(132f, -44f), new Vector2(90f, 30f));
            hud.fishText = fishTxt;

            var scoreTxt = CreateUIText("ScoreText", topBar.transform, "SCORE: 00000", 20, FontStyle.Bold, Color.white);
            scoreTxt.alignment = TextAnchor.MiddleLeft;
            SetTopLeft(scoreTxt.rectTransform, new Vector2(228f, -44f), new Vector2(190f, 30f));
            hud.scoreText = scoreTxt;

            // Top-right Dungeon Gear & Catnip Elixir Tray
            var gearBar = CreateUIImage("DungeonGearTray", canvas.transform, null, new Color(0.06f, 0.07f, 0.13f, 0.72f));
            var grt = gearBar.rectTransform;
            grt.anchorMin = new Vector2(1f, 1f);
            grt.anchorMax = new Vector2(1f, 1f);
            grt.pivot = new Vector2(1f, 1f);
            grt.anchoredPosition = new Vector2(-18f, -16f);
            grt.sizeDelta = new Vector2(290f, 78f);

            var gearTitle = CreateUIText("GearLabel", gearBar.transform, "MAX'S GEAR", 13, FontStyle.Bold, new Color(0.95f, 0.88f, 0.55f));
            SetTopLeft(gearTitle.rectTransform, new Vector2(10f, -4f), new Vector2(120f, 18f));
            gearTitle.alignment = TextAnchor.MiddleLeft;

            var collarImg = CreateUIImage("GearCollarIcon", gearBar.transform, LoadSprite("Assets/Sprites/UI/Gear_CatCollar.png"), Color.white);
            collarImg.preserveAspect = true;
            SetTopLeft(collarImg.rectTransform, new Vector2(12f, -24f), new Vector2(44f, 44f));
            hud.collarIcon = collarImg;

            var clawImg = CreateUIImage("GearClawIcon", gearBar.transform, LoadSprite("Assets/Sprites/UI/Gear_ClawCharm.png"), Color.white);
            clawImg.preserveAspect = true;
            SetTopLeft(clawImg.rectTransform, new Vector2(64f, -24f), new Vector2(44f, 44f));
            hud.clawCharmIcon = clawImg;

            var scarfImg = CreateUIImage("GearScarfIcon", gearBar.transform, LoadSprite("Assets/Sprites/UI/Gear_SwiftScarf.png"), Color.white);
            scarfImg.preserveAspect = true;
            SetTopLeft(scarfImg.rectTransform, new Vector2(116f, -24f), new Vector2(44f, 44f));
            hud.scarfIcon = scarfImg;

            var catnipImg = CreateUIImage("GearCatnipIcon", gearBar.transform, LoadSprite("Assets/Sprites/UI/Item_CatnipElixir.png"), Color.white);
            catnipImg.preserveAspect = true;
            SetTopLeft(catnipImg.rectTransform, new Vector2(174f, -24f), new Vector2(44f, 44f));
            hud.catnipIcon = catnipImg;

            var catnipTxt = CreateUIText("CatnipCountText", gearBar.transform, "x1 [E]", 16, FontStyle.Bold, new Color(0.65f, 1f, 0.55f));
            catnipTxt.alignment = TextAnchor.MiddleLeft;
            SetTopLeft(catnipTxt.rectTransform, new Vector2(222f, -34f), new Vector2(64f, 26f));
            hud.catnipCountText = catnipTxt;

            // Active Catnip Frenzy Gauge Bar (appears right below Gear Tray during Catnip Frenzy!)
            var catnipBarRoot = CreateUIImage("CatnipFrenzyBar", canvas.transform, null, new Color(0.05f, 0.14f, 0.08f, 0.88f));
            var cbrt = catnipBarRoot.rectTransform;
            cbrt.anchorMin = new Vector2(1f, 1f);
            cbrt.anchorMax = new Vector2(1f, 1f);
            cbrt.pivot = new Vector2(1f, 1f);
            cbrt.anchoredPosition = new Vector2(-18f, -100f);
            cbrt.sizeDelta = new Vector2(290f, 34f);

            var catnipBg = CreateUIImage("CatnipFillBg", catnipBarRoot.transform, null, new Color(0.12f, 0.24f, 0.15f, 1f));
            SetAnchored(catnipBg.rectTransform, new Vector2(0.5f, 0.24f), new Vector2(272f, 10f));
            var catnipFill = CreateUIImage("CatnipFill", catnipBg.transform, null, new Color(0.45f, 1f, 0.45f, 1f));
            StretchFull(catnipFill.rectTransform);
            var catnipLbl = CreateUIText("CatnipBarLabel", catnipBarRoot.transform, "CATNIP FRENZY 8.0s", 13, FontStyle.Bold, new Color(0.76f, 1f, 0.65f));
            SetAnchored(catnipLbl.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(278f, 18f));
            AddOutline(catnipLbl.gameObject, Color.black, 1.2f);
            catnipBarRoot.gameObject.SetActive(false);
            hud.catnipBarRoot = catnipBarRoot.gameObject;
            hud.catnipBarFill = catnipFill;
            hud.catnipBarLabel = catnipLbl;

            // Optional Contextual Interaction Prompt Pill (bottom-center above controls hint)
            var promptRoot = CreateUIImage("InteractionPromptPill", canvas.transform, null, new Color(0.06f, 0.08f, 0.16f, 0.88f));
            SetAnchored(promptRoot.rectTransform, new Vector2(0.5f, 0.095f), new Vector2(560f, 36f));
            var promptTxt = CreateUIText("InteractionPromptText", promptRoot.transform, "", 16, FontStyle.Bold, new Color(1f, 0.92f, 0.45f));
            StretchFull(promptTxt.rectTransform);
            AddOutline(promptTxt.gameObject, Color.black, 1.5f);
            promptRoot.gameObject.SetActive(false);
            hud.interactionPromptRoot = promptRoot.gameObject;
            hud.interactionPromptText = promptTxt;

            // Subtle bottom-left controls hint
            var hint = CreateUIText("ControlsHint", canvas.transform, "A/D: Walk (2-Leg) -> Run (4-Leg)  |  Alt: Walk  |  Space: Jump x2  |  J: Swipe  |  Shift: Dash  |  C: Roll  |  E: Catnip", 14, FontStyle.Bold, new Color(0.88f, 0.90f, 0.98f, 0.80f));
            hint.alignment = TextAnchor.LowerLeft;
            var hrt = hint.rectTransform;
            hrt.anchorMin = new Vector2(0f, 0f);
            hrt.anchorMax = new Vector2(0f, 0f);
            hrt.pivot = new Vector2(0f, 0f);
            hrt.anchoredPosition = new Vector2(18f, 12f);
            hrt.sizeDelta = new Vector2(1080f, 28f);
            AddOutline(hint.gameObject, Color.black, 1.5f);

            // Portrait Dialogue Box (for Max & Boss conversations!)
            var dlgMgr = canvas.gameObject.AddComponent<DialogueManager>();
            dlgMgr.maxPortrait = LoadSprite("Assets/Sprites/Player/Max_Portrait.png");
            dlgMgr.dogPortrait = LoadSprite("Assets/Sprites/Enemies/Enemy_Dog.png");
            dlgMgr.chickenPortrait = LoadSprite("Assets/Sprites/Enemies/Enemy_Chicken.png");
            dlgMgr.ratPortrait = LoadSprite("Assets/Sprites/Enemies/Enemy_Rat.png");
            dlgMgr.cerberusPortrait = LoadSprite("Assets/Sprites/Enemies/Enemy_Cerberus.png");

            var dlgPanel = CreateUIImage("DialoguePanel", canvas.transform, null, new Color(0.06f, 0.06f, 0.13f, 0.94f));
            SetAnchored(dlgPanel.rectTransform, new Vector2(0.5f, 0.16f), new Vector2(920f, 152f));

            var dlgBorder = CreateUIImage("DialogueTopAccent", dlgPanel.transform, null, new Color(1f, 0.82f, 0.30f, 0.9f));
            var dbrt = dlgBorder.rectTransform;
            dbrt.anchorMin = new Vector2(0f, 1f); dbrt.anchorMax = new Vector2(1f, 1f);
            dbrt.pivot = new Vector2(0.5f, 1f); dbrt.anchoredPosition = Vector2.zero; dbrt.sizeDelta = new Vector2(0f, 4f);

            var dlgPortraitBg = CreateUIImage("PortraitFrame", dlgPanel.transform, null, new Color(0.12f, 0.13f, 0.24f, 1f));
            SetTopLeft(dlgPortraitBg.rectTransform, new Vector2(16f, -16f), new Vector2(120f, 120f));
            var dlgPortrait = CreateUIImage("PortraitImage", dlgPortraitBg.transform, dlgMgr.maxPortrait, Color.white);
            dlgPortrait.preserveAspect = true;
            StretchFull(dlgPortrait.rectTransform);

            var dlgSpeaker = CreateUIText("SpeakerName", dlgPanel.transform, "MAX", 24, FontStyle.Bold, new Color(1f, 0.86f, 0.32f));
            dlgSpeaker.alignment = TextAnchor.MiddleLeft;
            SetTopLeft(dlgSpeaker.rectTransform, new Vector2(154f, -14f), new Vector2(560f, 32f));
            AddOutline(dlgSpeaker.gameObject, Color.black, 2f);

            var dlgBody = CreateUIText("DialogueText", dlgPanel.transform, "", 22, FontStyle.Bold, Color.white);
            dlgBody.alignment = TextAnchor.UpperLeft;
            SetTopLeft(dlgBody.rectTransform, new Vector2(154f, -50f), new Vector2(740f, 68f));

            var dlgPrompt = CreateUIText("ContinuePrompt", dlgPanel.transform, "SPACE / CLICK to continue  |  ESC to skip", 14, FontStyle.Bold, new Color(0.75f, 0.82f, 0.98f, 0.9f));
            dlgPrompt.alignment = TextAnchor.LowerRight;
            SetTopLeft(dlgPrompt.rectTransform, new Vector2(540f, -120f), new Vector2(360f, 24f));

            dlgPanel.gameObject.SetActive(false);
            dlgMgr.dialoguePanelRoot = dlgPanel.gameObject;
            dlgMgr.portraitImage = dlgPortrait;
            dlgMgr.speakerNameText = dlgSpeaker;
            dlgMgr.dialogueBodyText = dlgBody;
            dlgMgr.continuePromptText = dlgPrompt;

            // Stage Banner Toast (populated dynamically by GameHUD.Start() for the active Area)
            var banner = CreateUIText("StageBanner", canvas.transform, "", 36, FontStyle.Bold, new Color(1f, 0.88f, 0.35f));
            SetAnchored(banner.rectTransform, new Vector2(0.5f, 0.82f), new Vector2(880f, 54f));
            AddOutline(banner.gameObject, Color.black, 3f);
            banner.gameObject.SetActive(false);
            hud.bannerText = banner;

            // Boss Health Bar (bottom center)
            var bossRoot = CreateUIImage("BossHealthBar", canvas.transform, null, new Color(0.08f, 0.04f, 0.06f, 0.88f));
            SetAnchored(bossRoot.rectTransform, new Vector2(0.5f, 0.11f), new Vector2(640f, 58f));
            var bossName = CreateUIText("BossName", bossRoot.transform, "CERBERUS — GUARDIAN OF THE GATE", 20, FontStyle.Bold, new Color(1f, 0.52f, 0.42f));
            SetAnchored(bossName.rectTransform, new Vector2(0.5f, 0.74f), new Vector2(600f, 26f));

            var barBg = CreateUIImage("BarBg", bossRoot.transform, null, new Color(0.24f, 0.10f, 0.12f, 1f));
            SetAnchored(barBg.rectTransform, new Vector2(0.5f, 0.28f), new Vector2(600f, 18f));
            var barFill = CreateUIImage("BarFill", barBg.transform, null, new Color(0.92f, 0.18f, 0.20f, 1f));
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            barFill.fillAmount = 1f;
            StretchFull(barFill.rectTransform);
            bossRoot.gameObject.SetActive(false);

            hud.bossBarRoot = bossRoot.gameObject;
            hud.bossBarFill = barFill;
            hud.bossNameText = bossName;

            // Pause Overlay (Resume, Restart Checkpoint, Settings, Main Menu)
            var pausePanel = CreateOverlayPanel("PausePanel", canvas.transform, "PAUSED", new Color(0.98f, 0.86f, 0.35f));
            var resBtn = CreateUIButton("ResumeBtn", pausePanel.transform, "RESUME", new Color(0.25f, 0.62f, 0.36f), 24);
            SetAnchored(resBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.59f), new Vector2(300f, 52f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(resBtn.onClick, hud.OnResumeClicked);
            var rstCpBtn = CreateUIButton("RestartCheckpointBtn", pausePanel.transform, "RESTART CHECKPOINT", new Color(0.32f, 0.48f, 0.72f), 21);
            SetAnchored(rstCpBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.48f), new Vector2(300f, 48f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(rstCpBtn.onClick, hud.OnRespawnCheckpointClicked);
            var pauseSetBtn = CreateUIButton("PauseSettingsBtn", pausePanel.transform, "SETTINGS", new Color(0.36f, 0.34f, 0.58f), 21);
            SetAnchored(pauseSetBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.37f), new Vector2(300f, 48f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(pauseSetBtn.onClick, hud.OnTogglePauseSettingsClicked);
            var mmBtn = CreateUIButton("PauseMenuBtn", pausePanel.transform, "MAIN MENU", new Color(0.55f, 0.24f, 0.26f), 21);
            SetAnchored(mmBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.26f), new Vector2(300f, 48f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(mmBtn.onClick, hud.OnMainMenuClicked);

            var pauseSettingsModal = CreateSettingsModal(pausePanel.transform);
            pauseSettingsModal.SetActive(false);
            hud.pauseSettingsPanel = pauseSettingsModal;

            pausePanel.SetActive(false);
            hud.pausePanel = pausePanel;

            // Death Screen Overlay (Fainted Max visual, feedback, Respawn at Checkpoint & Main Menu)
            var goPanel = CreateOverlayPanel("GameOverPanel", canvas.transform, "MAX FAINTED!", new Color(1f, 0.38f, 0.36f));
            var goImg = CreateUIImage("MaxDeathImg", goPanel.transform, LoadSprite("Assets/Sprites/Player/Max_Death.png"), Color.white);
            goImg.preserveAspect = true;
            SetAnchored(goImg.rectTransform, new Vector2(0.5f, 0.61f), new Vector2(160f, 120f));
            var goSub = CreateUIText("GameOverStats", goPanel.transform, "The dungeon got the best of Max — respawn at your checkpoint!", 20, FontStyle.Bold, Color.white);
            SetAnchored(goSub.rectTransform, new Vector2(0.5f, 0.48f), new Vector2(760f, 64f));
            hud.gameOverStatsText = goSub;
            var respawnBtn = CreateUIButton("RespawnBtn", goPanel.transform, "RESPAWN AT CHECKPOINT (R)", new Color(0.92f, 0.50f, 0.16f), 22);
            SetAnchored(respawnBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.35f), new Vector2(350f, 54f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(respawnBtn.onClick, hud.OnRespawnCheckpointClicked);
            var restartAreaBtn = CreateUIButton("RestartAreaBtn", goPanel.transform, "RESTART AREA", new Color(0.28f, 0.42f, 0.62f), 19);
            SetAnchored(restartAreaBtn.GetComponent<RectTransform>(), new Vector2(0.39f, 0.23f), new Vector2(210f, 44f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(restartAreaBtn.onClick, hud.OnRetryClicked);
            var goMenuBtn = CreateUIButton("GameOverMenuBtn", goPanel.transform, "MAIN MENU", new Color(0.38f, 0.26f, 0.36f), 19);
            SetAnchored(goMenuBtn.GetComponent<RectTransform>(), new Vector2(0.61f, 0.23f), new Vector2(210f, 44f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(goMenuBtn.onClick, hud.OnMainMenuClicked);
            goPanel.SetActive(false);
            hud.gameOverPanel = goPanel;

            // Victory Overlay (Way Back Home!)
            var vicPanel = CreateOverlayPanel("VictoryPanel", canvas.transform, "MAX MADE IT HOME!", new Color(1f, 0.88f, 0.32f));
            var vicMax = CreateUIImage("VictoryMaxImg", vicPanel.transform, hud.maxPortraitSprite, Color.white);
            vicMax.preserveAspect = true;
            SetAnchored(vicMax.rectTransform, new Vector2(0.5f, 0.60f), new Vector2(180f, 155f));
            var vicStats = CreateUIText("VictoryStats", vicPanel.transform, "Max defeated Cerberus and escaped!", 22, FontStyle.Bold, Color.white);
            SetAnchored(vicStats.rectTransform, new Vector2(0.5f, 0.40f), new Vector2(680f, 110f));
            hud.victoryStatsText = vicStats;

            var playAgainBtn = CreateUIButton("PlayAgainBtn", vicPanel.transform, "PLAY AGAIN", new Color(0.24f, 0.66f, 0.38f), 24);
            SetAnchored(playAgainBtn.GetComponent<RectTransform>(), new Vector2(0.39f, 0.22f), new Vector2(230f, 54f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(playAgainBtn.onClick, hud.OnPlayAgainClicked);
            var vicMenuBtn = CreateUIButton("VictoryMenuBtn", vicPanel.transform, "MAIN MENU", new Color(0.32f, 0.42f, 0.64f), 24);
            SetAnchored(vicMenuBtn.GetComponent<RectTransform>(), new Vector2(0.61f, 0.22f), new Vector2(230f, 54f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(vicMenuBtn.onClick, hud.OnMainMenuClicked);
            vicPanel.SetActive(false);
            hud.victoryPanel = vicPanel;
        }

        private static void AddInteractionPrompt(Transform parent, string promptText, Vector2 zoneSize)
        {
            var go = new GameObject("InteractionPromptZone");
            go.transform.SetParent(parent, false);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = zoneSize;
            var zone = go.AddComponent<InteractionPromptZone>();
            zone.promptText = promptText;
        }

        private static GameObject CreateSettingsModal(Transform parent)
        {
            var modal = CreateUIImage("SettingsModal", parent, null, new Color(0.07f, 0.08f, 0.15f, 0.97f));
            SetAnchored(modal.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(620f, 450f));
            var ui = modal.gameObject.AddComponent<SettingsPanelUI>();

            var header = CreateUIText("SettingsTitle", modal.transform, "SETTINGS — AUDIO & DISPLAY", 28, FontStyle.Bold, new Color(1f, 0.86f, 0.34f));
            SetAnchored(header.rectTransform, new Vector2(0.5f, 0.90f), new Vector2(560f, 44f));
            AddOutline(header.gameObject, Color.black, 2f);

            (ui.masterSlider, ui.masterValueText) = CreateSettingsSliderRow(modal.transform, "Master Volume", 0.76f, new Color(1f, 0.78f, 0.28f));
            (ui.bgmSlider, ui.bgmValueText) = CreateSettingsSliderRow(modal.transform, "Music (BGM)", 0.64f, new Color(0.42f, 0.84f, 1f));
            (ui.sfxSlider, ui.sfxValueText) = CreateSettingsSliderRow(modal.transform, "Sound Effects", 0.52f, new Color(0.55f, 1f, 0.55f));
            (ui.ambienceSlider, ui.ambienceValueText) = CreateSettingsSliderRow(modal.transform, "Dungeon Ambience", 0.40f, new Color(0.82f, 0.58f, 1f));

            var muteBtn = CreateUIButton("SettingsMuteBtn", modal.transform, "MUTE ALL: OFF", new Color(0.26f, 0.32f, 0.46f), 17);
            SetAnchored(muteBtn.GetComponent<RectTransform>(), new Vector2(0.28f, 0.26f), new Vector2(210f, 42f));
            ui.muteButtonText = muteBtn.GetComponentInChildren<Text>();
            UnityEditor.Events.UnityEventTools.AddPersistentListener(muteBtn.onClick, ui.OnToggleMuteClicked);

            var fsBtn = CreateUIButton("SettingsFullscreenBtn", modal.transform, "DISPLAY: FULLSCREEN", new Color(0.26f, 0.32f, 0.46f), 16);
            SetAnchored(fsBtn.GetComponent<RectTransform>(), new Vector2(0.72f, 0.26f), new Vector2(220f, 42f));
            ui.fullscreenButtonText = fsBtn.GetComponentInChildren<Text>();
            UnityEditor.Events.UnityEventTools.AddPersistentListener(fsBtn.onClick, ui.OnToggleFullscreenClicked);

            var testBtn = CreateUIButton("TestSfxBtn", modal.transform, "TEST SOUND", new Color(0.24f, 0.52f, 0.42f), 18);
            SetAnchored(testBtn.GetComponent<RectTransform>(), new Vector2(0.32f, 0.12f), new Vector2(180f, 44f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(testBtn.onClick, ui.OnTestSfxClicked);

            var closeBtn = CreateUIButton("CloseSettingsBtn", modal.transform, "BACK / CLOSE", new Color(0.88f, 0.45f, 0.16f), 19);
            SetAnchored(closeBtn.GetComponent<RectTransform>(), new Vector2(0.68f, 0.12f), new Vector2(190f, 44f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(closeBtn.onClick, ui.OnCloseClicked);

            return modal.gameObject;
        }

        private static (Slider, Text) CreateSettingsSliderRow(Transform parent, string label, float anchorY, Color fillColor)
        {
            var lbl = CreateUIText($"{label}Label", parent, label, 18, FontStyle.Bold, Color.white);
            lbl.alignment = TextAnchor.MiddleLeft;
            SetAnchored(lbl.rectTransform, new Vector2(0.23f, anchorY), new Vector2(210f, 34f));

            var sliderGo = new GameObject($"{label}Slider");
            sliderGo.transform.SetParent(parent, false);
            var srt = sliderGo.AddComponent<RectTransform>();
            SetAnchored(srt, new Vector2(0.61f, anchorY), new Vector2(235f, 24f));

            var bg = CreateUIImage("Background", sliderGo.transform, null, new Color(0.18f, 0.20f, 0.30f, 1f));
            StretchFull(bg.rectTransform);

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var fart = fillArea.AddComponent<RectTransform>();
            StretchFull(fart);
            var fill = CreateUIImage("Fill", fillArea.transform, null, fillColor);
            StretchFull(fill.rectTransform);

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderGo.transform, false);
            var hart = handleArea.AddComponent<RectTransform>();
            StretchFull(hart);
            var handle = CreateUIImage("Handle", handleArea.transform, null, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(18f, 28f);

            var slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            var valTxt = CreateUIText($"{label}Value", parent, "80%", 18, FontStyle.Bold, new Color(0.95f, 0.92f, 0.65f));
            valTxt.alignment = TextAnchor.MiddleRight;
            SetAnchored(valTxt.rectTransform, new Vector2(0.88f, anchorY), new Vector2(72f, 34f));

            return (slider, valTxt);
        }

        private static GameObject CreateOverlayPanel(string name, Transform parent, string heading, Color headingColor)
        {
            var panel = CreateUIImage(name, parent, null, new Color(0.05f, 0.06f, 0.12f, 0.86f));
            StretchFull(panel.rectTransform);
            var title = CreateUIText("Heading", panel.transform, heading, 54, FontStyle.Bold, headingColor);
            SetAnchored(title.rectTransform, new Vector2(0.5f, 0.76f), new Vector2(760f, 80f));
            AddOutline(title.gameObject, Color.black, 3f);
            return panel.gameObject;
        }

        private static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void EnsureEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private static Image CreateUIImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        private static Text CreateUIText(string name, Transform parent, string content, int size, FontStyle style, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            return txt;
        }

        private static Button CreateUIButton(string name, Transform parent, string label, Color bgColor, int fontSize)
        {
            var img = CreateUIImage(name, parent, null, bgColor);
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = bgColor;
            colors.highlightedColor = bgColor * 1.18f;
            colors.pressedColor = bgColor * 0.85f;
            btn.colors = colors;

            var txt = CreateUIText("Label", img.transform, label, fontSize, FontStyle.Bold, Color.white);
            StretchFull(txt.rectTransform);
            AddOutline(txt.gameObject, Color.black, 1.5f);
            return btn;
        }

        private static void AddOutline(GameObject go, Color color, float dist)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(dist, -dist);
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetAnchored(RectTransform rt, Vector2 anchor, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }

        private static void SetTopLeft(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesRoot}/{GameManager.SceneMainMenu}.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/{GameManager.SceneIntroCutscene}.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/{GameManager.SceneArea1}.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/{GameManager.SceneArea2}.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/{GameManager.SceneArea3}.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/{GameManager.SceneArea4}.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/{GameManager.SceneArea5}.unity", true)
            };
        }
    }
}
