using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// ─────────────────────────────────────────────────────────────────────────────
//  MinijogoLatteArt
//  ────────────────
//  Final step of the Cappuccino flow. The player paints latte art on a
//  pixelated coffee surface using the mouse. Two modes:
//
//    • Livre    — blank canvas, paint anything, click "Concluir" to finish
//    • Estencil — a target pattern shows on top; score = % of stencil pixels
//                 covered. Needs ≥ pontuacaoMinima to pass.
//
//  Setup in Unity (see script + checklist):
//    PainelLatteArt
//    ├── ImagemCafe        (RawImage — script paints into it)
//    ├── ImagemEstencil    (Image    — overlays the stencil sprite)
//    ├── PainelEscolha
//    │   ├── BotaoLivre
//    │   └── BotaoEstencil
//    └── BotaoConcluir
// ─────────────────────────────────────────────────────────────────────────────

public enum ModoLatteArt { Livre, Estencil }

public class MinijogoLatteArt : MonoBehaviour
{
    // ── Surface ─────────────────────────────────────────────────────────────
    [Header("Surface")]
    [Tooltip("RawImage where the coffee circle is drawn (script will set its texture).")]
    public RawImage imagemCafe;

    [Tooltip("Image overlay that shows the stencil pattern (Estencil mode only).")]
    public Image imagemEstencil;

    [Range(64, 256)]
    [Tooltip("Texture resolution. Lower = chunkier pixels.")]
    public int resolucao = 128;

    public Color corBaseCafe  = new Color(0.30f, 0.16f, 0.08f);
    public Color corCremaCafe = new Color(0.55f, 0.36f, 0.20f);
    [Range(0f, 1f)] public float intensidadeCrema = 0.5f;

    // ── Brush ───────────────────────────────────────────────────────────────
    [Header("Brush")]
    [Range(1, 16)] public int tamanhoPincel = 4;
    public Color corLeite = new Color(0.98f, 0.96f, 0.88f);

    [Tooltip("How fast the brush shrinks when the cursor is moving fast (0 = constant size).")]
    [Range(0f, 1f)] public float reducaoVelocidade = 0.5f;

    [Tooltip("Cursor speed (px/s) at which the brush hits its minimum size.")]
    public float velocidadeReferencia = 600f;

    [Tooltip("Smoothness of the brush edge. 0 = hard pixels, 1 = soft fade.")]
    [Range(0f, 1f)] public float suavidadePincel = 0.65f;

    [Header("Brush Resize (scroll wheel)")]
    public int   tamanhoMin = 1;
    public int   tamanhoMax = 14;
    [Tooltip("Optional UI ring that previews the current brush size on the canvas.")]
    public RectTransform indicadorPincel;

    [Header("Pitcher Cursor")]
    [Tooltip("Milk pitcher sprite that follows the mouse. The spout marks the brush center.")]
    public RectTransform cursorJarro;
    [Tooltip("Pixel offset from the mouse to the pitcher pivot. Tweak so the pitcher's spout sits exactly at the cursor.")]
    public Vector2 offsetCursorJarro = new Vector2(20f, 30f);
    [Tooltip("Hide the OS cursor while latte art is active so only the pitcher is visible.")]
    public bool esconderCursorSistema = true;

    // ── Surface animation ───────────────────────────────────────────────────
    [Header("Crema Animation")]
    [Tooltip("Speed of the swirling crema. 0 = static.")]
    public float velocidadeCrema = 0.35f;

    [Tooltip("How often (seconds) the surface is updated. Higher = cheaper but choppier.")]
    [Range(0.02f, 0.5f)] public float intervaloAnimacao = 0.08f;

    [Header("Liquid Flow")]
    [Tooltip("Pixels per second the liquid drifts. 0 = no drift. Try 1–3 for subtle.")]
    public float velocidadeFluxo = 1.6f;

    [Tooltip("Scale of the flow swirls. Lower = bigger vortices, higher = busier turbulence.")]
    [Range(0.01f, 0.15f)] public float escalaFluxo = 0.045f;

    [Tooltip("How much milk drifts vs. crema. 1 = milk drifts the same, 0 = milk stays put.")]
    [Range(0f, 1f)] public float arrastoLeite = 0.5f;

    [Tooltip("How fast drifting milk dissolves into the surrounding coffee per animation tick.")]
    [Range(0f, 0.2f)] public float dissolucaoLeite = 0.025f;

    [Tooltip("Maximum dissolution. 0 = doesn't fade at all, 0.85 = fades down to 15% visible milk and stops.")]
    [Range(0f, 1f)] public float maxDissolucao = 0.85f;

    [Header("Ripples (impact rings)")]
    [Tooltip("Color of the expanding ring — should be just slightly lighter than the crema.")]
    public Color corOnda = new Color(0.78f, 0.55f, 0.32f, 1f);
    [Tooltip("How long each ripple lives, in seconds.")]
    public float duracaoOnda = 2.2f;
    [Tooltip("Multiplier on the cup radius — 1.0 means the ring reaches the cup edge.")]
    [Range(0.2f, 1.5f)] public float alcanceOnda = 1.0f;
    [Tooltip("Strength of the impact ring (when you first click).")]
    [Range(0f, 1f)] public float intensidadeOnda = 0.20f;
    [Tooltip("Strength of drag ripples (while moving the cursor with the button held).")]
    [Range(0f, 1f)] public float intensidadeOndaArrasto = 0.11f;
    [Tooltip("Width of the ring band in pixels (higher = softer, more diffuse).")]
    [Range(1f, 6f)] public float larguraOnda = 3.0f;
    [Tooltip("How much the ring blends into the surface (0 = no effect, 1 = saturates).")]
    [Range(0f, 1f)] public float misturaOnda = 0.45f;
    [Tooltip("Seconds between automatic ripples while you keep painting (drag).")]
    [Range(0.02f, 1f)] public float intervaloOnda = 0.06f;

