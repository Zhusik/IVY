using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Улучшения старых уровней. Всё новое складывается в объект «IVY_Upgrades»,
/// поэтому повторный запуск просто пересоздаёт его, ничего не дублируя.
/// </summary>
public static partial class IVYLevelBuilder
{
    private const string UpgradeRootName = "IVY_Upgrades";
    private const string DialogueUIPrefabPath = PrefabDir + "/DialogueUI.prefab";

    private const string FirstFloorPath = "Assets/Scenes/FirstFloor.unity";
    private const string BarbaraRoomPath = "Assets/Scenes/Barbara Room.unity";
    private const string FlowersPath = "Assets/Scenes/Загадка Цветки.unity";

    private const string SamPortrait = "Assets/Sprites/Avatars/Illustration123.png";
    private const string BarbaraPortrait = "Assets/Sprites/Avatars/Illustration123 (2).png";

    private static Scene editingScene;

    // В одну строку табличка почти сливалась с соседней «Пробел — прыжок».
    private const string FirstFloorMoveHint = "A / D — идти\nShift — бег";

    [MenuItem("IVY/Улучшить старые уровни")]
    public static void UpgradeOldLevels()
    {
        if (!PrepareAssets() || !EnsureDialogueUIPrefab())
            return;

        EditScene(FirstFloorPath, UpgradeFirstFloor);
        EditScene(OnionSourceScene, UpgradeThirdFloor);
        EditScene(BarbaraRoomPath, UpgradeBarbaraRoom);
        EditScene(PlayerSourceScene, UpgradeChase);
        EditScene(FlowersPath, UpgradeFlowers);
        Debug.Log("IVY: старые уровни улучшены.");
    }

    // ───────────────────────────── Сцены ─────────────────────────────

    private static int UpgradeFirstFloor(Scene scene)
    {
        const float floorTop = -3.05f;
        var root = BeginUpgrade(scene);
        UpgradePlayerAndGround(scene);
        EnsureDialogueUI(scene);

        // Вступление: Сэм сам заговорит, как только появится в коридоре.
        DialogueZone(root, "IntroDialogue", new Vector2(2f, floorTop), "Intro_FirstFloor", autoStart: true);

        Sign(root, new Vector2(7f, floorTop + 8.6f), FirstFloorMoveHint);
        Sign(root, new Vector2(19f, floorTop + 8.6f), "Пробел — прыжок\n(держи, чтобы прыгнуть выше)");
        Sign(root, new Vector2(37.5f, floorTop + 8.6f), "E — войти в дверь");

        // Ящики: учимся прыгать до погони.
        Sprite crate = LoadSprite("Assets/Sprites/wood_set/1.png");
        Crate(root, crate, new Vector2(16f, floorTop));
        Crate(root, crate, new Vector2(27f, floorTop));
        Crate(root, crate, new Vector2(30.5f, floorTop));
        Crate(root, crate, new Vector2(32.3f, floorTop));
        Crate(root, crate, new Vector2(32.3f, floorTop + 1.8f));

        // Пасхалка: «работник месяца» на стене.
        var picture = SpriteAt(root, "EmployeeOfTheMonth", LoadSprite("Assets/Sprites/Map/SAM_PICTURE.png"),
            new Vector2(23.5f, floorTop + 4.4f), new Vector2(2.6f, 2.6f), 1);
        picture.sharedMaterial = litMaterial;
        return 1;
    }

    private static int UpgradeThirdFloor(Scene scene)
    {
        const float floorTop = -3.05f;
        var root = BeginUpgrade(scene);
        UpgradePlayerAndGround(scene);
        EnsureDialogueUI(scene);

        foreach (var onion in FindInScene<OnionController>(scene))
        {
            onion.damage = 1;
            EditorUtility.SetDirty(onion);
        }

        DialogueZone(root, "OnionWarning", new Vector2(8f, floorTop), "Warning_ThirdFloor", autoStart: true);
        Sign(root, new Vector2(8f, floorTop + 8.6f), "Проходи под луком, пока он моргает");
        CheckpointAt(root, new Vector2(31f, floorTop));
        CheckpointAt(root, new Vector2(51f, floorTop));
        return 1;
    }

