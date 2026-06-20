using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  MinijogoPanquecas
//  ─────────────────
//  Self-contained pancake minigame. Three phases, played in order:
//
//    1. VERTER   — a non-interactive animation of the batter being poured.
//                  Auto-advances after `tempoVerter` seconds.
//    2. FLIP     — a timing minigame. A marker sweeps across a track; the player
//                  presses Space / clicks the flip button to flip. If the marker
//                  is inside the target zone it's a CLEAN flip (success anim),
//                  otherwise a SLOPPY flip (fail anim). Either way the round ends.
//    3. TOPPINGS — `numeroRondas` rounds; each round offers 2 toppings (A / B)
//                  via the two buttons at the bottom. Pick one per round.
//
//  When toppings are done the result is handed back and the window closes.
//  The whole thing lives on one panel (like the coffee panel, minus the left
//  drink-selection column).
// ─────────────────────────────────────────────────────────────────────────────

public class MinijogoPanquecas : MonoBehaviour
{
    enum Fase { Verter, Flip, Toppings, Concluido }

    [Header("Phase Panels")]
    public GameObject painelVerter;
    public GameObject painelFlip;
    public GameObject painelToppings;

    [Header("Phase 1 — Pour Batter")]
    [Tooltip("Animator on the pour-batter art. Plays once; purely visual.")]
    public Animator animVerter;
    public string   estadoVerter = "verter";
    [Tooltip("Seconds the pour animation plays before advancing.")]
    public float    tempoVerter = 2.5f;
    [Tooltip("Press-P-to-pour button (reused plank). Pressing it / P pours the batter.")]
    public Button   botaoVerter;

    [Header("Phase 1 — Batter parts (independently sized)")]
    [Tooltip("Part 1 of the batter (the pour). Its Animator plays 'verter' on P / click.")]
    public Image    massaParte1;
    [Tooltip("Part 2 of the batter (pan lifts away, batter settles). Plays after part 1.")]
    public Image    massaParte2;
    [Tooltip("Animator on part 1 (idle by default; 'verter' state is the pour).")]
    public Animator animMassaP1;
    [Tooltip("Animator on part 2 (idle by default; 'verter' state is the settle).")]
    public Animator animMassaP2;
    [Tooltip("Seconds part 1 takes before handing off to part 2.")]
    public float    duracaoParte1 = 0.6f;
    [Tooltip("Seconds part 2 takes before advancing to the flip.")]
    public float    duracaoParte2 = 0.6f;
    [Tooltip("Seconds part 1 (the ladle) stays visible after part 2 appears, for a smooth handoff.")]
    public float    sobreposicaoParte1 = 0.11f;
    [Tooltip("Sizing gauge for batter PART 1 — drag to scale it (live in the editor).")]
    [Range(0.3f, 2.5f)] public float escalaParte1 = 1f;
    [Tooltip("Sizing gauge for batter PART 2 — drag to scale it (live in the editor).")]
    [Range(0.3f, 2.5f)] public float escalaParte2 = 1f;

    [Header("Phase 2 — Flip Timing")]
    public Animator animFlip;
    public string   estadoIdle        = "idle";
    public string   estadoFlipCerto   = "flip_certo";
    public string   estadoFlipErrado  = "flip_errado";
    [Tooltip("The marker that sweeps back and forth.")]
    public RectTransform marcador;
    [Tooltip("The track the marker travels along (its width sets the range).")]
    public RectTransform trilho;
    [Tooltip("The success zone. Marker inside this = clean flip.")]
    public RectTransform zonaAlvo;
    public float velocidadeMarcador = 450f;
    [Tooltip("Seconds the flip result animation shows before moving on / retrying.")]
    public float tempoPosFlip = 1.0f;
    public Button botaoFlip;   // optional on-screen flip button

    [Header("Phase 3 — Toppings")]
    public int   numeroRondas = 3;
    public Button botaoToppingA;
    public Button botaoToppingB;
    public Image  iconeToppingA;
    public Image  iconeToppingB;
    [Tooltip("Topping option A for each round (length = numeroRondas).")]
    public ToppingArt[] toppingsA;
    [Tooltip("Topping option B for each round (length = numeroRondas).")]
    public ToppingArt[] toppingsB;
    [Tooltip("One overlay Image per round, stacked on the pancake. The chosen topping " +
             "animates onto its layer and stays there, so toppings build up visually.")]
    public Image[] camadasTopping;
    public TextMeshProUGUI textoRonda;