    [Header("Wave Bending (drag-rings)")]
    [Tooltip("How much drag-rings get squeezed along the drag direction. 0 = perfectly round, 1 = strong squash into the brush path.")]
    [Range(0f, 0.9f)] public float curvaturaArrasto = 0.55f;
    [Tooltip("Cursor speed (px/sec) at which drag-ring bending hits its maximum.")]
    public float velocidadeCurvaMax = 800f;
    [Tooltip("Amplitude of the sinusoidal wobble along the ring (% of radius).")]
    [Range(0f, 0.25f)] public float ondulacaoOnda = 0.025f;
    [Tooltip("Frequency of the wobble — higher = more sub-waves around the ring.")]
    [Range(2, 12)] public int frequenciaOnda = 3;

    [Header("Flow Disturbance (milk stirs the crema)")]
    [Tooltip("How much disturbance each painted stroke adds.")]
    [Range(0f, 1f)] public float perturbacaoPorPincelada = 0.6f;
    [Tooltip("Per-tick decay of the disturbance field. 0.9 = slow fade, 0.5 = quick fade.")]
    [Range(0f, 1f)] public float decaimentoPerturbacao = 0.88f;
    [Tooltip("How strongly disturbance boosts local flow speed. 0 = off, 3 = aggressive swirl.")]
    [Range(0f, 5f)] public float fatorPerturbacao = 2.2f;
    [Tooltip("How fast the disturbance spreads to nearby pixels.")]
    [Range(0f, 0.5f)] public float difusaoPerturbacao = 0.15f;

    [Header("Realism")]
    [Tooltip("Darker rim for cup-depth feel. 0 = flat, 1 = strong vignette.")]
    [Range(0f, 1f)] public float vinheta = 0.45f;

    [Tooltip("Soft top-left highlight for light reflection. 0 = none.")]
    [Range(0f, 1f)] public float brilho = 0.18f;

    [Tooltip("Detail noise strength on top of the main crema swirl.")]
    [Range(0f, 1f)] public float detalheCrema = 0.35f;

    // ── Stencil mode ────────────────────────────────────────────────────────
    [Header("Stencils (Estencil mode)")]
    [Tooltip("Pool of stencil sprites — one is picked at random when Estencil mode starts.")]
    public Sprite[] spritesEstencil;

    [Range(0f, 100f)]
    [Tooltip("Minimum % of the stencil that must be covered to pass.")]
    public float pontuacaoMinima = 55f;

    // ── Mode selection / finish UI ──────────────────────────────────────────
    [Header("Mode Selection UI")]
    public GameObject painelEscolha;
    public Button     botaoLivre;
    public Button     botaoEstencil;

    [Header("Finish")]
    public Button botaoConcluir;

    [Header("Tools")]
    public Button botaoLimpar;
    public Button botaoDesfazer;
    [Tooltip("Maximum number of undo steps kept in memory.")]
    [Range(1, 30)] public int maxUndo = 10;

    // ── Reference ───────────────────────────────────────────────────────────
    [Header("Reference")]
    public Minijogo_cafe minijogoCafe;

    // ── Runtime ─────────────────────────────────────────────────────────────
    private Texture2D    textura;
    private Color32[]    buffer;
    private Color32[]    bufferAux;         // advection scratch buffer
    private Color32[]    bufferBase;        // saved coffee+crema for repaint after Reset
    private bool[]       mascaraLeite;      // true = pixel painted by player
    private bool[]       mascaraAux;        // advection scratch for the mask
    private float[]      forcaDissolucao;   // 0 = pure milk, 1 = fully dissolved (capped at maxDissolucao)
    private float[]      forcaDissolucaoAux;
    private float[]      perturbacao;       // per-pixel flow amplifier from painted milk
    private float[]      perturbacaoAux;
    private float[]      vinhetaCache;      // pre-baked rim-darkening per pixel
    private System.Collections.Generic.List<Onda>      ondas      = new System.Collections.Generic.List<Onda>();
    private System.Collections.Generic.List<Snapshot>  historico  = new System.Collections.Generic.List<Snapshot>();
    private bool         desenhandoStroke;
    private float        relogioOnda;       // accumulator for periodic drag ripples

    struct Onda
    {
        public float cx, cy;       // center, in texture pixel coords
        public float dirX, dirY;   // unit vector along drag direction (0,0 if static impact)
        public float curva;        // 0 = round, up to ~0.9 = strongly elongated perpendicular to drag
        public float fasePhase;    // random phase for the sinusoidal wobble
        public float tempo;
        public float duracao;
        public float raioMax;
        public float intensidade;
    }

    struct Snapshot
    {
        public Color32[] buffer;
        public bool[]    mascaraLeite;
        public float[]   forcaDissolucao;
    }
    private bool         dirty;
    private Vector2Int?  ultimaPixel;
    private float        velocidadeCursor;
    private ModoLatteArt modoAtual;
    private int          estencilIdx;
    private bool         ativo;
    private float        seedRuido;
    private float        relogioCrema;
    private float        relogioAnim;

