using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// 택배 상자. 잡으면 사라지고 그 자리에 품목이 나오며, 잡고 있던 손이 품목을 이어서 쥔다
[RequireComponent(typeof(XRGrabInteractable))]
public class DeliveryBox : MonoBehaviour
{
    private XRGrabInteractable _grabInteractable;
    private ShopItem _item;
    private DeliverySpot _spot;
    private bool _isOpened;

    public ShopItem Item => _item;

    private void Awake() => CacheComponent();

    private void OnEnable() => BindGrabEvent();

    private void OnDisable() => UnbindGrabEvent();

    public void Init(ShopItem item, DeliverySpot spot)
    {
        _item = item;
        _spot = spot;
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        if(_isOpened) return;

        _isOpened = true;
        StartCoroutine(OpenRoutine(args.interactorObject, args.manager));
    }

    // 잡기 처리 도중에 잡기를 바꾸지 않도록 한 프레임 뒤에 연다
    private IEnumerator OpenRoutine(IXRSelectInteractor interactor, XRInteractionManager manager)
    {
        yield return null;

        GameObject unpacked = _spot.Unpack(_item, transform.position, transform.rotation);

        if(_grabInteractable.isSelected) manager.SelectExit(interactor, _grabInteractable);
        if(unpacked.TryGetComponent(out IXRSelectInteractable unpackedInteractable)) manager.SelectEnter(interactor, unpackedInteractable);

        Destroy(gameObject);
    }

    private void CacheComponent()
    {
        _grabInteractable = GetComponent<XRGrabInteractable>();
    }

    private void BindGrabEvent()
    {
        UnbindGrabEvent();
        _grabInteractable.selectEntered.AddListener(OnGrabbed);
    }

    private void UnbindGrabEvent()
    {
        _grabInteractable.selectEntered.RemoveListener(OnGrabbed);
    }
}
