using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  LugarInterativo
//  ───────────────
//  Drop on any world object the player can walk up to and press E to open a
//  specific panel (e.g. the shop building, a recipe book stand, etc.).
//
//  Tag the GameObject as "Lugar" so the player picks it up via proximity.
// ─────────────────────────────────────────────────────────────────────────────

public class LugarInterativo : MonoBehaviour
{
    public enum TipoAcao { AbrirLoja }

    [Header("Action")]
    public TipoAcao acao = TipoAcao.AbrirLoja;

    [Header("Target Panels")]
    [Tooltip("Required if Acao = AbrirLoja.")]
    public PainelLoja painelLoja;

    public void Interagir()
    {
        switch (acao)
        {
            case TipoAcao.AbrirLoja:
                if (painelLoja != null) painelLoja.Abrir();
                else Debug.LogWarning($"[LugarInterativo] {name}: painelLoja não atribuído.");
                break;
        }
    }
}
