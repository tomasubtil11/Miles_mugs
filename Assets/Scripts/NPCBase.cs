using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  NPCBase
//  ───────
//  Shared logic for every NPC in the café:
//    • walks from the entrance to a table (waypoints)
//    • sits down and waits for the player
//    • shows an indicator (icon) above its head when it wants attention
//    • leaves the café when its business is done
//
//  The actual "what does the NPC want from the player?" lives in subclasses:
//    • NPCCliente — wants to order a drink
//    • NPCFalante — wants to talk (visual-novel style)
// ─────────────────────────────────────────────────────────────────────────────

public abstract class NPCBase : MonoBehaviour
{
    // ── States shared by every NPC ──────────────────────────────────────────
    public enum EstadoBase
    {
        AEntrar,        // walking to the table
        ASentar,        // brief pause when arriving
        AEsperar,       // seated and waiting for player to interact
        AInteragindo,   // currently being handled by a subclass
        ASatisfeito,    // happy, will leave shortly
        ASair           // walking back to the exit
    }

    [Header("Movement")]
    [Tooltip("Walking speed in units per second.")]
    public float velocidade = 2f;

    [Header("Indicator")]
    [Tooltip("Icon shown above the NPC's head when it's waiting for the player.")]
    public GameObject iconeIndicador;

    [Header("Shadow")]
    [Tooltip("Show a simple shadow rectangle under the NPC.")]
    public bool    mostrarSombra = true;
    [Tooltip("Shadow size in world units (width, height) — same as the player's.")]
    public Vector2 tamanhoSombra = new Vector2(0.32f, 0.20f);
    [Tooltip("Fine nudge from the sprite's bottom-centre (world units).")]
    public Vector2 offsetSombra = Vector2.zero;
    [Tooltip("How far the shadow shifts OPPOSITE to where the NPC faces " +
             "(seated/looking down → shadow up, and vice-versa).")]
    public float   distanciaSombra = 0.12f;
    [Tooltip("Shadow colour (dark, slightly transparent reads best).")]
    public Color   corSombra = new Color(0f, 0f, 0f, 0.35f);

    [Header("Timing")]
    [Tooltip("Seconds the NPC stays at the table after being served before leaving.")]
    public float tempoFicarSatisfeito = 10f;

    [Tooltip("Seconds after being served before this NPC stops counting toward the max-NPC limit.")]
    public float tempoSairDoMax = 4f;

    // ── External setup (filled in by Gestor_NPC at spawn) ───────────────────
    [HideInInspector] public Transform   mesaAtribuida;
    [HideInInspector] public bool        mesaOcupada;
    [HideInInspector] public bool        contaParaMax = true;
    [HideInInspector] public Transform   pontoSaida;
    [HideInInspector] public Transform[] waypointsMesa;

    // ── Runtime state ───────────────────────────────────────────────────────
    protected EstadoBase     estado          = EstadoBase.AEntrar;
    protected Queue<Vector3> caminho         = new Queue<Vector3>();
    protected Vector3        destinoAtual;
    protected bool           aMovimentar;
    protected Animator       anim;
    protected string         animAtual       = "";
    protected Vector3        ultimaDirecao   = Vector3.down;

    // True while the player is close enough to interact — we hide the attention
    // icon then, so only the floating "E" prompt is shown over the NPC.
    private bool jogadorPerto;

    // ═══════════════════════════════════════════════════════════════════════
    protected virtual void Start()
    {
        anim = GetComponent<Animator>();
        if (iconeIndicador != null) iconeIndicador.SetActive(false);

        if (mostrarSombra) CriarSombra();

        AoIniciar();

        if (mesaAtribuida != null)
            MoverComCaminho(waypointsMesa, mesaAtribuida.position);
    }

    /// <summary>Subclass hook called at the end of Start() (before walking to table).</summary>
    protected virtual void AoIniciar() { }

    // ── Shadow ────────────────────────────────────────────────────────────────
    // A plain rectangle under the NPC, kept glued to the sprite's bottom-centre and
    // rendered above the floor but below furniture/characters (the "Chao" layer).
    static Sprite          _spriteSombra;
    private Transform      sombraT;
    private SpriteRenderer corpoSR;