    private static int UpgradeBarbaraRoom(Scene scene)
    {
        const float floorTop = -4.66f;
        var root = BeginUpgrade(scene);
        UpgradePlayerAndGround(scene);
        EnsureDialogueUI(scene);

        // Барбара: дышит, разговаривает, звучит музыка встречи.
        var barbara = scene.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith("BARB_IDLE"));
        InRange talk = null;
        if (barbara != null)
        {
            var anim = barbara.GetComponent<SimpleSpriteAnimator>();
            if (anim == null)
                anim = barbara.AddComponent<SimpleSpriteAnimator>();
            var so = new SerializedObject(anim);
            var frames = so.FindProperty("frames");
            var sprites = new[] { "BARB_IDLE1", "BARB_IDLE2" }
                .Select(n => LoadSprite($"Assets/Sprites/Barbara/{n}.png")).Where(s => s != null).ToArray();
            frames.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            so.FindProperty("framesPerSecond").floatValue = 2f;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Зона разговора — отдельный дочерний объект, чтобы не трогать спрайт Барбары.
            var zone = new GameObject("TalkZone");
            zone.transform.SetParent(root, false);
            zone.transform.position = new Vector3(barbara.transform.position.x, floorTop, 0f);
            var col = zone.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(7f, 5f);
            col.offset = new Vector2(0f, 2.5f);
            talk = zone.AddComponent<InRange>();
            SetField(talk, "inkJSON", LoadInk("Barbara"));
            SetField(talk, "promptOffset", (object)new Vector3(0f, 5.2f, 0f));
            SetField(talk, "startSound", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/BarbaraMeet.mp3"));
        }
        else
        {
            Debug.LogWarning("IVY: в Barbara Room не найдена Барбара (BARB_IDLE...).");
        }

        // Рабочая дверь: раньше компонент двери висел на самом игроке, и выйти было нельзя.
        var door = new GameObject("ExitDoor");
        door.transform.SetParent(root, false);
        door.transform.position = new Vector3(3.28f, floorTop, 0f);
        var doorCol = door.AddComponent<BoxCollider2D>();
        doorCol.isTrigger = true;
        doorCol.size = new Vector2(3f, 4.5f);
        doorCol.offset = new Vector2(0f, 2.25f);
        var doorLogic = door.AddComponent<DoorInteraction>();
        SetField(doorLogic, "targetScene", "Laboratory");
        SetField(doorLogic, "promptOffset", (object)new Vector3(0f, 7.3f, 0f));
        SetField(doorLogic, "lockedText", "Сначала поговори с Барбарой");
        if (talk != null)
            SetField(doorLogic, "requiredConversation", talk);

        return 1;
    }

    private static int UpgradeChase(Scene scene)
    {
        const float floorTop = -3.95f;
        var root = BeginUpgrade(scene);
        UpgradePlayerAndGround(scene);

        Sign(root, new Vector2(8f, floorTop + 7.5f), "Лоза проснулась! Беги!\nShift — бег, Пробел — прыжок");
        CheckpointAt(root, new Vector2(57.5f, floorTop));
        return 1;
    }

    private static int UpgradeFlowers(Scene scene)
    {
        var canvas = FindInScene<Canvas>(scene).FirstOrDefault(c => c.isRootCanvas);
        if (canvas == null)
        {
            Debug.LogWarning("IVY: в сцене с цветами не найден Canvas.");
            return 0;
        }

        var old = canvas.transform.Find("IVY_Hint");
        if (old != null)
            Object.DestroyImmediate(old.gameObject);

        var panelGo = new GameObject("IVY_Hint", typeof(RectTransform));
        panelGo.transform.SetParent(canvas.transform, false);
        var panel = (RectTransform)panelGo.transform;
        panel.anchorMin = new Vector2(0.5f, 1f);
        panel.anchorMax = new Vector2(0.5f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(0f, -20f);
        panel.sizeDelta = new Vector2(1100f, 120f);
        var bg = panelGo.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.55f);
        bg.raycastTarget = false;

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(panel, false);
        var rect = (RectTransform)textGo.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(20f, 10f);
        rect.offsetMax = new Vector2(-20f, -10f);
        var text = textGo.AddComponent<TextMeshProUGUI>();
        text.text = "Раскрой все четыре цветка.\n" +
                    "Каждая кнопка переключает свой цветок и соседние по цепочке: " +
                    "красный — синий — жёлтый — фиолетовый.";
        text.fontSize = 30f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        return 1;
    }

