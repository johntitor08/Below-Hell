using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Pointer ile sürüklenen basit yatay kaydırıcı (Unity Slider hiyerarşisine gerek yok).
/// track: tam-genişlik arka plan; fill: sol kısmı dolduran child (anchorMax.x = value).
/// </summary>
public class SimpleSlider : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public RectTransform track;
    public RectTransform fill;
    public float value = 1f;
    public System.Action<float> onChanged;

    public void OnPointerDown(PointerEventData e) => SetFromPointer(e);
    public void OnDrag(PointerEventData e) => SetFromPointer(e);

    void SetFromPointer(PointerEventData e)
    {
        if (track == null) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out var lp);
        float w = track.rect.width;
        float x = lp.x + w * track.pivot.x;      // pivot'a gore sol kenardan uzaklik
        value = Mathf.Clamp01(x / w);
        UpdateFill();
        onChanged?.Invoke(value);
    }

    public void SetValue(float v) { value = Mathf.Clamp01(v); UpdateFill(); }

    void UpdateFill()
    {
        if (fill == null) return;
        fill.anchorMin = new Vector2(0, 0);
        fill.anchorMax = new Vector2(value, 1);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
    }
}
