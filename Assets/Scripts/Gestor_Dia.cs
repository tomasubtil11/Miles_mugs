using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  Gestor_Dia
//  ──────────
//  The day clock. Runs from 8:00 to 20:00 over `duracaoDiaSegundos` real seconds.
//
//    • Broadcasts the current time so the HUD clock can show how much of the day
//      is left.
//    • A little before closing (horaFim − margemFecho) the café stops letting new
//      customers in — Gestor_NPC checks LojaAberta().
//    • Once it's past closing AND every remaining customer has been dealt with,
//      the day ends and OnFimDoDia fires with the day's stats (money made,
//      customers served, customers lost).
// ─────────────────────────────────────────────────────────────────────────────

public class Gestor_Dia : MonoBehaviour
{
    public static Gestor_Dia Instancia { get; private set; }

    [Header("Clock")]
    public float horaInicio = 8f;
    public float horaFim    = 20f;
    [Tooltip("Real seconds for a full 8:00 → 20:00 day.")]
    public float duracaoDiaSegundos = 300f;
    [Tooltip("Hours before closing when new customers stop arriving.")]
    public float margemFecho = 0.5f;

    [Header("References")]
    public Gestor_NPC gestorNpc;

    // ── Events ──────────────────────────────────────────────────────────────
    public static event System.Action<float, float> OnHoraMudou;   // (hora 8..20, fracçãoDoDia 0..1)
    public static event System.Action<int, int, int> OnFimDoDia;   // (dinheiroFeito, servidos, perdidos)

    // ── Runtime ───────────────────────────────────────────────────────────────
    private float horaAtual;
    private bool  diaAtivo;
    private bool  terminado;
    private int   dinheiroInicio;
    private int   servidos;
    private int   perdidos;

    public bool LojaAberta() => diaAtivo && horaAtual < (horaFim - margemFecho);
    public float HoraAtual() => horaAtual;

    // ═══════════════════════════════════════════════════════════════════════
    void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
    }

    void Start()
    {
        if (gestorNpc == null) gestorNpc = FindObjectOfType<Gestor_NPC>();
        IniciarDia();
    }

    public void IniciarDia()
    {
        horaAtual      = horaInicio;
        diaAtivo       = true;
        terminado      = false;
        servidos       = 0;
        perdidos       = 0;
        dinheiroInicio = Gestor_HUD.Instancia != null ? Gestor_HUD.Instancia.GetDinheiro() : 0;

        if (gestorNpc != null) gestorNpc.NovoDia();
        OnHoraMudou?.Invoke(horaAtual, 0f);
    }

    void Update()
    {
        if (!diaAtivo || terminado) return;

        float horasPorSegundo = (horaFim - horaInicio) / Mathf.Max(1f, duracaoDiaSegundos);
        horaAtual = Mathf.Min(horaFim, horaAtual + horasPorSegundo * Time.deltaTime);

        float fraccao = Mathf.InverseLerp(horaInicio, horaFim, horaAtual);
        OnHoraMudou?.Invoke(horaAtual, fraccao);

        // Day ends once it's closing time and nobody is left to serve.
        if (horaAtual >= horaFim - 0.0001f && !HaClientes()) Terminar();
    }

    bool HaClientes() => gestorNpc != null && gestorNpc.HaClientesAtivos();

    // ── Stat reporting (called by NPCs) ───────────────────────────────────────
    public void RegistarServido() { servidos++; }
    public void RegistarPerdido() { perdidos++; }

    // ── End of day ──────────────────────────────────────────────────────────
    void Terminar()
    {
        terminado = true;
        diaAtivo  = false;

        int dinheiroFim   = Gestor_HUD.Instancia != null ? Gestor_HUD.Instancia.GetDinheiro() : 0;
        int dinheiroFeito = Mathf.Max(0, dinheiroFim - dinheiroInicio);

        Debug.Log($"<color=cyan>[Dia]</color> Fim do dia — €{dinheiroFeito}, servidos {servidos}, perdidos {perdidos}.");
        OnFimDoDia?.Invoke(dinheiroFeito, servidos, perdidos);
    }
}
