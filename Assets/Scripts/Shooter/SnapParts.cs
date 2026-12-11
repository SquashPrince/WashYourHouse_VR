using UnityEngine;

public class SnapParts : MonoBehaviour, ISnapableParts
{
    [SerializeField] private GunParts _socketType;
    [SerializeField] private Collider _socketCollider;

    public GunParts SocketType => _socketType;
    public Collider SocketCollider => _socketCollider;
    public bool IsGrabbed { get; private set; }

    public void Grabbed(bool value)
    {
        IsGrabbed = value;
    }
}
