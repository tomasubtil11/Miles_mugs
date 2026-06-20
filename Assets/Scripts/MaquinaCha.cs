using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
//  MaquinaCha
//  ──────────
//  The kettle / tea station. Lives on the kettle's interaction point
//  (ponto_chaleira). Brewing is a simple timed bar shown above the kettle:
//
//    Vazia   → player opens the tea menu and confirms a choice.
//    AFerver → a bar above the kettle fills over `duracao` seconds.
//    Pronta  → bar is full; the player presses E by the kettle to pick the tea up.
//
//  The player controller (Controla_jogador) drives the transitions:
//    • opens the menu when Vazia,
//    • ignores interaction while AFerver,
//    • collects the drink when Pronta.
// ─────────────────────────────────────────────────────────────────────────────

public class MaquinaCha : MonoBehaviour
{
    public enum Estado { Vazia, AFerver, Pronta }

    [Header("Brewing")]
    [Tooltip("Seconds the kettle takes to brew a tea.")]
    public float duracao = 5f;

    [Header("World Bar (above the kettle)")]
    [Tooltip("Root object of the bar — shown only while brewing / ready.")]
    public GameObject barraRaiz;
    [Tooltip("Filled Image (Horizontal) driven 0→1 as the tea brews.")]
    public Image barraFill;
    [Tooltip("Bar colour while brewing.")]
    public Color corAFerver = new Color(0.85f, 0.55f, 0.25f);
    [Tooltip("Bar colour once the tea is ready to collect.")]
    public Color corPronta  = new Color(0.35f, 0.80f, 0.45f);

    // ── Runtime ──────────────────────────────────────────────────────────────
    private Estado     estado = Estado.Vazia;
    private TipoBebida chaAtual;
    private float      t;

    void Awake()
    {
        if (barraRaiz != null) barraRaiz.SetActive(false);
    }

    public bool EstaVazia()   => estado == Estado.Vazia;
    public bool EstaAFerver() => estado == Estado.AFerver;
    public bool EstaPronta()  => estado == Estado.Pronta;

    /// <summary>Begin brewing the chosen tea (called by the tea menu on confirm).</summary>
    public void Iniciar(TipoBebida cha)
    {
        chaAtual = cha;
        estado   = Estado.AFerver;
        t        = 0f;
        if (barraRaiz != null) barraRaiz.SetActive(true);
        Mostrar(0f, corAFerver);
        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.Chaleira();
    }

    void Update()
    {
        if (estado != Estado.AFerver) return;

        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / Mathf.Max(0.01f, duracao));
        Mostrar(k, corAFerver);

        if (k >= 1f)
        {
            estado = Estado.Pronta;
            Mostrar(1f, corPronta);
            if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.PararChaleira();
        }
    }

    /// <summary>Hand the finished tea over and reset the kettle. Returns the tea type.</summary>
    public TipoBebida Recolher()
    {
        estado = Estado.Vazia;
        if (barraRaiz != null) barraRaiz.SetActive(false);
        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.PararChaleira();
        return chaAtual;
    }

    void Mostrar(float fill, Color cor)
    {
        if (barraFill == null) return;
        barraFill.fillAmount = fill;
        barraFill.color      = cor;
    }
}
