using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  Gestor_HUD
//  ──────────
//  Pure state + event broadcaster. Holds three independent stats:
//
//    • dinheiro   — coins, just goes up & down
//    • XP/nivel   — gameplay progression, gated by xp per level
//    • reputação  — café standing, drives the star rating
//
//  Stars are NOT tied to level. They depend on the reputation int, which
//  grows from happy customers and shrinks from mistakes / abandonments.
//
//  Stars influence (gameplay-side, queried by other systems):
//    • Tip odds and tip size on every successful delivery
//    • Spawn chance of "special" (rare / lucrative) customers
//
//  Each HUD widget (HUD_Dinheiro, HUD_XP, HUD_Estrelas) subscribes to the
//  event it cares about and updates itself.
// ─────────────────────────────────────────────────────────────────────────────

public class Gestor_HUD : MonoBehaviour
{
    public static Gestor_HUD Instancia { get; private set; }

    [Header("Café Identity")]
    public string nomeCafe = "Miles Mugs";

    [Header("Money / XP")]
    public int dinheiroPerEntrega = 5;
    public int xpPerEntrega       = 10;
    [Tooltip("Base XP per level. XP needed for level n→n+1 = xpPorNivel × n, so each level is harder.")]
    public int xpPorNivel         = 100;
    [Tooltip("Highest reachable level.")]
    public int nivelMaximo        = 10;
    [Tooltip("Tables available at level 1. One more table unlocks per level.")]
    public int mesasNivel1        = 3;
    [Tooltip("Reward buff per level. Delivery coins are multiplied by 1 + (nivel-1)×this. 0.1 = +10% per level (so +0% at lv1, +90% at lv10).")]
    [Range(0f, 2f)] public float bonusRecompensaPorNivel = 0.10f;

    [Header("Reputation → Stars")]
    [Tooltip("Reputation gained for a correct delivery.")]
    public int reputacaoPorEntrega = 1;
    [Tooltip("Reputation lost when delivering the wrong drink.")]
    public int reputacaoPorErro = -1;
    [Tooltip("Reputation lost when a customer leaves without being served.")]
    public int reputacaoPorAbandono = -2;

    // Reputation thresholds for each star (index 0 = 1st star, always unlocked at 0 rep)
    public static readonly int[] LimiaresEstrela = { 0, 20, 50, 100, 200 };

    [Header("Tips (driven by stars)")]
    [Tooltip("Per-star tip chance per delivery. 0.15 = 0% at 1★, 60% at 5★.")]
    [Range(0f, 1f)] public float chanceGorjetaPorEstrela = 0.15f;
    [Tooltip("Tip coin amount per star above 1. 1 = ±0 at 1★, up to ±4 at 5★ (random).")]
    public int valorGorjetaPorEstrela = 1;

    [Header("Special Customers (driven by stars)")]
    [Tooltip("Per-star bonus to special customer spawn chance. 0.1 = 0% at 1★, 40% at 5★.")]
    [Range(0f, 1f)] public float chanceClienteEspecialPorEstrela = 0.10f;

    // ── State ───────────────────────────────────────────────────────────────
    private int dinheiro;
    private int nivel = 1;
    private int xpAtual;
    private int reputacao;

    // ── Events (HUD widgets subscribe to these) ─────────────────────────────
    public static event System.Action<int>           OnDinheiroMudou;     // (novoTotal)
    public static event System.Action<int, int, int> OnXPMudou;           // (xpAtual, xpPorNivel, nivel)
    public static event System.Action<int, int>      OnEstrelasMudou;     // (numEstrelas, max)
    public static event System.Action<int>           OnReputacaoMudou;    // (novaReputacao)
    public static event System.Action<int>           OnGorjetaRecebida;   // (valorGorjeta)
    public static event System.Action<int>           OnNivelSubiu;        // (novoNivel) — fire the level-up screen
    public static event System.Action                OnNivelMaximo;       // reached the max level — congrats screen