    // A topping's art: a static icon for the button + the frames played onto the pancake.
    [System.Serializable]
    public class ToppingArt
    {
        public string  nome;
        public Sprite  icone;     // shown on the choose-button (the finished look)
        public Sprite[] frames;   // played in order onto the pancake when chosen
        public float   fps = 14f;
    }

    [Header("UI Label (optional)")]
    public TextMeshProUGUI textoEtapa;

    [Header("Player Reference")]
    public Controla_jogador jogador;

    // ── Runtime ────────────────────────────────────────────────────────────────
    private Fase   fase;
    private float  tVerter;
    private bool   aVerter;          // true while the pour sequence is playing
    private bool   flipResolvido;
    private bool   flipSucesso;
    private float  marcadorX;
    private float  dirMarcador = 1f;
    private int    rondaAtual;
    private bool   aAnimarTopping;
    private readonly int[] escolhasToppings = new int[8];  // 0 = A, 1 = B per round

    // ═════════════════════════════════════════════════════════════════════════
    void OnEnable() => Reiniciar();

    // Live sizing gauges: scale each batter part as the slider is dragged in the editor.
    void OnValidate() => AplicarEscalasMassa();

    void AplicarEscalasMassa()
    {
        if (massaParte1 != null) massaParte1.rectTransform.localScale = Vector3.one * escalaParte1;
        if (massaParte2 != null) massaParte2.rectTransform.localScale = Vector3.one * escalaParte2;
    }

    void Awake()
    {
        if (botaoVerter    != null) botaoVerter.onClick.AddListener(AvancarVerter);
        if (botaoFlip      != null) botaoFlip.onClick.AddListener(TentarFlip);
        if (botaoToppingA  != null) botaoToppingA.onClick.AddListener(() => EscolherTopping(0));
        if (botaoToppingB  != null) botaoToppingB.onClick.AddListener(() => EscolherTopping(1));
    }

    // ── Public entry / reset (called by Player when opening/closing) ────────────
    public void Reiniciar()
    {
        StopAllCoroutines();
        CancelInvoke();
        fase           = Fase.Verter;
        tVerter        = 0f;
        flipResolvido  = false;
        flipSucesso    = false;
        rondaAtual     = 0;
        aAnimarTopping = false;
        LimparCamadasTopping();
        IniciarFaseVerter();
    }

    // Hide every stacked topping layer so a fresh pancake starts bare.
    void LimparCamadasTopping()
    {
        if (camadasTopping == null) return;
        foreach (var c in camadasTopping)
            if (c != null) { c.sprite = null; c.enabled = false; }
    }

    public void Reset() => Reiniciar();

    // ═════════════════════════════════════════════════════════════════════════
    void Update()
    {
        switch (fase)
        {
            case Fase.Verter: AtualizarVerter(); break;
            case Fase.Flip:   AtualizarFlip();   break;
            // Toppings is button-driven; nothing per-frame.
        }
    }

    // ── PHASE 1 — Pour ───────────────────────────────────────────────────────
    void IniciarFaseVerter()
    {
        fase    = Fase.Verter;
        aVerter = false;
        MostrarPainel(painelVerter);
        if (textoEtapa != null) textoEtapa.text = "Pour the batter";
        tVerter = 0f;
        PlaySeguro(animVerter, estadoVerter);   // ambient stove background (loops)
        if (animVerter != null) animVerter.speed = 1f;

        AplicarEscalasMassa();
        // No autoplay — both batter Animators sit on their static "idle" state. The
        // pour only runs when the player presses P / clicks the pour button.
        if (massaParte2 != null) massaParte2.enabled = false;
        if (massaParte1 != null) massaParte1.enabled = true;
        PlaySeguro(animMassaP1, "idle");
        PlaySeguro(animMassaP2, "idle");
    }

    void AtualizarVerter()
    {
        // Player-driven: press P (or the pour button) to pour the batter.
        if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
            AvancarVerter();
    }

    // P / click PLAYS the pour (part 1 → part 2) — it no longer autoplays on open.
    // When the batter has finished settling, advance to the flip phase.
    public void AvancarVerter()
    {
        if (fase != Fase.Verter || aVerter) return;
        StartCoroutine(SequenciaVerter());
    }