    // ═══════════════════════════════════════════════════════════════════════
    void Awake()
    {
        textura = new Texture2D(resolucao, resolucao, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode   = TextureWrapMode.Clamp
        };
        int n               = resolucao * resolucao;
        buffer              = new Color32[n];
        bufferAux           = new Color32[n];
        bufferBase          = new Color32[n];
        mascaraLeite        = new bool[n];
        mascaraAux          = new bool[n];
        forcaDissolucao     = new float[n];
        forcaDissolucaoAux  = new float[n];
        perturbacao         = new float[n];
        perturbacaoAux      = new float[n];
        vinhetaCache        = new float[n];
        seedRuido           = Random.value * 999f;

        if (imagemCafe != null) imagemCafe.texture = textura;

        // ── Make sure UI overlays never steal clicks from buttons ──────────
        // indicadorPincel follows the cursor, so it must never block raycasts
        if (indicadorPincel != null)
        {
            var g = indicadorPincel.GetComponent<UnityEngine.UI.Graphic>();
            if (g != null) g.raycastTarget = false;
        }
        // imagemEstencil is a guide overlay — buttons sit above it in the hierarchy
        // but paranoia: disable raycast on it too so mode doesn't matter
        if (imagemEstencil != null) imagemEstencil.raycastTarget = false;

        if (botaoLivre    != null) botaoLivre.onClick.AddListener(()    => IniciarModo(ModoLatteArt.Livre));
        if (botaoEstencil != null) botaoEstencil.onClick.AddListener(() => IniciarModo(ModoLatteArt.Estencil));
        if (botaoConcluir != null) botaoConcluir.onClick.AddListener(Concluir);
        else Debug.LogWarning("[LatteArt] Botao Concluir NÃO está atribuído no Inspector!");
        if (botaoLimpar   != null) botaoLimpar.onClick.AddListener(Limpar);
        if (botaoDesfazer != null) botaoDesfazer.onClick.AddListener(Desfazer);

        GerarBaseCafe();
        AplicarBaseAoBuffer();
        textura.SetPixels32(buffer);
        textura.Apply();
    }

    // ── Public API (called by Minijogo_cafe) ────────────────────────────────
    public void IniciarLatteArt()
    {
        ativo            = false;
        ultimaPixel      = null;
        velocidadeCursor = 0f;
        modoAtual        = ModoLatteArt.Livre;

        if (textura != null && buffer != null && bufferBase != null)
        {
            LimparMascara();
            AplicarBaseAoBuffer();
            textura.SetPixels32(buffer);
            textura.Apply();
        }

        if (painelEscolha  != null) painelEscolha.SetActive(true);
        if (botaoConcluir  != null) botaoConcluir.gameObject.SetActive(false);
        if (imagemEstencil != null) imagemEstencil.gameObject.SetActive(false);
    }

    public void Reset()
    {
        ativo            = false;
        ultimaPixel      = null;
        velocidadeCursor = 0f;

        Cursor.visible = true;

        if (painelEscolha  != null) painelEscolha.SetActive(false);
        if (botaoConcluir  != null) botaoConcluir.gameObject.SetActive(false);
        if (imagemEstencil != null) imagemEstencil.gameObject.SetActive(false);

        // If Reset() runs before Awake (the panel was never activated yet),
        // the buffers don't exist — nothing to clear.
        if (textura == null || buffer == null || bufferBase == null) return;

        LimparMascara();
        AplicarBaseAoBuffer();
        textura.SetPixels32(buffer);
        textura.Apply();
    }

    void LimparMascara()
    {
        if (mascaraLeite    != null) for (int i = 0; i < mascaraLeite.Length;    i++) mascaraLeite[i]    = false;
        if (forcaDissolucao != null) for (int i = 0; i < forcaDissolucao.Length; i++) forcaDissolucao[i] = 0f;
        if (perturbacao     != null) for (int i = 0; i < perturbacao.Length;     i++) perturbacao[i]     = 0f;
        ondas.Clear();
        relogioOnda = 0f;
        historico.Clear();
    }

    // ── Undo / Clear ────────────────────────────────────────────────────────
    void SalvarSnapshot()
    {
        if (buffer == null) return;
        if (historico.Count >= maxUndo) historico.RemoveAt(0);
        historico.Add(new Snapshot {
            buffer          = (Color32[])buffer.Clone(),
            mascaraLeite    = (bool[])   mascaraLeite.Clone(),
            forcaDissolucao = (float[])  forcaDissolucao.Clone()
        });
    }

    public void Desfazer()
    {
        if (!ativo || historico.Count == 0) return;
        Snapshot s = historico[historico.Count - 1];
        historico.RemoveAt(historico.Count - 1);

        System.Array.Copy(s.buffer,          buffer,          buffer.Length);
        System.Array.Copy(s.mascaraLeite,    mascaraLeite,    mascaraLeite.Length);
        System.Array.Copy(s.forcaDissolucao, forcaDissolucao, forcaDissolucao.Length);

        // Cancel any in-progress stroke + clear lingering ripples
        ultimaPixel      = null;
        desenhandoStroke = false;
        ondas.Clear();
        dirty = true;
    }

