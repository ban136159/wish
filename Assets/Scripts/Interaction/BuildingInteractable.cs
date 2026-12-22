using UnityEngine;

/// <summary>
/// 《雾钟》建筑交互组件，支持 NPC 对话立绘、对话选项与旧版结果组件。
/// </summary>
public class BuildingInteractable : MonoBehaviour, IInteractable
{
    public enum InteractionType { Investigation, Dialogue, OpenDoor }

    [Header("基本设置")]
    [SerializeField] private string buildingName = "老宅";
    [SerializeField] private InteractionType interactionType = InteractionType.Investigation;
    [SerializeField] private string promptAction = "调查";

    [Header("对话设置")]
    [SerializeField] private string speakerName = "旁白";
    [SerializeField] private Sprite speakerPortrait;
    [TextArea(2, 6)]
    [SerializeField] private string[] dialogueLines =
    {
        "门缝里透出一股潮湿的冷气。",
        "雾中似乎有人在低声呼唤。"
    };

    [Header("对话结束选项")]
    [SerializeField] private DialogueChoice[] dialogueChoices = new DialogueChoice[0];
    [SerializeField] private DialogueOutcome dialogueOutcome;

    [Header("开门设置")]
    [SerializeField] private GameObject doorVisual;
    [SerializeField] private Collider2D doorCollider;
    [SerializeField] private bool startsOpen;
    [SerializeField] private bool oneWayDoor = true;

    private bool isOpen;

    public string InteractionPrompt
    {
        get
        {
            switch (interactionType)
            {
                case InteractionType.Dialogue: return $"交谈{buildingName}";
                case InteractionType.OpenDoor: return isOpen ? $"{buildingName}已打开" : $"打开{buildingName}";
                default: return $"{promptAction}{buildingName}";
            }
        }
    }

    private void Awake()
    {
        isOpen = startsOpen;
        ApplyDoorState();
    }

    public void Interact()
    {
        switch (interactionType)
        {
            case InteractionType.Dialogue:
                if (DialogueManager.Instance != null)
                {
                    if (HasDialogueChoices())
                    {
                        DialogueManager.Instance.StartDialogue(speakerName, dialogueLines, dialogueChoices, speakerPortrait);
                    }
                    else
                    {
                        if (dialogueOutcome != null) dialogueOutcome.PrepareForNextDialogue();
                        DialogueManager.Instance.StartDialogue(speakerName, dialogueLines, null, speakerPortrait);
                    }
                }
                else
                {
                    Debug.LogWarning("场景中没有 DialogueManager，先创建并配置对话管理器。", this);
                    Debug.Log(speakerName + "：\n" + string.Join("\n", dialogueLines), this);
                }
                break;
            case InteractionType.OpenDoor:
                if (oneWayDoor && isOpen) return;
                isOpen = !isOpen;
                ApplyDoorState();
                Debug.Log(isOpen ? $"打开了：{buildingName}" : $"关闭了：{buildingName}", this);
                break;
            default:
                if (DialogueManager.Instance != null)
                    DialogueManager.Instance.StartDialogue(buildingName, dialogueLines, dialogueChoices, speakerPortrait);
                else Debug.Log($"玩家{promptAction}：{buildingName}", this);
                break;
        }
    }

    private bool HasDialogueChoices()
    {
        if (dialogueChoices == null || dialogueChoices.Length == 0) return false;
        foreach (DialogueChoice choice in dialogueChoices) if (choice != null) return true;
        return false;
    }

    private void ApplyDoorState()
    {
        if (doorVisual != null) doorVisual.SetActive(!isOpen);
        if (doorCollider != null) doorCollider.enabled = !isOpen;
    }
}
