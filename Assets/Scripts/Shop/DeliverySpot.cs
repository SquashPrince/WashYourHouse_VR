using UnityEngine;

// 현관 앞 배달 지점. 산 품목을 택배 상자로 놓고, 상자를 열면 품목을 꺼내 준다
public class DeliverySpot : MonoBehaviour
{
    [SerializeField] private DeliveryBox _boxPrefab;
    [SerializeField] private ItemInfoPanel _infoPanel;

    [Header("Holster")]
    [Tooltip("XR Origin (바닥 높이 기준). 배달된 홀스터에 넘겨준다")]
    [SerializeField] private Transform _origin;
    [Tooltip("Main Camera (머리). 배달된 홀스터에 넘겨준다")]
    [SerializeField] private Transform _head;

    [Header("Layout")]
    [Tooltip("한 줄에 놓는 상자 수")]
    [SerializeField, Min(1)] private int _columns = 3;
    [Tooltip("상자 사이 간격(m)")]
    [SerializeField] private float _spacing = 0.5f;
    [Tooltip("거름망이 돌려보낸 물건을 배달 칸에서 얼마나 위에 놓을지(m). 바닥에 박히지 않고 떨어져 놓이게 한다")]
    [SerializeField, Min(0f)] private float _receiveHeight = 0.3f;

    private int _deliveredCount;

    public void Deliver(ShopItem item)
    {
        DeliveryBox box = Instantiate(_boxPrefab, GetSlotPosition(_deliveredCount), transform.rotation);
        box.Init(item, this);
        AttachHoverInfo(box.gameObject, item);

        _deliveredCount++;
    }

    // 상자 자리에 품목을 꺼낸다. 홀스터는 바로 허리에 찬다
    public GameObject Unpack(ShopItem item, Vector3 position, Quaternion rotation)
    {
        GameObject unpacked = Instantiate(item.Prefab, position, rotation);

        if(unpacked.TryGetComponent(out WaistHolster holster))
        {
            holster.Init(_origin, _head);
            return unpacked;
        }

        AttachHoverInfo(unpacked, item);
        return unpacked;
    }

    // 거름망(ItemBugCatcher)이 받은 물건을 다음 배달 칸 위에 다시 놓는다. 떨어지던 속도는 없앤다
    public void Receive(Rigidbody body)
    {
        Vector3 position = GetSlotPosition(_deliveredCount) + Vector3.up * _receiveHeight;

        if(!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        body.transform.SetPositionAndRotation(position, transform.rotation);

        _deliveredCount++;
    }

    private void AttachHoverInfo(GameObject target, ShopItem item)
    {
        ItemHoverInfo hoverInfo = target.AddComponent<ItemHoverInfo>();
        hoverInfo.Init(item, _infoPanel);
    }

    // 상자가 겹치지 않도록 지점 기준으로 줄을 맞춰 놓는다
    private Vector3 GetSlotPosition(int index)
    {
        int column = index % _columns;
        int row = index / _columns;
        float centerOffset = (_columns - 1) * 0.5f;

        return transform.position + transform.right * ((column - centerOffset) * _spacing) + transform.forward * (row * _spacing);
    }
}
