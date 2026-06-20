using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  RevestimentoLoja
//  ────────────────
//  Drives a single SpriteRenderer that represents the café's floor or walls.
//
//  Unlike DecoracaoComprada (hidden-until-bought), this shows a FREE starting
//  look at game start — the rotten floor/wall the café begins with — and swaps
//  to a purchased option when the player buys one in the shop.
//
//  The options are mutually exclusive: the last owned option in the list wins,
//  so list later = higher priority (the newest/nicest finish on top).
//
//  Put this on the Chao / Paredes object. The shop builder (LojaPisosBuilder)
//  wires `spriteInicial` + `opcoes` automatically.
// ─────────────────────────────────────────────────────────────────────────────

public class RevestimentoLoja : MonoBehaviour
{
    [System.Serializable]
    public class Opcao
    {
        public ItemLoja item;     // the shop item that unlocks this look
        public Sprite   sprite;   // what the floor/walls become once it's owned
    }

    [Tooltip("The SpriteRenderer to drive. Defaults to the one on this object.")]
    public SpriteRenderer alvo;

    [Tooltip("Shown when the player owns none of the options — the free starting look " +
             "(e.g. chaopodre / parede_podre).")]
    public Sprite spriteInicial;

    [Tooltip("Purchasable finishes. Later entries override earlier owned ones.")]
    public Opcao[] opcoes;

    void Awake()
    {
        if (alvo == null) alvo = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        Gestor_Loja.OnItemComprado += AoComprar;
        Gestor_Loja.OnLojaMudou    += Atualizar;
        Atualizar();
    }

    void OnDisable()
    {
        Gestor_Loja.OnItemComprado -= AoComprar;
        Gestor_Loja.OnLojaMudou    -= Atualizar;
    }

    void AoComprar(ItemLoja _) => Atualizar();

    void Atualizar()
    {
        if (alvo == null) return;

        Sprite escolhido = spriteInicial;
        var loja = Gestor_Loja.Instancia;
        if (loja != null && opcoes != null)
            foreach (var o in opcoes)
                if (o != null && o.item != null && o.sprite != null && loja.EstaComprado(o.item))
                    escolhido = o.sprite;   // last owned in list order wins

        alvo.sprite  = escolhido;
        alvo.enabled = escolhido != null;
    }
}