    public void Limpar()
    {
        if (!ativo || textura == null) return;

        // Save a snapshot first so the player can undo a "clear"
        SalvarSnapshot();

        if (mascaraLeite    != null) for (int i = 0; i < mascaraLeite.Length;    i++) mascaraLeite[i]    = false;
        if (forcaDissolucao != null) for (int i = 0; i < forcaDissolucao.Length; i++) forcaDissolucao[i] = 0f;
        if (perturbacao     != null) for (int i = 0; i < perturbacao.Length;     i++) perturbacao[i]     = 0f;
        ondas.Clear();
        ultimaPixel      = null;
        desenhandoStroke = false;

        AplicarBaseAoBuffer();
        textura.SetPixels32(buffer);
        textura.Apply();
    }

    // ── Mode handling ───────────────────────────────────────────────────────
    void IniciarModo(ModoLatteArt modo)
    {
        modoAtual = modo;
        ativo     = true;

        if (esconderCursorSistema) Cursor.visible = false;

        if (painelEscolha != null) painelEscolha.SetActive(false);
        if (botaoConcluir != null) botaoConcluir.gameObject.SetActive(true);

        if (modo == ModoLatteArt.Estencil &&
            spritesEstencil != null && spritesEstencil.Length > 0 &&
            imagemEstencil != null)
        {
            estencilIdx = Random.Range(0, spritesEstencil.Length);
            imagemEstencil.sprite = spritesEstencil[estencilIdx];
            imagemEstencil.gameObject.SetActive(true);
            // Faded so it's a guide, not a final overlay
            Color c = imagemEstencil.color; c.a = 0.45f; imagemEstencil.color = c;
        }
        else if (imagemEstencil != null)
        {
            imagemEstencil.gameObject.SetActive(false);
        }

        Debug.Log($"<color=cyan>[LatteArt]</color> Modo: <b>{modo}</b>");
    }

    // ── Per-frame painting + crema animation ────────────────────────────────
    void Update()
    {
        relogioCrema += Time.deltaTime * velocidadeCrema;
        relogioAnim  += Time.deltaTime;

        // Animation tick: advect, dissolve, re-tint crema, age perturbation
        if (relogioAnim >= intervaloAnimacao && bufferBase != null)
        {
            float dt = relogioAnim;
            relogioAnim = 0f;

            if (velocidadeFluxo > 0.001f) AvecLiquido(dt);
            if (dissolucaoLeite > 0.0001f) DissolverLeite();
            AnimarCrema();
            AtualizarPerturbacao();
            dirty = true;
        }

        if (ativo && Mouse.current != null)
        {
            AtualizarRoda();
            AtualizarPincelada();
            AtualizarIndicador();
            AtualizarCursorJarro();
        }
        else
        {
            if (indicadorPincel != null && indicadorPincel.gameObject.activeSelf)
                indicadorPincel.gameObject.SetActive(false);
            if (cursorJarro != null && cursorJarro.gameObject.activeSelf)
                cursorJarro.gameObject.SetActive(false);
        }

        // Ripples are time-based — render them every frame on top of the buffer
        if (ondas.Count > 0 && bufferBase != null)
        {
            RenderizarOndas(Time.deltaTime);
            dirty = true;
        }

        if (dirty && textura != null)
        {
            textura.SetPixels32(buffer);
            textura.Apply();
            dirty = false;
        }
    }

    void AtualizarRoda()
    {
        Vector2 scroll = Mouse.current.scroll.ReadValue();
        if (scroll.y >  0.1f) tamanhoPincel = Mathf.Min(tamanhoMax, tamanhoPincel + 1);
        else if (scroll.y < -0.1f) tamanhoPincel = Mathf.Max(tamanhoMin, tamanhoPincel - 1);
    }

    void AtualizarIndicador()
    {
        if (indicadorPincel == null || imagemCafe == null) return;

        // Match brush radius in screen pixels (canvas-relative)
        RectTransform rt = imagemCafe.rectTransform;
        float diametroTextura = tamanhoPincel * 2f + 1f;       // pixels in our texture grid
        float fatorEcra = rt.rect.size.x / resolucao;            // canvas px per texture px
        float diametroEcra = diametroTextura * fatorEcra;

        indicadorPincel.gameObject.SetActive(true);
        indicadorPincel.sizeDelta = new Vector2(diametroEcra, diametroEcra);
        indicadorPincel.position  = (Vector3)Mouse.current.position.ReadValue();
    }

    void AtualizarCursorJarro()
    {
        if (cursorJarro == null) return;

        cursorJarro.gameObject.SetActive(true);
        Vector2 mouse = Mouse.current.position.ReadValue();
        cursorJarro.position = new Vector3(
            mouse.x + offsetCursorJarro.x,
            mouse.y + offsetCursorJarro.y,
            0f);
    }

