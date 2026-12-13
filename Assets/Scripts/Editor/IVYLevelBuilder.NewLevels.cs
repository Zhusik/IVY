using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Ещё два уровня: «Вентиляция» (между Лабораторией и Оранжереей)
/// и «Ядро IVY» (погоня между Оранжереей и финалом).
/// </summary>
public static partial class IVYLevelBuilder
{
    private const string VentsScenePath = "Assets/Scenes/Vents.unity";
    private const string CoreScenePath = "Assets/Scenes/Core.unity";

    [MenuItem("IVY/Уровни/Вентиляция")]
    public static void BuildVentsMenu()
    {
        if (PrepareAssets()) { BuildVents(); UpdateBuildSettings(); }
    }

    [MenuItem("IVY/Уровни/Ядро IVY")]
    public static void BuildCoreMenu()
    {
        if (PrepareAssets()) { BuildCore(); UpdateBuildSettings(); }
    }

    // ───────────────────────────── Вентиляция ─────────────────────────────

    public static void BuildVents()
    {
        if (!EnsureDialogueUIPrefab())
            return;
        if (!BeginScene(VentsScenePath, out Scene scene, out Scene previous))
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

        SetupCameraAndLight(new Color(0.06f, 0.07f, 0.09f), new Color(0.8f, 0.88f, 1f), 0.85f);
        Background(decor, new Rect(-12, -26, 138, 64), Gen("LabWall"), new Color(0.6f, 0.66f, 0.75f));
        HangingIvy(decor, -4, 116, 22f);

        Solid(tiles, "WallLeft", new Rect(-2, -4, 2, 30), metal);
        Solid(tiles, "WallRight", new Rect(114, -4, 2, 30), metal);

        // Участок 1: первый вентилятор поднимает на стену
        Solid(tiles, "Ground1", new Rect(0, -4, 15, 4), metal);
        DialogueZone(props, "IntroDialogue", new Vector2(3f, 0f), "Vents_Intro", autoStart: true);
        Sign(decor, new Vector2(6f, 8f), "Встань в поток воздуха —\nон поднимет наверх");
        Fan(props, "Fan_1", new Vector2(11.5f, 0f), 13f);
        Solid(tiles, "Shaft_1", new Rect(15, -4, 3, 12), metal);

        // Участок 2: воздуховод под током
        Solid(tiles, "Duct_1", new Rect(18, 7, 14, 1), metal, tileSize: 1f);
        CheckpointAt(props, new Vector2(19.5f, 8f));
        Beam(hazards, "Trap_A", new Vector2(25.5f, 8f), 4.5f, onTime: 1.3f, offTime: 1.7f, offset: 0f);

        // Спуск по рассыпающимся ящикам
        Crumble(props, new Vector2(34.5f, 6f), crate, crateBreak);
        Crumble(props, new Vector2(38f, 4.5f), crate, crateBreak);
        Crumble(props, new Vector2(41.5f, 3f), crate, crateBreak);

        // Участок 3: лук и вентилятор с перебоями над шахтой
        Solid(tiles, "Ground2", new Rect(44, -4, 16, 4), metal);
        CheckpointAt(props, new Vector2(46f, 0f));
        Onion(props, new Vector2(53f, 0f));
        Sign(decor, new Vector2(56f, 9.5f), "Этот вентилятор барахлит.\nПрыгай, когда раскрутится!");
        Solid(tiles, "FanLedge", new Rect(61.5f, -8, 3, 2), metal, tileSize: 1f);
        Fan(props, "Fan_2", new Vector2(63f, -6f), 19f, alwaysOn: false, onTime: 2.6f, offTime: 1.6f);
        Solid(tiles, "Shaft_2", new Rect(66, -12, 10, 20), metal);

        // Участок 4: платформа над пропастью
        MovingPlatformAt(props, "Lift_1", new Vector2(79f, 8f), 4f, new Vector2(8, 0), metal, speed: 2.5f);

        // Участок 5: последний подъём к люку
        Solid(tiles, "Ground3", new Rect(90, -4, 24, 4), metal);
        CheckpointAt(props, new Vector2(92f, 0f));
        Fan(props, "Fan_3", new Vector2(100f, 0f), 15f);
        Solid(tiles, "ExitLedge", new Rect(103, 9, 11, 1), metal, tileSize: 1f);
        Hatch(props, new Vector2(110f, 10f), "Greenhouse");
        Sign(decor, new Vector2(108.5f, 17f), "Выход к оранжерее");

        KillZoneAt(hazards, new Rect(-10, -20, 135, 4));

        SpawnPlayer(new Vector2(2.5f, 0f));
        EnsureDialogueUI(scene);
        EndScene(scene, previous, VentsScenePath);
    }

