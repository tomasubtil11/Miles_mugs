using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// ─────────────────────────────────────────────────────────────────────────────
//  MinijogoBatidos
//  ───────────────
//  The smoothie (batido) station, opened at the blender. Flow:
//    1. Selecionar    — "PICK YOUR SMOOTHIE": choose banana or berry.
//    2. Descascar     — banana only: plays the peel animation, then continues.
//    3. Cortar        — slice the fruit: drag the mouse down each dashed line.
//                       At ~fracaoCorte of the line's length the cut "fires" and
//                       the board Animator advances to the next sliced state.
//    4. Liquidificar  — plays the blender animation.
//    5. Pronto        — shows the finished smoothie + a Done button to deliver.
//  An X button leaves at any time without making the drink.
//
//  All step art lives on a single board Image driven by one Animator per smoothie
//  (states: descascar / corte0..corteN / liquidificar / pronto), played by name.
// ─────────────────────────────────────────────────────────────────────────────

public class MinijogoBatidos : MonoBehaviour
{
    public enum Fase { Selecionar, Descascar, Cortar, Liquidificar, Pronto }

    [Header("Screens")]
    public GameObject telaSelecao;     // escolher_batido background + the two pick buttons
    public GameObject telaPassos;      // fundo_batidos background (sidebar + main area)
    public Button     botaoBanana;
    public Button     botaoBerry;

    [Header("Action area (board)")]
    public Image     tabua;            // the board where every step plays
    public Animator  animTabua;        // lives on `tabua`
    public RuntimeAnimatorController ctrlBanana;
    public RuntimeAnimatorController ctrlMorango;
    public Image     faca;             // optional knife cursor, shown while slicing

    [Header("Done / leave")]
    public GameObject grupoBotaoDone;  // wrapper shown only in the Pronto phase
    public Button     botaoDone;
    public Button     botaoFechar;     // the X

    [Header("Cutting")]
    public int   numCortes  = 3;
    [Tooltip("Vertical distance (as a fraction of the board height) the drag must sweep " +
             "WHILE over a line before that cut fires. The fruit only spans part of the " +
             "board, so keep this modest (~0.3).")]
    [Range(0.1f, 0.9f)] public float fracaoCorte = 0.30f;
    [Tooltip("Half-width (in board widths) of the band around a dashed line that counts as 'on the line'.")]
    [Range(0.02f, 0.4f)] public float toleranciaX = 0.16f;
    [Tooltip("Normalised X (0=left .. 1=right) of each banana dashed line, in cut order.")]
    public float[] linhasBananaX  = { 0.40f, 0.54f, 0.68f };
    [Tooltip("Normalised X of each strawberry dashed line, in cut order.")]
    public float[] linhasMorangoX = { 0.34f, 0.52f, 0.70f };

    [Header("Timing")]
    public float duracaoDescascar    = 1.3f;
    public float duracaoLiquidificar = 1.6f;

    [Header("Refs")]
    public Controla_jogador jogador;

    // ── Runtime ──────────────────────────────────────────────────────────────
    private Fase          fase;
    private TipoBebida    tipo;
    private int           cortesFeitos;
    private float[]       linhasAtuais;
    private RectTransform tabuaRT, passosRT;
    private bool          arrastando;
    private bool          naBanda;       // true while the live stroke is inside the line's band
    private float         dragMinY, dragMaxY;
    private Camera        camUI;

    void Awake()
    {
        tabuaRT  = tabua      != null ? tabua.rectTransform              : null;
        passosRT = telaPassos != null ? telaPassos.transform as RectTransform : null;

        if (botaoBanana != null) botaoBanana.onClick.AddListener(() => EscolherTipo(TipoBebida.BananaSmoothie));
        if (botaoBerry  != null) botaoBerry.onClick.AddListener(() => EscolherTipo(TipoBebida.BerrySmoothie));
        if (botaoDone   != null) botaoDone.onClick.AddListener(Concluir);
        if (botaoFechar != null) botaoFechar.onClick.AddListener(Sair);

        var canvas = GetComponentInParent<Canvas>();
        camUI = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;
    }

    void OnEnable() => Reiniciar();

    // Called by the player when the blender window opens (and on enable).
    public void Reiniciar()
    {
        StopAllCoroutines();
        fase         = Fase.Selecionar;
        cortesFeitos = 0;
        arrastando   = false;
        if (telaSelecao    != null) telaSelecao.SetActive(true);
        if (telaPassos     != null) telaPassos.SetActive(false);
        if (grupoBotaoDone != null) grupoBotaoDone.SetActive(false);
        if (faca           != null) faca.enabled = false;
    }

    // ── Selection ──────────────────────────────────────────────────────────────
    void EscolherTipo(TipoBebida t)
    {
        tipo         = t;
        linhasAtuais = (t == TipoBebida.BananaSmoothie) ? linhasBananaX : linhasMorangoX;
        if (animTabua != null)
            animTabua.runtimeAnimatorController = (t == TipoBebida.BananaSmoothie) ? ctrlBanana : ctrlMorango;

        if (telaSelecao    != null) telaSelecao.SetActive(false);
        if (telaPassos     != null) telaPassos.SetActive(true);
        if (grupoBotaoDone != null) grupoBotaoDone.SetActive(false);

        if (t == TipoBebida.BananaSmoothie) StartCoroutine(FaseDescascar());
        else                                IniciarCorte();
    }