    void AtualizarPincelada()
    {
        Vector2Int? pixel = TelaParaPixel();

        // Track cursor speed for variable brush thickness
        Vector2 mouse = Mouse.current.position.ReadValue();
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        if (ultimaPixel.HasValue)
            velocidadeCursor = Mathf.Lerp(velocidadeCursor,
                Vector2.Distance(mouse, ultimaPosTela) / dt, 0.4f);
        else
            velocidadeCursor = 0f;
        ultimaPosTela = mouse;

        bool pressionado = Mouse.current.leftButton.isPressed;

        if (pressionado && pixel.HasValue)
        {
            int tamanho = TamanhoEfetivo();
            bool primeiroToque = !ultimaPixel.HasValue;

            // Snapshot at the start of every new stroke so undo can revert it
            if (primeiroToque && !desenhandoStroke)
            {
                SalvarSnapshot();
                desenhandoStroke = true;
            }

            if (primeiroToque) PintarPincel(pixel.Value, tamanho);
            else               PintarLinha(ultimaPixel.Value, pixel.Value, tamanho);

            // Local flow disturbance — strongest at the brush center
            AdicionarPerturbacao(pixel.Value, tamanho, perturbacaoPorPincelada);

            // Ripples — burst on initial impact, then periodically while dragging
            if (primeiroToque)
            {
                // Static impact ring — perfectly round, full radius
                SpawnOnda(pixel.Value, intensidadeOnda, 1f, Vector2.zero, 0f);
                relogioOnda = 0f;
            }
            else
            {
                relogioOnda += Time.deltaTime;
                if (relogioOnda >= intervaloOnda)
                {
                    relogioOnda = 0f;

                    // Drag-ring: bend along motion direction, more so when moving fast
                    Vector2 delta = (Vector2)(pixel.Value - ultimaPixel.Value);
                    Vector2 dir   = delta.sqrMagnitude > 0.01f ? delta.normalized : Vector2.zero;
                    float curva   = curvaturaArrasto *
                                    Mathf.Clamp01(velocidadeCursor / velocidadeCurvaMax);
                    SpawnOnda(pixel.Value, intensidadeOndaArrasto, 0.95f, dir, curva);
                }
            }

            ultimaPixel = pixel;
        }
        else
        {
            ultimaPixel       = null;
            desenhandoStroke  = false;   // mouse released — next press starts a fresh undo step
        }
    }

    void AdicionarPerturbacao(Vector2Int p, int raio, float quantidade)
    {
        int r2 = raio * raio;
        for (int dy = -raio; dy <= raio; dy++)
        for (int dx = -raio; dx <= raio; dx++)
        {
            int dist2 = dx * dx + dy * dy;
            if (dist2 > r2) continue;
            int x = p.x + dx, y = p.y + dy;
            if (x < 0 || x >= resolucao || y < 0 || y >= resolucao) continue;

            float cair = 1f - (Mathf.Sqrt(dist2) / Mathf.Max(1f, raio));
            perturbacao[y * resolucao + x] = Mathf.Min(1f,
                perturbacao[y * resolucao + x] + quantidade * cair);
        }
    }

    void SpawnOnda(Vector2Int p, float intensidade, float escala, Vector2 direcao, float curva)
    {
        float raioCup = resolucao * 0.5f;
        ondas.Add(new Onda {
            cx          = p.x,
            cy          = p.y,
            dirX        = direcao.x,
            dirY        = direcao.y,
            curva       = curva,
            fasePhase   = Random.value * Mathf.PI * 2f,
            tempo       = 0f,
            duracao     = duracaoOnda,
            raioMax     = raioCup * alcanceOnda * escala,
            intensidade = intensidade
        });
    }

    int TamanhoEfetivo()
    {
        float t = Mathf.Clamp01(velocidadeCursor / velocidadeReferencia);
        float fator = 1f - reducaoVelocidade * t;
        return Mathf.Max(1, Mathf.RoundToInt(tamanhoPincel * fator));
    }

    private Vector2 ultimaPosTela;

