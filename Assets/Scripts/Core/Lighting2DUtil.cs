using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// В 2D-рендерере URP сцена без 2D-света рисуется «как есть», но стоит добавить
/// хотя бы один Light2D — и всё, что он не освещает, становится чёрным.
/// Поэтому перед добавлением точечного света убеждаемся, что есть глобальный.
/// </summary>
public static class Lighting2DUtil
{
    public static void EnsureGlobalLight(float intensity = 1f)
    {
        foreach (var light in Object.FindObjectsByType<Light2D>())
        {
            if (light.lightType == Light2D.LightType.Global && light.isActiveAndEnabled)
                return;
        }

        var go = new GameObject("Global Light 2D (auto)");
        var global = go.AddComponent<Light2D>();
        global.lightType = Light2D.LightType.Global;
        global.intensity = intensity;
        global.color = Color.white;
    }
}
