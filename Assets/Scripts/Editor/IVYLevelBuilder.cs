using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Собирает новые уровни IVY из кода: Лаборатория, Оранжерея и финальный экран.
/// Меню: IVY → ...  Уже существующие сцены не трогаются, пока не включена
/// галочка «IVY/Разрешить перезапись сцен».
/// </summary>
public static partial class IVYLevelBuilder
{
    private const string GeneratedDir = "Assets/Sprites/Generated";
    private const string PrefabDir = "Assets/Prefabs";
    private const string PlayerPrefabPath = PrefabDir + "/Player.prefab";
    private const string OnionPrefabPath = PrefabDir + "/Onion.prefab";

    private const string LabScenePath = "Assets/Scenes/Laboratory.unity";
    private const string GreenhouseScenePath = "Assets/Scenes/Greenhouse.unity";
    private const string EndingScenePath = "Assets/Scenes/Ending.unity";

    private const string PlayerSourceScene = "Assets/Scenes/SampleScene.unity";
    private const string OnionSourceScene = "Assets/Scenes/ThirdFloor.unity";

    private const int GroundLayer = 3;
    private const float OnionHeightAboveGround = 7.6f;

    // Порядок сортировки спрайтов
    private const int OrderBackground = -20;
    private const int OrderDecorBack = -5;
    private const int OrderTiles = 0;
    private const int OrderProps = 5;
    private const int OrderDecorFront = 12;

    // Табличка в начале Оранжереи (раньше висела прямо на первом луке)
    private const string GreenhouseSignText = "Оранжерея IVY.\nЛук видит всё,\nкогда открывает глаза.";
    private static readonly Vector2 GreenhouseSignPos = new Vector2(4f, 7.5f);

    private static Material litMaterial;
    private static CamFollow currentFollow;
    private static Material unlitMaterial;

    // ───────────────────────────── Меню ─────────────────────────────

    [MenuItem("IVY/Собрать все новые уровни")]
    public static void BuildAll()
    {
        if (!PrepareAssets())
            return;

        BuildLaboratory();
        BuildVents();
        BuildGreenhouse();
        BuildCore();
        BuildEnding();
        UpdateBuildSettings();
        Debug.Log("IVY: все новые уровни собраны.");
    }

    [MenuItem("IVY/Уровни/Лаборатория")]
    public static void BuildLaboratoryMenu()
    {
        if (PrepareAssets()) { BuildLaboratory(); UpdateBuildSettings(); }
    }

    [MenuItem("IVY/Уровни/Оранжерея")]
    public static void BuildGreenhouseMenu()
    {
        if (PrepareAssets()) { BuildGreenhouse(); UpdateBuildSettings(); }
    }

    [MenuItem("IVY/Уровни/Финал")]
    public static void BuildEndingMenu()
    {
        if (PrepareAssets()) { BuildEnding(); UpdateBuildSettings(); }
    }

