using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  DecoracaoComprada
//  ─────────────────
//  A decoration that only appears in the café once its shop item is bought.
//  The GameObject stays active (so it keeps listening); only its SpriteRenderer
//  is toggled, so it shows/hides live as the player buys/resets.
// ─────────────────────────────────────────────────────────────────────────────

public class DecoracaoComprada : MonoBehaviour
{
    public ItemLoja      item;
    public SpriteRenderer alvo;

    void Awake() { if (alvo == null) alvo = GetComponent<SpriteRenderer>(); }

    void OnEnable()
    {
        Gestor_Loja.OnItemComprado += AoComprar;
        Gestor_Loja.OnLojaMudou    += AoMudar;
        Atualizar();
    }
    void OnDisable()
    {
        Gestor_Loja.OnItemComprado -= AoComprar;
        Gestor_Loja.OnLojaMudou    -= AoMudar;
    }

    void AoComprar(ItemLoja _) => Atualizar();
    void AoMudar()             => Atualizar();

    void Atualizar()
    {
        if (alvo == null || item == null) return;
        alvo.enabled = Gestor_Loja.Instancia != null && Gestor_Loja.Instancia.EstaComprado(item);
    }
}