    void CriarSombra()
    {
        var go = new GameObject("Sombra");
        go.transform.SetParent(transform, false);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteSombra();
        sr.color  = corSombra;
        sr.sortingLayerName = "Chao";   // above floor, below furniture & characters
        sr.sortingOrder     = 10;

        Vector3 ls = transform.lossyScale;
        go.transform.localScale = new Vector3(
            tamanhoSombra.x / Mathf.Max(0.0001f, ls.x),
            tamanhoSombra.y / Mathf.Max(0.0001f, ls.y), 1f);

        sombraT = go.transform;
        corpoSR = GetComponent<SpriteRenderer>();
    }

    // Shadow glued to the sprite's bottom-centre, shifted OPPOSITE to facing
    // (seated/idle = facing down → shadow up; walking → opposite the walk direction).
    // Same behaviour, size and look as the player's shadow.
    private bool    baseSombraOk;
    private Vector2 baseSombraOff;

    void LateUpdate()
    {
        if (sombraT == null) return;
        if (corpoSR == null) corpoSR = GetComponent<SpriteRenderer>();
        if (corpoSR == null) return;

        if (!baseSombraOk)
        {
            Vector3 bp = transform.position;
            Bounds  b0 = corpoSR.bounds;
            baseSombraOff = new Vector2(b0.center.x - bp.x, b0.min.y - bp.y);
            baseSombraOk = true;
        }

        Vector2 virado = aMovimentar ? (Vector2)ultimaDirecao : Vector2.down;
        Vector2 dir    = -virado;

        Vector3 p = transform.position;
        sombraT.position = new Vector3(
            p.x + baseSombraOff.x + offsetSombra.x + dir.x * distanciaSombra,
            p.y + baseSombraOff.y + offsetSombra.y + dir.y * distanciaSombra,
            sombraT.position.z);
    }

    // 1×1 white sprite at 1 px-per-unit → scaling gives an exact world-unit size.
    static Sprite SpriteSombra()
    {
        if (_spriteSombra == null)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _spriteSombra = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
        return _spriteSombra;
    }

    // ═══════════════════════════════════════════════════════════════════════
    protected virtual void Update()
    {
        AtualizarMovimento();
        AtualizarAnimacao();
        AtualizarLogica();
    }

    /// <summary>Subclass hook for per-frame logic (timers, etc.).</summary>
    protected virtual void AtualizarLogica() { }

    // ── Movement ────────────────────────────────────────────────────────────
    void AtualizarMovimento()
    {
        if (!aMovimentar) return;

        transform.position = Vector3.MoveTowards(
            transform.position, destinoAtual, velocidade * Time.deltaTime);

        if (Vector3.Distance(transform.position, destinoAtual) < 0.05f)
        {
            transform.position = destinoAtual;
            AvancarCaminho();
        }
    }

    public void MoverComCaminho(Transform[] waypoints, Vector3 destinoFinal)
    {
        caminho.Clear();
        if (waypoints != null)
            foreach (Transform wp in waypoints)
                if (wp != null) caminho.Enqueue(wp.position);
        caminho.Enqueue(destinoFinal);
        AvancarCaminho();
    }

    public void MoverComCaminhoInverso(Transform[] waypoints, Vector3 destinoFinal)
    {
        caminho.Clear();
        if (waypoints != null)
            for (int i = waypoints.Length - 1; i >= 0; i--)
                if (waypoints[i] != null) caminho.Enqueue(waypoints[i].position);
        caminho.Enqueue(destinoFinal);
        AvancarCaminho();
    }

    void AvancarCaminho()
    {
        while (caminho.Count > 0)
        {
            destinoAtual = caminho.Dequeue();
            if (Vector3.Distance(transform.position, destinoAtual) > 0.05f)
            {
                Vector3 dir = (destinoAtual - transform.position).normalized;
                if (dir.magnitude > 0.01f) ultimaDirecao = dir;
                aMovimentar = true;
                return;
            }
        }
        aMovimentar = false;
        ChegouAoDestino();
    }

    void ChegouAoDestino()
    {
        if (estado == EstadoBase.AEntrar)
        {
            estado = EstadoBase.ASentar;
            Sentar();
        }
        else if (estado == EstadoBase.ASair)
        {
            Destroy(gameObject);
        }
    }