    IEnumerator SequenciaVerter()
    {
        aVerter = true;
        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.PanquecaCair();

        // Part 1 — the ladle pour (on top).
        if (massaParte2 != null) massaParte2.enabled = false;
        if (massaParte1 != null) massaParte1.enabled = true;
        PlaySeguro(animMassaP1, "verter");
        yield return new WaitForSeconds(duracaoParte1);   // until part 1's 2nd-to-last frame

        // Part 2 — the poured batter, appearing right under the ladle (ladle frames trimmed).
        if (massaParte2 != null) { massaParte2.enabled = true; PlaySeguro(animMassaP2, "verter"); }
        yield return new WaitForSeconds(sobreposicaoParte1);
        if (massaParte1 != null) massaParte1.enabled = false;   // ladle lifts away
        yield return new WaitForSeconds(Mathf.Max(0f, duracaoParte2 - sobreposicaoParte1));

        aVerter = false;
        IniciarFaseFlip();
    }

    // ── PHASE 2 — Flip ───────────────────────────────────────────────────────
    void IniciarFaseFlip()
    {
        fase          = Fase.Flip;
        flipResolvido = false;
        dirMarcador   = 1f;
        marcadorX     = -MeiaLargura();
        MostrarPainel(painelFlip);
        RandomizarZona();
        if (textoEtapa != null) textoEtapa.text = "Flip! (Space)";
        PlaySeguro(animFlip, estadoIdle);
        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.Fritar();
    }

    void AtualizarFlip()
    {
        if (flipResolvido) return;

        // sweep the marker back and forth along the track
        float meia = MeiaLargura();
        marcadorX += dirMarcador * velocidadeMarcador * Time.deltaTime;
        if (marcadorX >  meia) { marcadorX =  meia; dirMarcador = -1f; }
        if (marcadorX < -meia) { marcadorX = -meia; dirMarcador =  1f; }
        if (marcador != null)
            marcador.anchoredPosition = new Vector2(marcadorX, marcador.anchoredPosition.y);

        // input — Space / Enter / click handled via button.
        // No timeout: the marker just keeps sweeping until the player flips,
        // and a miss simply lets them try again (see RetomarFlip).
        if (Keyboard.current != null &&
            (Keyboard.current.spaceKey.wasPressedThisFrame ||
             Keyboard.current.enterKey.wasPressedThisFrame))
            TentarFlip();
    }

    public void TentarFlip()
    {
        if (fase != Fase.Flip || flipResolvido) return;

        float zonaC = zonaAlvo != null ? zonaAlvo.anchoredPosition.x : 0f;
        float zonaW = zonaAlvo != null ? zonaAlvo.rect.width        : 90f;
        bool sucesso = Mathf.Abs(marcadorX - zonaC) <= zonaW * 0.5f;
        ResolverFlip(sucesso);
    }

    void ResolverFlip(bool sucesso)
    {
        flipResolvido = true;
        flipSucesso   = sucesso;
        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.VirarPanqueca();
        PlaySeguro(animFlip, sucesso ? estadoFlipCerto : estadoFlipErrado);
        Debug.Log($"[Panquecas] Flip {(sucesso ? "CERTO" : "ERRADO")}");

        if (sucesso)
        {
            if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.PararFritar();
            if (textoEtapa != null) textoEtapa.text = "Perfect flip!";
            Invoke(nameof(IniciarFaseToppings), tempoPosFlip);
        }
        else
        {
            // Missed the timing — show the fail anim, then let them try again.
            if (textoEtapa != null) textoEtapa.text = "Missed it — try again!";
            Invoke(nameof(RetomarFlip), tempoPosFlip);
        }
    }

    // Re-arm the flip after a miss: resume sweeping from a track edge.
    void RetomarFlip()
    {
        if (fase != Fase.Flip) return;
        flipResolvido = false;
        marcadorX     = -MeiaLargura();
        dirMarcador   = 1f;
        RandomizarZona();
        if (textoEtapa != null) textoEtapa.text = "Flip! (Space)";
        PlaySeguro(animFlip, estadoIdle);
    }

    float MeiaLargura() => trilho != null ? trilho.rect.width * 0.5f : 200f;

