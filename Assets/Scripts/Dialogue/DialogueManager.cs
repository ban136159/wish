using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 《雾钟》对话管理器：逐字对话、选项与可选 NPC 立绘。
/// </summary>
public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("对话 UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private TMP_Text continueHintText;
    [SerializeField] private Image speakerPortraitImage;

    [Header("显示设置")]
    [SerializeField, Min(0f)] private float characterDelay = 0.02f;
    [SerializeField] private KeyCode continueKey = KeyCode.E;

    [Header("选项操作")]
    [SerializeField] private KeyCode previousChoiceKey = KeyCode.UpArrow;
    [SerializeField] private KeyCode nextChoiceKey = KeyCode.DownArrow;
    [SerializeField] private KeyCode confirmChoiceKey = KeyCode.Return;
    [SerializeField] private KeyCode cancelChoiceKey = KeyCode.Escape;

    private string[] currentLines;
    private DialogueChoice[] currentChoices;
    private int currentLineIndex;
    private int selectedChoiceIndex;
    private Coroutine typingCoroutine;
    private bool isTyping;
    private bool isChoosing;
    private int startedFrame = -1;

    public bool IsDialogueOpen { get; private set; }
    public bool IsChoosing => isChoosing;

    private Text runtimeSpeaker, runtimeBody, runtimeHint;
    private Image protagonist;
    private Canvas runtimeCanvas;

    private void SetBody(string value)
    {
        if (runtimeBody != null) runtimeBody.text = value;
        else if (dialogueText != null) dialogueText.text = value;
    }

    private void SetHint(string value)
    {
        if (runtimeHint != null) runtimeHint.text = value;
        else if (continueHintText != null) continueHintText.text = value;
    }

    public void BuildView(Sprite playerPortrait)
    {
        if (runtimeCanvas != null) return;
        runtimeCanvas = WuzhongView.Overlay("雾钟 · 对话", 60);
        var panel = WuzhongView.Panel(runtimeCanvas.transform, "对话", 0, 230, 998, 388, WuzhongView.Ink);
        panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(.5f, 0);
        dialoguePanel = panel.gameObject;
        var t = panel.transform;
        WuzhongView.Panel(t, "金线", 0, 192, 998, 3, WuzhongView.Gold);
        protagonist = WuzhongView.Picture(t, -302, 364, 364, 342, playerPortrait);
        speakerPortraitImage = WuzhongView.Picture(t, 302, 364, 364, 342, null);
        runtimeSpeaker = WuzhongView.Label(t, "", 0, 141, 910, 63, 38, TextAnchor.MiddleLeft, WuzhongView.Gold);
        runtimeBody = WuzhongView.Label(t, "", 0, -8, 910, 222, 34, TextAnchor.UpperLeft);
        runtimeHint = WuzhongView.Label(t, "", 0, -152, 910, 52, 24, TextAnchor.MiddleRight, WuzhongView.Gold);
        dialoguePanel.SetActive(false);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("场景中存在多个 DialogueManager，重复对象将被销毁。", this);
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
    }

    private void Update()
    {
        if (!IsDialogueOpen || Time.frameCount <= startedFrame) return;
        if (isChoosing) { HandleChoiceInput(); return; }
        if (!ContinueKeyPressed()) return;

        if (isTyping)
        {
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            SetBody(currentLines[currentLineIndex]);
            isTyping = false;
            typingCoroutine = null;
            return;
        }
        ShowNextLine();
    }

    private bool ContinueKeyPressed() => Input.GetKeyDown(continueKey);

    public void StartDialogue(string speaker, string[] lines) => StartDialogue(speaker, lines, null, null);
    public void StartDialogue(string speaker, string[] lines, DialogueChoice[] choices) => StartDialogue(speaker, lines, choices, null);

    public void StartDialogue(string speaker, string[] lines, DialogueChoice[] choices, Sprite portrait)
    {
        if (lines == null || lines.Length == 0)
        {
            Debug.LogWarning("对话内容为空。", this);
            return;
        }
        if (dialoguePanel == null || (dialogueText == null && runtimeBody == null)) BuildView(null);
        if (IsDialogueOpen) CloseDialogue();

        currentLines = (string[])lines.Clone();
        currentChoices = HasChoices(choices) ? (DialogueChoice[])choices.Clone() : null;
        currentLineIndex = 0;
        selectedChoiceIndex = 0;
        isChoosing = false;
        IsDialogueOpen = true;
        startedFrame = Time.frameCount;
        dialoguePanel.SetActive(true);
        if (runtimeSpeaker != null) runtimeSpeaker.text = speaker;
        else if (speakerText != null) speakerText.text = speaker;
        if (protagonist != null)
        {
            protagonist.enabled = protagonist.sprite != null && (speaker == "沈度" || portrait != null);
            protagonist.color = portrait == null ? Color.white : new Color(.58f, .66f, .66f);
        }
        if (speakerPortraitImage != null)
        {
            if (runtimeCanvas != null)
            {
                bool flip = portrait != null && (portrait.name == "Cast_2" || portrait.name == "Cast_3");
                speakerPortraitImage.rectTransform.localScale = new Vector3(flip ? -1f : 1f, 1, 1);
            }
            speakerPortraitImage.sprite = portrait;
            speakerPortraitImage.enabled = portrait != null;
        }
        SetHint($"[ {continueKey} ]  继续");
        DisplayCurrentLine();
        WuzhongEvents.RaiseDialogueStarted(speaker, (string[])currentLines.Clone());
    }

    private static bool HasChoices(DialogueChoice[] choices)
    {
        if (choices == null || choices.Length == 0) return false;
        foreach (DialogueChoice choice in choices) if (choice != null) return true;
        return false;
    }

    public void CloseDialogue()
    {
        bool wasOpen = IsDialogueOpen;
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = null;
        isTyping = false;
        isChoosing = false;
        IsDialogueOpen = false;
        currentLines = null;
        currentChoices = null;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (speakerPortraitImage != null)
        {
            speakerPortraitImage.sprite = null;
            speakerPortraitImage.enabled = false;
        }
        if (wasOpen) { WuzhongInput.Consume(); WuzhongEvents.RaiseDialogueEnded(); }
    }

    private void ShowNextLine()
    {
        currentLineIndex++;
        if (currentLines == null || currentLineIndex >= currentLines.Length)
        {
            if (HasChoices(currentChoices)) BeginChoiceSelection();
            else CloseDialogue();
            return;
        }
        DisplayCurrentLine();
    }

    private void DisplayCurrentLine()
    {
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        if (characterDelay <= 0f)
        {
            SetBody(currentLines[currentLineIndex]);
            isTyping = false;
            typingCoroutine = null;
        }
        else typingCoroutine = StartCoroutine(TypeLine(currentLines[currentLineIndex]));
    }

    private IEnumerator TypeLine(string line)
    {
        isTyping = true;
        SetBody(string.Empty);
        for (int i = 1; i <= line.Length; i++)
        {
            SetBody(line.Substring(0, i));
            yield return new WaitForSecondsRealtime(characterDelay);
        }
        isTyping = false;
        typingCoroutine = null;
    }

    private void BeginChoiceSelection()
    {
        isChoosing = true;
        selectedChoiceIndex = 0;
        while (selectedChoiceIndex < currentChoices.Length && currentChoices[selectedChoiceIndex] == null)
            selectedChoiceIndex++;
        RenderChoices();
        SetHint("W / S  选择      E / Enter  确认      Esc  关闭");
    }

    private void HandleChoiceInput()
    {
        if (Input.GetKeyDown(cancelChoiceKey)) { CloseDialogue(); return; }
        if (Input.GetKeyDown(previousChoiceKey) || Input.GetKeyDown(KeyCode.W)) { MoveChoiceSelection(-1); return; }
        if (Input.GetKeyDown(nextChoiceKey) || Input.GetKeyDown(KeyCode.S)) { MoveChoiceSelection(1); return; }
        if (ContinueKeyPressed() || Input.GetKeyDown(confirmChoiceKey) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            ConfirmSelectedChoice();
    }

    private void MoveChoiceSelection(int direction)
    {
        if (currentChoices == null || currentChoices.Length == 0) return;
        int validCount = 0;
        foreach (DialogueChoice choice in currentChoices) if (choice != null) validCount++;
        if (validCount == 0) return;
        do
        {
            selectedChoiceIndex += direction;
            if (selectedChoiceIndex < 0) selectedChoiceIndex = currentChoices.Length - 1;
            else if (selectedChoiceIndex >= currentChoices.Length) selectedChoiceIndex = 0;
        } while (currentChoices[selectedChoiceIndex] == null);
        RenderChoices();
    }

    private void RenderChoices()
    {
        if (currentChoices == null) return;
        StringBuilder output = new StringBuilder();
        if (currentLines != null && currentLines.Length > 0)
            output.AppendLine(currentLines[currentLines.Length - 1]);
        for (int i = 0; i < currentChoices.Length; i++)
        {
            DialogueChoice choice = currentChoices[i];
            if (choice == null) continue;
            output.Append(i == selectedChoiceIndex ? "> " : "    ");
            output.Append(i + 1).Append(". ").AppendLine(choice.Label);
        }
        SetBody(output.ToString().TrimEnd());
    }

    private void ConfirmSelectedChoice()
    {
        if (currentChoices == null || selectedChoiceIndex < 0 || selectedChoiceIndex >= currentChoices.Length) return;
        DialogueChoice selected = currentChoices[selectedChoiceIndex];
        if (selected == null) return;
        if (!selected.CanExecute(out string reason))
        {
            if (!string.IsNullOrWhiteSpace(reason)) SetBody(reason + "\n\n按方向键选择其他选项。");
            return;
        }
        CloseDialogue();
        selected.Execute();
    }

    private void OnDestroy()
    {
        CloseDialogue();
        if (runtimeCanvas != null) Destroy(runtimeCanvas.gameObject);
        if (Instance == this) Instance = null;
    }
}
