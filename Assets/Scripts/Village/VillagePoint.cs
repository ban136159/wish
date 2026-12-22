using System;
using UnityEngine;

/// <summary>由章节装配的交互点，距离与输入仍交给 PlayerInteractor。</summary>
public sealed class VillagePoint : MonoBehaviour, IInteractable
{
    public string InteractionPrompt { get; private set; }
    private Action onInteract;

    public void Bind(string prompt, Action action)
    {
        InteractionPrompt = prompt;
        onInteract = action;
    }

    public void Interact() => onInteract?.Invoke();
}