    // ── Mouse → pixel conversion ────────────────────────────────────────────
    Vector2Int? TelaParaPixel()
    {
        if (imagemCafe == null) return null;

        RectTransform rt = imagemCafe.rectTransform;
        Vector2 mouseScreen = Mouse.current.position.ReadValue();
        Camera  cam = imagemCafe.canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : imagemCafe.canvas.worldCamera;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, mouseScreen, cam, out Vector2 local))
            return null;

        // local is in rect-space (pivot-relative). Convert to 0..1
        Rect r = rt.rect;
        float u = (local.x - r.x) / r.width;
        float v = (local.y - r.y) / r.height;
        if (u < 0f || u > 1f || v < 0f || v > 1f) return null;

        // Mask to circle inscribed in the rect
        float cx = u - 0.5f, cy = v - 0.5f;
        if (cx * cx + cy * cy > 0.25f) return null;

        return new Vector2Int(
            Mathf.Clamp(Mathf.FloorToInt(u * resolucao), 0, resolucao - 1),
            Mathf.Clamp(Mathf.FloorToInt(v * resolucao), 0, resolucao - 1));
    }

    // ── Painting primitives ─────────────────────────────────────────────────
    void PintarPincel(Vector2Int p, int raio)
    {
        int raio2 = raio * raio;
        float metade = resolucao * 0.5f;
        float circle2 = metade * metade;

        for (int dy = -raio; dy <= raio; dy++)
        for (int dx = -raio; dx <= raio; dx++)
        {
            int dist2 = dx * dx + dy * dy;
            if (dist2 > raio2) continue;

            int x = p.x + dx, y = p.y + dy;
            if (x < 0 || x >= resolucao || y < 0 || y >= resolucao) continue;

            // Stay inside the coffee circle
            float ex = x - metade + 0.5f, ey = y - metade + 0.5f;
            if (ex * ex + ey * ey > circle2) continue;

            int idx = y * resolucao + x;

            // Soft falloff: 1 at center, 0 at edge of brush
            float dist  = Mathf.Sqrt(dist2);
            float t     = 1f - (dist / Mathf.Max(1f, raio));
            float forca = Mathf.Lerp(1f, Mathf.SmoothStep(0f, 1f, t), suavidadePincel);

            // Blend milk over whatever's underneath (coffee crema or older milk)
            Color32 atual    = buffer[idx];
            Color   misturado = Color.Lerp(atual, corLeite, forca);
            buffer[idx]      = misturado;

            // Only flag as "milk" if we deposited a strong amount — soft edges stay coffee-side
            if (forca > 0.5f)
            {
                mascaraLeite[idx]     = true;
                forcaDissolucao[idx]  = 0f;   // freshly painted = not dissolved at all
            }
            dirty = true;
        }
    }

    void PintarLinha(Vector2Int a, Vector2Int b, int raio)
    {
        int x0 = a.x, y0 = a.y, x1 = b.x, y1 = b.y;
        int dx =  Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;

        while (true)
        {
            PintarPincel(new Vector2Int(x0, y0), raio);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    // ── Live crema swirl (re-tints non-milk pixels with multi-octave noise) ─
    void AnimarCrema()
    {
        float metade = resolucao * 0.5f;
        float raio2  = metade * metade;
        float t      = relogioCrema + seedRuido;

        for (int y = 0; y < resolucao; y++)
        for (int x = 0; x < resolucao; x++)
        {
            int idx = y * resolucao + x;
            if (mascaraLeite[idx]) continue;

            float ex = x - metade + 0.5f, ey = y - metade + 0.5f;
            if (ex * ex + ey * ey > raio2) continue;

            // 3-octave drifting noise: large swirls + medium streaks + fine grain
            float n1 = Mathf.PerlinNoise((x + t)         * 0.09f, (y + t * 0.6f)  * 0.09f);
            float n2 = Mathf.PerlinNoise((x - t * 0.7f)  * 0.22f, (y + t * 1.1f)  * 0.22f);
            float n3 = Mathf.PerlinNoise((x + t * 0.4f)  * 0.55f, (y - t * 0.5f)  * 0.55f);

            float swirl  = (n1 * 0.55f + n2 * 0.30f) ;
            float detail = (n3 - 0.5f) * detalheCrema;
            float n      = Mathf.Clamp01((swirl - 0.5f) * 2f * intensidadeCrema + 0.5f + detail * 0.4f);

            Color blended = Color.Lerp(corBaseCafe, corCremaCafe, n);

            // Apply vignette + highlight (baked, no per-frame cost beyond array read)
            float v = vinhetaCache[idx];
            blended = new Color(blended.r * v, blended.g * v, blended.b * v, 1f);

            buffer[idx] = blended;
        }
    }

    // ── Curl-noise advection: each pixel takes a step backward along the flow
    void AvecLiquido(float dt)
    {
        float metade   = resolucao * 0.5f;
        float raio2    = metade * metade;
        float t        = relogioCrema * 0.4f + seedRuido;
        float passoMax = velocidadeFluxo * dt;

        // Snapshot current state so reads aren't tainted by writes mid-loop
        System.Array.Copy(buffer,          bufferAux,          buffer.Length);
        System.Array.Copy(mascaraLeite,    mascaraAux,         mascaraLeite.Length);
        System.Array.Copy(forcaDissolucao, forcaDissolucaoAux, forcaDissolucao.Length);

        for (int y = 0; y < resolucao; y++)
        for (int x = 0; x < resolucao; x++)
        {
            float ex = x - metade + 0.5f, ey = y - metade + 0.5f;
            if (ex * ex + ey * ey > raio2) continue;

            // Curl of a Perlin field — gives divergence-free swirling flow
            float xs = (x + seedRuido) * escalaFluxo;
            float ys = (y + seedRuido + t) * escalaFluxo;
            float n_yp = Mathf.PerlinNoise(xs,        ys + 0.5f);
            float n_yn = Mathf.PerlinNoise(xs,        ys - 0.5f);
            float n_xp = Mathf.PerlinNoise(xs + 0.5f, ys);
            float n_xn = Mathf.PerlinNoise(xs - 0.5f, ys);

            float vx =  (n_yp - n_yn);
            float vy = -(n_xp - n_xn);

            // Scale flow factor for milk pixels — keeps the player's art recognizable
            int idx = y * resolucao + x;
            float fator = mascaraAux[idx] ? arrastoLeite : 1f;

            // Local disturbance amplifies flow speed (milk stirs the surrounding crema)
            float boost = 1f + perturbacao[idx] * fatorPerturbacao;

            int srcX = Mathf.Clamp(x - Mathf.RoundToInt(vx * passoMax * fator * boost * 8f), 0, resolucao - 1);
            int srcY = Mathf.Clamp(y - Mathf.RoundToInt(vy * passoMax * fator * boost * 8f), 0, resolucao - 1);

            int srcIdx           = srcY * resolucao + srcX;
            buffer[idx]          = bufferAux[srcIdx];
            mascaraLeite[idx]    = mascaraAux[srcIdx];
            forcaDissolucao[idx] = forcaDissolucaoAux[srcIdx];
        }
    }

    // ── Dissolve drifted milk into the underlying coffee, capped ────────────
    void DissolverLeite()
    {
        // Convert corLeite to byte once
        byte lr = (byte)(corLeite.r * 255f);
        byte lg = (byte)(corLeite.g * 255f);
        byte lb = (byte)(corLeite.b * 255f);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (!mascaraLeite[i]) continue;
            if (forcaDissolucao[i] >= maxDissolucao) continue;   // already at cap, leave alone

            Color32 cafe = bufferBase[i];
            if (cafe.a == 0) continue;

            forcaDissolucao[i] = Mathf.Min(maxDissolucao, forcaDissolucao[i] + dissolucaoLeite);
            float t = forcaDissolucao[i];

            // Recompute color from full milk → coffee, by current dissolution amount.
            // Doing it from full milk (not from the previous frame) avoids accumulated
            // float error and lets the cap precisely lock the final color.
            byte r = (byte)Mathf.Lerp(lr, cafe.r, t);
            byte g = (byte)Mathf.Lerp(lg, cafe.g, t);
            byte b = (byte)Mathf.Lerp(lb, cafe.b, t);
            buffer[i] = new Color32(r, g, b, 255);
        }
    }

    // ── Decay + diffuse the disturbance field ───────────────────────────────
    void AtualizarPerturbacao()
    {
        // Diffuse: each pixel pulls a fraction of its 4 neighbours' values
        if (difusaoPerturbacao > 0.001f)
        {
            System.Array.Copy(perturbacao, perturbacaoAux, perturbacao.Length);
            for (int y = 1; y < resolucao - 1; y++)
            for (int x = 1; x < resolucao - 1; x++)
            {
                int i = y * resolucao + x;
                float vizinhos =
                    perturbacaoAux[i - 1]          + perturbacaoAux[i + 1] +
                    perturbacaoAux[i - resolucao]  + perturbacaoAux[i + resolucao];
                perturbacao[i] = Mathf.Lerp(perturbacaoAux[i], vizinhos * 0.25f, difusaoPerturbacao);
            }
        }

        // Decay
        for (int i = 0; i < perturbacao.Length; i++)
            perturbacao[i] *= decaimentoPerturbacao;
    }

    // ── Ripple rendering (rotated ellipse + sinusoidal wobble) ──────────────
    void RenderizarOndas(float dt)
    {
        float metade   = resolucao * 0.5f;
        float raio2cup = metade * metade;

        for (int i = ondas.Count - 1; i >= 0; i--)
        {
            Onda o = ondas[i];
            o.tempo += dt;
            if (o.tempo >= o.duracao) { ondas.RemoveAt(i); continue; }
            ondas[i] = o;

            float t       = o.tempo / o.duracao;
            float raio    = t * o.raioMax;
            float fade    = 1f - t;

            // Bell-curve fade: ring is faintest at very start (it's just being born),
            // peaks early, then gently fades. Looks more like a gradient halo than a flash.
            float forca   = o.intensidade * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.5f);
            float largura = Mathf.Lerp(o.duracao * larguraOnda * 0.5f, larguraOnda, t * 0.5f + 0.5f);
            largura = Mathf.Max(1.5f, largura);

            // The bend relaxes as the wave travels — distant wavefronts look more circular
            float curvaAtual = o.curva * (1f - t);
            // squeeze < 1 along drag direction, > 1 perpendicular (= elongated perp)
            float squeeze = 1f - curvaAtual;          // along drag: up to 0.1
            float stretch = 1f + curvaAtual * 0.6f;   // perp: a touch wider

            // If no direction provided (static impact), default to identity axis
            float dirX = o.dirX, dirY = o.dirY;
            bool isAnimated = dirX != 0f || dirY != 0f;
            if (!isAnimated) { dirX = 1f; dirY = 0f; }

            int cx   = Mathf.RoundToInt(o.cx);
            int cy   = Mathf.RoundToInt(o.cy);
            // Loose bounding box that accounts for stretching
            int rOut = Mathf.CeilToInt((raio + largura + 2f) * Mathf.Max(stretch, 1f / Mathf.Max(squeeze, 0.1f)));

            for (int dy = -rOut; dy <= rOut; dy++)
            for (int dx = -rOut; dx <= rOut; dx++)
            {
                int x = cx + dx, y = cy + dy;
                if (x < 0 || x >= resolucao || y < 0 || y >= resolucao) continue;

                // Stay inside cup
                float ex = x - metade + 0.5f, ey = y - metade + 0.5f;
                if (ex * ex + ey * ey > raio2cup) continue;

                // Rotate (dx,dy) into ring-local coords:
                //   along  =  dx*dirX + dy*dirY
                //   perp   = -dx*dirY + dy*dirX
                float along = dx * dirX + dy * dirY;
                float perp  = -dx * dirY + dy * dirX;

                // Apply ellipse scaling (compress along drag, slight stretch perp)
                float ax = isAnimated ? along / Mathf.Max(squeeze, 0.05f) : along;
                float by = isAnimated ? perp  / Mathf.Max(stretch, 0.05f) : perp;
                float distEllipse = Mathf.Sqrt(ax * ax + by * by);

                // Sinusoidal wobble around the ring perimeter
                float ang  = Mathf.Atan2(perp, along);
                float wob  = Mathf.Sin(ang * frequenciaOnda + o.fasePhase + t * 4f) *
                             ondulacaoOnda * raio;
                float effRaio = raio + wob;

                float distAnel = Mathf.Abs(distEllipse - effRaio);
                if (distAnel > largura) continue;

                // Soft bell falloff across the band — no hard edge
                float u = distAnel / largura;          // 0 at center of band, 1 at edge
                float anel = Mathf.Exp(-u * u * 3.5f); // gaussian-like
                anel *= forca;

                int idx = y * resolucao + x;
                Color32 atual = buffer[idx];
                buffer[idx] = Color.Lerp(atual, corOnda, anel * misturaOnda);
            }
        }
    }

    // ── Generate the coffee + crema base + bake vignette/highlight cache ───
    void GerarBaseCafe()
    {
        float metade = resolucao * 0.5f;
        float raio   = metade;
        float raio2  = raio * raio;
        float seed   = seedRuido;

        // Highlight position — slightly up & left of center, like overhead light
        float hx = metade - raio * 0.35f;
        float hy = metade + raio * 0.30f;

        for (int y = 0; y < resolucao; y++)
        for (int x = 0; x < resolucao; x++)
        {
            int i = y * resolucao + x;
            float ex = x - metade + 0.5f, ey = y - metade + 0.5f;
            float d2 = ex * ex + ey * ey;

            if (d2 > raio2)
            {
                bufferBase[i]   = new Color32(0, 0, 0, 0);
                vinhetaCache[i] = 1f;
                continue;
            }

            // Vignette: 1 in the middle → (1 - vinheta) at the rim, smoothed
            float t   = Mathf.Sqrt(d2) / raio;     // 0..1
            float vig = Mathf.Lerp(1f, 1f - vinheta, Mathf.SmoothStep(0.55f, 1f, t));

            // Highlight: bright soft spot near (hx, hy), only on coffee
            float hd = Vector2.Distance(new Vector2(x, y), new Vector2(hx, hy)) / raio;
            float hi = Mathf.Clamp01(1f - hd * 1.7f);
            hi = Mathf.SmoothStep(0f, 1f, hi) * brilho;
            vig = Mathf.Min(1.4f, vig + hi);

            vinhetaCache[i] = vig;

            // Multi-octave noise for the static base
            float n1 = Mathf.PerlinNoise((x + seed) * 0.09f, (y + seed) * 0.09f);
            float n2 = Mathf.PerlinNoise((x - seed) * 0.22f, (y + seed) * 0.22f);
            float n3 = Mathf.PerlinNoise((x + seed) * 0.55f, (y - seed) * 0.55f);
            float swirl  = n1 * 0.55f + n2 * 0.30f;
            float detail = (n3 - 0.5f) * detalheCrema;
            float n = Mathf.Clamp01((swirl - 0.5f) * 2f * intensidadeCrema + 0.5f + detail * 0.4f);

            Color blended = Color.Lerp(corBaseCafe, corCremaCafe, n);
            blended = new Color(blended.r * vig, blended.g * vig, blended.b * vig, 1f);
            bufferBase[i] = blended;
        }
    }

    void AplicarBaseAoBuffer()
    {
        System.Array.Copy(bufferBase, buffer, buffer.Length);
        dirty = true;
    }

    // ── Finish ──────────────────────────────────────────────────────────────
    public void Concluir()
    {
        if (!ativo) return;
        ativo = false;
        Cursor.visible = true;

        bool passou = true;
        if (modoAtual == ModoLatteArt.Estencil &&
            spritesEstencil != null && spritesEstencil.Length > 0)
        {
            float pontos = CalcularPontuacao();
            passou = pontos >= pontuacaoMinima;
            Debug.Log($"<color=cyan>[LatteArt]</color> Pontuação: <b>{pontos:F1}%</b>  " +
                      (passou ? "<color=green>✓ Passou!</color>" : "<color=orange>✗ Tenta melhor.</color>"));
        }
        else
        {
            Debug.Log("<color=cyan>[LatteArt]</color> Modo livre — Cappuccino pronto!");
        }

        // Always advance for now; if you want the player to redo on fail, return early when !passou
        if (botaoConcluir  != null) botaoConcluir.gameObject.SetActive(false);
        if (imagemEstencil != null) imagemEstencil.gameObject.SetActive(false);

        if (minijogoCafe != null) minijogoCafe.EtapaConcluida();
        else Debug.LogWarning("[LatteArt] Minijogo_cafe não está atribuído.");
    }

    float CalcularPontuacao()
    {
        Sprite s = spritesEstencil[estencilIdx];
        if (s == null || s.texture == null) return 0f;

        Texture2D src = s.texture;
        Rect      r   = s.textureRect;

        int total = 0, batidos = 0;
        float metade = resolucao * 0.5f;
        float raio2  = metade * metade;

        for (int y = 0; y < resolucao; y++)
        for (int x = 0; x < resolucao; x++)
        {
            float ex = x - metade + 0.5f, ey = y - metade + 0.5f;
            if (ex * ex + ey * ey > raio2) continue;

            float u = (x + 0.5f) / resolucao;
            float v = (y + 0.5f) / resolucao;
            int sx = Mathf.FloorToInt(r.x + u * r.width);
            int sy = Mathf.FloorToInt(r.y + v * r.height);
            sx = Mathf.Clamp(sx, 0, src.width - 1);
            sy = Mathf.Clamp(sy, 0, src.height - 1);
            Color sten = src.GetPixel(sx, sy);
            if (sten.a < 0.5f) continue;
            total++;

            // Use the mask: only "strong" milk strokes count, so soft anti-aliased
            // edges don't artificially inflate the score.
            if (mascaraLeite[y * resolucao + x]) batidos++;
        }

        return total > 0 ? (batidos * 100f / total) : 0f;
    }
}