    // ───────────────────────────── Ядро IVY ─────────────────────────────

    public static void BuildCore()
    {
        if (!EnsureDialogueUIPrefab())
            return;
        if (!BeginScene(CoreScenePath, out Scene scene, out Scene previous))
            return;

        Sprite metal = LoadSprite("Assets/Sprites/wood_set/3.png");
        Sprite mossy = LoadSprite("Assets/Sprites/wood_set/2.PNG");
        Sprite box = LoadSprite("Assets/Sprites/wood_set/box/1.png");
        Sprite[] crateBreak = Enumerable.Range(2, 4)
            .Select(i => LoadSprite($"Assets/Sprites/wood_set/box/{i}.png")).ToArray();

        var root = new GameObject("Level").transform;
        var tiles = Group("Geometry", root);
        var hazards = Group("Hazards", root);
        var props = Group("Interactive", root);
        var decor = Group("Decor", root);

        SetupCameraAndLight(new Color(0.04f, 0.08f, 0.05f), new Color(0.85f, 1f, 0.88f), 0.85f);
        Background(decor, new Rect(-40, -26, 176, 60), Gen("LabWall"), new Color(0.55f, 0.75f, 0.6f));
        HangingIvy(decor, -36, 132, 15f);

        Solid(tiles, "WallLeft", new Rect(-32, -4, 2, 30), metal);
        Solid(tiles, "WallRight", new Rect(129, -4, 2, 30), metal);

        // Старт: Барбара по рации, потом лоза срывается с места
        Solid(tiles, "GroundA", new Rect(-30, -4, 62, 4), mossy);
        DialogueZone(props, "IntroDialogue", new Vector2(2f, 0f), "Core_Intro", autoStart: true);
        Sign(decor, new Vector2(8f, 8f), "БЕГИ! Shift — бег");
        Solid(tiles, "Crate_1", new Rect(12, 0, 2, 2), box);
        Solid(tiles, "Crate_2", new Rect(20, 0, 2, 2), box);
        Solid(tiles, "Crate_3", new Rect(22, 0, 2, 4), box);

        // Пропасть и аллея с луком
        Solid(tiles, "GroundB", new Rect(35, -4, 20, 4), mossy);
        CheckpointAt(props, new Vector2(37f, 0f));
        Onion(props, new Vector2(47f, 0f));

        // Ящики над пропастью
        foreach (float x in new[] { 57.5f, 61f, 64.5f, 68f })
            Crumble(props, new Vector2(x, -1f), box, crateBreak);

        // Ступени
        Solid(tiles, "GroundC", new Rect(70, -4, 26, 4), mossy);
        CheckpointAt(props, new Vector2(72f, 0f));
        Solid(tiles, "Step_1", new Rect(80, 0, 3, 2), metal);
        Solid(tiles, "Step_2", new Rect(83, 0, 3, 4), metal);
        Onion(props, new Vector2(91f, 0f));

        // Финишная прямая и консоль ядра
        Solid(tiles, "GroundD", new Rect(99, -4, 30, 4), metal);
        CheckpointAt(props, new Vector2(101f, 0f));
        var wall = ChaseWall(hazards, -14f, 0f);

        var console = Terminal(props, "CoreConsole", new Vector2(117f, 0f));
        SetField(console, "hackTime", 1.6f);
        SetField(console, "countsForPower", false);
        Sign(decor, new Vector2(117f, 6.5f), "Держи E — запереть IVY");
        ContainmentPod(decor, new Vector2(123.5f, 0f));

        var loaderGo = new GameObject("CoreLock");
        loaderGo.transform.SetParent(props, false);
        var loader = loaderGo.AddComponent<SceneLoader>();
        SetField(loader, "targetScene", "Ending");
        SetField(loader, "delay", 0.8f);
        SetField(loader, "dialogueBefore", LoadInk("Core_Locked"));
        AddListener(console, "onHacked", wall.Stop);
        AddListener(console, "onHacked", loader.Load);

        KillZoneAt(hazards, new Rect(-35, -16, 170, 4));

        SpawnPlayer(new Vector2(2f, 0f));
        EnsureDialogueUI(scene);
        EndScene(scene, previous, CoreScenePath);
    }

