using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class LoadingScreen : MonoBehaviour
{
    public static LoadingScreen Instance { get; private set; }

    [SerializeField] private CanvasGroup _fadeGroup;
    [SerializeField] private float _fadeDuration = 0.35f;

    private Coroutine _activeFade;
    private Coroutine _activeTransition;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        _fadeGroup.alpha = 0f;
    }


    [ContextMenu("Fade In")]
    public void FadeIn() => FadeTo(1f);

    [ContextMenu("Fade Out")]
    public void FadeOut() => FadeTo(0f);

    public void FadeToBlack(Action actionWhileBlack = null)
    {
        CancelTransition();
        _activeTransition = StartCoroutine(FadeToBlackRoutine(actionWhileBlack));
    }

    public void FadeFromBlack()
    {
        CancelTransition();
        FadeTo(0f);
    }

    public void FadeThroughBlack(Action actionWhileBlack)
    {
        CancelTransition();
        _activeTransition = StartCoroutine(TransitionRoutine(actionWhileBlack));
    }

    private IEnumerator FadeToBlackRoutine(Action actionWhileBlack)
    {
        yield return FadeToAndWait(1f);
        actionWhileBlack?.Invoke();
        _activeTransition = null;
    }

    private IEnumerator TransitionRoutine(Action actionWhileBlack)
    {
        yield return FadeToAndWait(1f);
        actionWhileBlack?.Invoke();
        yield return null;
        yield return FadeToAndWait(0f);
        _activeTransition = null;
    }

    private void CancelTransition()
    {
        if (_activeTransition == null)
            return;

        StopCoroutine(_activeTransition);
        _activeTransition = null;
    }

    private IEnumerator FadeToAndWait(float targetAlpha)
    {
        FadeTo(targetAlpha);
        while (_activeFade != null)
            yield return null;
    }

    private void FadeTo(float targetAlpha)
    {
        if (_activeFade != null)
        {
            StopCoroutine(_activeFade);
            _activeFade = null;
        }

        if (_fadeDuration <= 0f)
        {
            _fadeGroup.alpha = targetAlpha;
            return;
        }

        _activeFade = StartCoroutine(AnimateFade(targetAlpha));
    }

    private IEnumerator AnimateFade(float targetAlpha)
    {
        float startAlpha = _fadeGroup.alpha;

        for (float elapsed = 0f; elapsed < _fadeDuration; elapsed += Time.unscaledDeltaTime)
        {
            _fadeGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / _fadeDuration);
            yield return null;
        }

        _fadeGroup.alpha = targetAlpha;
        _activeFade = null;
    }
}
