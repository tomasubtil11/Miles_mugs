using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
//  NovoPedidoPopup
//  ───────────────
//  The "NEW ORDER!" card that pops up when a customer places an order, showing
//  the icon of what they want. Pauses the game until the player clicks OK.
//
//  NPCCliente.Interagir() calls Mostrar(icon) once the order is placed.
//
//  Built/wired by:  MilesMugs ▸ Build New Order Popup
// ─────────────────────────────────────────────────────────────────────────────

public class NovoPedidoPopup : MonoBehaviour
{
    public static NovoPedidoPopup Instancia { get; private set; }

    [Header("Pieces")]
    public GameObject painel;     // the card root (toggled)
    public Image      icone;      // the drink/food icon in the centre square
    public Button     botaoOk;

    [Header("Behaviour")]
    public bool  pausar    = true;
    public float tempoPop  = 0.25f;   // pop-in animation length (unscaled)

    private RectTransform rt;

    void Awake()
    {
        Instancia = this;
        rt = painel != null ? painel.transform as RectTransform : null;
        if (painel != null) painel.SetActive(false);
        if (botaoOk != null) botaoOk.onClick.AddListener(Fechar);
    }

    public void Mostrar(Sprite icoBebida)
    {
        if (painel == null) return;
        if (icone != null)
        {
            icone.sprite  = icoBebida;
            icone.enabled = icoBebida != null;
            icone.preserveAspect = true;
        }
        painel.SetActive(true);
        painel.transform.SetAsLastSibling();
        if (pausar) Time.timeScale = 0f;
        StopAllCoroutines();
        StartCoroutine(PopIn());
    }

    IEnumerator PopIn()
    {
        if (rt == null) yield break;
        float t = 0f;
        while (t < tempoPop)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / tempoPop));
            rt.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, k);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    public void Fechar()
    {
        if (painel != null) painel.SetActive(false);
        if (pausar) Time.timeScale = 1f;
    }
}