    [MenuItem("IVY/Обновить Build Settings")]
    public static void UpdateBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        foreach (var path in new[] { LabScenePath, VentsScenePath, GreenhouseScenePath, CoreScenePath, EndingScenePath })
        {
            if (!File.Exists(path))
                continue;
            scenes.RemoveAll(s => s.path == path);
            scenes.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    /// <summary>
    /// Правки старых сцен: в ThirdFloor луки отнимают 1 сердце (а не все 3 сразу),
    /// и у игрока убирается лишний компонент двери.
    /// </summary>
    [MenuItem("IVY/Починить старые сцены")]
    public static void FixExistingScenes()
    {
        EditScene(OnionSourceScene, scene =>
        {
            int changed = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var onion in root.GetComponentsInChildren<OnionController>(true))
                {
                    if (onion.damage != 1)
                    {
                        onion.damage = 1;
                        EditorUtility.SetDirty(onion);
                        changed++;
                    }
                }

                foreach (var player in root.GetComponentsInChildren<PlayerMovement>(true))
                {
                    foreach (var door in player.GetComponents<DoorInteraction>())
                    {
                        Object.DestroyImmediate(door);
                        changed++;
                    }
                }
            }
            return changed;
        });
    }

    private static void EditScene(string path, System.Func<Scene, int> edit)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = false;
        if (scene.isLoaded)
        {
            if (scene.isDirty)
            {
                Debug.LogError($"IVY: в {path} есть несохранённые изменения — сначала сохрани их.");
                return;
            }
        }
        else
        {
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            openedHere = true;
        }

        int changed = edit(scene);
        if (changed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log($"IVY: {path} — изменений: {changed}");

        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);
    }

    // ───────────────────────── Подготовка ассетов ─────────────────────────

    public static bool PrepareAssets()
    {
        GenerateTextures();
        if (!EnsurePlayerPrefab() || !EnsureOnionPrefab())
            return false;

        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        litMaterial = playerPrefab.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
        unlitMaterial = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        if (unlitMaterial == null)
            unlitMaterial = litMaterial;
        return true;
    }

    private static bool EnsurePlayerPrefab()
    {
        if (File.Exists(PlayerPrefabPath))
            return true;

        return CopyFromScene(PlayerSourceScene, PlayerPrefabPath,
            go => go.CompareTag("Player") && go.GetComponent<PlayerMovement>() != null,
            copy =>
            {
                foreach (var door in copy.GetComponents<DoorInteraction>())
                    Object.DestroyImmediate(door);

                var health = copy.GetComponent<Health>();
                if (health == null)
                    health = copy.AddComponent<Health>();
                health.maxHealth = 3;

                var so = new SerializedObject(copy.GetComponent<PlayerMovement>());
                so.FindProperty("groundLayer").intValue |= 1 << GroundLayer;
                so.ApplyModifiedPropertiesWithoutUndo();

                copy.transform.position = Vector3.zero;
            });
    }

    private static bool EnsureOnionPrefab()
    {
        if (File.Exists(OnionPrefabPath))
            return true;

        return CopyFromScene(OnionSourceScene, OnionPrefabPath,
            go => go.GetComponent<OnionController>() != null,
            copy =>
            {
                var onion = copy.GetComponent<OnionController>();
                onion.playerHealth = null;
                onion.damage = 1;
                var so = new SerializedObject(onion);
                so.FindProperty("snapToHeight").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                copy.transform.position = Vector3.zero;
                copy.name = "Onion";
            });
    }

    /// <summary>Копирует объект из сцены в новый префаб, не меняя исходную сцену.</summary>
    private static bool CopyFromScene(string scenePath, string prefabPath,
        System.Func<GameObject, bool> match, System.Action<GameObject> setup)
    {
        Directory.CreateDirectory(PrefabDir);

        Scene source = SceneManager.GetSceneByPath(scenePath);
        bool openedHere = false;
        if (!source.isLoaded)
        {
            source = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            openedHere = true;
        }

        GameObject original = source.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .Select(t => t.gameObject)
            .FirstOrDefault(match);

        bool ok = false;
        if (original == null)
        {
            Debug.LogError($"IVY: не нашёл нужный объект в {scenePath}");
        }
        else
        {
            Scene temp = EditorSceneManager.NewPreviewScene();
            GameObject copy = Object.Instantiate(original);
            SceneManager.MoveGameObjectToScene(copy, temp);
            copy.name = original.name;
            setup(copy);
            PrefabUtility.SaveAsPrefabAsset(copy, prefabPath, out ok);
            EditorSceneManager.ClosePreviewScene(temp);
        }

        if (openedHere)
            EditorSceneManager.CloseScene(source, true);

        return ok;
    }

    // ───────────────────────────── Лаборатория ─────────────────────────────

    public static void BuildLaboratory()
    {
        if (!BeginScene(LabScenePath, out Scene scene, out Scene previous))
            return;

        Sprite metal = LoadSprite("Assets/Sprites/wood_set/3.png");
        Sprite crate = LoadSprite("Assets/Sprites/wood_set/box/1.png");
        Sprite[] crateBreak = Enumerable.Range(2, 4)
            .Select(i => LoadSprite($"Assets/Sprites/wood_set/box/{i}.png")).ToArray();

        var root = new GameObject("Level").transform;
        var tiles = Group("Geometry", root);
        var hazards = Group("Hazards", root);
        var props = Group("Interactive", root);
        var decor = Group("Decor", root);

        SetupCameraAndLight(new Color(0.05f, 0.06f, 0.09f), new Color(0.75f, 0.85f, 1f), 0.55f);
        Background(decor, new Rect(-12, -26, 126, 60), Gen("LabWall"), new Color(0.55f, 0.6f, 0.7f));

        // Стены по краям
        Solid(tiles, "WallLeft", new Rect(-2, -4, 2, 24), metal);
        Solid(tiles, "WallRight", new Rect(100, -4, 2, 24), metal);

        // Зал 1: старт и первая ловушка
        Solid(tiles, "Ground1", new Rect(0, -4, 16, 4), metal);
        Sign(decor, new Vector2(5, 7f), "Пробел — прыжок (держи — выше)\nShift — бег");
        Beam(hazards, "Trap_A", new Vector2(10, 0), 5f, onTime: 1.4f, offTime: 1.6f, offset: 0f);

        // Пропасть с рассыпающимися ящиками
        foreach (float x in new[] { 18f, 21.5f, 25f, 28.5f })
            Crumble(props, new Vector2(x, -1), crate, crateBreak);
        Sign(decor, new Vector2(23, 6.5f), "Ящики не выдержат долго!");

        // Зал 2: первый терминал
        Solid(tiles, "Ground2", new Rect(30, -4, 14, 4), metal);
        var vine = Vine(props, "GrowingVine", new Vector2(66.6f, 0), 13f, startGrown: false);
        var t1 = Terminal(props, "Terminal_1", new Vector2(40, 0));
        AddListener(t1, "onHacked", vine.Grow);
        Sign(decor, new Vector2(36, 7f), "Удерживай E у терминала");

        // Пропасть с движущейся платформой
        MovingPlatformAt(props, "Lift_1", new Vector2(47, 0), 4f, new Vector2(10, 0), metal, speed: 3f);

        // Зал 3: стена, лоза, верхний коридор
        Solid(tiles, "Ground3", new Rect(60, -4, 40, 4), metal);
        CheckpointAt(props, new Vector2(62, 0));
        Solid(tiles, "TallWall", new Rect(68, 0, 4, 12), metal);
        Sign(decor, new Vector2(61f, 8.5f), "Лоза выросла?\nW — лезть, Пробел — спрыгнуть");

        Solid(tiles, "Walkway", new Rect(72, 11, 16, 1), metal, tileSize: 1f);
        CheckpointAt(props, new Vector2(73.5f, 12));
        Beam(hazards, "Trap_C", new Vector2(77, 12), 5f, onTime: 1.2f, offTime: 1.4f, offset: 0f);
        Beam(hazards, "Trap_D", new Vector2(82, 12), 5f, onTime: 1.2f, offTime: 1.4f, offset: 1.3f);
        Terminal(props, "Terminal_2", new Vector2(86, 12));
        Vine(props, "ReturnVine", new Vector2(89.6f, 0), 12.8f, startGrown: true);

        // Финал: ворота под током и дверь
        Beam(hazards, "Gate_1", new Vector2(92, 0), 7f, alwaysOn: true);
        Beam(hazards, "Gate_2", new Vector2(95, 0), 7f, alwaysOn: true);
        Door(props, new Vector2(98, 0), "Vents");

        // Пропасти убивают
        KillZoneAt(hazards, new Rect(-10, -16, 125, 4));

        // Система питания
        var power = new GameObject("PowerSystem").AddComponent<PowerSystem>();
        power.transform.SetParent(root, false);
        SetField(power, "terminalsRequired", 2);

        SpawnPlayer(new Vector2(3, 0));
        EndScene(scene, previous, LabScenePath);
    }

    // ───────────────────────────── Оранжерея ─────────────────────────────

    public static void BuildGreenhouse()
    {
        if (!BeginScene(GreenhouseScenePath, out Scene scene, out Scene previous))
            return;

        Sprite wood = LoadSprite("Assets/Sprites/wood_set/1.png");
        Sprite mossy = LoadSprite("Assets/Sprites/wood_set/2.PNG");
        Sprite crate = LoadSprite("Assets/Sprites/wood_set/box/1.png");
        Sprite[] crateBreak = Enumerable.Range(2, 4)
            .Select(i => LoadSprite($"Assets/Sprites/wood_set/box/{i}.png")).ToArray();

        var root = new GameObject("Level").transform;
        var tiles = Group("Geometry", root);
        var hazards = Group("Hazards", root);
        var props = Group("Interactive", root);
        var decor = Group("Decor", root);

        SetupCameraAndLight(new Color(0.16f, 0.24f, 0.2f), new Color(1f, 0.97f, 0.85f), 0.9f);
        Background(decor, new Rect(-12, -26, 122, 60), Gen("GreenhouseWall"), new Color(0.75f, 0.9f, 0.8f));
        HangingIvy(decor, -6, 104, 17f);

        Solid(tiles, "WallLeft", new Rect(-2, -4, 2, 26), wood);
        Solid(tiles, "WallRight", new Rect(96, -4, 2, 26), wood);

        // Участок 1: лук над грядкой
        Solid(tiles, "Ground1", new Rect(0, -4, 18, 4), mossy);
        Sign(decor, GreenhouseSignPos, GreenhouseSignText);
        Onion(props, new Vector2(12, 0));
        Grass(decor, 0, 18, 0);

        // Пропасть: движущаяся платформа
        MovingPlatformAt(props, "Lift_1", new Vector2(20.5f, 0), 4f, new Vector2(7, 0), wood, speed: 2.5f);

        // Участок 2: живая изгородь и лоза
        Solid(tiles, "Ground2", new Rect(30, -4, 12, 4), mossy);
        CheckpointAt(props, new Vector2(32, 0));
        Grass(decor, 30, 37, 0);
        Vine(props, "Vine_1", new Vector2(36.6f, 0), 9.6f, startGrown: true);
        Solid(tiles, "Hedge", new Rect(38, 0, 2, 9), mossy);

        // Пропасть: ящики на высоте
        foreach (float x in new[] { 42.5f, 46f, 49.5f, 53f })
            Crumble(props, new Vector2(x, 8), crate, crateBreak);
        Solid(tiles, "HighLedge", new Rect(55, 7, 6, 2), wood);

        // Участок 3: аллея луков
        Solid(tiles, "Ground3", new Rect(58, -4, 21, 4), mossy);
        CheckpointAt(props, new Vector2(63, 0));
        Onion(props, new Vector2(68, 0));
        Onion(props, new Vector2(74, 0));
        Grass(decor, 61, 79, 0);

        // Подъёмник к выходу
        MovingPlatformAt(props, "Lift_2", new Vector2(82, 0), 4f, new Vector2(0, 8), wood, speed: 2f);
        Solid(tiles, "ExitLedge", new Rect(85.5f, 4, 10.5f, 4), mossy);
        Grass(decor, 86, 95, 8);
        Finish(props, new Vector2(92, 8), "Core");
        Sign(decor, new Vector2(92f, 15f), "Карта IVY!");

        KillZoneAt(hazards, new Rect(-10, -16, 120, 4));

        SpawnPlayer(new Vector2(2.5f, 0));
        EndScene(scene, previous, GreenhouseScenePath);
    }

    // ───────────────────────────── Финал ─────────────────────────────

    public static void BuildEnding()
    {
        if (!BeginScene(EndingScenePath, out Scene scene, out Scene previous))
            return;

        var cam = CreateCamera(new Color(0.07f, 0.12f, 0.09f), 7f);
        cam.transform.position = new Vector3(0, 0, -10);
        GlobalLight(Color.white, 1f);

        var decor = Group("Decor", null);
        HangingIvy(decor, -16, 16, 8.5f);

        WorldText(decor, new Vector2(0, 2.2f), "Конец демо-версии", 18f, new Color(0.75f, 1f, 0.7f));
        WorldText(decor, new Vector2(0, -0.6f), "Спасибо, что играли в IVY!", 13f, Color.white);
        WorldText(decor, new Vector2(0, -4.5f), "Нажми любую клавишу, чтобы вернуться в меню", 7f,
            new Color(1f, 1f, 1f, 0.6f));

        new GameObject("Ending").AddComponent<EndingScreen>();

        EndScene(scene, previous, EndingScenePath);
    }

    // ───────────────────────── Работа со сценами ─────────────────────────

    private static bool singleSceneMode;

    private const string OverwritePref = "IVY.LevelBuilder.AllowOverwrite";

    [MenuItem("IVY/Разрешить перезапись сцен")]
    private static void ToggleOverwrite()
    {
        EditorPrefs.SetBool(OverwritePref, !EditorPrefs.GetBool(OverwritePref, false));
    }

    [MenuItem("IVY/Разрешить перезапись сцен", true)]
    private static bool ToggleOverwriteValidate()
    {
        Menu.SetChecked("IVY/Разрешить перезапись сцен", EditorPrefs.GetBool(OverwritePref, false));
        return true;
    }

    private static bool BeginScene(string path, out Scene scene, out Scene previous)
    {
        previous = SceneManager.GetActiveScene();
        scene = default;
        currentFollow = null;

        if (File.Exists(path) && !EditorPrefs.GetBool(OverwritePref, false))
        {
            Debug.LogWarning($"IVY: {path} уже существует — пропускаю. Чтобы пересобрать, включи «IVY/Разрешить перезапись сцен».");
            return false;
        }

        Scene existing = SceneManager.GetSceneByPath(path);
        if (existing.isLoaded)
        {
            Debug.LogError($"IVY: сцена {path} сейчас открыта в редакторе. Закрой её и запусти сборку снова.");
            return false;
        }

        if (string.IsNullOrEmpty(previous.path) && previous.isDirty)
        {
            Debug.LogError("IVY: сначала сохрани текущую безымянную сцену.");
            return false;
        }

        // Безымянную пустую сцену нельзя держать рядом с новой — тогда просто заменяем её.
        singleSceneMode = string.IsNullOrEmpty(previous.path);
        scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
            singleSceneMode ? NewSceneMode.Single : NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        return true;
    }

    private static void EndScene(Scene scene, Scene previous, string path)
    {
        EditorSceneManager.SaveScene(scene, path);
        if (singleSceneMode)
            return;
        if (previous.IsValid() && previous.isLoaded)
            SceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(scene, true);
        Debug.Log($"IVY: сцена собрана — {path}");
    }

    // ───────────────────────── Строительные блоки ─────────────────────────

    private static Transform Group(string name, Transform parent)
    {
        var go = new GameObject(name);
        if (parent != null)
            go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static Camera CreateCamera(Color background, float size)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = size;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        go.AddComponent<AudioListener>();
        go.AddComponent<UniversalAdditionalCameraData>();
        return cam;
    }

    private static void GlobalLight(Color color, float intensity)
    {
        var go = new GameObject("Global Light 2D");
        var light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.color = color;
        light.intensity = intensity;
    }

    private static void SetupCameraAndLight(Color background, Color lightColor, float lightIntensity)
    {
        var cam = CreateCamera(background, 7f);
        var follow = cam.gameObject.AddComponent<CamFollow>();
        follow.followSpeed = 3f;
        follow.yOffset = 1.5f;
        currentFollow = follow;
        GlobalLight(lightColor, lightIntensity);
    }

    private static GameObject SpawnPlayer(Vector2 groundPoint)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        // Опорная точка игрока примерно на 2.1 выше ступней.
        player.transform.position = new Vector3(groundPoint.x, groundPoint.y + 2.2f, 0f);

        var follow = currentFollow;
        if (follow != null)
        {
            follow.target = player.transform;
            follow.transform.position = new Vector3(groundPoint.x, groundPoint.y + 3.7f, -10f);
        }
        return player;
    }

    private static SpriteRenderer SpriteAt(Transform parent, string name, Sprite sprite, Vector2 localPos,
        Vector2 size, int order, Material material = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = material != null ? material : litMaterial;
        sr.sortingOrder = order;

        if (sprite != null)
        {
            Vector2 native = sprite.bounds.size;
            go.transform.localScale = new Vector3(size.x / native.x, size.y / native.y, 1f);
        }
        return sr;
    }

    private static SpriteRenderer TiledSprite(Transform parent, string name, Sprite sprite, Vector2 localPos,
        Vector2 size, int order, Material material = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = material != null ? material : litMaterial;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = size;
        sr.sortingOrder = order;
        return sr;
    }

    /// <summary>Твёрдый блок из ящиков: один коллайдер, плитки — дочерние спрайты.</summary>
    private static GameObject Solid(Transform parent, string name, Rect r, Sprite tile, float tileSize = 2f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = r.center;
        go.layer = GroundLayer;
        go.isStatic = true;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = r.size;

        FillTiles(go.transform, r.size, tile, tileSize);
        return go;
    }

    private static void FillTiles(Transform parent, Vector2 size, Sprite tile, float tileSize)
    {
        int nx = Mathf.Max(1, Mathf.RoundToInt(size.x / tileSize));
        int ny = Mathf.Max(1, Mathf.RoundToInt(size.y / tileSize));
        Vector2 cell = new Vector2(size.x / nx, size.y / ny);

        for (int ix = 0; ix < nx; ix++)
        {
            for (int iy = 0; iy < ny; iy++)
            {
                Vector2 pos = new Vector2(
                    -size.x / 2f + cell.x * (ix + 0.5f),
                    -size.y / 2f + cell.y * (iy + 0.5f));
                var sr = SpriteAt(parent, "Tile", tile, pos, cell, OrderTiles);
                // Нижние ряды темнее — так пол читается лучше.
                float shade = iy == ny - 1 ? 1f : 0.7f;
                sr.color = new Color(shade, shade, shade, 1f);
            }
        }
    }

    private static void Background(Transform parent, Rect r, Sprite tile, Color tint)
    {
        var sr = TiledSprite(parent, "Background", tile, r.center, r.size, OrderBackground);
        sr.color = tint;

        // Камера не выезжает за фон — ни по краям, ни сверху.
        if (currentFollow != null)
        {
            var cam = currentFollow.GetComponent<Camera>();
            SetField(currentFollow, "useBounds", true);
            SetField(currentFollow, "minPosition", (object)new Vector2(-10000f, -10000f));
            SetField(currentFollow, "maxPosition", (object)new Vector2(10000f, r.yMax - cam.orthographicSize));
            SetField(currentFollow, "clampToLevelEdges", true);
            SetField(currentFollow, "levelEdges", (object)new Vector2(r.xMin, r.xMax));
        }
    }

    private static void KillZoneAt(Transform parent, Rect r)
    {
        var go = new GameObject("KillZone");
        go.transform.SetParent(parent, false);
        go.transform.position = r.center;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = r.size;
        go.AddComponent<KillZone>();
    }

    private static ElectricTrap Beam(Transform parent, string name, Vector2 basePoint, float height,
        float onTime = 1.5f, float offTime = 1.5f, float offset = 0f, bool alwaysOn = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = basePoint;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.7f, height);
        col.offset = new Vector2(0f, height / 2f);

        var beam = TiledSprite(go.transform, "Beam", Gen("ElectricBeam"),
            new Vector2(0f, height / 2f), new Vector2(1f, height), OrderProps + 1, unlitMaterial);

        // Излучатели сверху и снизу
        var emitterColor = new Color(0.35f, 0.38f, 0.45f);
        SpriteAt(go.transform, "EmitterBottom", Gen("Pixel"), new Vector2(0f, 0.2f), new Vector2(1.2f, 0.4f), OrderProps + 2)
            .color = emitterColor;
        SpriteAt(go.transform, "EmitterTop", Gen("Pixel"), new Vector2(0f, height - 0.2f), new Vector2(1.2f, 0.4f), OrderProps + 2)
            .color = emitterColor;

        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, height / 2f, 0f);
        var glow = lightGo.AddComponent<Light2D>();
        glow.lightType = Light2D.LightType.Point;
        glow.color = new Color(0.4f, 0.85f, 1f);
        glow.pointLightOuterRadius = height * 0.75f;
        glow.pointLightInnerRadius = 0.3f;
        glow.intensity = 1f;

        var trap = go.AddComponent<ElectricTrap>();
        SetField(trap, "alwaysOn", alwaysOn);
        SetField(trap, "onTime", onTime);
        SetField(trap, "offTime", offTime);
        SetField(trap, "timeOffset", offset);
        SetField(trap, "beam", beam);
        SetField(trap, "glow", glow);
        return trap;
    }

    private static TerminalInteraction Terminal(Transform parent, string name, Vector2 groundPoint)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = groundPoint;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(3.5f, 4f);
        col.offset = new Vector2(0f, 2f);

        SpriteAt(go.transform, "Body", Gen("Terminal"), new Vector2(0f, 1.25f), new Vector2(1.9f, 2.5f), OrderProps);
        var screen = SpriteAt(go.transform, "Screen", Gen("Pixel"), new Vector2(0f, 1.75f), new Vector2(1.3f, 0.8f),
            OrderProps + 1, unlitMaterial);

        var lightGo = new GameObject("ScreenLight");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.pointLightOuterRadius = 3f;
        light.intensity = 0.6f;

        var terminal = go.AddComponent<TerminalInteraction>();
        SetField(terminal, "screen", screen);
        return terminal;
    }

    private static VineGrowth Vine(Transform parent, string name, Vector2 basePoint, float height, bool startGrown)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = basePoint;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.6f, height);
        col.offset = new Vector2(0f, height / 2f);

        var sr = TiledSprite(go.transform, "Vine", Gen("Vine"), new Vector2(0f, height / 2f),
            new Vector2(1f, height), OrderProps);

        go.AddComponent<VineClimb>();
        var growth = go.AddComponent<VineGrowth>();
        SetField(growth, "vineRenderer", sr);
        SetField(growth, "climbZone", col);
        SetField(growth, "maxHeight", height);
        SetField(growth, "width", 1f);
        SetField(growth, "startGrown", startGrown);
        return growth;
    }

    private static void MovingPlatformAt(Transform parent, string name, Vector2 topCenter, float width,
        Vector2 travel, Sprite tile, float speed)
    {
        const float thickness = 0.6f;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = topCenter - new Vector2(0f, thickness / 2f);
        go.layer = GroundLayer;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(width, thickness);

        FillTiles(go.transform, new Vector2(width, thickness), tile, thickness);

        var platform = go.AddComponent<MovingPlatform>();
        SetField(platform, "travel", travel);
        SetField(platform, "speed", speed);
        SetField(platform, "pauseAtEnds", 0.8f);
    }

    private static void Crumble(Transform parent, Vector2 center, Sprite intact, Sprite[] frames)
    {
        var go = new GameObject("CrumblingCrate");
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.layer = GroundLayer;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(2f, 2f);

        var sr = SpriteAt(go.transform, "Sprite", intact, Vector2.zero, new Vector2(2f, 2f), OrderTiles);

        var crumble = go.AddComponent<CrumblingPlatform>();
        SetField(crumble, "spriteRenderer", sr);
        var so = new SerializedObject(crumble);
        var arr = so.FindProperty("breakFrames");
        arr.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CheckpointAt(Transform parent, Vector2 groundPoint)
    {
        var go = new GameObject("Checkpoint");
        go.transform.SetParent(parent, false);
        go.transform.position = groundPoint;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.5f, 4f);
        col.offset = new Vector2(0f, 2f);

        var flag = SpriteAt(go.transform, "Flag", Gen("Flag"), new Vector2(0f, 1.5f), new Vector2(1.5f, 3f), OrderProps + 1);
        var cp = go.AddComponent<Checkpoint>();
        SetField(cp, "flag", flag);
    }

    private static void Door(Transform parent, Vector2 groundPoint, string targetScene)
    {
        var go = new GameObject("LaboratoryDoor");
        go.transform.SetParent(parent, false);
        go.transform.position = groundPoint;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(3f, 4.5f);
        col.offset = new Vector2(0f, 2.25f);

        var sr = SpriteAt(go.transform, "Door", LoadSprite("Assets/Sprites/Design/LAB_DOOR.png"),
            new Vector2(0f, 3f), new Vector2(6f, 6f), OrderProps);

        var lightGo = new GameObject("StatusLight");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 5.2f, 0f);
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.pointLightOuterRadius = 4f;
        light.intensity = 1.2f;

        var door = go.AddComponent<LaboratoryDoor>();
        SetField(door, "targetScene", targetScene);
        SetField(door, "doorRenderer", sr);
        SetField(door, "statusLight", light);
    }

    private static void Finish(Transform parent, Vector2 groundPoint, string targetScene)
    {
        var go = new GameObject("Finish_IvyCard");
        go.transform.SetParent(parent, false);
        go.transform.position = groundPoint;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.5f, 4f);
        col.offset = new Vector2(0f, 2f);

        var card = SpriteAt(go.transform, "Card", LoadSprite("Assets/Sprites/Map/Ivy Card/IVY_CARD1.png"),
            new Vector2(0f, 2.2f), new Vector2(2.4f, 2.4f), OrderProps);
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Sprites/Map/Ivy Card/IVY_CARD1.controller");
        if (controller != null)
            card.gameObject.AddComponent<Animator>().runtimeAnimatorController = controller;

        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(0.6f, 1f, 0.6f);
        light.pointLightOuterRadius = 4f;
        light.intensity = 1.2f;

        var finish = go.AddComponent<FinishPortal2D>();
        SetField(finish, "targetScene", targetScene);
    }

    private static void Onion(Transform parent, Vector2 groundPoint)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OnionPrefabPath);
        var onion = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        onion.transform.SetParent(parent, true);
        onion.transform.position = new Vector3(groundPoint.x, groundPoint.y + OnionHeightAboveGround, 0f);
    }

    private static void Sign(Transform parent, Vector2 pos, string text)
    {
        WorldText(parent, pos, text, 8f, new Color(1f, 1f, 1f, 0.85f));
    }

    private static TextMeshPro WorldText(Transform parent, Vector2 pos, string text, float size, Color color)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(30f, 6f);
        // Обводку не ставим: в редакторе это создало бы копию материала шрифта прямо в сцене.
        tmp.fontStyle = FontStyles.Bold;
        tmp.sortingOrder = OrderDecorFront;
        return tmp;
    }

    private static void Grass(Transform parent, float fromX, float toX, float groundY)
    {
        var sprites = Enumerable.Range(1, 6)
            .Select(i => LoadSprite($"Assets/Sprites/Design/grass {i}.png"))
            .Where(s => s != null).ToArray();
        if (sprites.Length == 0)
            return;

        var rng = new System.Random(Mathf.RoundToInt(fromX * 31 + groundY));
        for (float x = fromX + 1.5f; x < toX - 1f; x += 2.5f + (float)rng.NextDouble() * 1.5f)
        {
            var sprite = sprites[rng.Next(sprites.Length)];
            float w = 2.6f;
            float h = w * sprite.bounds.size.y / sprite.bounds.size.x;
            SpriteAt(parent, "Grass", sprite, new Vector2(x, groundY + h * 0.35f), new Vector2(w, h), OrderDecorFront);
        }
    }

    private static void HangingIvy(Transform parent, float fromX, float toX, float topY)
    {
        var sprites = new[] { "IvyTOP", "IvyMID", "IvyHIGH", "IvyLOW" }
            .Select(n => LoadSprite($"Assets/Sprites/Design/{n}.png"))
            .Where(s => s != null).ToArray();
        if (sprites.Length == 0)
            return;

        int i = 0;
        for (float x = fromX; x < toX; x += 7f, i++)
        {
            var sr = SpriteAt(parent, "Ivy", sprites[i % sprites.Length], new Vector2(x, topY - 3.5f),
                new Vector2(8f, 8f), OrderDecorBack);
            sr.color = new Color(0.8f, 0.9f, 0.8f, 1f);
            // Одинаковые порядок и z = случайный порядок отрисовки: лоза мигает при движении камеры.
            sr.transform.position += new Vector3(0f, 0f, 0.02f + 0.002f * i);
        }
    }

    // ─────────────────────────── Вспомогательное ───────────────────────────

    private static Sprite LoadSprite(string path)
    {
        var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (sprite == null)
            Debug.LogWarning($"IVY: спрайт не найден — {path}");
        return sprite;
    }

    private static Sprite Gen(string name) => LoadSprite($"{GeneratedDir}/{name}.png");

    private static void SetField(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null)
        {
            Debug.LogError($"IVY: поле {field} не найдено в {target.GetType().Name}");
            return;
        }

        switch (value)
        {
            case bool b: prop.boolValue = b; break;
            case int i: prop.intValue = i; break;
            case float f: prop.floatValue = f; break;
            case string s: prop.stringValue = s; break;
            case Vector2 v: prop.vector2Value = v; break;
            case Vector3 v3: prop.vector3Value = v3; break;
            case Object o: prop.objectReferenceValue = o; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddListener(Object target, string eventField, UnityAction action)
    {
        var field = target.GetType().GetField(eventField, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        var evt = (UnityEvent)field.GetValue(target);
        if (evt == null)
        {
            evt = new UnityEvent();
            field.SetValue(target, evt);
        }
        UnityEventTools.AddPersistentListener(evt, action);
        EditorUtility.SetDirty(target);
    }

    // ───────────────────── Процедурные текстуры ─────────────────────

    private static void GenerateTextures()
    {
        Directory.CreateDirectory(GeneratedDir);
        MakeTexture("Pixel", 4, 4, 4, false, (x, y, w, h) => Color.white);
        MakeTexture("LabWall", 128, 128, 32, true, LabWallPixel);
        MakeTexture("GreenhouseWall", 128, 128, 16, true, GreenhousePixel);
        MakeTexture("ElectricBeam", 32, 128, 32, true, BeamPixel);
        MakeTexture("Vine", 32, 64, 32, true, VinePixel);
        MakeTexture("Terminal", 48, 64, 32, false, TerminalPixel);
        MakeTexture("Flag", 32, 64, 16, false, FlagPixel);
        MakeTexture("Fan", 32, 32, 16, false, FanPixel);
        MakeTexture("Wind", 16, 32, 16, true, WindPixel);
    }

    private delegate Color PixelFunc(int x, int y, int w, int h);

    private static void MakeTexture(string name, int w, int h, float ppu, bool tiled, PixelFunc pixel)
    {
        string path = $"{GeneratedDir}/{name}.png";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, pixel(x, y, w, h));
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    private static float Hash(int x, int y)
    {
        unchecked
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0xffff) / 65535f;
        }
    }

    private static Color LabWallPixel(int x, int y, int w, int h)
    {
        Color baseColor = new Color(0.20f, 0.23f, 0.29f);
        float noise = (Hash(x, y) - 0.5f) * 0.04f;
        Color c = baseColor + new Color(noise, noise, noise, 0f);

        int px = x % 64, py = y % 64;
        bool seam = px == 0 || py == 0;
        bool bevel = px == 1 || py == 63;
        bool rivet = (px == 5 || px == 58) && (py == 5 || py == 58);
        bool stripe = y >= 96 && y < 100;

        if (seam) c = new Color(0.10f, 0.11f, 0.14f);
        else if (bevel) c = new Color(0.28f, 0.32f, 0.38f);
        else if (rivet) c = new Color(0.45f, 0.48f, 0.55f);
        else if (stripe) c = new Color(0.26f, 0.30f, 0.36f);
        c.a = 1f;
        return c;
    }

    private static Color GreenhousePixel(int x, int y, int w, int h)
    {
        bool frame = x % 64 < 3 || y % 64 < 3;
        if (frame)
            return new Color(0.85f, 0.9f, 0.85f, 1f);

        float t = (float)y / h;
        Color glass = Color.Lerp(new Color(0.35f, 0.55f, 0.45f), new Color(0.55f, 0.75f, 0.7f), t);
        bool glare = (x + y) % 64 > 40 && (x + y) % 64 < 46;
        if (glare)
            glass = Color.Lerp(glass, Color.white, 0.25f);
        float noise = (Hash(x, y) - 0.5f) * 0.03f;
        glass += new Color(noise, noise, noise, 0f);
        glass.a = 1f;
        return glass;
    }

    private static Color BeamPixel(int x, int y, int w, int h)
    {
        // Зигзаг, бесшовный по вертикали (периоды делят высоту).
        float t = (float)y / h * Mathf.PI * 2f;
        float center = w / 2f + Mathf.Sin(t * 4f) * 5f + Mathf.Sin(t * 9f + 1f) * 2.5f;
        float d = Mathf.Abs(x + 0.5f - center);

        float core = Mathf.Clamp01(1.5f - d);
        float glow = Mathf.Clamp01(1f - d / 9f);
        Color c = Color.Lerp(new Color(0.3f, 0.8f, 1f, glow * glow * 0.8f), Color.white, core);
        c.a = Mathf.Max(c.a, core);
        return c;
    }

    private static Color VinePixel(int x, int y, int w, int h)
    {
        float t = (float)y / h * Mathf.PI * 2f;
        float stem = w / 2f + Mathf.Sin(t) * 3f;
        float d = Mathf.Abs(x + 0.5f - stem);

        Color dark = new Color(0.12f, 0.35f, 0.12f, 1f);
        Color light = new Color(0.35f, 0.65f, 0.25f, 1f);

        if (d < 1.6f)
            return dark;

        // Листья: по два на период, слева и справа.
        for (int i = 0; i < 4; i++)
        {
            float leafY = h * (i + 0.5f) / 4f;
            float side = i % 2 == 0 ? -1f : 1f;
            float leafX = stem + side * 6f;
            float dx = (x + 0.5f - leafX) / 6f;
            float dy = (y + 0.5f - leafY) / 3.5f;
            if (dx * dx + dy * dy < 1f)
                return dx * dx + dy * dy < 0.35f ? light : Color.Lerp(light, dark, 0.4f);
        }

        return new Color(0, 0, 0, 0);
    }

    private static Color TerminalPixel(int x, int y, int w, int h)
    {
        Color clear = new Color(0, 0, 0, 0);
        Color body = new Color(0.32f, 0.35f, 0.4f, 1f);
        Color edge = new Color(0.15f, 0.16f, 0.19f, 1f);
        Color screenFrame = new Color(0.08f, 0.09f, 0.1f, 1f);

        // Стойка
        if (y < 18)
        {
            if (x >= 18 && x < 30) return (x == 18 || x == 29) ? edge : body;
            if (y < 4 && x >= 8 && x < 40) return y == 3 ? edge : body;
            return clear;
        }

        // Корпус
        if (x < 2 || x >= w - 2 || y >= h - 2 || y < 20) return edge;
        if (x >= 6 && x < w - 6 && y >= 34 && y < h - 6) return screenFrame;
        if (y >= 22 && y < 28 && x % 6 < 3 && x > 6 && x < w - 6)
            return new Color(0.55f, 0.58f, 0.62f, 1f); // кнопки
        return body;
    }

    private static Color FlagPixel(int x, int y, int w, int h)
    {
        if (x >= 4 && x < 7)
            return new Color(0.7f, 0.7f, 0.72f, 1f); // древко
        if (y < 3 && x < 12)
            return new Color(0.4f, 0.4f, 0.42f, 1f); // основание

        // Флажок-треугольник
        int top = h - 4, bottom = h - 28;
        if (y <= top && y >= bottom && x >= 7)
        {
            float mid = (top + bottom) / 2f;
            float halfHeight = (top - bottom) / 2f * (1f - (x - 7f) / (w - 8f));
            if (Mathf.Abs(y - mid) <= halfHeight)
                return Color.white;
        }
        return new Color(0, 0, 0, 0);
    }
}