    IEnumerator FaseDescascar()
    {
        fase = Fase.Descascar;
        PlayTabua("descascar");
        yield return new WaitForSeconds(duracaoDescascar);
        IniciarCorte();
    }

    void IniciarCorte()
    {
        fase         = Fase.Cortar;
        cortesFeitos = 0;
        arrastando   = false;
        PlayTabua("corte0");
        if (faca != null) faca.enabled = true;
    }

    // ── Slicing (mouse drag) ─────────────────────────────────────────────────
    void Update()
    {
        if (Mouse.current == null) return;
        Vector2 screen = Mouse.current.position.ReadValue();

        if (faca != null && faca.enabled) PosicionarFaca(screen);

        if (fase != Fase.Cortar) return;

        if      (Mouse.current.leftButton.wasPressedThisFrame)  ComecarArrasto(screen);
        else if (Mouse.current.leftButton.isPressed)            ContinuarArrasto(screen);
        else if (Mouse.current.leftButton.wasReleasedThisFrame) arrastando = false;
    }

    float AlvoX()
    {
        if (linhasAtuais != null && cortesFeitos < linhasAtuais.Length) return linhasAtuais[cortesFeitos];
        return (cortesFeitos + 0.5f) / Mathf.Max(1, numCortes);   // even fallback if no lines set
    }

    bool BoardFrac(Vector2 screen, out Vector2 frac)
    {
        frac = Vector2.zero;
        if (tabuaRT == null) return false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(tabuaRT, screen, camUI, out Vector2 lp)) return false;
        Rect r = tabuaRT.rect;
        frac = new Vector2((lp.x - r.x) / r.width, (lp.y - r.y) / r.height);
        return true;
    }

    // Armed as soon as the mouse goes down anywhere on the board — the player does
    // NOT have to start the stroke exactly on the line.
    void ComecarArrasto(Vector2 screen)
    {
        arrastando = false;
        naBanda    = false;
        if (cortesFeitos >= numCortes) return;
        if (!BoardFrac(screen, out Vector2 f)) return;
        if (f.x < -0.1f || f.x > 1.1f || f.y < -0.1f || f.y > 1.1f) return;   // pressed on the board
        arrastando = true;
    }

    // The cut fires when the stroke sweeps `fracaoCorte` of the board's height WHILE
    // staying within the current line's band. Leaving the band resets the measure so
    // the next pass through the line starts fresh.
    void ContinuarArrasto(Vector2 screen)
    {
        if (!arrastando) return;
        if (!BoardFrac(screen, out Vector2 f)) return;

        bool perto = Mathf.Abs(f.x - AlvoX()) <= toleranciaX;
        if (!perto) { naBanda = false; return; }

        float y = Mathf.Clamp01(f.y);
        if (!naBanda) { naBanda = true; dragMinY = dragMaxY = y; return; }
        dragMinY = Mathf.Min(dragMinY, y);
        dragMaxY = Mathf.Max(dragMaxY, y);
        if (dragMaxY - dragMinY >= fracaoCorte) RegistarCorte();
    }

    void RegistarCorte()
    {
        cortesFeitos++;
        arrastando = false;   // lift and re-stroke for the next line (left → right)
        naBanda    = false;
        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.Faca();
        PlayTabua("corte" + Mathf.Clamp(cortesFeitos, 0, numCortes));
        if (cortesFeitos >= numCortes) StartCoroutine(FaseLiquidificar());
    }

    IEnumerator FaseLiquidificar()
    {
        fase = Fase.Liquidificar;
        if (faca != null) faca.enabled = false;
        yield return new WaitForSeconds(0.25f);
        PlayTabua("liquidificar");
        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.Batedeira();
        yield return new WaitForSeconds(duracaoLiquidificar);
        FasePronto();
    }

    void FasePronto()
    {
        fase = Fase.Pronto;
        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.PararBatedeira();
        PlayTabua("pronto");
        if (grupoBotaoDone != null) grupoBotaoDone.SetActive(true);
    }

    // ── Knife cursor ─────────────────────────────────────────────────────────
    void PosicionarFaca(Vector2 screen)
    {
        if (faca == null || passosRT == null) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(passosRT, screen, camUI, out Vector2 lp))
            faca.rectTransform.anchoredPosition = lp;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    void PlayTabua(string estado)
    {
        if (animTabua != null && animTabua.runtimeAnimatorController != null)
            animTabua.Play(estado, 0, 0f);
    }

    void Concluir()
    {
        if (jogador == null) return;
        jogador.RecolherBebida(tipo);
        jogador.FecharJanela();
    }

    void Sair()
    {
        if (jogador != null) jogador.FecharJanela();
    }
}
