using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

// 고무장갑 포즈를 손의 상태에 맞춰 하나만 켠다
// - 잡고 있음 : 세척총이면 총 쥔 손(GunGrip), 그 밖은 물건 감싼 손(ItemGrab)
// - 잡은 것 없이 레이 · Poke 가 무언가를 가리킴(UI 포함) : 검지 포즈(Point)
// - 그 밖 : 편하게 쥔 주먹(Idle)
public class GlovePoseSwitcher : MonoBehaviour
{
    private enum GlovePose
    {
        Idle,
        GunGrip,
        ItemGrab,
        Point,
    }

    [SerializeField] private NearFarInteractor _nearFarInteractor;
    [SerializeField] private XRPokeInteractor _pokeInteractor;

    [Header("Poses")]
    [SerializeField] private GameObject _idlePose;
    [SerializeField] private GameObject _gunGripPose;
    [SerializeField] private GameObject _itemGrabPose;
    [SerializeField] private GameObject _pointPose;

    // UI 는 Interactable 이 아니라 hasHover 에 잡히지 않으므로 이벤트로 센다
    private int _uiHoverCount;
    private GlovePose _currentPose;
    private bool _hasAppliedPose;

    private void OnEnable() => BindUIHoverEvent();

    private void OnDisable()
    {
        UnbindUIHoverEvent();
        _uiHoverCount = 0;
    }

    private void Start() => Init();

    private void Update()
    {
        GlovePose pose = DecidePose();
        if(_hasAppliedPose && pose == _currentPose) return;

        ApplyPose(pose);
    }

    private GlovePose DecidePose()
    {
        if(_nearFarInteractor.hasSelection)
        {
            Transform selected = _nearFarInteractor.firstInteractableSelected.transform;
            return selected.GetComponentInParent<XRWashGun>() != null ? GlovePose.GunGrip : GlovePose.ItemGrab;
        }

        bool isPointing = _uiHoverCount > 0 || _nearFarInteractor.hasHover || _pokeInteractor.hasHover;
        return isPointing ? GlovePose.Point : GlovePose.Idle;
    }

    private void ApplyPose(GlovePose pose)
    {
        _currentPose = pose;
        _hasAppliedPose = true;

        _idlePose.SetActive(pose == GlovePose.Idle);
        _gunGripPose.SetActive(pose == GlovePose.GunGrip);
        _itemGrabPose.SetActive(pose == GlovePose.ItemGrab);
        _pointPose.SetActive(pose == GlovePose.Point);
    }

    private void OnUIHoverEntered(UIHoverEventArgs args) => _uiHoverCount++;

    private void OnUIHoverExited(UIHoverEventArgs args) => _uiHoverCount = Mathf.Max(0, _uiHoverCount - 1);

    private void Init() => ApplyPose(GlovePose.Idle);

    private void BindUIHoverEvent()
    {
        UnbindUIHoverEvent();
        _nearFarInteractor.uiHoverEntered.AddListener(OnUIHoverEntered);
        _nearFarInteractor.uiHoverExited.AddListener(OnUIHoverExited);
        _pokeInteractor.uiHoverEntered.AddListener(OnUIHoverEntered);
        _pokeInteractor.uiHoverExited.AddListener(OnUIHoverExited);
    }

    private void UnbindUIHoverEvent()
    {
        _nearFarInteractor.uiHoverEntered.RemoveListener(OnUIHoverEntered);
        _nearFarInteractor.uiHoverExited.RemoveListener(OnUIHoverExited);
        _pokeInteractor.uiHoverEntered.RemoveListener(OnUIHoverEntered);
        _pokeInteractor.uiHoverExited.RemoveListener(OnUIHoverExited);
    }
}
