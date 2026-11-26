using UnityEngine;
using System.Collections;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFader : MonoBehaviour, IFadeable
{
    [SerializeField] private float fadeAlpha    = 0.5f;
    [SerializeField] private float fadeDuration = 0.2f;

    private SpriteRenderer sr;
    private Coroutine currentCoroutine;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public void FadeOut() => StartFade(fadeAlpha);
    public void FadeIn()  => StartFade(1f);

    private void StartFade(float targetAlpha)
    {
        if (currentCoroutine != null)
            StopCoroutine(currentCoroutine);
        currentCoroutine = StartCoroutine(FadeRoutine(targetAlpha));
    }

    private IEnumerator FadeRoutine(float targetAlpha)
    {
        float startAlpha = sr.color.a;
        float elapsed    = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t   = elapsed / fadeDuration;
            float a   = Mathf.Lerp(startAlpha, targetAlpha, t);
            sr.color  = new Color(sr.color.r, sr.color.g, sr.color.b, a);
            yield return null;
        }

        sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, targetAlpha);
    }
}