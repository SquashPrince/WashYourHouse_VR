using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// 택배 상자. 잡으면 사라지고 그 자리에 품목이 나오며, 잡고 있던 손이 품목을 이어서 쥔다
[RequireComponent(typeof(XRSimpleInteractable))]
public class DeliveryBox : MonoBehaviour
{
    private XRSimpleInteractable _simpleInteractable;
    private ShopItem _item;
    private DeliverySpot _spot;
    private bool _isOpened;

    public ShopItem Item => _item;

    private void Awake() => CacheComponent();

    private void OnEnable() => BindSelectEvent();

    private void OnDisable() => UnbindSelectEvent();

    public void Init(ShopItem item, DeliverySpot spot)
    {
        _item = item;
        _spot = spot;
    }

    private void OnSelected(SelectEnterEventArgs args)
    {
        if(_isOpened) return;

        _isOpened = true;
        StartCoroutine(OpenRoutine(args.interactorObject, args.manager));
    }

    // 잡기 처리 도중에 잡기를 바꾸지 않도록 한 프레임 뒤에 연다
    private IEnumerator OpenRoutine(IXRSelectInteractor interactor, XRInteractionManager manager)
    {
        yield return null;

        _spot.Unpack(_item, transform.position, transform.rotation);

        if (_simpleInteractable.isSelected) manager.SelectExit(interactor, _simpleInteractable);

        Destroy(gameObject);
    }

    private void CacheComponent()
    {
        _simpleInteractable = GetComponent<XRSimpleInteractable>();
    }

    private void BindSelectEvent()
    {
        UnbindSelectEvent();
        _simpleInteractable.selectEntered.AddListener(OnSelected);
    }

    private void UnbindSelectEvent()
    {
        _simpleInteractable.selectEntered.RemoveListener(OnSelected);
    }
}
