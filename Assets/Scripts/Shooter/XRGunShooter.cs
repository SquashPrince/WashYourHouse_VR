using UnityEngine;

public class XRGunShooter : MonoBehaviour
{
    [SerializeField] private Transform _muzzle;
    [SerializeField] private GameObject _bullet;
    [SerializeField] private float _fireCooldown;

    private float _fireTime;

    private bool _isGrabbed = false;
    private bool _fireTrigger = false;

    private bool CanFire => _fireTime > _fireCooldown;

    private void OnEnable() => ResetState();
    private void OnDisable() => ResetState();

    private void Update()
    {
        if(!_isGrabbed) return;

        FireCool();
        Fire();
    }

    public void GrabbedGun(bool value)
    {
        _isGrabbed = value;
    }

    public void FireGun(bool value)
    {
        _fireTrigger = value;
    }

    private void FireCool()
    {
        if(CanFire) return;

        _fireTime += Time.deltaTime;
    }

    private void Fire()
    {
        if(!CanFire || !_fireTrigger) return;

        Instantiate(_bullet, _muzzle.position, _muzzle.rotation);

        _fireTime = 0;
    }

    private void ResetState()
    {
        _isGrabbed = false;
        _fireTrigger = false;

        _fireTime = 0;
    }
}
