using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// ─────────────────────────────────────────────────────────────────────────────
//  MinijogoMocha
//  ─────────────
//  The Mocha "step" of the coffee minigame. The player presses P (or clicks the
//  pour button) once and a single Unity AnimationClip plays the whole build
//  (tirar → natas → chantilly → chocolate, with the inter-step pauses baked in).
//
//  The clip is generated + wired by MinijogoMochaBuilder and lives in an Animator
//  on the ImagemMocha. It does NOT loop, so it holds its final frame cleanly when
//  done (no residual motion). Before the player presses P the Animator is held at
//  frame 0 (speed = 0).
// ─────────────────────────────────────────────────────────────────────────────

public class MinijogoMocha : MonoBehaviour
{
    [Header("Display")]
    [Tooltip("Image the Animator drives (its m_Sprite is animated by the generated clip).")]
    public Image imagem;
    [Tooltip("Uniform scale of the animation image so it fills the panel (clipped by the " +
             "panel's mask). 1 = letterboxed default; >1 = bigger / less empty space.")]
    public float escalaImagem = 1.35f;
    [Tooltip("Animator on the ImagemMocha, playing the generated 'mocha' clip.")]
    public Animator animador;
    [Tooltip("The 'Press P to pour' button — shown before, hidden while playing.")]
    public GameObject prompt;
    [Tooltip("Button that also starts the sequence (P key does the same).")]
    public Button botao;

    [Header("Animation")]
    [Tooltip("State/clip name in the Animator controller.")]
    public string estado = "mocha";
    [Tooltip("Total length of the generated clip in seconds (set by the builder).")]
    public float duracaoTotal = 4f;
    [Tooltip("Pause holding the finished mocha before closing (seconds).")]
    public float pausaFinal = 0.6f;

    [Header("Reference")]
    public Minijogo_cafe minijogoCafe;

    private Coroutine rotina;
    private bool      aReproduzir;
    private bool      concluido;
    private bool      ligado;
    private bool      aguardarSoltarP;   // ignore P until released once after enable

    void Awake()
    {
        if (botao != null && !ligado)
        {
            botao.onClick.AddListener(IniciarSequencia);
            ligado = true;
        }
        AplicarEscala();
    }

    // Scale the animation image up to fill the panel (the panel's mask clips the edges).
    void AplicarEscala()
    {
        if (imagem != null)
            imagem.rectTransform.localScale = new Vector3(escalaImagem, escalaImagem, 1f);
    }

    void OnEnable()
    {
        aguardarSoltarP = true;     // don't let a P held over from a previous step auto-start
        SegurarPrimeiroFrame();     // hold frame 0 until P (no auto-play)
    }
    void OnDisable() => Parar();

    /// <summary>Called by Minijogo_cafe when the mocha step opens.</summary>
    public void Iniciar()
    {
        Parar();
        concluido       = false;
        aReproduzir     = false;
        aguardarSoltarP = true;
        if (prompt != null) prompt.SetActive(true);
        SegurarPrimeiroFrame();
    }

    void Update()
    {
        if (concluido || aReproduzir) return;
        if (Keyboard.current == null) return;

        if (aguardarSoltarP)
        {
            if (!Keyboard.current.pKey.isPressed) aguardarSoltarP = false;
            return;
        }
        if (Keyboard.current.pKey.wasPressedThisFrame)
            IniciarSequencia();
    }

    /// <summary>Start the build animation (P key or the pour button).</summary>
    public void IniciarSequencia()
    {
        if (concluido || aReproduzir) return;
        rotina = StartCoroutine(Reproduzir());
    }

    IEnumerator Reproduzir()
    {
        aReproduzir = true;
        if (prompt != null) prompt.SetActive(false);

        if (animador != null)
        {
            animador.Play(estado, 0, 0f);
            animador.speed = 1f;       // let Unity's animation engine play it once
        }

        yield return new WaitForSeconds(duracaoTotal);   // clip ends and holds its last frame
        if (pausaFinal > 0f) yield return new WaitForSeconds(pausaFinal);

        concluido   = true;
        aReproduzir = false;
        rotina      = null;
        if (minijogoCafe != null) minijogoCafe.EtapaConcluida();
        else Debug.LogWarning("[MinijogoMocha] Minijogo_cafe não está atribuído!");
    }

    // Park the Animator on the first frame (speed 0) so nothing moves before P.
    void SegurarPrimeiroFrame()
    {
        AplicarEscala();
        if (animador == null) return;
        animador.Play(estado, 0, 0f);
        animador.speed = 0f;
    }

    void Parar()
    {
        if (rotina != null) { StopCoroutine(rotina); rotina = null; }
        aReproduzir = false;
        if (animador != null) animador.speed = 0f;
    }

    /// <summary>Called by Minijogo_cafe when the panel is reset / closed.</summary>
    public void Reset()
    {
        Parar();
        concluido = false;
        if (prompt != null) prompt.SetActive(true);
        SegurarPrimeiroFrame();
    }
}
