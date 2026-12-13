using TMPro;
using UnityEngine;

/// <summary>
/// Подсказка над объектом («E», «Держи E»...). Создаётся из кода,
/// поэтому её не нужно настраивать в каждой сцене вручную.
/// </summary>
public class InteractPrompt : MonoBehaviour
{
    private TextMeshPro text;
    private Vector3 basePosition;

    public static InteractPrompt Create(Transform owner, string label, Vector3 offset)
    {
        var go = new GameObject("InteractPrompt");
        go.transform.SetParent(owner, false);
        go.transform.localPosition = offset;

        // Родитель мог быть отражён (scale.x < 0) — компенсируем, чтобы текст не был зеркальным.
        Vector3 lossy = owner.lossyScale;
        go.transform.localScale = new Vector3(
            1f / Mathf.Max(0.0001f, Mathf.Abs(lossy.x)) * Mathf.Sign(lossy.x),
            1f / Mathf.Max(0.0001f, Mathf.Abs(lossy.y)),
            1f);

        var prompt = go.AddComponent<InteractPrompt>();
        prompt.text = go.AddComponent<TextMeshPro>();
        prompt.text.alignment = TextAlignmentOptions.Center;
        prompt.text.fontSize = 8f;
        prompt.text.color = Color.white;
        prompt.text.outlineWidth = 0.25f;
        prompt.text.outlineColor = new Color32(0, 0, 0, 255);
        prompt.text.rectTransform.sizeDelta = new Vector2(18f, 1.5f);
        prompt.text.sortingOrder = 100;
        prompt.text.text = label;
        prompt.basePosition = offset;
        go.SetActive(false);
        return prompt;
    }

    public void Show(bool visible)
    {
        if (gameObject.activeSelf != visible)
            gameObject.SetActive(visible);
    }

    public void SetText(string label)
    {
        if (text != null)
            text.text = label;
    }

    private void Update()
    {
        transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(Time.time * 4f) * 0.08f);
    }
}
