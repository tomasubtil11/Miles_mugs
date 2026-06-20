using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  CamadaAtualizavel
//  ─────────────────
//  Drop this on any room object (a table, the counter, a machine, the floor)
//  whose sprite should change as the player progresses.
//
//  Each "tier" is just a sprite + the condition to show it:
//    • itemNecessario  — a shop purchase (null = no purchase required)
//    • nivelNecessario — a minimum café level (0 = no level required)
//
//  Tiers are evaluated top to bottom; the LAST tier whose conditions are met
//  wins. Order them cheapest/lowest first, best/highest last.
//
//  Size & position are NOT touched — author every tier sprite to the same
//  world size (via Pixels Per Unit) and a Center pivot, so swapping is seamless.
//  When nothing is unlocked it reverts to whatever sprite the renderer had in
//  the editor (the level-0 look).
// ─────────────────────────────────────────────────────────────────────────────

public class CamadaAtualizavel : MonoBehaviour
{
    [System.Serializable]
    public class Tier
    {
        [Tooltip("Sprite shown when this tier is the highest unlocked one.")]
        public Sprite sprite;

        [Tooltip("Optional: shop item that must be owned. Leave null for no purchase requirement.")]
        public ItemLoja itemNecessario;

        [Tooltip("Optional: minimum café level. 0 = no level requirement.")]
        public int nivelNecessario = 0;
    }

    [Header("Target")]
    [Tooltip("The SpriteRenderer to update. Defaults to this object's renderer.")]
    public SpriteRenderer alvo;

    [Header("Tiers (lowest first, highest last)")]
    public Tier[] tiers;

    // The sprite set in the editor — the level-0 look we revert to.
    private Sprite spriteBase;
    private bool   baseCapturado;

    void Awake()
    {
        if (alvo == null) alvo = GetComponent<SpriteRenderer>();
        CapturarBase();
    }

    void CapturarBase()
    {
        if (alvo == null || baseCapturado) return;
        spriteBase    = alvo.sprite;
        baseCapturado = true;
    }

    void OnEnable()
    {
        Gestor_Loja.OnItemComprado += AoComprar;
        Gestor_Loja.OnLojaMudou    += AoMudarLoja;
        Gestor_HUD.OnXPMudou       += AoMudarNivel;
        Atualizar();
    }

    void OnDisable()
    {
        Gestor_Loja.OnItemComprado -= AoComprar;
        Gestor_Loja.OnLojaMudou    -= AoMudarLoja;
        Gestor_HUD.OnXPMudou       -= AoMudarNivel;
    }

    void AoComprar(ItemLoja _)             => Atualizar();
    void AoMudarLoja()                     => Atualizar();
    void AoMudarNivel(int a, int b, int c) => Atualizar();

    public void Atualizar()
    {
        if (alvo == null) return;
        CapturarBase();

        Sprite escolhido = spriteBase;   // default to the level-0 look
        if (tiers != null)
            foreach (var t in tiers)
            {
                if (t == null || t.sprite == null) continue;
                if (TierDesbloqueado(t)) escolhido = t.sprite;
            }

        alvo.sprite = escolhido;
    }

    bool TierDesbloqueado(Tier t)
    {
        // Purchase requirement
        if (t.itemNecessario != null)
        {
            if (Gestor_Loja.Instancia == null) return false;
            if (!Gestor_Loja.Instancia.EstaComprado(t.itemNecessario)) return false;
        }

        // Level requirement
        if (t.nivelNecessario > 0)
        {
            if (Gestor_HUD.Instancia == null) return false;
            if (Gestor_HUD.Instancia.GetNivel() < t.nivelNecessario) return false;
        }

        return true;
    }
}
