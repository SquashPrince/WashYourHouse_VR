using UnityEngine;

public interface ISnapableParts
{
    public GunParts SocketType { get; }
    public Collider SocketCollider { get; }
    public bool IsGrabbed { get; }
}
