using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
//  IntroCutscene
//  ─────────────
//  Story intro shown when "New Game" is pressed (the background music is already
//  playing — Gestor_Audio starts it when the gameplay scene loads).
//
//  The illustrations come in pairs. For each pair the LEFT illustration slides up
//  from below into its place, then the RIGHT one slides up beside it (so they read
//  left-to-right and never overlap). A "Next" button advances to the next pair;
//  after the last pair it fades to black and then fades into the gameplay.
//
//  New Game sets MostrarNoArranque = true before loading the scene; Continue
//  leaves it false, so the intro is skipped.
//
//  Built/wired by:  MilesMugs ▸ Build Intro
// ─────────────────────────────────────────────────────────────────────────────

public class IntroCutscene : MonoBehaviour
{
    public static bool MostrarNoArranque;

    [Header("Overlay (hidden when no intro)")]
    public GameObject painel;        // dark backdrop + images
    public Image      imagemEsq;     // left illustration of the current pair
    public Image      imagemDir;     // right illustration
    public Button     botaoNext;
    public Image      fade;          // full-screen black, separate so it survives the swap

    [Header("Illustrations (flattened pairs: esq0, dir0, esq1, dir1, ...)")]
    public Sprite[] pares;

    [Header("Timing")]
    public float tempoSlide   = 0.5f;
    public float tempoFade    = 0.7f;
    public float deslocaForaY = -1400f;   // off-screen-below offset for the slide

    [Header("Debug")]
    [Tooltip("Play the intro even when entering this scene directly (for testing).")]
    public bool testarSempre = false;

    private bool          esperar;
    private float         podeAvancarEm;        // unscaled time the Next click is accepted from
    private RectTransform rtE, rtD;
    private float         baseE, baseD;

    void Awake()
    {
        // Debounced: ignore clicks for a moment after a pair appears, so a stray
        // double-click can't skip the next pair.
        if (botaoNext != null) botaoNext.onClick.AddListener(() =>
        {
            if (Time.unscaledTime >= podeAvancarEm) esperar = false;
        });
    }

    void Start()
    {
        if (!MostrarNoArranque && !testarSempre)
        {
            if (painel != null) painel.SetActive(false);
            if (fade   != null) fade.gameObject.SetActive(false);
            return;
        }
        MostrarNoArranque = false;
        StartCoroutine(Reproduzir());
    }

    IEnumerator Reproduzir()
    {
        Time.timeScale = 0f;                       // freeze gameplay during the intro
        if (painel != null) painel.SetActive(true);
        if (fade   != null) { fade.gameObject.SetActive(true); SetAlpha(fade, 0f); }
        if (botaoNext != null) botaoNext.gameObject.SetActive(false);

        rtE = imagemEsq != null ? imagemEsq.rectTransform : null;
        rtD = imagemDir != null ? imagemDir.rectTransform : null;
        baseE = rtE != null ? rtE.anchoredPosition.y : 0f;
        baseD = rtD != null ? rtD.anchoredPosition.y : 0f;

        int nPares = pares != null ? pares.Length / 2 : 0;
        for (int k = 0; k < nPares; k++)
        {
            Sprite e = pares[2 * k];
            Sprite d = (2 * k + 1 < pares.Length) ? pares[2 * k + 1] : null;
            if (imagemEsq != null) { imagemEsq.sprite = e; imagemEsq.enabled = e != null; }
            if (imagemDir != null) { imagemDir.sprite = d; imagemDir.enabled = d != null; }

            Park(rtE, deslocaForaY); Park(rtD, deslocaForaY);
            yield return Deslizar(rtE, deslocaForaY, baseE);   // left in...
            yield return Deslizar(rtD, deslocaForaY, baseD);   // ...then right

            if (botaoNext != null) botaoNext.gameObject.SetActive(true);
            podeAvancarEm = Time.unscaledTime + 0.35f;         // debounce stray double-clicks
            esperar = true;
            while (esperar) yield return null;                 // wait for "Next"
            if (botaoNext != null) botaoNext.gameObject.SetActive(false);

            if (k < nPares - 1)                                // clear before the next pair
            {
                StartCoroutine(Deslizar(rtD, baseD, deslocaForaY));
                yield return Deslizar(rtE, baseE, deslocaForaY);
            }
        }

        // Fade to black, switch to gameplay behind it, then fade in.
        yield return Fade(0f, 1f);
        Time.timeScale = 1f;
        if (painel != null) painel.SetActive(false);
        if (fade   != null) fade.transform.SetAsLastSibling();
        yield return Fade(1f, 0f);
        if (fade != null) fade.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    void Park(RectTransform rt, float y)
    {
        if (rt != null) rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
    }

    IEnumerator Deslizar(RectTransform rt, float de, float para)
    {
        if (rt == null) yield break;
        float t = 0f, x = rt.anchoredPosition.x;
        while (t < tempoSlide)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / tempoSlide));
            rt.anchoredPosition = new Vector2(x, Mathf.Lerp(de, para, k));
            yield return null;
        }
        rt.anchoredPosition = new Vector2(x, para);
    }

    IEnumerator Fade(float de, float para)
    {
        if (fade == null) yield break;
        float t = 0f;
        while (t < tempoFade)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(fade, Mathf.Lerp(de, para, Mathf.Clamp01(t / tempoFade)));
            yield return null;
        }
        SetAlpha(fade, para);
    }

    static void SetAlpha(Image img, float a) { var c = img.color; c.a = a; img.color = c; }
}
