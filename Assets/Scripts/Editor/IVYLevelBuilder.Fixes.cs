using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ремонт визуала уже готовых сцен. Запуск повторно ничего не ломает:
/// все значения выставляются, а не прибавляются.
///
/// Главная проблема — спрайты с одинаковым sortingOrder и одинаковой глубиной z.
/// Unity рисует их в случайном порядке, и при движении камеры (прыжок!)
/// порядок меняется: лоза то видна, то пропадает за стеной.
/// </summary>
public static partial class IVYLevelBuilder
{
    private const int OrderWallsA = -10;
    private const int OrderWallsB = -11;

    [MenuItem("IVY/Починить визуал уровней")]
    public static void FixLevelVisuals()
    {
        foreach (var path in new[]
                 {
                     FirstFloorPath, OnionSourceScene, PlayerSourceScene, BarbaraRoomPath,
                     LabScenePath, VentsScenePath, GreenhouseScenePath, CoreScenePath,
                 })
        {
            if (System.IO.File.Exists(path))
                EditScene(path, FixSceneVisuals);
        }

        if (System.IO.File.Exists(FlowersPath))
            EditScene(FlowersPath, FixFlowersCard);
        Debug.Log("IVY: визуал уровней починен.");
    }

    private static int FixSceneVisuals(Scene scene)
    {
        int changed = 0;
        changed += FixWallOrder(scene);
        changed += FixIvyDepth(scene);
        changed += FixPropOrder(scene);
        changed += FixCameraEdges(scene);
        if (scene.path == GreenhouseScenePath)
            changed += FixGreenhouseSign(scene);
        if (scene.path == FirstFloorPath)
            changed += FixFirstFloorSigns(scene);
        return changed;
    }

    private static int FixFirstFloorSigns(Scene scene)
    {
        var sign = FindInScene<TextMeshPro>(scene).FirstOrDefault(t => t.text.StartsWith("A / D"));
        if (sign == null || sign.text == FirstFloorMoveHint)
            return 0;
        sign.text = FirstFloorMoveHint;
        EditorUtility.SetDirty(sign);
        return 1;
    }

    /// <summary>Стены — в самый низ, соседние куски через один (-10/-11), чтобы стыки не мигали.</summary>
    private static int FixWallOrder(Scene scene)
    {
        var walls = FindInScene<SpriteRenderer>(scene)
            .Where(sr => sr.sprite != null && sr.sprite.texture.name.StartsWith("Walls"))
            .OrderBy(sr => sr.bounds.center.x)
            .ToList();

        int changed = 0;
        for (int i = 0; i < walls.Count; i++)
        {
            int order = i % 2 == 0 ? OrderWallsA : OrderWallsB;
            // Специально уложенные ещё ниже не трогаем.
            if (walls[i].sortingOrder < OrderWallsB || walls[i].sortingOrder == order)
                continue;
            walls[i].sortingOrder = order;
            EditorUtility.SetDirty(walls[i]);
            changed++;
        }
        return changed;
    }

    /// <summary>
    /// Каждой лозе — своя крошечная глубина z (дальше от камеры, чем пол и персонажи),
    /// тогда их порядок между собой и с соседями больше не случаен.
    /// </summary>
    private static int FixIvyDepth(Scene scene)
    {
        var ivy = FindInScene<SpriteRenderer>(scene)
            .Where(sr => sr.sprite != null && sr.sprite.texture.name.StartsWith("Ivy", System.StringComparison.Ordinal))
            .OrderBy(sr => sr.bounds.center.x)
            .ThenBy(sr => sr.bounds.center.y)
            .ToList();

        int changed = 0;
        for (int k = 0; k < ivy.Count; k++)
        {
            var t = ivy[k].transform;
            float z = 0.02f + 0.002f * k;
            if (Mathf.Abs(t.position.z - z) < 0.0001f)
                continue;
            var p = t.position;
            t.position = new Vector3(p.x, p.y, z);
            EditorUtility.SetDirty(t);
            changed++;
        }
        return changed;
    }

