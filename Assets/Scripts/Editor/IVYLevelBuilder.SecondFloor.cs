using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Второй этаж — офис OLL с компьютерами. Лестница наверх заперта охранной системой:
/// цифры пароля разбросаны по этажу (почта и чат на компьютерах, надписи на стенах),
/// а вводится пароль на компьютере охраны у выхода.
/// Сборка идёт прямо в Assets/Scenes/SecondFloor.unity: меню паузы и EventSystem
/// из сцены сохраняются, всё остальное пересоздаётся (повторный запуск ничего не дублирует).
/// </summary>
public static partial class IVYLevelBuilder
{
    private const string SecondFloorPath = "Assets/Scenes/SecondFloor.unity";
    private const string LoginScreenPath = "Assets/Sprites/UI/Desktop - 2.png";
    private const string DesktopScreenPath = "Assets/Sprites/UI/Desktop - 3.png";
    private const string DigitsPath = "Assets/Sprites/Design/numbers.png";
    private const string SecondFloorPassword = "7482";

    // Объекты, которые сборка создаёт сама (их можно удалять при пересборке).
    private static readonly string[] SecondFloorGenerated =
        { "Main Camera", "Global Light 2D", "Level", "Player", "PasswordPuzzle" };

    private const float F2 = -3.05f;          // верх пола (там стоят ноги), как на 1-м и 3-м этажах
    private const int OrderWalls = -10;

    [MenuItem("IVY/Уровни/2-й этаж (компьютеры)")]
    public static void BuildSecondFloorMenu()
    {
        if (!PrepareAssets() || !EnsureDialogueUIPrefab())
            return;
        BuildSecondFloor();
    }

    public static void BuildSecondFloor()
    {
        if (LoadInk("Intro_SecondFloor") == null)
        {
            AssetDatabase.ImportAsset("Assets/DialogueINK/Intro_SecondFloor.ink");
            Debug.LogWarning("IVY: диалог Intro_SecondFloor ещё компилируется — запусти сборку 2-го этажа ещё раз через пару секунд.");
        }

        EditScene(SecondFloorPath, BuildSecondFloorInto);
        AddSceneToBuildAfter(SecondFloorPath, FirstFloorPath);
    }

