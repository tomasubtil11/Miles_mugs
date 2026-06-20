using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  TicketPedido
//  ────────────
//  One order "ticket" in the HUD orders dropdown. Shows the drink icon + name,
//  which table it's for, and how much time is left. Food orders (pancakes) also
//  show a row of small topping icons. PainelPedidos clones a hidden template of
//  this and fills it each refresh.
// ─────────────────────────────────────────────────────────────────────────────

public class TicketPedido : MonoBehaviour
{
    public Image            iconeBebida;   // main order icon
    public TextMeshProUGUI  textoBebida;
    public TextMeshProUGUI  textoMesa;
    public TextMeshProUGUI  textoTempo;
    public Image            barraTempo;    // optional fill (Image type = Filled)

    [Header("Toppings (food orders only)")]
    public GameObject linhaToppings;       // row container — hidden when no toppings
    public Image[]    slotsTopping;        // fixed pool of topping icon slots

    public void Mostrar(string bebida, string mesa, float restante, float total,
                        Sprite icone = null, int[] toppings = null, Sprite[] conjuntoToppings = null)
    {
        if (textoBebida != null) textoBebida.text = bebida;
        if (textoMesa   != null) textoMesa.text   = mesa;
        if (textoTempo  != null) textoTempo.text  = Mathf.CeilToInt(restante) + "s";

        if (iconeBebida != null && icone != null) iconeBebida.sprite = icone;

        AtualizarToppings(toppings, conjuntoToppings);

        if (barraTempo != null)
        {
            barraTempo.fillAmount = total > 0f ? Mathf.Clamp01(restante / total) : 0f;
            // green → red as time runs out
            barraTempo.color = Color.Lerp(new Color(0.85f, 0.3f, 0.3f),
                                          new Color(0.3f, 0.8f, 0.4f),
                                          barraTempo.fillAmount);
        }
    }

    // Show one slot per requested topping. The sprite is pulled from the topping
    // set if it exists; until topping art is wired the slot shows an empty frame
    // (so the order's topping COUNT is still visible).
    void AtualizarToppings(int[] toppings, Sprite[] conjunto)
    {
        int n = toppings != null ? toppings.Length : 0;
        if (linhaToppings != null) linhaToppings.SetActive(n > 0);
        if (slotsTopping == null) return;

        for (int i = 0; i < slotsTopping.Length; i++)
        {
            var slot = slotsTopping[i];
            if (slot == null) continue;

            bool usar = i < n;
            slot.gameObject.SetActive(usar);
            if (!usar) continue;

            Sprite sp = null;
            int idx = toppings[i];
            if (conjunto != null && idx >= 0 && idx < conjunto.Length) sp = conjunto[idx];

            slot.sprite = sp;
            slot.preserveAspect = true;
            // With art: show the icon. Without art yet: a faint placeholder box so
            // the player can see how many toppings the order wants.
            slot.color = sp != null ? Color.white : new Color(0.35f, 0.24f, 0.12f, 0.30f);
        }
    }
}
