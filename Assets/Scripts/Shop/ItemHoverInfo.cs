using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// 레이나 손을 대면(Hover) 품목 정보 패널을 이 물체 위에 띄운다. 배달 지점이 생성 시 붙여 준다.
// 잡거나 소켓에 끼우면 숨긴다 (소켓도 Hover 를 계속 걸고 있으므로 소켓은 손으로 치지 않는다)
public class ItemHoverInfo : MonoBehaviour
{
    private XRBaseInteractable _interactable;
    private ShopItem _item;
    private ItemInfoPanel _panel;

    // 상자가 열려 사라질 때 떠 있던 패널도 함께 숨긴다
    private void OnDestroy()
    {
        UnbindInteractEvent();
        if(_panel != null) _panel.Hide(transform);
    }

    public void Init(ShopItem item, ItemInfoPanel panel)
    {
        _item = item;
        _panel = panel;
        _interactable = GetComponent<XRBaseInteractable>();

        BindInteractEvent();
    }

    private void OnHoverEntered(HoverEnterEventArgs args)
    {
        if(args.interactorObject is XRSocketInteractor || _interactable.isSelected) return;

        _panel.Show(_item, transform);
    }

    private void OnHoverExited(HoverExitEventArgs args)
    {
        if(IsHoveredByHand()) return;

        _panel.Hide(transform);
    }

    private void OnSelectEntered(SelectEnterEventArgs args) => _panel.Hide(transform);

    // 소켓을 뺀 손(레이 · 직접)이 아직 대고 있는지
    private bool IsHoveredByHand()
    {
        foreach (IXRHoverInteractor interactor in _interactable.interactorsHovering)
        {
            if(interactor is not XRSocketInteractor) return true;
        }

        return false;
    }

    private void BindInteractEvent()
    {
        UnbindInteractEvent();
        _interactable.hoverEntered.AddListener(OnHoverEntered);
        _interactable.hoverExited.AddListener(OnHoverExited);
        _interactable.selectEntered.AddListener(OnSelectEntered);
    }

    private void UnbindInteractEvent()
    {
        if(_interactable == null) return;

        _interactable.hoverEntered.RemoveListener(OnHoverEntered);
        _interactable.hoverExited.RemoveListener(OnHoverExited);
        _interactable.selectEntered.RemoveListener(OnSelectEntered);
    }
}
