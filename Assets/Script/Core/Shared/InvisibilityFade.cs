using UnityEngine;

// Görünmezlik alfa geçişinin ortak matematiği. elapsedTime iki fazlı
// çalışır: [0, TransitionTime] solma (alfa 1→0), [TransitionTime,
// 2*TransitionTime] belirme (alfa 0→1). Görünmezlik başlarken
// BeginFadeOut çağrılır; belirme fazı solmanın kaldığı yerden sürer.
public class InvisibilityFade
{
    public const float TransitionTime = 1f;

    private float elapsedTime = TransitionTime * 2;

    public void BeginFadeOut() => elapsedTime = 0f;

    public float FadeOutAlpha(float deltaTime)
    {
        if (elapsedTime <= TransitionTime)
        {
            elapsedTime += deltaTime;
        }

        return Mathf.Lerp(1, 0, elapsedTime / TransitionTime);
    }

    public float FadeInAlpha(float deltaTime)
    {
        if (elapsedTime - TransitionTime <= TransitionTime)
        {
            elapsedTime += deltaTime;
        }

        return Mathf.Lerp(0, 1, (elapsedTime - TransitionTime) / TransitionTime);
    }

    public static void ApplyAlpha(SpriteRenderer renderer, float alpha)
    {
        Color c = renderer.color;
        renderer.color = new Color(c.r, c.g, c.b, alpha);
    }
}
