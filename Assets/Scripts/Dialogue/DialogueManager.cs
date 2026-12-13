using System;
using System.Collections;
using System.Collections.Generic;
using Ink.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    [Header("Dialogue UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private TextMeshProUGUI displayName;
    [SerializeField] private Image portraitImage;

    [Header("Печатная машинка")]
    [Tooltip("Букв в секунду. 0 — показывать строку сразу.")]
    [SerializeField] private float charactersPerSecond = 45f;

    [Header("Character Portraits")]
    [SerializeField] private List<CharacterPortrait> characterPortraits;

    [System.Serializable]
    public class CharacterPortrait
    {
        public string characterName;
        public Sprite portraitSprite;
    }

    private Story currentStory;
    private bool dialogueIsPlaying;
    private static DialogueManager instance;

    private PlayerMovement player;
    private Coroutine typingRoutine;
    private bool isTyping;
    private int openedOnFrame = -1;

    public event Action OnDialogueStart;
    public event Action OnDialogueEnd;

    /// <summary>Идёт ли сейчас диалог (без ошибки, если менеджера в сцене нет).</summary>
    public static bool IsDialoguePlaying => instance != null && instance.dialogueIsPlaying;

    private const string SPEAKER_TAG = "speaker";
    private const string PORTRAIT_TAG = "portrait";
    private const string LAYOUT_TAG = "layout";

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("Found more than one dialogue manager in the scene");
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    public static DialogueManager GetInstance()
    {
        return instance;
    }

    private void Start()
    {
        dialogueIsPlaying = false;
        dialoguePanel.SetActive(false);

        if (portraitImage != null)
            portraitImage.gameObject.SetActive(false);

        player = FindAnyObjectByType<PlayerMovement>();
    }

    private void Update()
    {
        if (!dialogueIsPlaying || Time.frameCount == openedOnFrame)
            return;

        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.E) ||
            Input.GetMouseButtonDown(0))
        {
            if (isTyping)
                FinishTyping();
            else
                ContinueStory();
        }
    }

    public void EnterDialogueMode(TextAsset inkJSON)
    {
        if (inkJSON == null)
        {
            Debug.LogError("Ink JSON file is null!");
            return;
        }

        if (dialogueIsPlaying)
            return;

        currentStory = new Story(inkJSON.text);
        dialogueIsPlaying = true;
        openedOnFrame = Time.frameCount; // то же нажатие E не должно пролистнуть первую реплику
        dialoguePanel.SetActive(true);

        if (portraitImage != null)
            portraitImage.gameObject.SetActive(true);

        player?.DisableMovement();

        OnDialogueStart?.Invoke();
        ContinueStory();
    }

    private void ExitDialogueMode()
    {
        dialogueIsPlaying = false;
        dialoguePanel.SetActive(false);
        dialogueText.text = "";
        displayName.text = "";

        if (portraitImage != null)
            portraitImage.gameObject.SetActive(false);

        player?.EnableMovement();

        OnDialogueEnd?.Invoke();
    }

    private void ContinueStory()
    {
        if (currentStory.canContinue)
        {
            string line = currentStory.Continue().Trim();
            HandleTags(currentStory.currentTags);
            ShowLine(line);
        }
        else
        {
            ExitDialogueMode();
        }
    }

    private void ShowLine(string line)
    {
        if (typingRoutine != null)
            StopCoroutine(typingRoutine);

        dialogueText.text = line;

        if (charactersPerSecond <= 0f)
        {
            dialogueText.maxVisibleCharacters = int.MaxValue;
            isTyping = false;
            return;
        }

        typingRoutine = StartCoroutine(TypeLine());
    }

    private IEnumerator TypeLine()
    {
        isTyping = true;
        dialogueText.ForceMeshUpdate();
        int total = dialogueText.textInfo.characterCount;
        float visible = 0f;
        dialogueText.maxVisibleCharacters = 0;

        while (visible < total)
        {
            visible += charactersPerSecond * Time.deltaTime;
            dialogueText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(visible));
            yield return null;
        }

        FinishTyping();
    }

    private void FinishTyping()
    {
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }

        dialogueText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
    }

    private void HandleTags(List<string> currentTags)
    {
        if (currentTags == null) return;

        foreach (string tag in currentTags)
        {
            string[] splitTag = tag.Split(':');
            if (splitTag.Length != 2)
            {
                Debug.LogWarning("Tag not parsed: " + tag);
                continue;
            }

            string tagKey = splitTag[0].Trim();
            string tagValue = splitTag[1].Trim();

            switch (tagKey)
            {
                case SPEAKER_TAG:
                    if (displayName != null)
                        displayName.text = tagValue;
                    break;

                case PORTRAIT_TAG:
                    SetPortrait(tagValue);
                    break;

                case LAYOUT_TAG:
                    break;

                default:
                    Debug.LogWarning("Unknown tag: " + tag);
                    break;
            }
        }
    }

    private void SetPortrait(string characterName)
    {
        if (portraitImage == null)
            return;

        if (characterPortraits == null || characterPortraits.Count == 0)
            return;

        CharacterPortrait character = characterPortraits.Find(c =>
            c.characterName.Equals(characterName, StringComparison.OrdinalIgnoreCase));

        if (character != null && character.portraitSprite != null)
            portraitImage.sprite = character.portraitSprite;
        else
            Debug.LogWarning($"Portrait not found for character: {characterName}");
    }
}
