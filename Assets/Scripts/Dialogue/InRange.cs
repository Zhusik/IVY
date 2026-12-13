using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Вешается на NPC (или невидимую зону) с триггер-коллайдером.
/// Когда игрок рядом — подсказка «E», по нажатию начинается диалог из Ink JSON.
/// В режиме autoStartOnce диалог запускается сам при входе в зону, один раз.
/// </summary>
public class InRange : MonoBehaviour
{
    [Header("Ink JSON")]
    [SerializeField] private TextAsset inkJSON;

    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 2.2f, 0f);
    [Tooltip("Начать диалог сразу при входе в зону, один раз")]
    [SerializeField] private bool autoStartOnce = false;
    [Tooltip("Можно ли поговорить ещё раз после первого разговора")]
    [SerializeField] private bool repeatable = true;
    [Tooltip("Звук в начале разговора (необязательно)")]
    [SerializeField] private AudioClip startSound;
    [SerializeField, Range(0f, 1f)] private float startSoundVolume = 0.8f;

    private bool playerInRange;
    private bool started;
    private bool waitingForEnd;
    private InteractPrompt prompt;

    /// <summary>Разговор уже состоялся (дошли до конца).</summary>
    public bool HasTalked { get; private set; }

    public event Action OnTalked;

    private bool CanTalk => inkJSON != null && (!started || repeatable);

    private string MemoryKey => SceneManager.GetActiveScene().name + "/" + name;

    private void Start()
    {
        if (!autoStartOnce)
            prompt = InteractPrompt.Create(transform, "E", promptOffset);
        else if (AutoDialogueMemory.WasPlayed(MemoryKey))
            started = true; // после смерти и перезапуска уровня вступление не повторяем
    }

    private void Update()
    {
        bool talking = DialogueManager.IsDialoguePlaying;

        if (prompt != null)
            prompt.Show(playerInRange && !talking && CanTalk);

        if (!playerInRange || talking || !CanTalk)
            return;

        if (autoStartOnce || Input.GetKeyDown(KeyCode.E))
            StartDialogue();
    }

    private void StartDialogue()
    {
        var manager = DialogueManager.GetInstance();
        if (manager == null)
        {
            Debug.LogWarning("InRange: в сцене нет DialogueManager.");
            return;
        }

        started = true;
        if (autoStartOnce)
            AutoDialogueMemory.MarkPlayed(MemoryKey);

        if (!waitingForEnd)
        {
            waitingForEnd = true;
            manager.OnDialogueEnd += HandleDialogueEnd;
        }

        if (startSound != null)
            AudioSource.PlayClipAtPoint(startSound, Camera.main != null ? Camera.main.transform.position : transform.position, startSoundVolume);

        manager.EnterDialogueMode(inkJSON);
    }

    private void HandleDialogueEnd()
    {
        var manager = DialogueManager.GetInstance();
        if (manager != null)
            manager.OnDialogueEnd -= HandleDialogueEnd;
        waitingForEnd = false;

        HasTalked = true;
        OnTalked?.Invoke();
    }

    private void OnDestroy()
    {
        var manager = DialogueManager.GetInstance();
        if (waitingForEnd && manager != null)
            manager.OnDialogueEnd -= HandleDialogueEnd;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            playerInRange = false;
    }
}

/// <summary>
/// Помнит автоматические диалоги, которые уже звучали на этом уровне,
/// чтобы они не повторялись после смерти. Сбрасывается при переходе на другую сцену.
/// </summary>
public static class AutoDialogueMemory
{
    private static readonly HashSet<string> played = new HashSet<string>();
    private static string sceneName;

    public static bool WasPlayed(string key) => played.Contains(key);

    public static void MarkPlayed(string key)
    {
        sceneName = SceneManager.GetActiveScene().name;
        played.Add(key);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        played.Clear();
        sceneName = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && scene.name != sceneName)
            played.Clear();
    }
}
