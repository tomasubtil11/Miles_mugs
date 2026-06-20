using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  Gestor_Loja
//  ───────────
//  Pure state. Holds the master list of shop items + which ones the player
//  owns. Handles purchase validation (price, prerequisite chain). Persists
//  ownership in PlayerPrefs so progress carries across sessions.
//
//  UI components subscribe to OnLojaMudou to refresh themselves.
// ─────────────────────────────────────────────────────────────────────────────

public class Gestor_Loja : MonoBehaviour
{
    public static Gestor_Loja Instancia { get; private set; }

    [Header("Catalog")]
    [Tooltip("All purchasable items in the game. Drag every ItemLoja asset here.")]
    public ItemLoja[] todosItens;

    [Header("Save")]
    [Tooltip("If true, ownership is saved to PlayerPrefs.")]
    public bool persistirEntreSessoes = true;

    private readonly HashSet<string> comprados = new HashSet<string>();

    // Events any UI / world object can subscribe to
    public static event System.Action<ItemLoja> OnItemComprado;
    public static event System.Action           OnLojaMudou;

    // ═══════════════════════════════════════════════════════════════════════
    void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
        if (persistirEntreSessoes) CarregarSalvo();
    }

    // ── Money upgrades ────────────────────────────────────────────────────────
    // Bought upgrades that boost delivery earnings. Ids are assigned by the shop
    // builder; each stacks multiplicatively with the others.
    public const string UpgradeCafe     = "up_cafe";     // +50% on coffee orders
    public const string UpgradePanqueca = "up_panqueca"; // +50% on pancakes
    public const string UpgradeGeral    = "up_geral";    // +30% on everything

    /// <summary>True if the upgrade with this id has been bought.</summary>
    public bool TemUpgrade(string id) => !string.IsNullOrEmpty(id) && comprados.Contains(id);

    static bool EhCafe(TipoBebida b) =>
        b == TipoBebida.Espresso || b == TipoBebida.Cappuccino || b == TipoBebida.Mocha;

    /// <summary>Money multiplier for delivering this drink, from owned upgrades.</summary>
    public float MultiplicadorDinheiro(TipoBebida b)
    {
        float m = 1f;
        if (TemUpgrade(UpgradeGeral))                       m *= 1.30f;
        if (TemUpgrade(UpgradeCafe)     && EhCafe(b))        m *= 1.50f;
        if (TemUpgrade(UpgradePanqueca) && b == TipoBebida.Pancakes) m *= 1.50f;
        return m;
    }

    // ── Queries ─────────────────────────────────────────────────────────────
    public bool EstaComprado(ItemLoja item)
        => item != null && !string.IsNullOrEmpty(item.id) && comprados.Contains(item.id);

    public bool EstaBloqueado(ItemLoja item)
        => item != null && item.prerequisito != null && !EstaComprado(item.prerequisito);

    public bool PodeComprar(ItemLoja item)
    {
        if (item == null) return false;
        if (EstaComprado(item)) return false;
        if (EstaBloqueado(item)) return false;
        if (Gestor_HUD.Instancia == null) return false;
        return Gestor_HUD.Instancia.GetDinheiro() >= item.preco;
    }

    public IEnumerable<ItemLoja> ItensDaCategoria(CategoriaLoja cat)
    {
        if (todosItens == null) yield break;
        foreach (var i in todosItens)
            if (i != null && i.categoria == cat) yield return i;
    }

    // ── Actions ─────────────────────────────────────────────────────────────
    public bool ComprarItem(ItemLoja item)
    {
        if (!PodeComprar(item))
        {
            Debug.Log($"<color=orange>[Loja]</color> Não podes comprar {(item != null ? item.nome : "null")}.");
            return false;
        }

        Gestor_HUD.Instancia.AdicionarDinheiro(-item.preco);
        comprados.Add(item.id);
        if (persistirEntreSessoes) Salvar();

        Debug.Log($"<color=green>[Loja]</color> Comprado: <b>{item.nome}</b> (-{item.preco})");
        OnItemComprado?.Invoke(item);
        OnLojaMudou?.Invoke();
        return true;
    }

    /// <summary>Debug helper: wipe all save data.</summary>
    [ContextMenu("Limpar Compras")]
    public void LimparTudo()
    {
        comprados.Clear();
        if (persistirEntreSessoes && todosItens != null)
        {
            foreach (var i in todosItens)
                if (i != null && !string.IsNullOrEmpty(i.id))
                    PlayerPrefs.DeleteKey("loja_" + i.id);
            PlayerPrefs.Save();
        }
        OnLojaMudou?.Invoke();
        Debug.Log("<color=red>[Loja]</color> Todas as compras apagadas.");
    }

    // ── Persistence ─────────────────────────────────────────────────────────
    void CarregarSalvo()
    {
        if (todosItens == null) return;
        foreach (var i in todosItens)
            if (i != null && !string.IsNullOrEmpty(i.id) &&
                PlayerPrefs.GetInt("loja_" + i.id, 0) == 1)
                comprados.Add(i.id);
    }

    void Salvar()
    {
        if (todosItens == null) return;
        foreach (var i in todosItens)
            if (i != null && !string.IsNullOrEmpty(i.id))
                PlayerPrefs.SetInt("loja_" + i.id, comprados.Contains(i.id) ? 1 : 0);
        PlayerPrefs.Save();
    }
}
