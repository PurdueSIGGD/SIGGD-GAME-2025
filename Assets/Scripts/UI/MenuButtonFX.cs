using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Visor Ring main-menu button states. On hover or selection it brightens the backing and
/// outline, shows the outer glow line and the left accent bar, and lightens the label.
/// The Button's own transition is set to None so it doesn't fight this script.
/// </summary>
public class MenuButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Image backing;
    [SerializeField] private Image outline;
    [SerializeField] private Image glow;
    [SerializeField] private Image accent;
    [SerializeField] private TMP_Text label;
    [SerializeField] private bool primary;

    [Header("Colours")]
    [SerializeField] private Color backNormal = new Color(14 / 255f, 44 / 255f, 46 / 255f, 0.86f);
    [SerializeField] private Color backHover = new Color(18 / 255f, 70 / 255f, 70 / 255f, 0.9f);
    [SerializeField] private Color lineColor = new Color(110 / 255f, 240 / 255f, 225 / 255f, 1f);
    [SerializeField] private Color textNormal = new Color(190 / 255f, 230 / 255f, 225 / 255f, 1f);
    [SerializeField] private Color textHover = new Color(235 / 255f, 255 / 255f, 250 / 255f, 1f);
    [SerializeField, Range(0f, 1f)] private float outlineAlpha = 0.55f;
    [SerializeField, Range(0f, 1f)] private float primaryOutlineAlpha = 0.9f;
    [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.35f;

    private bool hovered, selected;

    void OnEnable() { hovered = selected = false; Refresh(); }

    public void OnPointerEnter(PointerEventData e) { hovered = true; Refresh(); }
    public void OnPointerExit(PointerEventData e) { hovered = false; Refresh(); }
    public void OnSelect(BaseEventData e) { selected = true; Refresh(); }
    public void OnDeselect(BaseEventData e) { selected = false; Refresh(); }

    void Refresh()
    {
        bool on = hovered || selected;
        if (backing != null) backing.color = on ? backHover : backNormal;
        if (outline != null)
            outline.color = WithAlpha(lineColor, on ? 1f : (primary ? primaryOutlineAlpha : outlineAlpha));
        if (glow != null)
        {
            glow.color = WithAlpha(lineColor, glowAlpha);
            glow.enabled = on || primary;
            if (!on && primary) glow.color = WithAlpha(lineColor, glowAlpha * 0.5f);
        }
        if (accent != null) accent.enabled = on;
        if (label != null) label.color = on || primary ? textHover : textNormal;
    }

    static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
}