    // ───────────────────────────── Общие шаги ─────────────────────────────

    private static Transform BeginUpgrade(Scene scene)
    {
        editingScene = scene;

        foreach (var old in scene.GetRootGameObjects().Where(g => g.name == UpgradeRootName).ToArray())
            Object.DestroyImmediate(old);

        var root = new GameObject(UpgradeRootName);
        SceneManager.MoveGameObjectToScene(root, scene);
        return root.transform;
    }

    /// <summary>
    /// Включает прыжок у старого игрока (GroundCheck + слой Ground),
    /// переводит полы и ящики на слой Ground и убирает лишнюю «дверь» с игрока.
    /// </summary>
    private static void UpgradePlayerAndGround(Scene scene)
    {
        foreach (var player in FindInScene<PlayerMovement>(scene))
        {
            foreach (var door in player.GetComponents<DoorInteraction>())
                Object.DestroyImmediate(door);

            var so = new SerializedObject(player);
            var groundCheck = so.FindProperty("groundCheck");
            if (groundCheck.objectReferenceValue == null)
            {
                var gc = new GameObject("GroundCheck").transform;
                gc.SetParent(player.transform, false);
                gc.localPosition = new Vector3(0f, -2f, 0f);
                groundCheck.objectReferenceValue = gc;
                so.FindProperty("jumpForce").floatValue = 12f;
            }
            so.FindProperty("groundLayer").intValue |= 1 << GroundLayer;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(player);
        }

        foreach (var col in FindInScene<Collider2D>(scene))
        {
            if (col.isTrigger || col.gameObject.layer != 0)
                continue;
            if (col.GetComponentInParent<PlayerMovement>() != null)
                continue;
            if (col.GetComponentInParent<ChasingWall2D>() != null)
                continue;
            var body = col.attachedRigidbody;
            if (body != null && body.bodyType == RigidbodyType2D.Dynamic)
                continue;

            col.gameObject.layer = GroundLayer;
            EditorUtility.SetDirty(col.gameObject);
        }

        // Стена-погоня — не земля (раньше могла попасть на слой Ground).
        foreach (var wall in FindInScene<ChasingWall2D>(scene))
        {
            if (wall.gameObject.layer == GroundLayer)
            {
                wall.gameObject.layer = 0;
                EditorUtility.SetDirty(wall.gameObject);
            }
        }

        ClampCameraToWalls(scene);
    }

    /// <summary>
    /// Камера не поднимается выше верхнего края стен (спрайты «Walls…») и не заезжает
    /// за края уровня, иначе при прыжке или у края виден пустой фон камеры.
    /// </summary>
    private static void ClampCameraToWalls(Scene scene)
    {
        FixCameraEdges(scene);
    }

