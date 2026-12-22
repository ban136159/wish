using UnityEngine;

/// <summary>关闭对话的 E 只交给对话框一次，与 MonoBehaviour 的 Update 顺序无关。</summary>
public static class WuzhongInput
{
    private static int consumedFrame = -1;
    public static bool InDialogue => DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueOpen;
    public static bool MapOpen { get; set; }
    public static bool BlockWorld => consumedFrame == Time.frameCount || InDialogue || InventoryUI.IsOpen || MapOpen;
    public static bool Consumed => consumedFrame == Time.frameCount;
    public static void Consume() => consumedFrame = Time.frameCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() { consumedFrame = -1; MapOpen = false; }
}
