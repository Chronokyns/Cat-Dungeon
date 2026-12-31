using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PawsAndPanic.EditorTools
{
    /// <summary>
    /// Automated QA verification script for PAWS & PANIC.
    /// Checks all scenes for missing scripts, missing sprites, broken references, enemy coverage, and boss wiring.
    /// </summary>
    public static class PawsAndPanicValidator
    {
        [MenuItem("Paws & Panic/3. Run QA Scene & Asset Verification")]
        public static void ValidateAll()
        {
            var errors = new List<string>();
            string[] scenes =
            {
                $"Assets/Scenes/{GameManager.SceneMainMenu}.unity",
                $"Assets/Scenes/{GameManager.SceneIntroCutscene}.unity",
                $"Assets/Scenes/{GameManager.SceneArea1}.unity",
                $"Assets/Scenes/{GameManager.SceneArea2}.unity",
                $"Assets/Scenes/{GameManager.SceneArea3}.unity",
                $"Assets/Scenes/{GameManager.SceneArea4}.unity",
                $"Assets/Scenes/{GameManager.SceneArea5}.unity"
            };

            int totalSlimes = 0, totalRats = 0, totalChickens = 0, totalDogs = 0, totalCerberus = 0, totalGearPickups = 0;
            int totalLightingZones = 0, totalSecretChambers = 0, totalWaterPools = 0;

            foreach (var scenePath in scenes)
            {
                if (!File.Exists(Path.GetFullPath(scenePath)))
                {
                    Debug.Log($"[PawsAndPanic QA] Scene '{scenePath}' not built yet — running BuildAll() first...");
                    PawsAndPanicSceneBuilder.BuildAll();
                    break;
                }
            }

            foreach (var scenePath in scenes)
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                if (!scene.IsValid())
                {
                    errors.Add($"Invalid scene: {scenePath}");
                    continue;
                }

                // 1. Check for any missing scripts on any GameObject
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                    {
                        var comps = tr.GetComponents<Component>();
                        foreach (var c in comps)
                        {
                            if (c == null) errors.Add($"{scenePath}: Missing script on '{tr.name}'");
                        }
                    }
                }

                // 2. Check all SpriteRenderers have valid sprites
                foreach (var sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
                {
                    if (sr.sprite == null) errors.Add($"{scenePath}: Null sprite on SpriteRenderer '{sr.name}'");
                }

                // 3. Check EventSystem exists
                if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
                {
                    errors.Add($"{scenePath}: Missing EventSystem");
                }

                // 4. Scene-specific assertions
                if (scene.name == GameManager.SceneMainMenu)
                {
                    var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
                    if (menu == null) errors.Add("MainMenu: Missing MainMenuController");
                    else
                    {
                        if (menu.continueButton == null) errors.Add("MainMenu: Missing Continue button");
                        if (menu.settingsPanel == null) errors.Add("MainMenu: Missing Settings panel");
                    }
                    var buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include);
                    if (buttons.Length < 10) errors.Add($"MainMenu: Expected >= 10 UI buttons, found {buttons.Length}");
                }
                else if (scene.name == GameManager.SceneIntroCutscene)
                {
                    var cut = UnityEngine.Object.FindAnyObjectByType<IntroCutsceneController>();
                    if (cut == null) errors.Add("IntroCutscene: Missing IntroCutsceneController");
                    else
                    {
                        if (cut.maxSleepSprite == null || cut.maxIdleSprite == null || cut.maxFallSprite == null || cut.maxHurtSprite == null || cut.maxDungeonStandSprite == null)
                            errors.Add("IntroCutscene: Missing Max cutscene sprites");
                        if (cut.portalCrackRenderer == null || cut.portalCrackRenderer.sprite == null)
                            errors.Add("IntroCutscene: Missing PortalCrack renderer/sprite");
                        if (cut.skipButton == null) errors.Add("IntroCutscene: Missing Skip button");
                        if (cut.cozyHouseGroup == null || cut.dungeonArrivalGroup == null)
                            errors.Add("IntroCutscene: Missing CozyHouseGroup or DungeonArrivalGroup");
                    }
                    if (UnityEngine.Object.FindAnyObjectByType<MaxPlayerController>() != null)
                        errors.Add("IntroCutscene: Must be non-playable (found MaxPlayerController!)");
                }
                else
                {
                    var max = UnityEngine.Object.FindAnyObjectByType<MaxPlayerController>();
                    if (max == null) errors.Add($"{scene.name}: Missing MaxPlayerController");
                    else
                    {
                        if (max.pawSlashHitbox == null) errors.Add($"{scene.name}: Max missing pawSlashHitbox");
                        if (max.spriteAnimator == null || max.spriteAnimator.idleSprite == null) errors.Add($"{scene.name}: Max missing SpriteAnimator/idleSprite");
                        if (max.spriteAnimator != null)
                        {
                            if (max.spriteAnimator.walkSprites == null || max.spriteAnimator.walkSprites.Length < 2) errors.Add($"{scene.name}: Max missing 2-legged walkSprites");
                            if (max.spriteAnimator.runSprites == null || max.spriteAnimator.runSprites.Length < 2) errors.Add($"{scene.name}: Max missing 4-legged runSprites");
                            if (max.spriteAnimator.jumpSprite == null) errors.Add($"{scene.name}: Max missing jumpSprite");
                            if (max.spriteAnimator.fallSprite == null) errors.Add($"{scene.name}: Max missing fallSprite");
                            if (max.spriteAnimator.attackSprite == null) errors.Add($"{scene.name}: Max missing attackSprite");
                            if (max.spriteAnimator.hurtSprite == null) errors.Add($"{scene.name}: Max missing hurtSprite");
                            if (max.spriteAnimator.deathSprite == null) errors.Add($"{scene.name}: Max missing deathSprite");
                            if (max.spriteAnimator.dashSprite == null) errors.Add($"{scene.name}: Max missing dashSprite");
                            if (max.spriteAnimator.rollSprite == null) errors.Add($"{scene.name}: Max missing rollSprite");
                        }
                    }

                    var hud = UnityEngine.Object.FindAnyObjectByType<GameHUD>();
                    if (hud == null) errors.Add($"{scene.name}: Missing GameHUD");
                    else
                    {
                        if (hud.heartImages == null || hud.heartImages.Length != GameManager.MaxPlayerHealthCap)
                            errors.Add($"{scene.name}: HUD heart images count mismatch");
                        if (hud.collarIcon == null || hud.clawCharmIcon == null || hud.scarfIcon == null || hud.catnipIcon == null)
                            errors.Add($"{scene.name}: HUD missing dungeon gear icons");
                        if (hud.pauseSettingsPanel == null)
                            errors.Add($"{scene.name}: HUD missing Pause Settings panel");
                        if (hud.catnipBarRoot == null || hud.interactionPromptRoot == null)
                            errors.Add($"{scene.name}: HUD missing Catnip bar or Interaction Prompt pill");
                    }

                    var dlg = UnityEngine.Object.FindAnyObjectByType<DialogueManager>();
                    if (dlg == null || dlg.dialoguePanelRoot == null) errors.Add($"{scene.name}: Missing DialogueManager/dialoguePanelRoot");

                    var portal = UnityEngine.Object.FindAnyObjectByType<LevelExitPortal>(FindObjectsInactive.Include);
                    if (portal == null) errors.Add($"{scene.name}: Missing LevelExitPortal");

                    totalSlimes += UnityEngine.Object.FindObjectsByType<SlimeEnemy>(FindObjectsInactive.Include).Length;
                    totalRats += UnityEngine.Object.FindObjectsByType<RatEnemy>(FindObjectsInactive.Include).Length;
                    totalChickens += UnityEngine.Object.FindObjectsByType<ChickenEnemy>(FindObjectsInactive.Include).Length;
                    totalDogs += UnityEngine.Object.FindObjectsByType<DogEnemy>(FindObjectsInactive.Include).Length;
                    totalCerberus += UnityEngine.Object.FindObjectsByType<CerberusBoss>(FindObjectsInactive.Include).Length;
                    totalGearPickups += UnityEngine.Object.FindObjectsByType<DungeonGearPickup>(FindObjectsInactive.Include).Length;
                    totalLightingZones += UnityEngine.Object.FindObjectsByType<LightingZone2D>(FindObjectsInactive.Include).Length;
                    totalSecretChambers += UnityEngine.Object.FindObjectsByType<SecretChamberWall>(FindObjectsInactive.Include).Length;
                    totalWaterPools += UnityEngine.Object.FindObjectsByType<UndergroundWater>(FindObjectsInactive.Include).Length;

                    if (scene.name == GameManager.SceneArea5)
                    {
                        var boss = UnityEngine.Object.FindAnyObjectByType<CerberusBoss>(FindObjectsInactive.Include);
                        if (boss == null) errors.Add("Area5: Missing CerberusBoss");
                        else
                        {
                            if (boss.victoryPortalToActivate == null) errors.Add("Area5: Cerberus missing victoryPortalToActivate");
                            if (boss.fireballPrefab == null) errors.Add("Area5: Cerberus missing fireballPrefab");
                        }
                        var trigger = UnityEngine.Object.FindAnyObjectByType<BossArenaTrigger>(FindObjectsInactive.Include);
                        if (trigger == null || trigger.boss == null) errors.Add("Area5: Missing/unwired BossArenaTrigger");
                    }
                }
            }

            if (totalSlimes == 0) errors.Add("Global: No SlimeEnemy placed in any level");
            if (totalRats == 0) errors.Add("Global: No RatEnemy placed in any level");
            if (totalChickens == 0) errors.Add("Global: No ChickenEnemy placed in any level");
            if (totalDogs == 0) errors.Add("Global: No DogEnemy placed in any level");
            if (totalCerberus == 0) errors.Add("Global: No CerberusBoss placed in Level 3");
            if (totalGearPickups < 5) errors.Add($"Global: Expected >= 5 DungeonGearPickups across levels, found {totalGearPickups}");
            if (totalLightingZones < 6) errors.Add($"Global: Expected >= 6 LightingZone2D regions, found {totalLightingZones}");
            if (totalSecretChambers < 2) errors.Add($"Global: Expected >= 2 hidden chambers, found {totalSecretChambers}");
            if (totalWaterPools < 3) errors.Add($"Global: Expected >= 3 underground water pools, found {totalWaterPools}");

            if (EditorBuildSettings.scenes.Length != 7)
            {
                errors.Add($"BuildSettings: Expected 7 scenes (MainMenu + IntroCutscene + 5 Dungeon Areas), found {EditorBuildSettings.scenes.Length}");
            }

            if (errors.Count > 0)
            {
                string summary = string.Join("\n - ", errors);
                Debug.LogError($"[PawsAndPanic QA] FAILED with {errors.Count} issue(s):\n - {summary}");
                throw new Exception($"QA validation failed with {errors.Count} error(s).");
            }

            EditorSceneManager.OpenScene($"Assets/Scenes/{GameManager.SceneMainMenu}.unity", OpenSceneMode.Single);
            Debug.Log($"[PawsAndPanic QA] PASSED! All 7 scenes (MainMenu + Intro + 5 Connected Dungeon Areas) verified clean. LightZones:{totalLightingZones}, HiddenChambers:{totalSecretChambers}, WaterPools:{totalWaterPools}, GearPickups:{totalGearPickups}. Enemies -> Slimes:{totalSlimes}, Rats:{totalRats}, Chickens:{totalChickens}, Dogs:{totalDogs}, Cerberus:{totalCerberus}.");
        }
    }
}
