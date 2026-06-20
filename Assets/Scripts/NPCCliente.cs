using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  NPCCliente
//  ──────────
//  Generic customer. Sits at a table, picks a random allowed drink, shows an
//  exclamation mark to call the player over, and waits for the correct drink.
//  Wrong deliveries cost time, correct ones reward XP/cash and the customer
//  leaves happy.
// ─────────────────────────────────────────────────────────────────────────────

public class NPCCliente : NPCBase
{
    [Header("Order Bubble")]
    public GameObject     bolhaPedido;
    public SpriteRenderer iconeBebida;
    public Sprite[]       spritesBebidas;
    public Transform      barraTimerFill;

    [Tooltip("Icon size as a fraction of the bubble (the icon's largest side is fit to this × the bubble's smaller side). Keeps every order icon inside the bubble regardless of its source dimensions.")]
    [Range(0.2f, 1f)] public float fracaoIconeNaBolha = 0.68f;
    [Tooltip("How far up to nudge the centred icon so it sits in the rounded part, above the bubble's tail (fraction of bubble height).")]
    [Range(0f, 0.3f)] public float liftIconeNaBolha = 0.07f;

    [Header("Order Timing")]
    public float tempoEspera     = 60f;
    public float tempoPenalidade = 5f;

    [Header("Drinks")]
    [Tooltip("Allowed drinks. Leave empty to allow any.")]
    public TipoBebida[] bebidasPermitidas;

    [Header("Pancake Toppings (only used when the order is Pancakes)")]
    [Tooltip("How many toppings a pancake order asks for.")]
    public int numToppingsPanqueca = 3;
    [Tooltip("How many distinct topping types exist to choose from. The topping art is wired separately; orders pick indices in [0, this).")]
    public int tiposToppingDisponiveis = 6;

    // ── Runtime ─────────────────────────────────────────────────────────────
    private TipoBebida bebidaPedida;
    private int[]          toppingsPedidos = System.Array.Empty<int>();
    private float          timerEspera;
    private bool           jaEncomendou;
    private Vector3        escalaInicialFill;
    private SpriteRenderer balaoFundo;   // speech-bubble background, behind the icon

    // ═══════════════════════════════════════════════════════════════════════
    protected override void AoIniciar()
    {
        if (bolhaPedido != null)
        {
            var f = bolhaPedido.transform.Find("BalaoFundo");
            balaoFundo = f != null ? f.GetComponent<SpriteRenderer>() : null;
            bolhaPedido.SetActive(false);
        }

        bebidaPedida    = EscolherBebida();
        toppingsPedidos = Bebidas.TemToppings(bebidaPedida) ? GerarToppings()
                                                            : System.Array.Empty<int>();

        if (barraTimerFill != null)
            escalaInicialFill = barraTimerFill.localScale;

        Debug.Log($"[NPC] {gameObject.name} entrou. Vai pedir: {bebidaPedida}");
    }

    TipoBebida EscolherBebida()
    {
        if (bebidasPermitidas != null && bebidasPermitidas.Length > 0)
            return bebidasPermitidas[Random.Range(0, bebidasPermitidas.Length)];
        return (TipoBebida)Random.Range(0, Bebidas.Total);
    }

    // Pick `numToppingsPanqueca` distinct topping indices in [0, tiposToppingDisponiveis).
    int[] GerarToppings()
    {
        int tipos = Mathf.Max(1, tiposToppingDisponiveis);
        int quant = Mathf.Clamp(numToppingsPanqueca, 0, tipos);

        var todos = new System.Collections.Generic.List<int>();
        for (int i = 0; i < tipos; i++) todos.Add(i);
        // Fisher–Yates shuffle, take the first `quant`.
        for (int i = 0; i < quant; i++)
        {
            int j = Random.Range(i, todos.Count);
            (todos[i], todos[j]) = (todos[j], todos[i]);
        }
        return todos.GetRange(0, quant).ToArray();
    }

    // ═══════════════════════════════════════════════════════════════════════
    protected override void AtualizarLogica()
    {
        // Only tick the timer while still actively waiting / mid-order
        bool aContar = estado == EstadoBase.AEsperar ||
                       (estado == EstadoBase.AInteragindo && jaEncomendou);
        if (!aContar) return;

        timerEspera += Time.deltaTime;
        if (timerEspera >= tempoEspera) { Sair(); return; }

        // Visual countdown (only meaningful after the order has been placed)
        if (jaEncomendou && barraTimerFill != null)
        {
            float progresso = 1f - (timerEspera / tempoEspera);
            Vector3 escala  = escalaInicialFill;
            escala.x        = escalaInicialFill.x * Mathf.Clamp01(progresso);
            barraTimerFill.localScale = escala;
        }
    }

    protected override void AoSair()
    {
        if (bolhaPedido != null) bolhaPedido.SetActive(false);

        // Customer leaving without being served = reputation hit + a lost customer
        if (estado != EstadoBase.ASatisfeito)
        {
            if (Gestor_HUD.Instancia != null) Gestor_HUD.Instancia.RegistarClienteAbandonou();
            if (Gestor_Dia.Instancia != null) Gestor_Dia.Instancia.RegistarPerdido();
        }

        jaEncomendou = false;   // make sure the timer can never tick again
    }

