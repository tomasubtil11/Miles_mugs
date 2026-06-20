using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  SeletorVariacao
//  ───────────────
//  When you have SEPARATE GameObjects for each variation (different colliders,
//  shapes, child objects) rather than one sprite that swaps. This activates
//  exactly ONE variation — the highest unlocked one — and disables the rest.
//
//  Put this on a parent that holds all the variation GameObjects as children
//  (or assign them manually). Each option lists its GameObject + unlock rule.
// ─────────────────────────────────────────────────────────────────────────────

public class SeletorVariacao : MonoBehaviour
{
    [System.Serializable]
    public class Opcao
    {
        [Tooltip("The GameObject for this variation (a full counter, machine, etc.).")]
        public GameObject objeto;

        [Tooltip("Optional: shop item that must be owned. Leave null for the default.")]
        public ItemLoja itemNecessario;

        [Tooltip("Optional: minimum café level. 0 = no level requirement.")]
        public int nivelNecessario = 0;
    }

    [Header("Variations (lowest first, highest last)")]
    [Tooltip("Only the LAST unlocked option stays active; all others are disabled.")]
    public Opcao[] opcoes;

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
        if (opcoes == null) return;

        // Find the highest unlocked option
        int escolhido = -1;
        for (int i = 0; i < opcoes.Length; i++)
            if (opcoes[i] != null && OpcaoDesbloqueada(opcoes[i])) escolhido = i;

        // Activate only that one; disable everything else
        for (int i = 0; i < opcoes.Length; i++)
            if (opcoes[i] != null && opcoes[i].objeto != null)
                opcoes[i].objeto.SetActive(i == escolhido);
    }

    bool OpcaoDesbloqueada(Opcao o)
    {
        if (o.itemNecessario != null)
        {
            if (Gestor_Loja.Instancia == null) return false;
            if (!Gestor_Loja.Instancia.EstaComprado(o.itemNecessario)) return false;
        }
        if (o.nivelNecessario > 0)
        {
            if (Gestor_HUD.Instancia == null) return false;
            if (Gestor_HUD.Instancia.GetNivel() < o.nivelNecessario) return false;
        }
        return true;
    }
}