    void Sentar()
    {
        Debug.Log($"[NPC] {gameObject.name} sentou-se em {mesaAtribuida?.name}.");
        Invoke(nameof(ComecarEspera), 0.5f);
    }

    void ComecarEspera()
    {
        estado = EstadoBase.AEsperar;
        AoComecarEspera();
        MostrarIcone();
    }

    /// <summary>Subclass hook called once seated and ready for the player.</summary>
    protected virtual void AoComecarEspera() { }

    // ── Animation ───────────────────────────────────────────────────────────
    void AtualizarAnimacao()
    {
        if (estado == EstadoBase.ASentar      ||
            estado == EstadoBase.AEsperar     ||
            estado == EstadoBase.AInteragindo ||
            estado == EstadoBase.ASatisfeito)
        {
            PlayAnim("Velho_sentado");
            return;
        }

        if (aMovimentar)
        {
            if (Mathf.Abs(ultimaDirecao.x) > Mathf.Abs(ultimaDirecao.y))
                PlayAnim(ultimaDirecao.x < 0f ? "Velho_lado_esq" : "Velho_lado");
            else if (ultimaDirecao.y > 0)
                PlayAnim("Velho_cima");
            else
                PlayAnim("Velho_baixo");
        }
        else
        {
            PlayAnim("Velho_idle");
        }
    }

    protected void PlayAnim(string nome)
    {
        // Skip if there's no controller — calling Play() then would spam
        // "Animator does not have an AnimatorController" for any NPC that wasn't
        // given one (e.g. a stray/un-built prefab instance).
        if (anim == null || anim.runtimeAnimatorController == null || animAtual == nome) return;
        anim.Play(nome);
        animAtual = nome;
    }

    // ── Indicator ───────────────────────────────────────────────────────────
    protected void MostrarIcone()
    {
        // Don't pop the icon back up while the player is standing right next to us.
        if (iconeIndicador != null) iconeIndicador.SetActive(!jogadorPerto);
    }

    /// <summary>
    /// Called by the player controller as it enters/leaves interaction range.
    /// While the player is near, the attention icon hides so only the "E" shows.
    /// </summary>
    public void DefinirJogadorPerto(bool perto)
    {
        jogadorPerto = perto;
        if (estado == EstadoBase.AEsperar && iconeIndicador != null)
            iconeIndicador.SetActive(!perto);
    }

    protected void EsconderIcone()
    {
        if (iconeIndicador != null) iconeIndicador.SetActive(false);
    }

    // ── Public API used by the player ───────────────────────────────────────

    /// <summary>True while the NPC is seated and waiting to be interacted with.</summary>
    public virtual bool EstaDisponivel() => estado == EstadoBase.AEsperar;

    /// <summary>True only for clientes that have already ordered and are waiting for a drink.</summary>
    public virtual bool EstaAEsperarEntrega() => false;

    /// <summary>Try to deliver a drink. Default: not a customer, ignore.</summary>
    public virtual bool TentarReceber(TipoBebida bebida) => false;

    /// <summary>Player pressed E nearby — let the subclass decide what happens.</summary>
    public abstract void Interagir();

    // ── Leaving ─────────────────────────────────────────────────────────────
    protected void Sair()
    {
        // Guard against double-leave (e.g. timer + Invoke firing in the same frame)
        if (estado == EstadoBase.ASair) return;

        EsconderIcone();
        AoSair();

        bool satisfeito = estado == EstadoBase.ASatisfeito;
        mesaOcupada = false;
        estado      = EstadoBase.ASair;

        if (!satisfeito)
            Debug.Log($"[NPC] {gameObject.name} foi embora sem ser servido!");

        if (pontoSaida != null)
            MoverComCaminhoInverso(waypointsMesa, pontoSaida.position);
        else
            Destroy(gameObject, 2f);
    }

    /// <summary>Subclass hook called the moment the NPC starts leaving.</summary>
    protected virtual void AoSair() { }

    /// <summary>Decouple from the max-NPC count without leaving the table.</summary>
    protected void LibertarSlotMax()
    {
        contaParaMax = false;
        Debug.Log($"[NPC] {gameObject.name} já não conta para o máximo " +
                  $"(mesa {mesaAtribuida?.name} ainda ocupada).");
    }
}
