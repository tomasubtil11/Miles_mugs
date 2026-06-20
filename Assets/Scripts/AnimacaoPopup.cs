using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  AnimacaoPopup
//  ─────────────
//  Drop on a popup's content. Each time it's enabled it pops in: scales up from
//  `escalaInicial` to 1 and fades from 0 to 1, using UNSCALED time so it plays
//  even while the game is paused (Time.timeScale = 0).
// ─────────────────────────────────────────────────────────────────────────────

[RequireComponent(typeof(CanvasGroup))]
public class AnimacaoPopup : MonoBehaviour
{
    public float duracao       = 0.3f;
    public float escalaInicial = 0.7f;

    private RectTransform rt;
    private CanvasGroup   cg;
    private float t;
    private bool  animar;

    void Awake()
    {
        rt = transform as RectTransform;
        cg = GetComponent<CanvasGroup>();
    }

    void OnEnable()
    {
        t = 0f; animar = true;
        if (cg != null) cg.alpha = 0f;
        if (rt != null) rt.localScale = Vector3.one * escalaInicial;
    }

    void Update()
    {
        if (!animar) return;
        t += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(t / Mathf.Max(0.0001f, duracao));
        float e = 1f - Mathf.Pow(1f - k, 3f);   // ease-out cubic

        if (cg != null) cg.alpha = k;
        if (rt != null) rt.localScale = Vector3.one * Mathf.Lerp(escalaInicial, 1f, e);
        if (k >= 1f) animar = false;
    }
}
