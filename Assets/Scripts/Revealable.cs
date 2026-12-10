using System;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class Revealable : MonoBehaviour
{
    [SerializeField] private string revealId = "new_discovery";
    [SerializeField] private bool startRevealed;
    [SerializeField] private UnityEvent onRevealed = new UnityEvent();

    private bool revealed;
    private int originalLayer;

    public string RevealId => revealId;
    public bool IsRevealed => revealed;
    public UnityEvent OnRevealed => onRevealed;

    private void Awake()
    {
        originalLayer = gameObject.layer;
    }

    private void Start()
    {
        if (startRevealed)
            SetRevealedImmediate();
        else
            SetLayerRecursively(gameObject, originalLayer);
        RevealManager.Instance?.Register(this);
    }

    internal void BeginReveal()
    {
        if (revealed)
            return;
        SetLayerRecursively(gameObject, LayerMask.NameToLayer("Revealing"));
    }

    internal void CompleteReveal()
    {
        if (revealed)
            return;
        revealed = true;
        SetLayerRecursively(gameObject, LayerMask.NameToLayer("Revealed"));
        onRevealed?.Invoke();
    }

    internal void SetRevealedImmediate()
    {
        revealed = true;
        SetLayerRecursively(gameObject, LayerMask.NameToLayer("Revealed"));
    }

    internal void ResetReveal()
    {
        revealed = false;
        SetLayerRecursively(gameObject, originalLayer);
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        if (layer < 0)
            return;
        root.layer = layer;
        foreach (Transform child in root.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}
