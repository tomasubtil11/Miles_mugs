using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  LojaSlot
//  ────────
//  One purchasable card in the shop grid. Structured around the 3 visual
//  pieces of the design:
//    1. Card background  → the cream-colored button frame
//    2. Item             → the icon of the decoration / floor / upgrade
//    3. Price tag        → the small wooden plaque with coin + amount
//
//  Three visual states:
//    • Comprado   → greyed out + "SOLD OUT" overlay, button disabled
//    • Disponível → normal, button enabled if player has the money
//    • Bloqueado  → solid black overlay, no info visible, button disabled
// ─────────────────────────────────────────────────────────────────────────────

public class LojaSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Card (background + click)")]
    [Tooltip("The cream-colored rectangle behind the card. Optional — purely visual.")]
    public Image  fundoBotao;
    [Tooltip("The Button covering the whole card (usually the same GameObject as Fundo Botao).")]
    public Button botaoComprar;

    [Header("Item")]
    [Tooltip("The big icon in the middle of the card — table, plant, floor, etc.")]
    public Image iconeItem;
    [Tooltip("Optional. Only set if you want item names on the card.")]
    public TextMeshProUGUI textoNome;

    [Header("Price Tag")]
    [Tooltip("Wooden plaque background sprite for the price tag. Optional — purely visual.")]
    public Image fundoEtiqueta;
    [Tooltip("Coin sprite inside the price tag. Optional.")]
    public Image iconeMoeda;
    [Tooltip("The price number itself.")]
    public TextMeshProUGUI textoPreco;

    [Header("State Overlays")]
    [Tooltip("Greyed-out tint + SOLD OUT stamp. Shown when item is owned.")]
    public GameObject overlayVendido;
    [Tooltip("Solid black square hiding everything. Shown when item is locked.")]
    public GameObject overlayBloqueado;

    private ItemLoja item;

    void Awake()
    {
        if (botaoComprar != null) botaoComprar.onClick.AddListener(TentarComprar);
    }

    public void Configurar(ItemLoja itemLoja)
    {
        item = itemLoja;
        if (item == null) return;

        if (iconeItem  != null) iconeItem.sprite = item.icone;
        if (textoNome  != null) textoNome.text   = item.nome;
        if (textoPreco != null) textoPreco.text  = item.preco.ToString();

        AtualizarEstado();
    }

    public void AtualizarEstado()
    {
        if (item == null) return;
        if (Gestor_Loja.Instancia == null) return;

        bool comprado    = Gestor_Loja.Instancia.EstaComprado(item);
        bool bloqueado   = Gestor_Loja.Instancia.EstaBloqueado(item);
        bool podeComprar = Gestor_Loja.Instancia.PodeComprar(item);

        if (overlayVendido   != null) overlayVendido.SetActive(comprado);
        if (overlayBloqueado != null) overlayBloqueado.SetActive(!comprado && bloqueado);
        if (botaoComprar     != null) botaoComprar.interactable = podeComprar;
    }

    void TentarComprar()
    {
        if (item == null) return;
        Gestor_Loja.Instancia?.ComprarItem(item);
    }

    // ── Hover description popup ────────────────────────────────────────────────
    public void OnPointerEnter(PointerEventData e)
    {
        if (item == null || TooltipLoja.Instancia == null) return;
        // Don't reveal anything for a locked item.
        if (Gestor_Loja.Instancia != null && Gestor_Loja.Instancia.EstaBloqueado(item)) return;
        TooltipLoja.Instancia.Mostrar(item.nome, item.descricao, transform as RectTransform);
    }

    public void OnPointerExit(PointerEventData e)
    {
        if (TooltipLoja.Instancia != null) TooltipLoja.Instancia.Esconder();
    }
}