    // Move the green target zone to a new random spot along the track. Called when
    // the flip phase starts and after every miss, so it's never in the same place.
    void RandomizarZona()
    {
        if (zonaAlvo == null) return;
        float meia  = MeiaLargura();
        float zonaW = zonaAlvo.rect.width;
        float lim   = Mathf.Max(0f, meia - zonaW * 0.5f);
        float x     = Random.Range(-lim, lim);
        zonaAlvo.anchoredPosition = new Vector2(x, zonaAlvo.anchoredPosition.y);
    }

    // ── PHASE 3 — Toppings ───────────────────────────────────────────────────
    void IniciarFaseToppings()
    {
        fase       = Fase.Toppings;
        rondaAtual = 0;
        MostrarPainel(painelToppings);
        MostrarRonda();
    }

    void MostrarRonda()
    {
        if (textoEtapa != null) textoEtapa.text = "Choose a topping";
        if (textoRonda != null) textoRonda.text = $"Round {rondaAtual + 1} / {numeroRondas}";

        ToppingArt a = ArtRonda(toppingsA, rondaAtual);
        ToppingArt b = ArtRonda(toppingsB, rondaAtual);
        if (iconeToppingA != null) iconeToppingA.sprite = a != null ? a.icone : null;
        if (iconeToppingB != null) iconeToppingB.sprite = b != null ? b.icone : null;
    }

    void EscolherTopping(int qual)   // 0 = A, 1 = B
    {
        if (fase != Fase.Toppings || aAnimarTopping) return;

        if (rondaAtual < escolhasToppings.Length) escolhasToppings[rondaAtual] = qual;
        Debug.Log($"[Panquecas] Ronda {rondaAtual + 1}: escolheu topping {(qual == 0 ? "A" : "B")}");

        ToppingArt art   = ArtRonda(qual == 0 ? toppingsA : toppingsB, rondaAtual);
        Image      camada = (camadasTopping != null && rondaAtual < camadasTopping.Length)
                            ? camadasTopping[rondaAtual] : null;
        StartCoroutine(SequenciaEscolha(art, camada));
    }

    // Animate the chosen topping onto its layer, then advance (or finish).
    IEnumerator SequenciaEscolha(ToppingArt art, Image camada)
    {
        aAnimarTopping = true;
        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.Chantilly();
        ActivarBotoesTopping(false);
        yield return AnimarTopping(art, camada);
        aAnimarTopping = false;
        ActivarBotoesTopping(true);

        rondaAtual++;
        if (rondaAtual >= numeroRondas) Concluir();
        else                            MostrarRonda();
    }

    // Play a topping's frames onto its overlay layer, leaving the last frame visible
    // so the topping stays on the pancake (later rounds stack on top).
    IEnumerator AnimarTopping(ToppingArt art, Image camada)
    {
        if (art == null || camada == null) yield break;

        Sprite[] fr = art.frames;
        if (fr == null || fr.Length == 0)
        {
            if (art.icone != null) { camada.sprite = art.icone; camada.enabled = true; }
            yield break;
        }

        camada.enabled = true;
        float espera = 1f / Mathf.Max(1f, art.fps);
        for (int i = 0; i < fr.Length; i++)
        {
            if (fr[i] != null) camada.sprite = fr[i];
            yield return new WaitForSeconds(espera);
        }
    }

    void ActivarBotoesTopping(bool ativo)
    {
        if (botaoToppingA != null) botaoToppingA.interactable = ativo;
        if (botaoToppingB != null) botaoToppingB.interactable = ativo;
    }

    static ToppingArt ArtRonda(ToppingArt[] arr, int i)
        => (arr != null && i < arr.Length) ? arr[i] : null;

    // ── Done ─────────────────────────────────────────────────────────────────
    void Concluir()
    {
        fase = Fase.Concluido;
        Debug.Log($"[Panquecas] Prato concluído! Flip limpo: {flipSucesso}.");
        if (jogador != null)
        {
            jogador.RecolherBebida(TipoBebida.Pancakes);
            jogador.FecharJanela();
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    // Play an animator state only if a controller is assigned (avoids warnings
    // while the art is still placeholders without an Animator Controller).
    void PlaySeguro(Animator anim, string estado)
    {
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.Play(estado, 0, 0f);
    }

    void MostrarPainel(GameObject alvo)
    {
        if (painelVerter   != null) painelVerter.SetActive(alvo == painelVerter);
        if (painelFlip     != null) painelFlip.SetActive(alvo == painelFlip);
        if (painelToppings != null) painelToppings.SetActive(alvo == painelToppings);
    }
}