    // ───────────────────────── Новые блоки ─────────────────────────

    /// <summary>Вентилятор в полу и поток воздуха высотой height.</summary>
    private static Updraft Fan(Transform parent, string name, Vector2 basePoint, float height,
        bool alwaysOn = true, float onTime = 2.5f, float offTime = 1.5f, float offset = 0f)
    {
        const float width = 2.4f;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = basePoint;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(width, height);
        col.offset = new Vector2(0f, height / 2f);

        SpriteAt(go.transform, "Housing", Gen("Pixel"), new Vector2(0f, 0.25f), new Vector2(width + 0.8f, 0.5f), OrderProps + 1)
            .color = new Color(0.28f, 0.31f, 0.36f);
        var blades = SpriteAt(go.transform, "Blades", Gen("Fan"), new Vector2(0f, 1f), new Vector2(1.6f, 1.6f), OrderProps + 2);

        // Полосы ветра: на один период короче зоны, чтобы при прокрутке не вылезать за неё.
        Sprite wind = Gen("Wind");
        float period = wind != null ? wind.bounds.size.y : 2f;
        float streakHeight = Mathf.Max(period, height - period);
        var streaks = TiledSprite(go.transform, "Wind", wind, new Vector2(0f, streakHeight / 2f),
            new Vector2(width, streakHeight), OrderProps - 1, unlitMaterial);
        streaks.color = new Color(0.8f, 0.95f, 1f, 0.55f);

        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1f, 0f);
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(0.55f, 0.85f, 1f);
        light.pointLightOuterRadius = 3.5f;
        light.intensity = 0.7f;