    // ═══════════════════════════════════════════════════════════════════════
    public override void Interagir()
    {
        if (estado != EstadoBase.AEsperar) return;

        EsconderIcone();
        estado       = EstadoBase.AInteragindo;
        jaEncomendou = true;
        timerEspera  = 0f;

        // Show order bubble if available
        Sprite icoPedido = (spritesBebidas != null && (int)bebidaPedida < spritesBebidas.Length)
                         ? spritesBebidas[(int)bebidaPedida] : null;
        if (bolhaPedido != null)
        {
            bolhaPedido.SetActive(true);
            if (iconeBebida != null && icoPedido != null)
                iconeBebida.sprite = icoPedido;

            AjustarIconeNaBolha();   // fit + centre the icon inside the bubble
        }

        // "NEW ORDER!" card with the ordered item's icon.
        if (NovoPedidoPopup.Instancia != null)
            NovoPedidoPopup.Instancia.Mostrar(icoPedido);

        Debug.Log($"<color=cyan>[ORDEM]</color> {gameObject.name} pediu: <b>{bebidaPedida}</b>  " +
                  $"| Tens {tempoEspera}s para entregar.");
    }

    public override bool EstaAEsperarEntrega() => jaEncomendou && estado == EstadoBase.AInteragindo;

    public override bool TentarReceber(TipoBebida bebidaEntregue)
    {
        if (!EstaAEsperarEntrega()) return false;

        if (bebidaEntregue == bebidaPedida)
        {
            float tempoRestante = tempoEspera - timerEspera;
            Debug.Log($"[NPC] {gameObject.name} recebeu {bebidaEntregue} ✓  " +
                      $"(restavam {tempoRestante:F1}s)");

            estado       = EstadoBase.ASatisfeito;
            jaEncomendou = false;
            EsconderIcone();
            if (bolhaPedido != null) bolhaPedido.SetActive(false);
            if (Gestor_Dia.Instancia != null) Gestor_Dia.Instancia.RegistarServido();

            Invoke(nameof(LibertarSlotMax), tempoSairDoMax);
            Invoke(nameof(Sair),            tempoFicarSatisfeito);
            return true;
        }

        // Wrong drink — apply penalty
        timerEspera = Mathf.Min(timerEspera + tempoPenalidade, tempoEspera);
        float restante = tempoEspera - timerEspera;
        Debug.Log($"[NPC] {gameObject.name} recebeu {bebidaEntregue} ✗  " +
                  $"(queria {bebidaPedida})  | -{tempoPenalidade}s | Restam: {restante:F1}s");
        return false;
    }

    public TipoBebida GetBebidaPedida() => bebidaPedida;

    /// <summary>Requested topping indices (empty unless the order is Pancakes).</summary>
    public int[] GetToppingsPedidos() => toppingsPedidos;

    /// <summary>Seconds left before this customer gives up (0 if not waiting).</summary>
    public float GetTempoRestante() => EstaAEsperarEntrega()
                                     ? Mathf.Max(0f, tempoEspera - timerEspera) : 0f;

    /// <summary>Total patience window, for filling a progress bar.</summary>
    public float GetTempoTotal() => tempoEspera;

    // Scale the just-set order icon so its largest side fits a fraction of the
    // bubble, then centre it (lifted slightly into the rounded part). Because the
    // nine order sprites differ in size, this keeps every one inside the bubble
    // and consistently sized — independent of the bubble's authored scale.
    void AjustarIconeNaBolha()
    {
        if (iconeBebida == null || iconeBebida.sprite == null ||
            balaoFundo  == null || balaoFundo.sprite  == null) return;

        Vector3 tamBolha = balaoFundo.bounds.size;                 // world size of the bubble
        Transform pai    = iconeBebida.transform.parent;
        float paiX = pai != null ? Mathf.Abs(pai.lossyScale.x) : 1f;
        float paiY = pai != null ? Mathf.Abs(pai.lossyScale.y) : 1f;

        Vector2 spr = iconeBebida.sprite.bounds.size;              // sprite size at scale 1
        float larguraMundo = spr.x * paiX;                         // icon size at localScale 1
        float alturaMundo  = spr.y * paiY;
        if (larguraMundo <= 0f || alturaMundo <= 0f) return;

        // Fit the icon's larger side to a fraction of the bubble's smaller side.
        float alvo = Mathf.Min(tamBolha.x, tamBolha.y) * fracaoIconeNaBolha;
        float s    = alvo / Mathf.Max(larguraMundo, alturaMundo);
        var ls = iconeBebida.transform.localScale;
        iconeBebida.transform.localScale = new Vector3(s, s, ls.z);

        // Centre on the bubble, lifted up so it sits above the tail.
        Vector3 centro = balaoFundo.transform.position;
        centro.y += tamBolha.y * liftIconeNaBolha;
        centro.z  = iconeBebida.transform.position.z;
        iconeBebida.transform.position = centro;
    }
}