    private static int BuildSecondFloorInto(Scene scene)
    {
        Scene previousActive = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(scene);
        try
        {
            // Старая камера могла быть камерой для Canvas меню паузы — запомним, кому её вернуть.
            var oldCameras = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).ToList();
            var canvasesNeedingCamera = FindInScene<Canvas>(scene)
                .Where(c => c.worldCamera != null && oldCameras.Contains(c.worldCamera)).ToList();

            foreach (var go in scene.GetRootGameObjects())
            {
                if (SecondFloorGenerated.Contains(go.name))
                    Object.DestroyImmediate(go);
            }

            currentFollow = null;
            var cam = CreateCamera(new Color(0.09f, 0.13f, 0.11f), 6f);
            var follow = cam.gameObject.AddComponent<CamFollow>();
            follow.followSpeed = 2f;
            follow.yOffset = 2f;
            currentFollow = follow;
            foreach (var canvas in canvasesNeedingCamera)
                canvas.worldCamera = cam;

            // Обычный дневной свет: без него точечные огни (искры, мониторы) сделали бы всё чёрным.
            GlobalLight(Color.white, 1f);

            BuildSecondFloorLevel(scene, cam, follow);
            EnsureDialogueUI(scene);
        }
        finally
        {
            if (previousActive.IsValid() && previousActive.isLoaded)
                SceneManager.SetActiveScene(previousActive);
        }
        return 1;
    }

    private static void BuildSecondFloorLevel(Scene scene, Camera cam, CamFollow follow)
    {
        Sprite crate = LoadSprite("Assets/Sprites/wood_set/1.png");
        Sprite metal = LoadSprite("Assets/Sprites/wood_set/3.png");
        Sprite arrow = LoadSprite("Assets/Sprites/wood_set/4.png");
        Sprite box = LoadSprite("Assets/Sprites/wood_set/box/1.png");
        Sprite[] boxBreak = Enumerable.Range(2, 4)
            .Select(i => LoadSprite($"Assets/Sprites/wood_set/box/{i}.png")).ToArray();
        Sprite login = LoadSprite(LoginScreenPath);
        Sprite desktop = LoadSprite(DesktopScreenPath);
        Sprite[] digits = LoadDigitSprites();

        var root = new GameObject("Level").transform;
        var decor = Group("Decor", root);
        var tiles = Group("Geometry", root);
        var props = Group("Interactive", root);
        var hazards = Group("Hazards", root);

        // ── Пол, стены, плющ ──
        float wallTop = OfficeShell(decor, tiles, -10f, 128f);

        var puzzleGo = new GameObject("PasswordPuzzle");
        var puzzle = puzzleGo.AddComponent<PasswordPuzzle>();
        SetField(puzzle, "password", SecondFloorPassword);

        // ── Зона A: лифтовой холл ──
        Wall(tiles, "BoundLeft", -3.5f);
        FloorDoor(decor, "Elevator_2", "Assets/Sprites/Design/2NDFLOOR.png", 1f);
        DialogueZone(props, "IntroDialogue", new Vector2(4f, F2), "Intro_SecondFloor", autoStart: true);
        DarkSign(decor, new Vector2(8.5f, F2 + 7.6f), "2 этаж · офис OLL");
        DarkSign(decor, new Vector2(8.5f, F2 + 6.4f), "E — сесть за компьютер", 6f);

        Desk(props, "Desk_IT", 12f, out var monitorIT);
        OfficePc(props, "Desk_IT", monitorIT, desktop, 1, "Почта",
            "Почта · от: IT-отдел",
            "Коллеги, ещё раз: пароль от охранной системы НЕ пишем на стикерах и НЕ рисуем на стенах!\n\n" +
            "Кто опять написал на доске объявлений, что вторая цифра — <b>4</b>?\n\n" +
            "Остальные цифры знают только охрана и админ.");

        Desk(props, "Desk_Accounting", 18.5f, out var monitorAcc);
        OfficePc(props, "Desk_Accounting", monitorAcc, desktop, -1, "",
            "Почта · от: Бухгалтерия",
            "Тема: СРОЧНО!!!\n\nКто съел мой обед из общего холодильника? Там был подписанный контейнер.\n\n" +
            "P.S. И уберите уже этот плющ с принтера, он печатает только листья.");

        // ── Зона B: опенспейс, полка с надписью ──
        Arrow(decor, arrow, new Vector2(22f, F2));
        Crate(tiles, crate, new Vector2(24.5f, F2));
        Crate(tiles, crate, new Vector2(26.6f, F2));
        Crate(tiles, crate, new Vector2(26.6f, F2 + 1.8f));
        Shelf(tiles, "Shelf_1", 28.4f, 35f, F2 + 5.4f, metal);
        DigitBoard(props, digits, SecondFloorPassword, 0, new Vector2(32.4f, F2 + 8.1f), "1-я");
        DarkSign(decor, new Vector2(31.7f, F2 + 10.9f), "Доска объявлений", 6f);

        Desk(props, "Desk_Marketing", 38.5f, out var monitorMk);
        OfficePc(props, "Desk_Marketing", monitorMk, desktop, -1, "",
            "Чат · Маркетинг",
            "— Слоган для IVY: «Растёт вместе с вашим бизнесом»?\n" +
            "— Растёт она уже вместе со зданием...\n" +
            "— Ладно, пусть будет «Зелёная энергия».\n" +
            "— Она провода ест, если что.");

        CheckpointAt(props, new Vector2(43f, F2));

        // ── Зона C: серверная ──
        DarkSign(decor, new Vector2(52f, F2 + 7.9f), "Серверная");
        DarkSign(decor, new Vector2(52f, F2 + 6.7f), "Оборванный кабель искрит — жди, пока погаснет", 6f);
        Beam(hazards, "Cable_1", new Vector2(48f, F2), wallTop - F2, onTime: 1.2f, offTime: 1.8f, offset: 0f);

        Crate(tiles, crate, new Vector2(53f, F2));
        ServerRack(tiles, "Rack_1", new Rect(54.6f, F2, 3f, 3.4f), metal);
        ServerRack(tiles, "Rack_2", new Rect(59f, F2, 3f, 5f), metal);
        // Под током всё время: перепрыгни со стойки на стойку (Shift — разбег).
        Beam(hazards, "Cable_2", new Vector2(63.1f, F2), 4f, alwaysOn: true);
        ServerRack(tiles, "Rack_3", new Rect(64.2f, F2, 3f, 3.4f), metal);
        DarkSign(decor, new Vector2(63f, F2 + 8f), "Перепрыгни! Shift — разбег", 6f);

        Beam(hazards, "Cable_3", new Vector2(71.5f, F2), wallTop - F2, onTime: 1f, offTime: 1.7f, offset: 0.6f);

        Desk(props, "Desk_Admin", 76.5f, out var monitorAdm);
        OfficePc(props, "Desk_Admin", monitorAdm, desktop, 2, "Чат админа",
            "Чат · Охрана ↔ Админ",
            "Охрана: какой там пароль от системы? Опять забыл.\n" +
            "Админ: третья цифра — <b>8</b>. Остальное ищи сам, я не справочное бюро.\n" +
            "Охрана: а первая?\n" +
            "Админ: на доске объявлений, где ж ещё. Всё равно уже весь офис знает.");

        CheckpointAt(props, new Vector2(81f, F2));

        // ── Зона D: архив, надпись под потолком ──
        DarkSign(decor, new Vector2(86f, F2 + 8.4f), "Архив");
        Crate(tiles, crate, new Vector2(85f, F2));
        Crate(tiles, crate, new Vector2(87.1f, F2));
        Crate(tiles, crate, new Vector2(87.1f, F2 + 1.8f));
        Crate(tiles, crate, new Vector2(89.2f, F2));
        Crate(tiles, crate, new Vector2(89.2f, F2 + 1.8f));
        // Верхняя коробка старая — проломится, если на ней стоять.
        Crumble(props, new Vector2(89.2f, F2 + 4.6f), box, boxBreak);
        Shelf(tiles, "Shelf_2", 91.4f, 97.5f, F2 + 7.4f, metal);
        DigitBoard(props, digits, SecondFloorPassword, 3, new Vector2(95f, F2 + 9.9f), "4-я");

        // ── Зона E: пост охраны и лестница ──
        DarkSign(decor, new Vector2(106f, F2 + 7.6f), "Пост охраны");
        Desk(props, "Desk_Security", 104f, out var monitorSec);

        var exitDoor = FloorDoor(decor, "Stairs_3", "Assets/Sprites/Design/3RDFLOOR.png", 111.5f);
        // Лампа над дверью: красная — заперто, зелёная — открыто.
        var lamp = SpriteAt(decor, "StatusLamp", Gen("Pixel"),
            Vector2.zero, new Vector2(0.6f, 0.6f), 4, unlitMaterial);
        lamp.transform.position = new Vector3(111.5f, exitDoor.bounds.max.y + 0.6f, 0f);
        var lampLightGo = new GameObject("StatusLight");
        lampLightGo.transform.SetParent(decor, false);
        lampLightGo.transform.position = lamp.transform.position;
        var lampLight = lampLightGo.AddComponent<Light2D>();
        lampLight.lightType = Light2D.LightType.Point;
        lampLight.pointLightOuterRadius = 3f;
        lampLight.intensity = 1.1f;
        // Сразу красная, чтобы и в редакторе было видно, что дверь заперта.
        lamp.color = lampLight.color = new Color(1f, 0.25f, 0.2f);

        var security = SecurityPc(props, monitorSec, login, desktop, lamp, lampLight);

        // Вернулись с 3-го этажа (лифтом) — дверь уже открыта, вступление про блокировку не нужно.
        var intro = props.Find("IntroDialogue");
        if (intro != null)
        {
            var so = new SerializedObject(security);
            var hide = so.FindProperty("hideWhenUnlocked");
            hide.arraySize = 1;
            hide.GetArrayElementAtIndex(0).objectReferenceValue = intro.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var doorGo = new GameObject("ExitDoor");
        doorGo.transform.SetParent(props, false);
        doorGo.transform.position = new Vector3(111.5f, F2, 0f);
        var doorCol = doorGo.AddComponent<BoxCollider2D>();
        doorCol.isTrigger = true;
        doorCol.size = new Vector2(3f, 4.5f);
        doorCol.offset = new Vector2(0f, 2.25f);
        var door = doorGo.AddComponent<DoorInteraction>();
        SetField(door, "targetScene", "ThirdFloor");
        SetField(door, "promptOffset", (object)new Vector3(0f, 8.9f, 0f));
        SetField(door, "requiredComputer", security);
        SetField(door, "lockedText", "Заперто. Нужен пароль на компьютере охраны");

        Wall(tiles, "BoundRight", 115.5f);

        SpawnPlayer(new Vector2(4f, F2));

        // ── Камера: не выше потолка и не дальше краёв стен ──
        float halfW = cam.orthographicSize * 16f / 9f;
        SetField(follow, "useBounds", true);
        SetField(follow, "minPosition", (object)new Vector2(-10000f, -10000f));
        SetField(follow, "maxPosition", (object)new Vector2(10000f, wallTop - cam.orthographicSize));
        SetField(follow, "clampToLevelEdges", true);
        SetField(follow, "levelEdges", (object)new Vector2(-10f, 124f));
        var camPos = cam.transform.position;
        cam.transform.position = new Vector3(Mathf.Max(camPos.x, -10f + halfW), Mathf.Min(camPos.y, wallTop - cam.orthographicSize), -10f);
    }

    // ───────────────────────── Блоки офиса ─────────────────────────

    /// <summary>Пол, стены WallsLVL3 и плющ под потолком. Возвращает высоту верхнего края стен.</summary>
    private static float OfficeShell(Transform decor, Transform tiles, float fromX, float toX)
    {
        Sprite floor = LoadSprite("Assets/Sprites/Map/Floor.png");
        for (float x = fromX; x < toX; x += 16f)
            SpriteAt(decor, "Floor", floor, new Vector2(x + 8f, -4f), floor.bounds.size, 2);

        var floorCol = new GameObject("FloorCollider");
        floorCol.transform.SetParent(tiles, false);
        floorCol.transform.position = new Vector3((fromX + toX) / 2f, F2 - 1.5f, 0f);
        floorCol.layer = GroundLayer;
        floorCol.isStatic = true;
        floorCol.AddComponent<BoxCollider2D>().size = new Vector2(toX - fromX, 3f);

        var walls = LoadSprites("Assets/Sprites/Map/WallsLVL3.png");
        Vector2 wallSize = walls[0].bounds.size * 1.34f;
        float step = wallSize.x - 0.15f;
        float wallTop = float.MinValue;
        int i = 0;
        for (float x = fromX; x < toX + step; x += step, i++)
        {
            // Соседние куски чуть перекрываются — разный порядок, чтобы шов не «мигал».
            var sr = SpriteAt(decor, "Wall", walls[i % walls.Length], new Vector2(x, 3.09f), wallSize,
                OrderWalls - (i % 2));
            wallTop = Mathf.Max(wallTop, sr.bounds.max.y);
        }

        var ivy = new[] { "IvyTOP", "IvyMID", "IvyHIGH", "IvyLOW" }
            .SelectMany(n => LoadSprites($"Assets/Sprites/Design/{n}.png")).ToArray();
        var rng = new System.Random(2);
        // Над досками с цифрами плющ не вешаем, чтобы их было видно.
        var keepClear = new[] { (28f, 36.5f), (91f, 99f) };
        int k = 0;
        for (float x = fromX + 3f; x < toX - 2f; x += 6f + (float)rng.NextDouble() * 4f)
        {
            if (keepClear.Any(r => x > r.Item1 && x < r.Item2))
                continue;
            var sprite = ivy[rng.Next(ivy.Length)];
            Vector2 size = (Vector2)sprite.bounds.size * 1.11f;
            var sr = SpriteAt(decor, "Ivy", sprite, Vector2.zero, size, -6 + (k % 4));
            // Верх лозы — у потолка; z чуть разный, чтобы перекрытия всегда рисовались одинаково.
            sr.transform.position = new Vector3(x, wallTop - 0.3f - size.y / 2f, 0.02f + 0.002f * k);
            k++;
        }
        return wallTop;
    }

    /// <summary>Невидимая стена — край уровня.</summary>
    private static void Wall(Transform parent, string name, float x)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, F2 + 7f, 0f);
        go.layer = GroundLayer;
        go.AddComponent<BoxCollider2D>().size = new Vector2(1f, 14f);
    }

    /// <summary>Дверь лифта/лестницы с номером этажа (как 2NDFLOOR на первом этаже).</summary>
    private static SpriteRenderer FloorDoor(Transform parent, string name, string spritePath, float x)
    {
        Sprite sprite = LoadSprite(spritePath);
        Vector2 size = (Vector2)sprite.bounds.size * 2.08f;
        var sr = SpriteAt(parent, name, sprite, Vector2.zero, size, -2);
        sr.transform.position = new Vector3(x, F2 + 0.35f + size.y / 2f, 0f);
        return sr;
    }

    /// <summary>Стол с компьютером OLL. На столешницу можно запрыгнуть, сквозь стол — пройти.</summary>
    private static GameObject Desk(Transform parent, string name, float x, out Vector2 monitor)
    {
        Sprite table = LoadSprite("Assets/Sprites/Map/TABLE.png");
        const float width = 4.4f;
        Vector2 size = new Vector2(width, width * table.bounds.size.y / table.bounds.size.x);

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, F2, 0f);
        SpriteAt(go.transform, "Sprite", table, new Vector2(0f, size.y / 2f), size, 3);

        // Точки на исходной картинке 500×500: столешница y=252, центр монитора (367, 305).
        Rect r = table.rect;
        float surface = (252f - r.y) / r.height * size.y;
        monitor = new Vector2(
            x + (367f - r.center.x) / r.width * size.x,
            F2 + (305f - r.y) / r.height * size.y);

        var top = new GameObject("Top");
        top.transform.SetParent(go.transform, false);
        top.transform.localPosition = new Vector3(0f, surface - 0.15f, 0f);
        top.layer = GroundLayer;
        var col = top.AddComponent<BoxCollider2D>();
        col.size = new Vector2(width * 0.9f, 0.3f);
        col.usedByEffector = true;
        var effector = top.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 150f;
        return go;
    }

    private static OfficeComputer OfficePc(Transform parent, string deskName, Vector2 monitor, Sprite screen,
        int slot, string source, string title, string body)
    {
        var desk = parent.Find(deskName).gameObject;
        var col = desk.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(4.4f, 4.5f);
        col.offset = new Vector2(0f, 2.25f);

        var lightGo = new GameObject("ScreenLight");
        lightGo.transform.SetParent(desk.transform, false);
        lightGo.transform.position = monitor;
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(0.55f, 1f, 0.65f);
        light.pointLightOuterRadius = slot >= 0 ? 2.6f : 1.6f;
        light.pointLightInnerRadius = 0.2f;
        light.intensity = slot >= 0 ? 1.4f : 0.6f;

        var pc = desk.AddComponent<OfficeComputer>();
        SetField(pc, "screenSprite", screen);
        SetField(pc, "title", title);
        SetField(pc, "body", body);
        SetField(pc, "revealsSlot", slot);
        SetField(pc, "clueSource", string.IsNullOrEmpty(source) ? title : source);
        SetField(pc, "screenLight", light);
        SetField(pc, "promptOffset", (object)new Vector3(monitor.x - desk.transform.position.x, monitor.y - F2 + 1.3f, 0f));
        return pc;
    }

    private static SecurityComputer SecurityPc(Transform parent, Vector2 monitor, Sprite login, Sprite desktop,
        SpriteRenderer lamp, Light2D lampLight)
    {
        var desk = parent.Find("Desk_Security").gameObject;
        var col = desk.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(4.4f, 4.5f);
        col.offset = new Vector2(0f, 2.25f);

        var lightGo = new GameObject("ScreenLight");
        lightGo.transform.SetParent(desk.transform, false);
        lightGo.transform.position = monitor;
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(0.55f, 1f, 0.65f);
        light.pointLightOuterRadius = 2.6f;
        light.intensity = 1.4f;

        var pc = desk.AddComponent<SecurityComputer>();
        SetField(pc, "loginSprite", login);
        SetField(pc, "desktopSprite", desktop);
        SetField(pc, "fallbackPassword", SecondFloorPassword);
        SetField(pc, "statusLight", lampLight);
        SetField(pc, "statusLamp", lamp);
        SetField(pc, "promptOffset", (object)new Vector3(monitor.x - desk.transform.position.x, monitor.y - F2 + 1.3f, 0f));
        return pc;
    }

    /// <summary>Тонкая полка: снизу можно запрыгнуть сквозь неё, сверху — стоять.</summary>
    private static void Shelf(Transform parent, string name, float x0, float x1, float top, Sprite tile)
    {
        const float thickness = 0.5f;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((x0 + x1) / 2f, top - thickness / 2f, 0f);
        go.layer = GroundLayer;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(x1 - x0, thickness);
        col.usedByEffector = true;
        var effector = go.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 150f;
        FillTiles(go.transform, new Vector2(x1 - x0, thickness), tile, thickness);

        // Кронштейны под полкой
        foreach (float bx in new[] { x0 + 0.6f, x1 - 0.6f })
        {
            var bracket = SpriteAt(go.transform, "Bracket", Gen("Pixel"), Vector2.zero, new Vector2(0.18f, 0.9f), -1);
            bracket.transform.position = new Vector3(bx, top - thickness - 0.45f, 0f);
            bracket.color = new Color(0.25f, 0.27f, 0.3f);
        }
    }

    /// <summary>Серверная стойка: твёрдый блок с мигающими (на вид) лампочками.</summary>
    private static void ServerRack(Transform parent, string name, Rect r, Sprite metal)
    {
        var go = Solid(parent, name, r, metal, tileSize: 1f);
        var rng = new System.Random(name.GetHashCode());
        for (float y = r.yMin + 0.5f; y < r.yMax - 0.3f; y += 0.6f)
        {
            for (float x = r.xMin + 0.5f; x < r.xMax - 0.3f; x += 0.7f)
            {
                if (rng.NextDouble() < 0.45)
                    continue;
                var led = SpriteAt(go.transform, "Led", Gen("Pixel"), Vector2.zero, new Vector2(0.14f, 0.14f), 2, unlitMaterial);
                led.transform.position = new Vector3(x, y, 0f);
                led.color = rng.NextDouble() < 0.75 ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.6f, 0.2f);
            }
        }
    }

    /// <summary>Доска с цифрой пароля из numbers.png. Цифра засчитывается, когда Сэм до неё дотронется.</summary>
    private static void DigitBoard(Transform parent, Sprite[] digits, string password, int slot, Vector2 center, string caption)
    {
        int d = password[slot] - '0';
        Sprite sprite = digits != null && digits.Length == 10 ? digits[d == 0 ? 9 : d - 1] : null;

        var go = new GameObject($"Digit_{slot + 1}");
        go.transform.SetParent(parent, false);
        go.transform.position = center;

        var frame = SpriteAt(go.transform, "Frame", Gen("Pixel"), Vector2.zero, new Vector2(2.3f, 3.3f), -3);
        frame.color = new Color(0.22f, 0.16f, 0.1f);
        var board = SpriteAt(go.transform, "Board", Gen("Pixel"), Vector2.zero, new Vector2(2f, 3f), -2);
        board.color = new Color(0.92f, 0.9f, 0.82f);

        SpriteRenderer digit = null;
        if (sprite != null)
        {
            float h = 2.4f;
            Vector2 size = new Vector2(h * sprite.bounds.size.x / sprite.bounds.size.y, h);
            digit = SpriteAt(go.transform, "Digit", sprite, new Vector2(0f, 0.15f), size, -1);
        }
        else
        {
            WorldText(go.transform, center + new Vector2(0f, 0.15f), password[slot].ToString(), 20f, Color.black)
                .sortingOrder = -1;
        }

        var label = WorldText(go.transform, center + new Vector2(0f, -1.25f), caption, 4f, new Color(0.15f, 0.1f, 0.05f));
        label.sortingOrder = -1;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(3.2f, 4.2f);
        col.offset = new Vector2(0f, -1f);

        var pd = go.AddComponent<PasswordDigit>();
        SetField(pd, "slot", slot);
        var so = new SerializedObject(pd);
        var arr = so.FindProperty("highlight");
        arr.arraySize = 1;
        arr.GetArrayElementAtIndex(0).objectReferenceValue = board;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Arrow(Transform parent, Sprite arrow, Vector2 groundPoint)
    {
        if (arrow == null)
            return;
        var sr = SpriteAt(parent, "Arrow", arrow, Vector2.zero, new Vector2(1.8f, 1.8f), 4);
        sr.transform.position = new Vector3(groundPoint.x, groundPoint.y + 0.9f, 0f);
    }

    /// <summary>Тёмная надпись — на светлых стенах офиса белый текст почти не читается.</summary>
    private static TextMeshPro DarkSign(Transform parent, Vector2 pos, string text, float size = 8f)
    {
        var tmp = WorldText(parent, pos, text, size, new Color(0.1f, 0.2f, 0.15f, 0.95f));
        tmp.sortingOrder = -1;
        return tmp;
    }

    private static Sprite[] LoadDigitSprites()
    {
        // Нарезка numbers.png: _0.._4 — цифры 1..5 (верхний ряд), _5.._9 — 6,7,8,9,0.
        var all = AssetDatabase.LoadAllAssetsAtPath(DigitsPath).OfType<Sprite>()
            .OrderBy(s => int.TryParse(s.name.Substring(s.name.LastIndexOf('_') + 1), out int n) ? n : 99)
            .ToArray();
        if (all.Length != 10)
            Debug.LogWarning($"IVY: в {DigitsPath} ожидалось 10 цифр, найдено {all.Length} — будет текст.");
        return all;
    }

    private static Sprite[] LoadSprites(string path)
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).ToArray();
        if (sprites.Length == 0)
            Debug.LogWarning($"IVY: спрайты не найдены — {path}");
        return sprites;
    }

    /// <summary>Ставит сцену в Build Settings сразу после другой (если её там ещё нет).</summary>
    private static void AddSceneToBuildAfter(string path, string afterPath)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path))
        {
            scenes.First(s => s.path == path).enabled = true;
            EditorBuildSettings.scenes = scenes.ToArray();
            return;
        }
        int index = scenes.FindIndex(s => s.path == afterPath);
        scenes.Insert(index < 0 ? scenes.Count : index + 1, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