    private static void EnsureDialogueUI(Scene scene)
    {
        if (FindInScene<DialogueManager>(scene).Any())
            return;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DialogueUIPrefabPath);
        var ui = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        ui.name = "DialogueUI";
    }

    private static void DialogueZone(Transform parent, string name, Vector2 groundPoint, string ink, bool autoStart)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = groundPoint;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(3f, 6f);
        col.offset = new Vector2(0f, 3f);
        var talk = go.AddComponent<InRange>();
        SetField(talk, "inkJSON", LoadInk(ink));
        SetField(talk, "autoStartOnce", autoStart);
        SetField(talk, "repeatable", !autoStart);
    }

    private static void Crate(Transform parent, Sprite sprite, Vector2 bottomCenter)
    {
        const float size = 1.8f;
        var go = new GameObject("Crate");
        go.transform.SetParent(parent, false);
        go.transform.position = bottomCenter + new Vector2(0f, size / 2f);
        go.layer = GroundLayer;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(size, size);
        SpriteAt(go.transform, "Sprite", sprite, Vector2.zero, new Vector2(size, size), OrderProps);
    }

    private static TextAsset LoadInk(string name)
    {
        var json = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/DialogueINK/{name}.json");
        if (json == null)
            Debug.LogError($"IVY: нет скомпилированного диалога Assets/DialogueINK/{name}.json");
        return json;
    }

    private static System.Collections.Generic.IEnumerable<T> FindInScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true));
    }

    // ───────────────────────── Префаб диалогового окна ─────────────────────────

    /// <summary>
    /// Копирует окно диалога из SampleScene в префаб DialogueUI
    /// (Canvas + DialogueManager на корне) и добавляет портреты Сэма и Барбары.
    /// </summary>
    private static bool EnsureDialogueUIPrefab()
    {
        if (System.IO.File.Exists(DialogueUIPrefabPath))
            return true;

        Scene source = SceneManager.GetSceneByPath(PlayerSourceScene);
        bool openedHere = false;
        if (!source.isLoaded)
        {
            source = EditorSceneManager.OpenScene(PlayerSourceScene, OpenSceneMode.Additive);
            openedHere = true;
        }

        bool ok = false;
        var manager = FindInScene<DialogueManager>(source).FirstOrDefault();
        if (manager == null)
        {
            Debug.LogError("IVY: в SampleScene нет DialogueManager — не из чего сделать окно диалога.");
        }
        else
        {
            var src = new SerializedObject(manager);
            var panel = (GameObject)src.FindProperty("dialoguePanel").objectReferenceValue;
            var canvasRoot = panel.GetComponentInParent<Canvas>().rootCanvas.gameObject;

            Scene temp = EditorSceneManager.NewPreviewScene();
            var copy = Object.Instantiate(canvasRoot);
            SceneManager.MoveGameObjectToScene(copy, temp);
            copy.name = "DialogueUI";

            var newManager = copy.AddComponent<DialogueManager>();
            EditorUtility.CopySerialized(manager, newManager);

            var dst = new SerializedObject(newManager);
            foreach (var field in new[] { "dialoguePanel", "dialogueText", "displayName", "portraitImage" })
            {
                var original = src.FindProperty(field).objectReferenceValue;
                Transform originalTransform = original is GameObject g ? g.transform : (original as Component)?.transform;
                if (originalTransform == null)
                    continue;

                string path = AnimationUtility.CalculateTransformPath(originalTransform, canvasRoot.transform);
                Transform mapped = string.IsNullOrEmpty(path) ? copy.transform : copy.transform.Find(path);
                Object value = original is GameObject ? (Object)mapped.gameObject : mapped.GetComponent(original.GetType());
                dst.FindProperty(field).objectReferenceValue = value;
            }

            var portraits = dst.FindProperty("characterPortraits");
            AddPortrait(portraits, "Sam", LoadSprite(SamPortrait));
            AddPortrait(portraits, "Barbara", LoadSprite(BarbaraPortrait));
            dst.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(copy, DialogueUIPrefabPath, out ok);
            EditorSceneManager.ClosePreviewScene(temp);
        }

        if (openedHere)
            EditorSceneManager.CloseScene(source, true);
        return ok;
    }

    private static void AddPortrait(SerializedProperty list, string name, Sprite sprite)
    {
        int i = list.arraySize;
        list.arraySize = i + 1;
        var element = list.GetArrayElementAtIndex(i);
        element.FindPropertyRelative("characterName").stringValue = name;
        element.FindPropertyRelative("portraitSprite").objectReferenceValue = sprite;
    }
}