    /// <summary>Флажок чекпоинта и луч ловушки — над полом и дверями (раньше делили с ними один порядок).</summary>
    private static int FixPropOrder(Scene scene)
    {
        int changed = 0;
        foreach (var cp in FindInScene<Checkpoint>(scene))
        {
            var flag = new SerializedObject(cp).FindProperty("flag").objectReferenceValue as SpriteRenderer;
            changed += SetOrder(flag, OrderProps + 1);
        }

        foreach (var trap in FindInScene<ElectricTrap>(scene))
        {
            var beam = new SerializedObject(trap).FindProperty("beam").objectReferenceValue as SpriteRenderer;
            changed += SetOrder(beam, OrderProps + 1);
            foreach (var sr in trap.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.name.StartsWith("Emitter"))
                    changed += SetOrder(sr, OrderProps + 2);
            }
        }
        return changed;
    }

    private static int SetOrder(SpriteRenderer sr, int order)
    {
        if (sr == null || sr.sortingOrder >= order)
            return 0;
        sr.sortingOrder = order;
        EditorUtility.SetDirty(sr);
        return 1;
    }

    /// <summary>
    /// Камера не заезжает за нарисованный фон: слева/справа — по краям уровня
    /// (с учётом ширины экрана), сверху — по верху стен.
    /// </summary>
    private static int FixCameraEdges(Scene scene)
    {
        var renderers = FindInScene<SpriteRenderer>(scene).Where(sr => sr.sprite != null).ToList();

        // Уровни, собранные кодом: один большой спрайт «Background».
        var background = renderers.FirstOrDefault(sr => sr.name == "Background" && sr.sortingOrder == OrderBackground);
        float left, right, top;
        if (background != null)
        {
            left = background.bounds.min.x;
            right = background.bounds.max.x;
            top = background.bounds.max.y;
        }
        else
        {
            var walls = renderers.Where(sr => sr.sprite.texture.name.StartsWith("Walls")).ToList();
            var floors = renderers.Where(sr => sr.sprite.texture.name == "Floor").ToList();
            if (walls.Count == 0)
                return 0;
            left = walls.Min(sr => sr.bounds.min.x);
            right = walls.Max(sr => sr.bounds.max.x);
            top = walls.Min(sr => sr.bounds.max.y);
            if (floors.Count > 0)
            {
                left = Mathf.Max(left, floors.Min(sr => sr.bounds.min.x));
                right = Mathf.Min(right, floors.Max(sr => sr.bounds.max.x));
            }
        }

        int changed = 0;
        foreach (var follow in FindInScene<CamFollow>(scene))
        {
            var cam = follow.GetComponent<Camera>();
            if (cam == null || !cam.orthographic)
                continue;

            var so = new SerializedObject(follow);
            so.FindProperty("useBounds").boolValue = true;
            so.FindProperty("minPosition").vector2Value = new Vector2(-10000f, -10000f);
            so.FindProperty("maxPosition").vector2Value = new Vector2(10000f, top - cam.orthographicSize);
            so.FindProperty("clampToLevelEdges").boolValue = true;
            so.FindProperty("levelEdges").vector2Value = new Vector2(left, right);
            if (so.ApplyModifiedPropertiesWithoutUndo())
                changed++;
        }
        return changed;
    }

    /// <summary>Табличка в Оранжерее висела прямо на луке — сдвигаем и переносим строки.</summary>
    private static int FixGreenhouseSign(Scene scene)
    {
        var sign = FindInScene<TextMeshPro>(scene).FirstOrDefault(t => t.text.StartsWith("Оранжерея IVY"));
        var p = sign != null ? sign.transform.position : Vector3.zero;
        if (sign == null || (sign.text == GreenhouseSignText && (Vector2)p == GreenhouseSignPos))
            return 0;
        sign.text = GreenhouseSignText;
        sign.transform.position = new Vector3(GreenhouseSignPos.x, GreenhouseSignPos.y, p.z);
        EditorUtility.SetDirty(sign);
        EditorUtility.SetDirty(sign.transform);
        return 1;
    }

    /// <summary>
    /// Загадка с цветами: карта и обвивающая её лоза лежали на одной глубине —
    /// лоза могла «нырять» под карту. Карту чуть отодвигаем назад.
    /// </summary>
    private static int FixFlowersCard(Scene scene)
    {
        var renderers = FindInScene<SpriteRenderer>(scene).Where(sr => sr.sprite != null).ToList();
        var ivyCard = renderers.FirstOrDefault(sr => sr.sprite.texture.name.StartsWith("IVY_CARD"));
        var card = renderers.FirstOrDefault(sr => sr.sprite.texture.name == "CARD");
        if (ivyCard == null || card == null)
            return 0;

        float z = ivyCard.transform.position.z + 0.01f;
        var p = card.transform.position;
        if (Mathf.Abs(p.z - z) < 0.0001f)
            return 0;
        card.transform.position = new Vector3(p.x, p.y, z);
        EditorUtility.SetDirty(card.transform);
        return 1;
    }
}
