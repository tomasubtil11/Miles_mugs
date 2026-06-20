using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
//  PainelLoja
//  ──────────
//  The shop window. Has three category tabs on the left and a grid of items
//  on the right. Spawns one LojaSlot per item in the current category.
//
//  Listens to:
//    • Gestor_Loja.OnLojaMudou      → refresh slot states after a purchase
//    • Gestor_HUD.OnDinheiroMudou   → refresh "buyable" state on every coin change
// ─────────────────────────────────────────────────────────────────────────────

public class PainelLoja : MonoBehaviour
{
    public static PainelLoja Instancia { get; private set; }

    [Header("Tabs (left column)")]
    public Button botaoDecoracoes;
    public Button botaoPisos;
    public Button botaoMaquinas;

    [Header("Content area (right side)")]
    [Tooltip("Parent transform with a GridLayoutGroup. Slots are spawned here.")]
    public Transform containerSlots;
    public LojaSlot  prefabSlot;
    [Tooltip("Shown when the selected category has no items.")]
    public GameObject mensagemVazio;

    [Header("Close")]
    public Button     botaoFechar;
    public GameObject overlay;     // dimming background behind the panel

    [Header("Reference")]
    [Tooltip("So we can re-enable player movement when the shop closes.")]
    public Controla_jogador jogador;

    private CategoriaLoja      categoriaAtual = CategoriaLoja.Decoracoes;
    private readonly List<LojaSlot> slotsAtivos = new List<LojaSlot>();

    // ═══════════════════════════════════════════════════════════════════════
    void Awake()
    {
        Instancia = this;

        if (botaoDecoracoes != null) botaoDecoracoes.onClick.AddListener(() => MudarCategoria(CategoriaLoja.Decoracoes));
        if (botaoPisos      != null) botaoPisos.onClick.AddListener(()      => MudarCategoria(CategoriaLoja.PisosParedes));
        if (botaoMaquinas   != null) botaoMaquinas.onClick.AddListener(()   => MudarCategoria(CategoriaLoja.Maquinas));
        if (botaoFechar     != null) botaoFechar.onClick.AddListener(Fechar);
    }

    void OnEnable()
    {
        Gestor_Loja.OnLojaMudou   += AoMudarLoja;
        Gestor_HUD.OnDinheiroMudou += AoMudarDinheiro;
        Refresh();
    }

    void OnDisable()
    {
        Gestor_Loja.OnLojaMudou   -= AoMudarLoja;
        Gestor_HUD.OnDinheiroMudou -= AoMudarDinheiro;
    }

    // ── Public API ─────────────────────────────────────────────────────────
    public void Abrir()
    {
        gameObject.SetActive(true);
        if (overlay != null) overlay.SetActive(true);
        Refresh();
    }

    public void Fechar()
    {
        gameObject.SetActive(false);
        if (overlay != null) overlay.SetActive(false);
    }

    // ── Category switching ─────────────────────────────────────────────────
    void MudarCategoria(CategoriaLoja cat)
    {
        categoriaAtual = cat;
        Refresh();
    }

    // ── Slot lifecycle ─────────────────────────────────────────────────────
    void Refresh()
    {
        // Wipe old slots
        foreach (var s in slotsAtivos) if (s != null) Destroy(s.gameObject);
        slotsAtivos.Clear();

        if (Gestor_Loja.Instancia == null || prefabSlot == null || containerSlots == null) return;

        int count = 0;
        foreach (var item in Gestor_Loja.Instancia.ItensDaCategoria(categoriaAtual))
        {
            LojaSlot slot = Instantiate(prefabSlot, containerSlots);
            slot.Configurar(item);
            slotsAtivos.Add(slot);
            count++;
        }

        if (mensagemVazio != null) mensagemVazio.SetActive(count == 0);
    }

    void AtualizarTodosSlots()
    {
        foreach (var s in slotsAtivos) if (s != null) s.AtualizarEstado();
    }

    void AoMudarLoja()           => AtualizarTodosSlots();
    void AoMudarDinheiro(int _)  => AtualizarTodosSlots();
}
