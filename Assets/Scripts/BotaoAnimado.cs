using UnityEngine;
using UnityEngine.EventSystems;

// ─────────────────────────────────────────────────────────────────────────────
//  BotaoAnimado
//  ────────────
//  Drop on a UI Button (or any RectTransform) for two bits of life:
//    • a gentle idle bob (floats up/down)
//    • a smooth scale-up when the pointer hovers over it
//
//  Uses UNSCALED time, so it keeps animating even while the game is paused
//  (handy if reused on the pause menu).
// ─────────────────────────────────────────────────────────────────────────────

public class BotaoAnimado : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hover")]
    [Tooltip("Scale multiplier while hovered.")]
    public float escalaHover = 1.12f;
    [Tooltip("How snappy the scale change is.")]
    public float velocidadeEscala = 12f;

    [Header("Idle float")]
    [Tooltip("Vertical bob amplitude, in UI pixels.")]
    public float amplitude = 6f;
    [Tooltip("Bobs per second.")]
    public float frequencia = 1.2f;
    [Tooltip("Randomise the start phase so buttons don't bob in lock-step.")]
    public bool faseAleatoria = true;

    private RectTransform rt;
    private Vector2 posBase;
    private Vector3 escalaBase;
    private float   fase;
    private bool    hover;

    void Awake()
    {
        rt = transform as RectTransform;
        escalaBase = rt != null ? rt.localScale : Vector3.one;
        if (faseAleatoria) fase = Random.Range(0f, Mathf.PI * 2f);
    }

    void OnEnable()
    {
        // Capture the resting position each time it's shown (panels toggle on/off).
        if (rt != null) posBase = rt.anchoredPosition;
        hover = false;
    }

    void Update()
    {
        if (rt == null) return;

        // idle bob
        float offset = Mathf.Sin(Time.unscaledTime * frequencia * Mathf.PI * 2f + fase) * amplitude;
        rt.anchoredPosition = posBase + new Vector2(0f, offset);

        // hover scale
        Vector3 alvo = hover ? escalaBase * escalaHover : escalaBase;
        rt.localScale = Vector3.Lerp(rt.localScale, alvo, velocidadeEscala * Time.unscaledDeltaTime);
    }

    public void OnPointerEnter(PointerEventData e) => hover = true;
    public void OnPointerExit(PointerEventData e)  => hover = false;
}