    // ═══════════════════════════════════════════════════════════════════════
    void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
    }

    void Start() => EmitirTudo();

    // ═══════════════════════════════════════════════════════════════════════
    //  PUBLIC API — called by Player / NPCs / Gestor_NPC
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>NPC accepted the correct drink. Awards money + XP + reputation,
    /// rolls for a tip (chance & amount scale with stars). Returns the total coins
    /// earned (base × level buff + any tip) so callers can show a payout popup.</summary>
    public int RegistarEntregaCorreta(int bonus = 0) => RegistarEntregaCorreta(null, bonus);

    /// <summary>Same, but applies shop money-upgrade multipliers for the delivered drink.</summary>
    public int RegistarEntregaCorreta(TipoBebida? bebida, int bonus = 0)
    {
        float mUpgrades = (bebida.HasValue && Gestor_Loja.Instancia != null)
                        ? Gestor_Loja.Instancia.MultiplicadorDinheiro(bebida.Value) : 1f;
        int ganho = Mathf.RoundToInt((dinheiroPerEntrega + bonus) * MultiplicadorRecompensa() * mUpgrades);

        // Tip roll — chance & magnitude both scale with star rating
        float chance = ChanceGorjeta();
        if (chance > 0f && Random.value < chance)
        {
            int max = ValorGorjetaMax();
            int gorjeta = Random.Range(1, max + 1);
            ganho += gorjeta;
            OnGorjetaRecebida?.Invoke(gorjeta);
            Debug.Log($"<color=yellow>[Gorjeta]</color> +{gorjeta} (chance era {chance:P0})");
        }

        AdicionarDinheiro(ganho);
        AdicionarXP(xpPerEntrega);
        AdicionarReputacao(reputacaoPorEntrega);
        return ganho;
    }

    /// <summary>Wrong drink delivered. Optional money fine + reputation hit.</summary>
    public void RegistarEntregaErrada(int multa = 0)
    {
        if (multa > 0) AdicionarDinheiro(-multa);
        AdicionarReputacao(reputacaoPorErro);
    }

    /// <summary>Customer left angry (timer ran out). Pure reputation hit.</summary>
    public void RegistarClienteAbandonou()
    {
        AdicionarReputacao(reputacaoPorAbandono);
    }

    public void AdicionarDinheiro(int delta)
    {
        dinheiro = Mathf.Max(0, dinheiro + delta);
        OnDinheiroMudou?.Invoke(dinheiro);
    }

    public void AdicionarXP(int xp)
    {
        if (nivel >= nivelMaximo) { EmitirXPCheio(); return; }

        xpAtual += xp;
        while (nivel < nivelMaximo && xpAtual >= XPNecessario(nivel))
        {
            xpAtual -= XPNecessario(nivel);
            nivel++;
            OnNivelSubiu?.Invoke(nivel);
            if (nivel >= nivelMaximo)
            {
                xpAtual = 0;
                OnNivelMaximo?.Invoke();
                EmitirXPCheio();
                return;
            }
        }
        OnXPMudou?.Invoke(xpAtual, XPNecessario(nivel), nivel);
    }

    // At max level there's no next requirement — show the bar full.
    void EmitirXPCheio() => OnXPMudou?.Invoke(XPNecessario(nivel), XPNecessario(nivel), nivel);

    public void AdicionarReputacao(int delta)
    {
        int estrelasAntes = CalcularEstrelas();
        reputacao = Mathf.Max(0, reputacao + delta);
        OnReputacaoMudou?.Invoke(reputacao);

        int estrelasDepois = CalcularEstrelas();
        if (estrelasDepois != estrelasAntes) EmitirEstrelas();
    }

    // ── Resets (dev / new game) ─────────────────────────────────────────────
    public void ResetDinheiro()
    {
        dinheiro = 0;
        OnDinheiroMudou?.Invoke(dinheiro);
    }

    public void ResetXPNivel()
    {
        xpAtual = 0;
        nivel   = 1;
        OnXPMudou?.Invoke(xpAtual, XPNecessario(nivel), nivel);
    }

    public void ResetReputacao()
    {
        reputacao = 0;
        OnReputacaoMudou?.Invoke(reputacao);
        EmitirEstrelas();
    }

    public void ResetTudo()
    {
        ResetDinheiro();
        ResetXPNivel();
        ResetReputacao();
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  QUERIES — called by other systems
    // ═══════════════════════════════════════════════════════════════════════
    public int GetDinheiro()  => dinheiro;
    public int GetNivel()     => nivel;
    public int GetXP()        => xpAtual;
    public int GetReputacao() => reputacao;
    public string GetNomeCafe() => nomeCafe;

    /// <summary>XP required to go from level n to n+1 (grows with level).</summary>
    public int XPNecessario(int n) => xpPorNivel * Mathf.Max(1, n);

    /// <summary>How many tables are unlocked at the current level (3 at lv1, +1 per level).</summary>
    public int GetMesasDesbloqueadas() => mesasNivel1 + (nivel - 1);

    /// <summary>Tables gained on each level-up (always one).</summary>
    public int GetMesasPorNivel() => 1;

    /// <summary>Reward multiplier from level: 1.0 at lv1, +bonusRecompensaPorNivel per level after.</summary>
    public float MultiplicadorRecompensa() => 1f + (nivel - 1) * bonusRecompensaPorNivel;

    /// <summary>Reward buff as a whole percentage (0 at lv1, e.g. 20 = +20%). Scales every level.</summary>
    public int BonusRecompensaPercent() => Mathf.RoundToInt((nivel - 1) * bonusRecompensaPorNivel * 100f);

    public bool NoNivelMaximo() => nivel >= nivelMaximo;

    /// <summary>Current star count (1..LimiaresEstrela.Length).</summary>
    public int CalcularEstrelas()
    {
        int n = 1;
        for (int i = LimiaresEstrela.Length - 1; i >= 0; i--)
            if (reputacao >= LimiaresEstrela[i]) { n = i + 1; break; }
        return n;
    }

    /// <summary>Chance (0..1) that a successful delivery yields a tip.</summary>
    public float ChanceGorjeta()
        => Mathf.Clamp01((CalcularEstrelas() - 1) * chanceGorjetaPorEstrela);

    /// <summary>Maximum coin value of a single tip (random 1..this).</summary>
    public int ValorGorjetaMax()
        => Mathf.Max(1, (CalcularEstrelas() - 1) * valorGorjetaPorEstrela);

    /// <summary>Probability (0..1) that the next spawned NPC is a "special" customer.
    /// Use this from Gestor_NPC when rolling who to spawn.</summary>
    public float ChanceClienteEspecial()
        => Mathf.Clamp01((CalcularEstrelas() - 1) * chanceClienteEspecialPorEstrela);

    // ── Internal ────────────────────────────────────────────────────────────
    void EmitirEstrelas()
        => OnEstrelasMudou?.Invoke(CalcularEstrelas(), LimiaresEstrela.Length);

    void EmitirTudo()
    {
        OnDinheiroMudou?.Invoke(dinheiro);
        OnXPMudou?.Invoke(xpAtual, XPNecessario(nivel), nivel);
        OnReputacaoMudou?.Invoke(reputacao);
        EmitirEstrelas();
    }
}
