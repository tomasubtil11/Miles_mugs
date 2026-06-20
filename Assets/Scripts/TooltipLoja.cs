using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  TooltipLoja
//  ───────────
//  A single floating description popup for the shop. A LojaSlot calls Mostrar()
//  on hover (passing the slot's rect) and Esconder() when the pointer leaves.
//  The popup positions itself next to the hovered slot and shows the item's name
//  + description (used for the money-upgrade explanations).
//
//  Built/wired by:  MilesMugs ▸ Build Shop Upgrades
// ─────────────────────────────────────────────────────────────────────────────

public class TooltipLoja : MonoBehaviour
{
    public static TooltipLoja Instancia { get; private set; }

    [Header("Pieces")]
    public GameObject      painel;     // the popup root (toggled)
    public TextMeshProUGUI textoNome;
    public TextMeshProUGUI textoDescricao;

    [Header("Placement")]
    [Tooltip("Offset (in canvas units) from the hovered slot's right edge.")]
    public Vector2 deslocamento = new Vector2(16f, 0f);

    private RectTransform rt;

    void Awake()
    {
        Instancia = this;
        rt = painel != null ? painel.transform as RectTransform : transform as RectTransform;
        if (painel != null) painel.SetActive(false);
    }

    public void Mostrar(string nome, string descricao, RectTransform alvo)
    {
        if (painel == null) return;
        if (textoNome      != null) textoNome.text      = nome;
        if (textoDescricao != null) textoDescricao.text = descricao;
        painel.SetActive(true);
        painel.transform.SetAsLastSibling();   // draw above the slots

        if (rt != null && alvo != null)
        {
            // Sit just to the right of the hovered slot.
            Vector3[] cantos = new Vector3[4];
            alvo.GetWorldCorners(cantos);              // 0=BL,1=TL,2=TR,3=BR
            Vector3 meioDireita = (cantos[2] + cantos[3]) * 0.5f;
            rt.position = meioDireita;
            rt.anchoredPosition += deslocamento;
        }
    }

    public void Esconder()
    {
        if (painel != null) painel.SetActive(false);
    }
}
