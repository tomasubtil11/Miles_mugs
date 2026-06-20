using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  PainelPedidos
//  ─────────────
//  A HUD dropdown listing every active order: drink, table, and time left.
//  Tickets are laid out in a GRID — they fill left-to-right up to `maxColunas`,
//  then wrap to a new row. The background panel resizes to fit (wider as columns
//  fill, taller as rows are added). Data comes live from the waiting NPCs.
// ─────────────────────────────────────────────────────────────────────────────

public class PainelPedidos : MonoBehaviour
{
    [Header("Toggle")]
    public Button     botaoToggle;
    public GameObject painel;          // the dropdown panel (also the background image)

    [Header("List")]
    public Transform        container;       // tickets are parented here
    public TicketPedido     ticketTemplate;  // hidden template to clone
    public GameObject       avisoVazio;      // "No orders" label
    public TextMeshProUGUI  textoContador;   // count on the button

    [Header("Drink icons (optional, indexed by TipoBebida)")]
    public Sprite[] iconesBebida;
    [Tooltip("Topping icons, indexed by topping id. Leave empty until topping art exists.")]
    public Sprite[] iconesTopping;

    [Header("Grid layout")]
    [Tooltip("Tickets stacked in a column before starting a new column to the right. " +
             "The panel keeps its base size up to this many orders, then widens by one " +
             "base-width per extra column (e.g. 3 → doubles to the right at the 4th order).")]
    public int   porColuna     = 3;
    [Tooltip("Deprecated — kept for older scenes. Use porColuna.")]
    public int   maxPorColuna  = 4;
    public float celulaLargura = 300f;
    public float celulaAltura  = 116f;
    public float espacamento   = 8f;
    public float margem        = 8f;
    [Tooltip("How far down (from the content top) the FIRST ticket spawns, so the list " +
             "clears the panel's title art. Tickets then stack downward from here.")]
    public float offsetTopoTickets = 91.87f;
    [Tooltip("Vertical space reserved at the top of the panel for the title.")]
    public float alturaTitulo  = 64f;
    [Tooltip("The panel's fixed footprint for 1..porColuna orders (e.g. 370×409). " +
             "Width is multiplied by the column count; height never changes.")]
    public Vector2 tamanhoBase = new Vector2(370, 409);
    [Tooltip("Deprecated — the panel now always uses tamanhoBase, even when empty.")]
    public Vector2 tamanhoVazio = new Vector2(240, 120);

    [Header("Refresh")]
    public float intervalo = 0.5f;

    private readonly List<TicketPedido> pool = new List<TicketPedido>();
    private RectTransform rtContainer, rtPainel;
    private bool  aberto;
    private float t;

    // ═══════════════════════════════════════════════════════════════════════
    void Awake()
    {
        if (botaoToggle    != null) botaoToggle.onClick.AddListener(Alternar);
        if (ticketTemplate != null) ticketTemplate.gameObject.SetActive(false);
        if (painel         != null) painel.SetActive(false);

        rtPainel    = painel    != null ? painel.transform as RectTransform : null;
        rtContainer = container as RectTransform;

        // Container is the ScrollRect content: top-anchored, positioned by us, and
        // it grows downward so the (fixed-size) panel can scroll instead of stretch.
        if (rtContainer != null)
        {
            var lg = rtContainer.GetComponent<LayoutGroup>();
            if (lg != null) lg.enabled = false;             // tickets are positioned manually
            rtContainer.anchorMin = rtContainer.anchorMax = new Vector2(0.5f, 1f);
            rtContainer.pivot     = new Vector2(0.5f, 1f);
        }

        aberto = false;
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        if (t < intervalo) return;
        t = 0f;

        var pedidos = Recolher();
        if (textoContador != null) textoContador.text = pedidos.Count.ToString();
        if (aberto) Preencher(pedidos);
    }

    public void Alternar()
    {
        aberto = !aberto;
        if (painel != null) painel.SetActive(aberto);
        if (aberto) Preencher(Recolher());
    }

    // ── Gather current orders ─────────────────────────────────────────────────
    List<NPCCliente> Recolher()
    {
        var lista = new List<NPCCliente>();
        foreach (var n in FindObjectsOfType<NPCCliente>())
            if (n != null && n.EstaAEsperarEntrega()) lista.Add(n);
        return lista;
    }

    // ── Build / update the scrollable list ────────────────────────────────────
    // Tickets stack in a single column inside the fixed-size panel; the content
    // grows taller as orders come in and the ScrollRect scrolls — the panel itself
    // never changes size.
    void Preencher(List<NPCCliente> pedidos)
    {
        if (ticketTemplate == null || rtContainer == null) return;

        int   count = pedidos.Count;
        float cellH = celulaAltura;
        float cellW = celulaLargura;

        while (pool.Count < count) pool.Add(Instantiate(ticketTemplate, rtContainer));

        for (int i = 0; i < pool.Count; i++)
        {
            bool usar = i < count;
            pool[i].gameObject.SetActive(usar);
            if (!usar) continue;

            var rt = pool[i].transform as RectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot     = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(cellW, cellH);
            rt.anchoredPosition = new Vector2(0f, -offsetTopoTickets - i * (cellH + espacamento));

            NPCCliente npc = pedidos[i];
            TipoBebida b   = npc.GetBebidaPedida();
            string mesa    = LimparNomeMesa(npc.mesaAtribuida != null ? npc.mesaAtribuida.name : "—");
            Sprite icone   = (iconesBebida != null && (int)b < iconesBebida.Length) ? iconesBebida[(int)b] : null;
            int[] toppings = npc.GetToppingsPedidos();
            pool[i].Mostrar(Bebidas.Nome(b), mesa, npc.GetTempoRestante(), npc.GetTempoTotal(),
                            icone, toppings, iconesTopping);
        }

        if (avisoVazio != null) avisoVazio.SetActive(count == 0);

        // Grow the content (not the panel) so the ScrollRect can scroll through them.
        // Includes the top offset so the scroll range accounts for the title gap.
        float totalH = offsetTopoTickets + count * cellH + Mathf.Max(0, count - 1) * espacamento + margem;
        rtContainer.sizeDelta = new Vector2(cellW, Mathf.Max(totalH, 0f));
    }

    // "PontoMesa4" → "Table 4"; otherwise show the raw name.
    static string LimparNomeMesa(string nome)
    {
        if (string.IsNullOrEmpty(nome)) return "—";
        string n = nome.Replace("PontoMesa", "").Replace("Mesa", "");
        return n != nome ? "Table " + n.Trim() : nome;
    }
}
