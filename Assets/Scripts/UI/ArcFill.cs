using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class ArcFill : MonoBehaviour
{
    [SerializeField] private Slider source;
    [SerializeField, Range(0f, 1f)] private float arcFraction = 0.25f;

    [Header("Optional readout")]
    [SerializeField] private TMP_Text label;
    [SerializeField] private string labelPrefix = "";

    private Image image;
    private int lastShown = -1;

    void Awake()
    {
        image = GetComponent<Image>();
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Radial360;
        image.fillOrigin = (int)Image.Origin360.Top;
        image.fillClockwise = true;

        var rt = (RectTransform)transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        if (source == null) source = GetComponentInParent<Slider>();
        if (source != null && source.fillRect == rt) source.fillRect = null;
    }

    void LateUpdate()
    {
        if (source == null) return;
        float v = Mathf.Clamp01(source.normalizedValue);
        image.fillAmount = arcFraction * v;

        if (label != null)
        {
            int pct = Mathf.RoundToInt(v * 100f);
            if (pct != lastShown)
            {
                lastShown = pct;
                label.text = labelPrefix + pct;
            }
            label.color = new Color(image.color.r, image.color.g, image.color.b, label.color.a);
        }
    }
}
