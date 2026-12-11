using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class TargetHighlighter : MonoBehaviour
{
    [SerializeField] private XRSimpleInteractable _interactable;
    [SerializeField] private Renderer _targetRenderer;
    [SerializeField] private Color _hoverColor = Color.yellow;
    [SerializeField] private Color _selectColor = Color.red;

    private Color _originalColor;

    private void Awake() => Init();
    private void OnEnable() => BindInteractableEvents();
    private void OnDisable() => UnbindInteractableEvents();

    private void OnFirstHoverEntered(HoverEnterEventArgs args)
    {
        SetColor(_hoverColor);
    }

    private void OnLastHoverExited(HoverExitEventArgs args)
    {
        if(_interactable.isSelected) return;

        SetColor(_originalColor);
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        SetColor(_selectColor);
#if UNITY_EDITOR
        Debug.Log($"TargetHighlighter: {args.interactorObject.transform.name}이(가) 선택");
#endif
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        SetColor(_interactable.isHovered ? _hoverColor : _originalColor);
    }

    private void SetColor(Color color)
    {
        _targetRenderer.material.color = color;
    }

    private void Init()
    {
        _originalColor = _targetRenderer.material.color;
    }

    private void BindInteractableEvents()
    {
        _interactable.firstHoverEntered.AddListener(OnFirstHoverEntered);
        _interactable.lastHoverExited.AddListener(OnLastHoverExited);
        _interactable.selectEntered.AddListener(OnSelectEntered);
        _interactable.selectExited.AddListener(OnSelectExited);
    }

    private void UnbindInteractableEvents()
    {
        _interactable.firstHoverEntered.RemoveListener(OnFirstHoverEntered);
        _interactable.lastHoverExited.RemoveListener(OnLastHoverExited);
        _interactable.selectEntered.RemoveListener(OnSelectEntered);
        _interactable.selectExited.RemoveListener(OnSelectExited);
    }
}