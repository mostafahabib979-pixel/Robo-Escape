using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class RoboEscapeSetup
{
    static RoboEscapeSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists("Assets/Scenes/MainMenu.unity"))
            {
                BuildAll();
            }
        };
    }

    private const string SpritesPath = "Assets/Sprites";
    private const string AnimPath = "Assets/Animations";
    private const string MatPath = "Assets/Materials";
    private const string ParticlePath = "Assets/Particles";
    private const string PrefabPath = "Assets/Prefabs";
    private const string UIPrefabPath = "Assets/Prefabs/UI";
    private const string ScenePath = "Assets/Scenes";
    private const string AudioPath = "Assets/Audio";

    [MenuItem("Tools/Robo-Escape/Build Complete Project (Mouse Only)")]
    public static void BuildAll()
    {
        EnsureFolders();
        SetupTagManager();
        SetupAndSliceSprites();
        Material spriteLitMat = SetupMaterials(out Material particleMat);
        SetupAnimations();
        CreateParticlePrefabs(particleMat);
        CreateGameplayAndUIPrefabs(spriteLitMat, particleMat);
        CreateAllScenes(spriteLitMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Check activeInputHandler in ProjectSettings
        int inputMode = GetActiveInputHandler();
        if (inputMode == 1)
        {
            SetActiveInputHandler(2); // Switch to Both
            EditorUtility.DisplayDialog(
                "Robo-Escape Build Complete!",
                "All Sorting Layers, Sprites, Animations, Particles, Prefabs, and 5 Scenes have been created!\n\n" +
                "IMPORTANT: Active Input Handling was switched to 'Both' so keyboard controls work.\n" +
                "Please restart Unity once (or click Edit > Project Settings > Player > Active Input Handling) if controls don't respond immediately, then open MainMenu and press Play!",
                "OK"
            );
        }
        else
        {
            EditorUtility.DisplayDialog(
                "Robo-Escape Build Complete!",
                "All Sorting Layers, Sprites, Animations, Particles, Prefabs, and 5 Scenes are ready!\n\n" +
                "Open Assets/Scenes/MainMenu.unity and click Play to test!",
                "OK"
            );
        }
    }

    private static void EnsureFolders()
    {
        string[] dirs = { AnimPath, MatPath, ParticlePath, PrefabPath, UIPrefabPath, ScenePath };
        foreach (string d in dirs)
        {
            if (!Directory.Exists(d)) Directory.CreateDirectory(d);
        }
    }

    // ---------- 1. TAGS, LAYERS & SORTING LAYERS ----------
    private static void SetupTagManager()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return;

        SerializedObject tagManager = new SerializedObject(assets[0]);

        // Tags
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        string[] requiredTags = { "Enemy", "Projectile", "Hazard" };
        foreach (string t in requiredTags)
        {
            bool exists = false;
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == t) { exists = true; break; }
            }
            if (!exists)
            {
                tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
                tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = t;
            }
        }

        // Layer "Ground"
        SerializedProperty layersProp = tagManager.FindProperty("layers");
        bool hasGround = false;
        int emptyIdx = -1;
        for (int i = 6; i < layersProp.arraySize; i++)
        {
            string val = layersProp.GetArrayElementAtIndex(i).stringValue;
            if (val == "Ground") { hasGround = true; break; }
            if (string.IsNullOrEmpty(val) && emptyIdx == -1) emptyIdx = i;
        }
        if (!hasGround && emptyIdx != -1)
        {
            layersProp.GetArrayElementAtIndex(emptyIdx).stringValue = "Ground";
        }

        // Sorting Layers
        SerializedProperty sortingProp = tagManager.FindProperty("m_SortingLayers");
        string[] requiredSorting = { "Background", "Platforms", "Hazards", "Items", "Characters", "Projectiles", "Particles", "UI" };
        foreach (string s in requiredSorting)
        {
            bool exists = false;
            for (int i = 0; i < sortingProp.arraySize; i++)
            {
                if (sortingProp.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == s)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                int newIdx = sortingProp.arraySize;
                sortingProp.InsertArrayElementAtIndex(newIdx);
                SerializedProperty elem = sortingProp.GetArrayElementAtIndex(newIdx);
                elem.FindPropertyRelative("name").stringValue = s;
                elem.FindPropertyRelative("uniqueID").intValue = Mathf.Abs(s.GetHashCode()) + newIdx + 100;
            }
        }

        tagManager.ApplyModifiedProperties();
    }

    private static int GetActiveInputHandler()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0) return 2;
        SerializedObject ps = new SerializedObject(assets[0]);
        SerializedProperty prop = ps.FindProperty("activeInputHandler");
        return prop != null ? prop.intValue : 2;
    }

    private static void SetActiveInputHandler(int val)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0) return;
        SerializedObject ps = new SerializedObject(assets[0]);
        SerializedProperty prop = ps.FindProperty("activeInputHandler");
        if (prop != null)
        {
            prop.intValue = val;
            ps.ApplyModifiedProperties();
        }
    }

    // ---------- 2. SPRITE IMPORT & GRID SLICING ----------
    private static void SetupAndSliceSprites()
    {
        SliceGridSheet($"{SpritesPath}/Player_Sheet.png", "Player_Sheet", 4, 3, 64);
        SliceGridSheet($"{SpritesPath}/Enemy_Sheet.png", "Enemy_Sheet", 4, 1, 64);
        SliceGridSheet($"{SpritesPath}/Environment_Sheet.png", "Environment_Sheet", 4, 2, 64);
        SliceGridSheet($"{SpritesPath}/Items_Sheet.png", "Items_Sheet", 4, 2, 64);

        string[] singles = {
            "LaserProjectile.png", "ParticleGlow.png", "FactoryBackground.png",
            "UI_HeartFull.png", "UI_HeartEmpty.png", "UI_BatteryIcon.png",
            "UI_Button.png", "UI_Panel.png"
        };

        foreach (string file in singles)
        {
            string full = $"{SpritesPath}/{file}";
            TextureImporter ti = AssetImporter.GetAtPath(full) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 64f;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            if (file == "UI_Button.png" || file == "UI_Panel.png")
            {
                ti.spriteBorder = new Vector4(18, 18, 18, 18);
            }
            ti.SaveAndReimport();
        }
    }

    private static void SliceGridSheet(string path, string baseName, int cols, int rows, int cellSize)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 64f;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(ti);
        if (dataProvider == null) return;

        dataProvider.InitSpriteEditorDataProvider();

        List<SpriteRect> rects = new List<SpriteRect>();
        int totalH = rows * cellSize;
        int index = 0;

        // Top-to-bottom, left-to-right naming matches Unity Grid Slice order
        for (int r = 0; r < rows; r++)
        {
            int unityY = totalH - (r + 1) * cellSize;
            for (int c = 0; c < cols; c++)
            {
                SpriteRect sr = new SpriteRect
                {
                    name = $"{baseName}_{index}",
                    spriteID = GUID.Generate(),
                    rect = new Rect(c * cellSize, unityY, cellSize, cellSize),
                    pivot = new Vector2(0.5f, 0.5f),
                    alignment = SpriteAlignment.Center
                };
                rects.Add(sr);
                index++;
            }
        }

        dataProvider.SetSpriteRects(rects.ToArray());
        dataProvider.Apply();
        ti.SaveAndReimport();
    }

    // ---------- 3. MATERIALS ----------
    private static Material SetupMaterials(out Material particleMat)
    {
        // Sprite Lit Default (from URP package)
        Material urpSpriteLit = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat"
        );
        Material spriteLitMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatPath}/SpriteLitMat.mat");
        if (spriteLitMat == null)
        {
            spriteLitMat = urpSpriteLit != null
                ? new Material(urpSpriteLit)
                : new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default"));
            AssetDatabase.CreateAsset(spriteLitMat, $"{MatPath}/SpriteLitMat.mat");
        }

        // Particle Glow Material
        Material urpParticle = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat"
        );
        particleMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatPath}/ParticleGlowMat.mat");
        if (particleMat == null)
        {
            particleMat = urpParticle != null
                ? new Material(urpParticle)
                : new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(particleMat, $"{MatPath}/ParticleGlowMat.mat");
        }
        Texture2D glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SpritesPath}/ParticleGlow.png");
        if (glowTex != null)
        {
            if (particleMat.HasProperty("_BaseMap")) particleMat.SetTexture("_BaseMap", glowTex);
            if (particleMat.HasProperty("_MainTex")) particleMat.SetTexture("_MainTex", glowTex);
        }
        EditorUtility.SetDirty(particleMat);

        return spriteLitMat;
    }

    // ---------- 4. ANIMATIONS & ANIMATOR CONTROLLERS ----------
    private static void SetupAnimations()
    {
        Sprite[] p = LoadSprites($"{SpritesPath}/Player_Sheet.png");
        AnimationClip pIdle = CreateSpriteClip($"{AnimPath}/Player_Idle.anim", new[] { p[0], p[1], p[2], p[3] }, 6f, true);
        AnimationClip pRun  = CreateSpriteClip($"{AnimPath}/Player_Run.anim",  new[] { p[4], p[5], p[6], p[7] }, 10f, true);
        AnimationClip pJump = CreateSpriteClip($"{AnimPath}/Player_Jump.anim", new[] { p[8], p[9], p[10], p[11] }, 8f, false);

        AnimatorController pCtrl = AnimatorController.CreateAnimatorControllerAtPath($"{AnimPath}/Player.controller");
        pCtrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        pCtrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine pSm = pCtrl.layers[0].stateMachine;
        AnimatorState sIdle = pSm.AddState("Idle"); sIdle.motion = pIdle;
        AnimatorState sRun  = pSm.AddState("Run");  sRun.motion = pRun;
        AnimatorState sJump = pSm.AddState("Jump"); sJump.motion = pJump;
        pSm.defaultState = sIdle;

        var tIdleRun = sIdle.AddTransition(sRun); tIdleRun.hasExitTime = false; tIdleRun.duration = 0f;
        tIdleRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        var tRunIdle = sRun.AddTransition(sIdle); tRunIdle.hasExitTime = false; tRunIdle.duration = 0f;
        tRunIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        var tAnyJump = pSm.AddAnyStateTransition(sJump); tAnyJump.hasExitTime = false; tAnyJump.duration = 0f;
        tAnyJump.canTransitionToSelf = false;
        tAnyJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");

        var tJumpIdle = sJump.AddTransition(sIdle); tJumpIdle.hasExitTime = false; tJumpIdle.duration = 0f;
        tJumpIdle.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        tJumpIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        var tJumpRun = sJump.AddTransition(sRun); tJumpRun.hasExitTime = false; tJumpRun.duration = 0f;
        tJumpRun.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        tJumpRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        // Enemy Animator
        Sprite[] e = LoadSprites($"{SpritesPath}/Enemy_Sheet.png");
        AnimationClip ePatrol = CreateSpriteClip($"{AnimPath}/Enemy_Patrol.anim", new[] { e[0], e[1], e[2], e[3] }, 8f, true);
        AnimatorController eCtrl = AnimatorController.CreateAnimatorControllerAtPath($"{AnimPath}/Enemy.controller");
        AnimatorState eState = eCtrl.layers[0].stateMachine.AddState("Patrol");
        eState.motion = ePatrol;
        eCtrl.layers[0].stateMachine.defaultState = eState;

        // Battery Animator
        Sprite[] items = LoadSprites($"{SpritesPath}/Items_Sheet.png");
        AnimationClip bPulse = CreateSpriteClip($"{AnimPath}/Battery_Pulse.anim", new[] { items[0], items[1], items[2], items[3] }, 6f, true);
        AnimatorController bCtrl = AnimatorController.CreateAnimatorControllerAtPath($"{AnimPath}/Battery.controller");
        AnimatorState bState = bCtrl.layers[0].stateMachine.AddState("Pulse");
        bState.motion = bPulse;
        bCtrl.layers[0].stateMachine.defaultState = bState;

        // Portal Animator
        AnimationClip portLocked = CreateSpriteClip($"{AnimPath}/Portal_Locked.anim", new[] { items[4] }, 1f, true);
        AnimationClip portOpen   = CreateSpriteClip($"{AnimPath}/Portal_Open.anim",   new[] { items[5], items[6], items[7] }, 8f, true);
        AnimatorController portCtrl = AnimatorController.CreateAnimatorControllerAtPath($"{AnimPath}/Portal.controller");
        portCtrl.AddParameter("IsOpen", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine portSm = portCtrl.layers[0].stateMachine;
        AnimatorState sLocked = portSm.AddState("Locked"); sLocked.motion = portLocked;
        AnimatorState sOpen   = portSm.AddState("Open");   sOpen.motion = portOpen;
        portSm.defaultState = sLocked;

        var tOpen = sLocked.AddTransition(sOpen); tOpen.hasExitTime = false; tOpen.duration = 0f;
        tOpen.AddCondition(AnimatorConditionMode.If, 0f, "IsOpen");
    }

    private static AnimationClip CreateSpriteClip(string path, Sprite[] frames, float fps, bool loop)
    {
        AnimationClip clip = new AnimationClip { frameRate = fps };
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        }
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    // ---------- 5. PARTICLE PREFABS ----------
    private static void CreateParticlePrefabs(Material particleMat)
    {
        CreateBurstParticle($"{ParticlePath}/HitSparks.prefab", particleMat, new Color(0.25f, 0.9f, 1f), 14, 0.3f, 3.5f);
        CreateBurstParticle($"{ParticlePath}/ExplosionFX.prefab", particleMat, new Color(1f, 0.45f, 0.15f), 25, 0.45f, 5f);
        CreateBurstParticle($"{ParticlePath}/PickupFX.prefab", particleMat, new Color(0.35f, 1f, 0.55f), 18, 0.4f, 4f);

        // Ambient Dust
        GameObject dust = new GameObject("AmbientDust");
        ParticleSystem ps = dust.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 4f;
        main.startSpeed = 0.35f;
        main.startSize = 0.15f;
        main.startColor = new Color(0.6f, 0.9f, 1f, 0.35f);
        var emission = ps.emission;
        emission.rateOverTime = 12f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(24f, 10f, 1f);
        var renderer = dust.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = particleMat;
        renderer.sortingLayerName = "Particles";
        PrefabUtility.SaveAsPrefabAsset(dust, $"{ParticlePath}/AmbientDust.prefab");
        Object.DestroyImmediate(dust);
    }

    private static void CreateBurstParticle(string path, Material mat, Color col, int count, float life, float speed)
    {
        GameObject go = new GameObject(Path.GetFileNameWithoutExtension(path));
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = life;
        main.startSpeed = speed;
        main.startSize = 0.25f;
        main.startColor = col;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.2f;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.sortingLayerName = "Particles";
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    // ---------- 6. GAMEPLAY & UI PREFABS ----------
    private static void CreateGameplayAndUIPrefabs(Material spriteLitMat, Material particleMat)
    {
        GameObject hitSparks = AssetDatabase.LoadAssetAtPath<GameObject>($"{ParticlePath}/HitSparks.prefab");
        GameObject pickupFX  = AssetDatabase.LoadAssetAtPath<GameObject>($"{ParticlePath}/PickupFX.prefab");

        // 1. LaserProjectile
        GameObject proj = new GameObject("LaserProjectile");
        proj.tag = "Projectile";
        SpriteRenderer projSr = proj.AddComponent<SpriteRenderer>();
        projSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesPath}/LaserProjectile.png");
        projSr.sortingLayerName = "Projectiles";
        projSr.sharedMaterial = spriteLitMat;
        Rigidbody2D projRb = proj.AddComponent<Rigidbody2D>();
        projRb.gravityScale = 0f;
        projRb.freezeRotation = true;
        CircleCollider2D projCol = proj.AddComponent<CircleCollider2D>();
        projCol.isTrigger = true;
        projCol.radius = 0.2f;
        Light2D projLight = proj.AddComponent<Light2D>();
        projLight.lightType = Light2D.LightType.Point;
        projLight.color = new Color(0.2f, 0.9f, 1f);
        projLight.intensity = 1.4f;
        projLight.pointLightOuterRadius = 2.2f;
        Projectile projScript = proj.AddComponent<Projectile>();
        projScript.impactParticlePrefab = hitSparks;
        GameObject projAsset = PrefabUtility.SaveAsPrefabAsset(proj, $"{PrefabPath}/LaserProjectile.prefab");
        Object.DestroyImmediate(proj);

        // 2. EnergyCell
        Sprite[] items = LoadSprites($"{SpritesPath}/Items_Sheet.png");
        GameObject bat = new GameObject("EnergyCell");
        SpriteRenderer batSr = bat.AddComponent<SpriteRenderer>();
        batSr.sprite = items[0];
        batSr.sortingLayerName = "Items";
        batSr.sharedMaterial = spriteLitMat;
        CircleCollider2D batCol = bat.AddComponent<CircleCollider2D>();
        batCol.isTrigger = true;
        batCol.radius = 0.35f;
        Animator batAnim = bat.AddComponent<Animator>();
        batAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{AnimPath}/Battery.controller");
        Light2D batLight = bat.AddComponent<Light2D>();
        batLight.lightType = Light2D.LightType.Point;
        batLight.color = new Color(0.3f, 1f, 0.55f);
        batLight.intensity = 1.3f;
        batLight.pointLightOuterRadius = 2.5f;
        Collectible batScript = bat.AddComponent<Collectible>();
        batScript.pickupParticlePrefab = pickupFX;
        PrefabUtility.SaveAsPrefabAsset(bat, $"{PrefabPath}/EnergyCell.prefab");
        Object.DestroyImmediate(bat);

        // 3. ExitPortal
        GameObject portal = new GameObject("ExitPortal");
        SpriteRenderer portSr = portal.AddComponent<SpriteRenderer>();
        portSr.sprite = items[4];
        portSr.sortingLayerName = "Items";
        portSr.sharedMaterial = spriteLitMat;
        BoxCollider2D portCol = portal.AddComponent<BoxCollider2D>();
        portCol.isTrigger = true;
        portCol.size = new Vector2(0.75f, 0.9f);
        Animator portAnim = portal.AddComponent<Animator>();
        portAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{AnimPath}/Portal.controller");
        Light2D portLight = portal.AddComponent<Light2D>();
        portLight.lightType = Light2D.LightType.Point;
        portLight.color = new Color(1f, 0.25f, 0.25f);
        portLight.intensity = 0.8f;
        portLight.pointLightOuterRadius = 3.2f;
        ParticleSystem portPs = portal.AddComponent<ParticleSystem>();
        var pMain = portPs.main;
        pMain.playOnAwake = false;
        pMain.startLifetime = 1.0f;
        pMain.startSpeed = 1.0f;
        pMain.startSize = 0.2f;
        pMain.startColor = new Color(0.25f, 0.95f, 1f);
        var pEm = portPs.emission; pEm.rateOverTime = 16f;
        var pShape = portPs.shape; pShape.shapeType = ParticleSystemShapeType.Circle; pShape.radius = 0.4f;
        var pRen = portal.GetComponent<ParticleSystemRenderer>();
        pRen.sharedMaterial = particleMat;
        pRen.sortingLayerName = "Particles";
        ExitPortal portScript = portal.AddComponent<ExitPortal>();
        portScript.portalLight = portLight;
        portScript.portalParticles = portPs;
        PrefabUtility.SaveAsPrefabAsset(portal, $"{PrefabPath}/ExitPortal.prefab");
        Object.DestroyImmediate(portal);

        // 4. EnemyGuard
        Sprite[] enemySprites = LoadSprites($"{SpritesPath}/Enemy_Sheet.png");
        GameObject enemy = new GameObject("EnemyGuard");
        enemy.tag = "Enemy";
        SpriteRenderer enSr = enemy.AddComponent<SpriteRenderer>();
        enSr.sprite = enemySprites[0];
        enSr.sortingLayerName = "Characters";
        enSr.sharedMaterial = spriteLitMat;
        Rigidbody2D enRb = enemy.AddComponent<Rigidbody2D>();
        enRb.gravityScale = 2f;
        enRb.freezeRotation = true;
        BoxCollider2D enCol = enemy.AddComponent<BoxCollider2D>();
        enCol.size = new Vector2(0.65f, 0.72f);
        Animator enAnim = enemy.AddComponent<Animator>();
        enAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{AnimPath}/Enemy.controller");
        Light2D enLight = enemy.AddComponent<Light2D>();
        enLight.lightType = Light2D.LightType.Point;
        enLight.color = new Color(1f, 0.25f, 0.25f);
        enLight.intensity = 1.0f;
        enLight.pointLightOuterRadius = 2.0f;
        enemy.AddComponent<EnemyPatrol>();
        PrefabUtility.SaveAsPrefabAsset(enemy, $"{PrefabPath}/EnemyGuard.prefab");
        Object.DestroyImmediate(enemy);

        // 5. ElectricHazard
        Sprite[] env = LoadSprites($"{SpritesPath}/Environment_Sheet.png");
        GameObject haz = new GameObject("ElectricHazard");
        haz.tag = "Hazard";
        SpriteRenderer hazSr = haz.AddComponent<SpriteRenderer>();
        hazSr.sprite = env[3];
        hazSr.sortingLayerName = "Hazards";
        hazSr.sharedMaterial = spriteLitMat;
        BoxCollider2D hazCol = haz.AddComponent<BoxCollider2D>();
        hazCol.isTrigger = true;
        hazCol.size = new Vector2(0.85f, 0.45f);
        hazCol.offset = new Vector2(0f, -0.15f);
        Light2D hazLight = haz.AddComponent<Light2D>();
        hazLight.lightType = Light2D.LightType.Point;
        hazLight.color = new Color(1f, 0.35f, 0.15f);
        hazLight.intensity = 1.1f;
        hazLight.pointLightOuterRadius = 1.8f;
        haz.AddComponent<Hazard>();
        PrefabUtility.SaveAsPrefabAsset(haz, $"{PrefabPath}/ElectricHazard.prefab");
        Object.DestroyImmediate(haz);

        // 6. Player
        Sprite[] playerSprites = LoadSprites($"{SpritesPath}/Player_Sheet.png");
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        SpriteRenderer plSr = player.AddComponent<SpriteRenderer>();
        plSr.sprite = playerSprites[0];
        plSr.sortingLayerName = "Characters";
        plSr.sharedMaterial = spriteLitMat;
        Rigidbody2D plRb = player.AddComponent<Rigidbody2D>();
        plRb.gravityScale = 2.5f;
        plRb.freezeRotation = true;
        plRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        BoxCollider2D plCol = player.AddComponent<BoxCollider2D>();
        plCol.size = new Vector2(0.45f, 0.78f);
        plCol.offset = new Vector2(0f, -0.04f);
        Animator plAnim = player.AddComponent<Animator>();
        plAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{AnimPath}/Player.controller");
        Light2D plLight = player.AddComponent<Light2D>();
        plLight.lightType = Light2D.LightType.Point;
        plLight.color = new Color(0.75f, 0.95f, 1f);
        plLight.intensity = 1.5f;
        plLight.pointLightInnerRadius = 0.8f;
        plLight.pointLightOuterRadius = 4.8f;

        GameObject gc = new GameObject("GroundCheck");
        gc.transform.SetParent(player.transform);
        gc.transform.localPosition = new Vector2(0f, -0.44f);

        GameObject fp = new GameObject("FirePoint");
        fp.transform.SetParent(player.transform);
        fp.transform.localPosition = new Vector2(0.45f, 0f);

        PlayerController pc = player.AddComponent<PlayerController>();
        pc.groundCheck = gc.transform;
        pc.groundCheckRadius = 0.16f;
        pc.groundLayer = LayerMask.GetMask("Ground");
        pc.projectilePrefab = projAsset;
        pc.firePoint = fp.transform;
        PrefabUtility.SaveAsPrefabAsset(player, $"{PrefabPath}/Player.prefab");
        Object.DestroyImmediate(player);

        // 7. UI Prefabs: UI_HeartIcon & UI_Button
        GameObject heart = new GameObject("UI_HeartIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        heart.GetComponent<RectTransform>().sizeDelta = new Vector2(38, 38);
        heart.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesPath}/UI_HeartFull.png");
        PrefabUtility.SaveAsPrefabAsset(heart, $"{UIPrefabPath}/UI_HeartIcon.prefab");
        Object.DestroyImmediate(heart);

        GameObject btnObj = CreateButtonObject("UI_Button", "Button", new Vector2(240, 60));
        PrefabUtility.SaveAsPrefabAsset(btnObj, $"{UIPrefabPath}/UI_Button.prefab");
        Object.DestroyImmediate(btnObj);
    }

    // ---------- 7. SCENES ----------
    private static void CreateAllScenes(Material spriteLitMat)
    {
        BuildMenuScene($"{ScenePath}/MainMenu.unity", "ROBO-ESCAPE", "Escape the Dark Factory", "START GAME", "QUIT", false, false);
        BuildGameplayLevel1($"{ScenePath}/Level1.unity", spriteLitMat);
        BuildGameplayLevel2($"{ScenePath}/Level2.unity", spriteLitMat);
        BuildMenuScene($"{ScenePath}/WinScreen.unity", "MISSION COMPLETE!", "You Escaped the Factory!", "PLAY AGAIN", "MAIN MENU", true, false);
        BuildMenuScene($"{ScenePath}/LoseScreen.unity", "SYSTEM FAILURE", "The Guard Bots Caught You", "RETRY LEVEL", "MAIN MENU", false, true);

        // Register all 5 scenes in Build Settings
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene($"{ScenePath}/MainMenu.unity", true),
            new EditorBuildSettingsScene($"{ScenePath}/Level1.unity", true),
            new EditorBuildSettingsScene($"{ScenePath}/Level2.unity", true),
            new EditorBuildSettingsScene($"{ScenePath}/WinScreen.unity", true),
            new EditorBuildSettingsScene($"{ScenePath}/LoseScreen.unity", true),
        };

        EditorSceneManager.OpenScene($"{ScenePath}/MainMenu.unity");
    }

    private static void BuildMenuScene(string sceneFile, string titleText, string subText, string btn1Label, string btn2Label, bool isWin, bool isLose)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera(Vector3.zero, 5.5f, false);
        CreateEventSystem();

        AudioManager am = CreateAudioManager();
        GameObject mcObj = new GameObject("MenuController");
        MenuController mc = mcObj.AddComponent<MenuController>();
        mc.playWinSoundOnStart = isWin;
        mc.playLoseSoundOnStart = isLose;

        Canvas canvas = CreateCanvas();
        // Background Image
        GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvas.transform, false);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        Image bgImg = bg.GetComponent<Image>();
        bgImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesPath}/FactoryBackground.png");
        bgImg.color = new Color(0.55f, 0.6f, 0.75f, 1f);

        // Center Panel
        GameObject panel = CreatePanel(canvas.transform, "MenuPanel", new Vector2(560, 400));
        CreateLabel(panel.transform, "TitleText", titleText, 44, new Vector2(0, 115), isLose ? new Color(1f, 0.35f, 0.35f) : new Color(0.25f, 0.9f, 1f));
        CreateLabel(panel.transform, "SubText", subText, 22, new Vector2(0, 60), Color.white);

        GameObject btn1 = InstantiateUIButton(panel.transform, "PrimaryButton", btn1Label, new Vector2(0, -25));
        GameObject btn2 = InstantiateUIButton(panel.transform, "SecondaryButton", btn2Label, new Vector2(0, -105));

        Button b1 = btn1.GetComponent<Button>();
        Button b2 = btn2.GetComponent<Button>();

        if (!isWin && !isLose)
        {
            UnityEventTools.AddPersistentListener(b1.onClick, new UnityAction(mc.StartGame));
            UnityEventTools.AddPersistentListener(b2.onClick, new UnityAction(mc.QuitGame));
        }
        else if (isWin)
        {
            UnityEventTools.AddPersistentListener(b1.onClick, new UnityAction(mc.StartGame));
            UnityEventTools.AddPersistentListener(b2.onClick, new UnityAction(mc.LoadMainMenu));
        }
        else
        {
            UnityEventTools.AddPersistentListener(b1.onClick, new UnityAction(mc.RetryLastLevel));
            UnityEventTools.AddPersistentListener(b2.onClick, new UnityAction(mc.LoadMainMenu));
        }

        EditorSceneManager.SaveScene(scene, sceneFile);
    }

    private static void BuildGameplayLevel1(string sceneFile, Material spriteLitMat)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CameraFollow cam = CreateCamera(new Vector3(0, 0.5f, -10f), 5.5f, true);
        cam.minX = -1f; cam.maxX = 11f;
        CreateEventSystem();
        CreateAudioManager();

        // Global Light 2D
        CreateGlobalLight(0.32f);
        // Background Tiles
        CreateScrollingBackdrop(spriteLitMat, -10f, 22f);
        // Ambient Dust
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{ParticlePath}/AmbientDust.prefab"));

        Sprite[] env = LoadSprites($"{SpritesPath}/Environment_Sheet.png");
        Transform levelRoot = new GameObject("Environment").transform;
        // Solid Floor (-9..18 at y=-3.5)
        BuildPlatformRow(levelRoot, env[0], spriteLitMat, -9, 18, -3.5f);
        // Boundary Walls
        BuildWallColumn(levelRoot, env[1], spriteLitMat, -9.5f, -2.5f, 5.5f);
        BuildWallColumn(levelRoot, env[1], spriteLitMat, 18.5f, -2.5f, 5.5f);

        // Platforms
        BuildPlatformRow(levelRoot, env[0], spriteLitMat, -2, 2, -1.5f);
        BuildPlatformRow(levelRoot, env[0], spriteLitMat, 4, 8, 0.3f);
        BuildPlatformRow(levelRoot, env[0], spriteLitMat, 11, 16, -1.2f);

        // Wall Lamps
        CreateWallLamp(levelRoot, env[5], spriteLitMat, new Vector2(-4f, 1.8f));
        CreateWallLamp(levelRoot, env[5], spriteLitMat, new Vector2(6f, 2.8f));
        CreateWallLamp(levelRoot, env[5], spriteLitMat, new Vector2(15f, 1.8f));

        // Player
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabPath}/Player.prefab"));
        player.transform.position = new Vector3(-7f, -2.4f, 0f);
        cam.target = player.transform;

        // 4 Batteries
        SpawnPrefab($"{PrefabPath}/EnergyCell.prefab", new Vector3(0f, -0.5f, 0f));
        SpawnPrefab($"{PrefabPath}/EnergyCell.prefab", new Vector3(6f, 1.3f, 0f));
        SpawnPrefab($"{PrefabPath}/EnergyCell.prefab", new Vector3(13.5f, -0.2f, 0f));
        SpawnPrefab($"{PrefabPath}/EnergyCell.prefab", new Vector3(16f, -2.5f, 0f));

        // 2 Guard Bots (slow)
        SpawnEnemyWithWaypoints(new Vector3(5f, -2.55f, 0f), new Vector3(1f, -2.55f, 0f), new Vector3(9f, -2.55f, 0f), 2.2f);
        SpawnEnemyWithWaypoints(new Vector3(13.5f, -0.25f, 0f), new Vector3(11.3f, -0.25f, 0f), new Vector3(15.7f, -0.25f, 0f), 2.0f);

        // Exit Portal
        GameObject portal = SpawnPrefab($"{PrefabPath}/ExitPortal.prefab", new Vector3(17.2f, -2.5f, 0f));

        // GameManager + UIManager + HUD
        SetupLevelManagers("LEVEL 1", "Level2", player.GetComponent<PlayerController>(), portal.GetComponent<ExitPortal>());

        EditorSceneManager.SaveScene(scene, sceneFile);
    }

    private static void BuildGameplayLevel2(string sceneFile, Material spriteLitMat)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CameraFollow cam = CreateCamera(new Vector3(0, 0.5f, -10f), 5.5f, true);
        cam.minX = -1f; cam.maxX = 18f;
        CreateEventSystem();
        CreateAudioManager();

        // Dimmer Global Light 2D for Level 2 atmosphere
        CreateGlobalLight(0.18f);
        CreateScrollingBackdrop(spriteLitMat, -10f, 30f);
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{ParticlePath}/AmbientDust.prefab"));

        Sprite[] env = LoadSprites($"{SpritesPath}/Environment_Sheet.png");
        Transform levelRoot = new GameObject("Environment").transform;

        // Solid Floor (-9..26 at y=-3.5)
        BuildPlatformRow(levelRoot, env[0], spriteLitMat, -9, 26, -3.5f);
        BuildWallColumn(levelRoot, env[1], spriteLitMat, -9.5f, -2.5f, 6.5f);
        BuildWallColumn(levelRoot, env[1], spriteLitMat, 26.5f, -2.5f, 6.5f);

        // Challenging Higher & Staggered Platforms
        BuildPlatformRow(levelRoot, env[0], spriteLitMat, -4, 0, -1.5f);
        BuildPlatformRow(levelRoot, env[0], spriteLitMat, 2, 6, 0.3f);
        BuildPlatformRow(levelRoot, env[0], spriteLitMat, 8, 11, 1.9f);
        BuildPlatformRow(levelRoot, env[0], spriteLitMat, 13, 17, 0.2f);
        BuildPlatformRow(levelRoot, env[0], spriteLitMat, 19, 23, -1.2f);

        // Wall Lamps
        CreateWallLamp(levelRoot, env[5], spriteLitMat, new Vector2(-5f, 2.0f));
        CreateWallLamp(levelRoot, env[5], spriteLitMat, new Vector2(9.5f, 3.8f));
        CreateWallLamp(levelRoot, env[5], spriteLitMat, new Vector2(21f, 2.0f));

        // Electric Hazard Traps
        SpawnPrefab($"{PrefabPath}/ElectricHazard.prefab", new Vector3(1.5f, -2.65f, 0f));
        SpawnPrefab($"{PrefabPath}/ElectricHazard.prefab", new Vector3(2.5f, -2.65f, 0f));
        SpawnPrefab($"{PrefabPath}/ElectricHazard.prefab", new Vector3(12f, -2.65f, 0f));
        SpawnPrefab($"{PrefabPath}/ElectricHazard.prefab", new Vector3(13f, -2.65f, 0f));
        SpawnPrefab($"{PrefabPath}/ElectricHazard.prefab", new Vector3(16.5f, 1.05f, 0f));

        // Player
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabPath}/Player.prefab"));
        player.transform.position = new Vector3(-7.5f, -2.4f, 0f);
        cam.target = player.transform;

        // 6 Batteries
        SpawnPrefab($"{PrefabPath}/EnergyCell.prefab", new Vector3(-2f, -0.5f, 0f));
        SpawnPrefab($"{PrefabPath}/EnergyCell.prefab", new Vector3(4f, 1.3f, 0f));
        SpawnPrefab($"{PrefabPath}/EnergyCell.prefab", new Vector3(9.5f, 2.9f, 0f));
        SpawnPrefab($"{PrefabPath}/EnergyCell.prefab", new Vector3(15f, 1.2f, 0f));
        SpawnPrefab($"{PrefabPath}/EnergyCell.prefab", new Vector3(17.5f, -2.5f, 0f));
        SpawnPrefab($"{PrefabPath}/EnergyCell.prefab", new Vector3(21f, -0.2f, 0f));

        // 3 Faster Guard Bots
        SpawnEnemyWithWaypoints(new Vector3(6f, -2.55f, 0f), new Vector3(4f, -2.55f, 0f), new Vector3(10.5f, -2.55f, 0f), 3.4f);
        SpawnEnemyWithWaypoints(new Vector3(4f, 1.25f, 0f), new Vector3(2.3f, 1.25f, 0f), new Vector3(5.7f, 1.25f, 0f), 3.0f);
        SpawnEnemyWithWaypoints(new Vector3(21f, -0.25f, 0f), new Vector3(19.3f, -0.25f, 0f), new Vector3(22.7f, -0.25f, 0f), 3.6f);

        // Exit Portal
        GameObject portal = SpawnPrefab($"{PrefabPath}/ExitPortal.prefab", new Vector3(24.8f, -2.5f, 0f));

        // GameManager + UIManager + HUD
        SetupLevelManagers("LEVEL 2", "WinScreen", player.GetComponent<PlayerController>(), portal.GetComponent<ExitPortal>());

        EditorSceneManager.SaveScene(scene, sceneFile);
    }

    // ---------- SCENE HELPERS ----------
    private static CameraFollow CreateCamera(Vector3 pos, float size, bool addFollow)
    {
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.position = new Vector3(pos.x, pos.y, -10f);
        Camera c = camObj.AddComponent<Camera>();
        c.orthographic = true;
        c.orthographicSize = size;
        c.backgroundColor = new Color(0.06f, 0.08f, 0.14f);
        camObj.AddComponent<AudioListener>();
        camObj.AddComponent<UniversalAdditionalCameraData>();
        return addFollow ? camObj.AddComponent<CameraFollow>() : null;
    }

    private static void CreateEventSystem()
    {
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    private static AudioManager CreateAudioManager()
    {
        GameObject go = new GameObject("AudioManager");
        AudioManager am = go.AddComponent<AudioManager>();
        AudioSource music = go.AddComponent<AudioSource>();
        music.volume = 0.35f;
        music.loop = true;
        AudioSource sfx = go.AddComponent<AudioSource>();
        sfx.volume = 0.8f;
        am.musicSource = music;
        am.sfxSource = sfx;

        am.bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/BGM_Factory.wav");
        am.jumpClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_Jump.wav");
        am.laserClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_Laser.wav");
        am.pickupClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_Pickup.wav");
        am.explosionClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_Explosion.wav");
        am.hurtClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_Hurt.wav");
        am.portalOpenClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_PortalOpen.wav");
        am.winClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_Win.wav");
        am.loseClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_Lose.wav");
        am.clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_Click.wav");
        return am;
    }

    private static void CreateGlobalLight(float intensity)
    {
        GameObject gl = new GameObject("Global Light 2D");
        Light2D l = gl.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Global;
        l.color = new Color(0.75f, 0.85f, 1f);
        l.intensity = intensity;
    }

    private static void CreateScrollingBackdrop(Material litMat, float startX, float endX)
    {
        Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesPath}/FactoryBackground.png");
        Transform bgRoot = new GameObject("Backgrounds").transform;
        for (float x = startX; x <= endX; x += 16f)
        {
            GameObject bg = new GameObject("FactoryBG");
            bg.transform.SetParent(bgRoot);
            bg.transform.position = new Vector3(x + 6f, 0.5f, 0f);
            bg.transform.localScale = new Vector3(1.1f, 1.35f, 1f);
            SpriteRenderer sr = bg.AddComponent<SpriteRenderer>();
            sr.sprite = bgSprite;
            sr.sortingLayerName = "Background";
            sr.sharedMaterial = litMat;
        }
    }

    private static void BuildPlatformRow(Transform parent, Sprite tile, Material litMat, int startX, int endX, float y)
    {
        int groundLayer = LayerMask.NameToLayer("Ground");
        for (int x = startX; x <= endX; x++)
        {
            GameObject block = new GameObject($"Platform_{x}_{y}");
            block.transform.SetParent(parent);
            block.transform.position = new Vector3(x, y, 0f);
            if (groundLayer >= 0) block.layer = groundLayer;
            SpriteRenderer sr = block.AddComponent<SpriteRenderer>();
            sr.sprite = tile;
            sr.sortingLayerName = "Platforms";
            sr.sharedMaterial = litMat;
            block.AddComponent<BoxCollider2D>();
        }
    }

    private static void BuildWallColumn(Transform parent, Sprite tile, Material litMat, float x, float startY, float endY)
    {
        int groundLayer = LayerMask.NameToLayer("Ground");
        for (float y = startY; y <= endY; y += 1f)
        {
            GameObject wall = new GameObject($"Wall_{x}_{y}");
            wall.transform.SetParent(parent);
            wall.transform.position = new Vector3(x, y, 0f);
            if (groundLayer >= 0) wall.layer = groundLayer;
            SpriteRenderer sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = tile;
            sr.sortingLayerName = "Platforms";
            sr.sharedMaterial = litMat;
            wall.AddComponent<BoxCollider2D>();
        }
    }

    private static void CreateWallLamp(Transform parent, Sprite lampSprite, Material litMat, Vector2 pos)
    {
        GameObject lamp = new GameObject("WallLamp");
        lamp.transform.SetParent(parent);
        lamp.transform.position = pos;
        SpriteRenderer sr = lamp.AddComponent<SpriteRenderer>();
        sr.sprite = lampSprite;
        sr.sortingLayerName = "Background";
        sr.sortingOrder = 1;
        sr.sharedMaterial = litMat;
        Light2D l = lamp.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = new Color(0.45f, 0.9f, 1f);
        l.intensity = 1.2f;
        l.pointLightOuterRadius = 5f;
    }

    private static GameObject SpawnPrefab(string path, Vector3 pos)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        go.transform.position = pos;
        return go;
    }

    private static void SpawnEnemyWithWaypoints(Vector3 pos, Vector3 ptA, Vector3 ptB, float speed)
    {
        GameObject enemy = SpawnPrefab($"{PrefabPath}/EnemyGuard.prefab", pos);
        GameObject a = new GameObject($"{enemy.name}_PointA"); a.transform.position = ptA;
        GameObject b = new GameObject($"{enemy.name}_PointB"); b.transform.position = ptB;
        EnemyPatrol patrol = enemy.GetComponent<EnemyPatrol>();
        patrol.pointA = a.transform;
        patrol.pointB = b.transform;
        patrol.speed = speed;
    }

    private static void SetupLevelManagers(string levelTitle, string nextScene, PlayerController player, ExitPortal portal)
    {
        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();
        gm.nextLevelName = nextScene;
        gm.player = player;
        gm.exitPortal = portal;

        Canvas canvas = CreateCanvas();
        GameObject lvlTxtObj = new GameObject("LevelTitleText", typeof(RectTransform), typeof(Text));
        lvlTxtObj.transform.SetParent(canvas.transform, false);
        RectTransform ltRt = lvlTxtObj.GetComponent<RectTransform>();
        ltRt.anchorMin = new Vector2(0.5f, 1f); ltRt.anchorMax = new Vector2(0.5f, 1f);
        ltRt.anchoredPosition = new Vector2(0f, -35f);
        ltRt.sizeDelta = new Vector2(220f, 40f);
        Text lt = lvlTxtObj.GetComponent<Text>();
        lt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        lt.text = levelTitle;
        lt.fontSize = 24;
        lt.fontStyle = FontStyle.Bold;
        lt.alignment = TextAnchor.MiddleCenter;
        lt.color = new Color(0.75f, 0.92f, 1f);
        GameObject uiObj = new GameObject("UIManager");
        UIManager ui = uiObj.AddComponent<UIManager>();
        ui.heartFullSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesPath}/UI_HeartFull.png");
        ui.heartEmptySprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesPath}/UI_HeartEmpty.png");

        // HUD Hearts (Top Left)
        Image[] hearts = new Image[3];
        GameObject heartPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UIPrefabPath}/UI_HeartIcon.prefab");
        for (int i = 0; i < 3; i++)
        {
            GameObject h = (GameObject)PrefabUtility.InstantiatePrefab(heartPrefab, canvas.transform);
            RectTransform hRt = h.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0, 1); hRt.anchorMax = new Vector2(0, 1);
            hRt.anchoredPosition = new Vector2(45 + i * 48, -40);
            hearts[i] = h.GetComponent<Image>();
        }
        ui.heartImages = hearts;

        // HUD Battery Counter (Top Left below hearts or Top Center)
        GameObject batIcon = new GameObject("HUD_BatteryIcon", typeof(RectTransform), typeof(Image));
        batIcon.transform.SetParent(canvas.transform, false);
        RectTransform biRt = batIcon.GetComponent<RectTransform>();
        biRt.anchorMin = new Vector2(0, 1); biRt.anchorMax = new Vector2(0, 1);
        biRt.anchoredPosition = new Vector2(45, -95);
        biRt.sizeDelta = new Vector2(36, 36);
        batIcon.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesPath}/UI_BatteryIcon.png");

        GameObject batTxtObj = new GameObject("BatteryText", typeof(RectTransform), typeof(Text));
        batTxtObj.transform.SetParent(canvas.transform, false);
        RectTransform btRt = batTxtObj.GetComponent<RectTransform>();
        btRt.anchorMin = new Vector2(0, 1); btRt.anchorMax = new Vector2(0, 1);
        btRt.anchoredPosition = new Vector2(125, -95);
        btRt.sizeDelta = new Vector2(120, 40);
        Text bt = batTxtObj.GetComponent<Text>();
        bt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        bt.fontSize = 26;
        bt.fontStyle = FontStyle.Bold;
        bt.color = new Color(0.45f, 1f, 0.65f);
        bt.alignment = TextAnchor.MiddleLeft;
        bt.text = "0 / 0";
        ui.batteryText = bt;

        // Pause Button (Top Right)
        GameObject pauseBtnObj = InstantiateUIButton(canvas.transform, "PauseButton", "PAUSE", new Vector2(-80, -40));
        RectTransform pbRt = pauseBtnObj.GetComponent<RectTransform>();
        pbRt.anchorMin = new Vector2(1, 1); pbRt.anchorMax = new Vector2(1, 1);
        pbRt.sizeDelta = new Vector2(120, 44);
        UnityEventTools.AddPersistentListener(pauseBtnObj.GetComponent<Button>().onClick, new UnityAction(gm.TogglePause));

        // Pause Panel (Hidden by default)
        GameObject pausePanel = CreatePanel(canvas.transform, "PausePanel", new Vector2(400, 340));
        CreateLabel(pausePanel.transform, "PauseTitle", "PAUSED", 38, new Vector2(0, 105), new Color(0.25f, 0.9f, 1f));
        GameObject btnRes = InstantiateUIButton(pausePanel.transform, "ResumeBtn", "RESUME", new Vector2(0, 25));
        GameObject btnRst = InstantiateUIButton(pausePanel.transform, "RestartBtn", "RESTART", new Vector2(0, -45));
        GameObject btnMenu = InstantiateUIButton(pausePanel.transform, "MainMenuBtn", "MAIN MENU", new Vector2(0, -115));

        UnityEventTools.AddPersistentListener(btnRes.GetComponent<Button>().onClick, new UnityAction(gm.TogglePause));
        UnityEventTools.AddPersistentListener(btnRst.GetComponent<Button>().onClick, new UnityAction(gm.RestartLevel));
        UnityEventTools.AddPersistentListener(btnMenu.GetComponent<Button>().onClick, new UnityAction(gm.LoadMainMenu));

        pausePanel.SetActive(false);
        ui.pausePanel = pausePanel;
    }

    // ---------- UI HELPERS ----------
    private static Canvas CreateCanvas()
    {
        GameObject cObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas c = cObj.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cObj.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1280, 720);
        return c;
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 size)
    {
        GameObject p = new GameObject(name, typeof(RectTransform), typeof(Image));
        p.transform.SetParent(parent, false);
        p.GetComponent<RectTransform>().sizeDelta = size;
        Image img = p.GetComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesPath}/UI_Panel.png");
        img.type = Image.Type.Sliced;
        return p;
    }

    private static void CreateLabel(Transform parent, string name, string text, int size, Vector2 pos, Color col)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(500, 70);
        Text t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = col;
    }

    private static GameObject CreateButtonObject(string name, string label, Vector2 size)
    {
        GameObject bObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        bObj.GetComponent<RectTransform>().sizeDelta = size;
        Image img = bObj.GetComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesPath}/UI_Button.png");
        img.type = Image.Type.Sliced;

        GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
        txtObj.transform.SetParent(bObj.transform, false);
        RectTransform tRt = txtObj.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one; tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;
        Text t = txtObj.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = label;
        t.fontSize = 22;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        return bObj;
    }

    private static GameObject InstantiateUIButton(Transform parent, string name, string label, Vector2 pos)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UIPrefabPath}/UI_Button.prefab");
        GameObject go = prefab != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)
            : CreateButtonObject(name, label, new Vector2(240, 56));
        if (prefab == null) go.transform.SetParent(parent, false);
        go.name = name;
        go.GetComponent<RectTransform>().anchoredPosition = pos;
        Text t = go.GetComponentInChildren<Text>();
        if (t != null) t.text = label;
        return go;
    }

    private static Sprite[] LoadSprites(string assetPath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .OrderBy(s =>
            {
                int idx = s.name.LastIndexOf('_');
                return (idx >= 0 && int.TryParse(s.name.Substring(idx + 1), out int n)) ? n : 0;
            })
            .ToArray();
    }
}