        var updraft = go.AddComponent<Updraft>();
        SetField(updraft, "alwaysOn", alwaysOn);
        SetField(updraft, "onTime", onTime);
        SetField(updraft, "offTime", offTime);
        SetField(updraft, "timeOffset", offset);
        SetField(updraft, "spinner", blades.transform);
        SetField(updraft, "streaks", streaks);
        return updraft;
    }

    /// <summary>Люк-выход: касание переносит на следующий уровень.</summary>
    private static void Hatch(Transform parent, Vector2 groundPoint, string targetScene)
    {
        var go = new GameObject("ExitHatch");
        go.transform.SetParent(parent, false);
        go.transform.position = groundPoint;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.5f, 4f);
        col.offset = new Vector2(0f, 2f);

        SpriteAt(go.transform, "Door", LoadSprite("Assets/Sprites/Design/LAB_DOOR.png"),
            new Vector2(0f, 2.5f), new Vector2(5f, 5f), OrderProps);

        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 4.6f, 0f);
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(0.3f, 1f, 0.4f);
        light.pointLightOuterRadius = 4f;
        light.intensity = 1.2f;

        var finish = go.AddComponent<FinishPortal2D>();
        SetField(finish, "targetScene", targetScene);
    }

    /// <summary>Стена лозы, которая гонится за игроком слева направо.</summary>
    private static ChasingWall2D ChaseWall(Transform parent, float frontX, float groundY)
    {
        var go = new GameObject("IvyWall");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector2(frontX, groundY);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(6f, 40f);
        col.offset = new Vector2(-3f, 10f);

        // Тёмная масса + стебли + крупные листья спереди.
        SpriteAt(go.transform, "Mass", Gen("Pixel"), new Vector2(-8f, 10f), new Vector2(14f, 44f), OrderDecorFront - 2)
            .color = new Color(0.04f, 0.14f, 0.05f);
        for (int i = 0; i < 6; i++)
        {
            var stem = TiledSprite(go.transform, "Stem", Gen("Vine"), new Vector2(-5f + i * 1f, 10f),
                new Vector2(1.6f, 44f), OrderDecorFront - 1);
            float shade = 0.65f + 0.07f * i;
            stem.color = new Color(shade, shade, shade, 1f);
        }

        var leaves = new[] { "IvyHIGH", "IvyMID", "IvyLOW", "IvyTOP" }
            .Select(n => LoadSprite($"Assets/Sprites/Design/{n}.png")).Where(s => s != null).ToArray();
        for (int i = 0; i < 5 && leaves.Length > 0; i++)
        {
            var leaf = SpriteAt(go.transform, "Leaves", leaves[i % leaves.Length],
                new Vector2(-1.5f, -2f + i * 5f), new Vector2(7f, 7f), OrderDecorFront);
            leaf.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); // срез спрайта — внутрь массы
        }

        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(1f, 3f, 0f);
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(0.4f, 1f, 0.4f);
        light.pointLightOuterRadius = 8f;
        light.intensity = 0.9f;

        var wall = go.AddComponent<ChasingWall2D>();
        SetField(wall, "wallSpeed", 4.2f);
        SetField(wall, "startDelay", 1.5f);
        SetField(wall, "acceleration", 0.05f);
        SetField(wall, "maxSpeed", 6.3f);
        SetField(wall, "catchUpDistance", 15f);
        SetField(wall, "catchUpMultiplier", 1.6f);
        SetField(wall, "respawnGap", 15f);
        return wall;
    }

    /// <summary>Стеклянная капсула с образцом IVY — цель последнего уровня.</summary>
    private static void ContainmentPod(Transform parent, Vector2 groundPoint)
    {
        var go = new GameObject("ContainmentPod");
        go.transform.SetParent(parent, false);
        go.transform.position = groundPoint;

        var frame = new Color(0.3f, 0.34f, 0.4f);
        SpriteAt(go.transform, "Base", Gen("Pixel"), new Vector2(0f, 0.4f), new Vector2(5f, 0.8f), OrderProps + 1).color = frame;
        SpriteAt(go.transform, "Cap", Gen("Pixel"), new Vector2(0f, 10.6f), new Vector2(5f, 0.8f), OrderProps + 1).color = frame;
        SpriteAt(go.transform, "Glass", Gen("Pixel"), new Vector2(0f, 5.5f), new Vector2(4f, 9.4f), OrderProps - 1, unlitMaterial)
            .color = new Color(0.4f, 1f, 0.55f, 0.25f);
        TiledSprite(go.transform, "Sample", Gen("Vine"), new Vector2(0f, 5.5f), new Vector2(2f, 9f), OrderProps);

        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 5.5f, 0f);
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(0.4f, 1f, 0.5f);
        light.pointLightOuterRadius = 9f;
        light.intensity = 1.4f;
    }

    // ───────────────────── Текстуры для новых блоков ─────────────────────

    private static Color FanPixel(int x, int y, int w, int h)
    {
        float dx = x + 0.5f - w / 2f, dy = y + 0.5f - h / 2f;
        float r = Mathf.Sqrt(dx * dx + dy * dy);
        if (r > 15.5f)
            return new Color(0, 0, 0, 0);
        if (r > 14f)
            return new Color(0.16f, 0.17f, 0.2f, 1f); // обод
        if (r < 3.5f)
            return new Color(0.55f, 0.58f, 0.63f, 1f); // ступица

        // Четыре изогнутые лопасти.
        float a = Mathf.Atan2(dy, dx) + r * 0.06f;
        float blade = Mathf.Repeat(a / (Mathf.PI / 2f), 1f);
        if (blade < 0.38f)
            return Color.Lerp(new Color(0.75f, 0.78f, 0.82f, 1f), new Color(0.45f, 0.48f, 0.53f, 1f), blade / 0.38f);
        return new Color(0.09f, 0.1f, 0.12f, 0.85f);
    }

    private static Color WindPixel(int x, int y, int w, int h)
    {
        bool dashA = (x == 3 || x == 4) && y >= 2 && y < 14;
        bool dashB = (x == 11 || x == 12) && y >= 18 && y < 30;
        bool dashC = x == 8 && y >= 8 && y < 16;
        if (dashA || dashB)
            return new Color(1f, 1f, 1f, 0.75f);
        if (dashC)
            return new Color(1f, 1f, 1f, 0.45f);
        return new Color(0, 0, 0, 0);
    }
}
