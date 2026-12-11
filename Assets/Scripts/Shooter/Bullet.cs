using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class Bullet : MonoBehaviour
{
    private static readonly Queue<GameObject> _decals = new();

    [SerializeField] private float _speed = 20f;
    [SerializeField] private float _lifeTime = 3f;
    [SerializeField] private LayerMask _paintableMask = ~0;

    [Header("Decal")]
    [SerializeField] private DecalProjector[] _decalPrefabs;   // 색깔별 프리팹
    [SerializeField] private Vector2 _sizeRange = new(0.15f, 0.35f);
    [SerializeField] private float _projectDepth = 0.2f;
    [SerializeField] private int _maxDecals = 200;

    private void Start() => Destroy(gameObject, _lifeTime);
    private void Update() => Move();

    private void Move()
    {
        float step = _speed * Time.deltaTime;

        if(Physics.Raycast(transform.position, transform.forward, out RaycastHit hit,
                            step, _paintableMask, QueryTriggerInteraction.Ignore))
        {
            SpawnDecal(hit);
            Destroy(gameObject);
            return;
        }
        transform.position += transform.forward * step;
    }

    private void SpawnDecal(RaycastHit hit)
    {
        // 데칼은 로컬 +Z 방향으로 투영되므로 표면 안쪽(-normal)을 바라보게 한다
        Vector3 up = Mathf.Abs(hit.normal.y) > 0.99f ? Vector3.forward : Vector3.up;
        Quaternion rot = Quaternion.LookRotation(-hit.normal, up)
                       * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)); // 랜덤 회전

        DecalProjector prefab = _decalPrefabs[Random.Range(0, _decalPrefabs.Length)];
        DecalProjector decal = Instantiate(prefab, hit.point, rot);

        float s = Random.Range(_sizeRange.x, _sizeRange.y);
        decal.size = new Vector3(s, s, _projectDepth);
        decal.pivot = Vector3.zero;             // 박스가 표면 앞뒤로 걸치게

        // 움직이는 물체에 맞았다면 따라가도록 부모 지정
        if(hit.rigidbody != null) decal.transform.SetParent(hit.transform, true);

        // 개수 제한 (오래된 것부터 제거) → VR 성능 보호
        _decals.Enqueue(decal.gameObject);
        while (_decals.Count > _maxDecals)
        {
            GameObject old = _decals.Dequeue();
            if(old) Destroy(old);
        }
    }
}