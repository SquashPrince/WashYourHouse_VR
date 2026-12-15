using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static PaintShaderProperty;

// 오른손 B 버튼을 누르면 총으로 조준하고 있는 대상의 덜 닦인 오염 자국을 일정 시간 빛나게 한다.
// 빛나는 동안(켜짐 → 유지 → 꺼짐)에는 다른 대상을 조준해 눌러도 반응하지 않는다 (한 번에 하나, 재사용 대기 시간 없음).
// 조준한 대상이 없으면(총을 들지 않았거나 허공) 아무 일도 일어나지 않는다.
// 길게 누르면 조준과 상관없이 아직 덜 닦인 모든 대상이 함께 빛나고,
// 제자리에 없는 물건의 원래 자리에 그 물건 모양(빨간 소켓 미리보기)이 같은 시간 동안 보였다 사라진다
public class DirtGlow : MonoBehaviour
{
    [SerializeField] private InputActionReference _glowAction;
    [SerializeField] private GunProgressDisplay _gunDisplay;
    [SerializeField, ColorUsage(false, true)] private Color _glowColor = new Color(1f, 0.2f, 0f);
    [SerializeField] private float _holdTime = 3f;
    [SerializeField] private float _fadeTime = 0.3f;
    [Tooltip("이 시간(초) 이상 누르고 있으면 전체 발광")]
    [SerializeField] private float _longPressTime = 0.6f;

    private readonly List<Paintable> _glowTargets = new();
    private readonly List<ReturnSpot> _ghostSpots = new();

    private Coroutine _glowRoutine;
    private Coroutine _longPressRoutine;

    private void OnEnable() => BindGlowActionEvent();

    private void OnDisable()
    {
        UnbindGlowActionEvent();
        StopLongPress();
        StopGlow();
    }

    private void Start() => Init();

    private void OnGlowActionStarted(InputAction.CallbackContext context)
    {
        if(_glowRoutine != null) return;

        StopLongPress();
        _longPressRoutine = StartCoroutine(LongPressRoutine());
    }

    // 길게 누르기 전에 떼면 조준한 대상 하나만 빛난다
    private void OnGlowActionCanceled(InputAction.CallbackContext context)
    {
        if(_longPressRoutine == null) return;

        StopLongPress();

        Paintable target = _gunDisplay.CurrentTarget;
        if(target == null) return;

        _glowTargets.Add(target);
        _glowRoutine = StartCoroutine(GlowRoutine());
    }

    private IEnumerator LongPressRoutine()
    {
        yield return new WaitForSeconds(_longPressTime);

        _longPressRoutine = null;
        GlowAll();
    }

    private void GlowAll()
    {
        foreach (Paintable paintable in FindObjectsByType<Paintable>(FindObjectsSortMode.None))
        {
            if(!paintable.IsCleanClear) _glowTargets.Add(paintable);
        }

        foreach (ReturnSpot spot in FindObjectsByType<ReturnSpot>(FindObjectsSortMode.None))
        {
            if(spot.IsFilled) continue;

            spot.ShowGhost();
            _ghostSpots.Add(spot);
        }

        // 다 닦였어도 제자리에 없는 물건이 있으면 자리 표시만이라도 보여 준다
        if(_glowTargets.Count > 0 || _ghostSpots.Count > 0) _glowRoutine = StartCoroutine(GlowRoutine());
    }

    private void StopLongPress()
    {
        if(_longPressRoutine != null) StopCoroutine(_longPressRoutine);

        _longPressRoutine = null;
    }

    private IEnumerator GlowRoutine()
    {
        yield return FadeRoutine(0f, 1f);
        SetIntensity(1f);
        yield return new WaitForSeconds(_holdTime);
        yield return FadeRoutine(1f, 0f);

        StopGlow();
    }

    private IEnumerator FadeRoutine(float from, float to)
    {
        for (float time = 0f; time < _fadeTime; time += Time.deltaTime)
        {
            SetIntensity(Mathf.Lerp(from, to, time / _fadeTime));
            yield return null;
        }
    }

    private void StopGlow()
    {
        if(_glowRoutine != null) StopCoroutine(_glowRoutine);

        SetIntensity(0f);
        HideGhosts();
        _glowRoutine = null;
        _glowTargets.Clear();
    }

    private void HideGhosts()
    {
        foreach (ReturnSpot spot in _ghostSpots)
        {
            if(spot != null) spot.HideGhost();
        }

        _ghostSpots.Clear();
    }

    // 빛나는 중에 대상이 사라질 수 있다 (먹는 물건 등)
    private void SetIntensity(float intensity)
    {
        foreach (Paintable target in _glowTargets)
        {
            if(target != null) target.SetGlowIntensity(intensity);
        }
    }

    private void Init() => Shader.SetGlobalColor(DIRT_GLOW_COLOR_ID, _glowColor);

    private void BindGlowActionEvent()
    {
        UnbindGlowActionEvent();
        _glowAction.action.started += OnGlowActionStarted;
        _glowAction.action.canceled += OnGlowActionCanceled;
    }

    private void UnbindGlowActionEvent()
    {
        _glowAction.action.started -= OnGlowActionStarted;
        _glowAction.action.canceled -= OnGlowActionCanceled;
    }
}
