using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  ItemLoja
//  ────────
//  One purchasable item. Create one asset per item via:
//    Right-click → Create → MilesMugs → Item da Loja
// ─────────────────────────────────────────────────────────────────────────────

public enum CategoriaLoja
{
    Decoracoes,    // tables, lamps, paintings, plants
    PisosParedes,  // floor tiles, wallpaper
    Maquinas       // coffee machine upgrades (empty for now)
}

[CreateAssetMenu(menuName = "MilesMugs/Item da Loja")]
public class ItemLoja : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Unique key used to remember if this item was bought. Don't change after release.")]
    public string id;
    public string nome;
    [TextArea] public string descricao;

    [Header("Visuals")]
    public Sprite icone;

    [Header("Economy")]
    public int preco = 100;

    [Header("Category")]
    public CategoriaLoja categoria = CategoriaLoja.Decoracoes;

    [Header("Unlock Chain")]
    [Tooltip("Optional. Item is locked (black square) until this prerequisite is owned.")]
    public ItemLoja prerequisito;

    [Header("Effect (optional, used when activated in-game)")]
    [Tooltip("Prefab spawned/applied when the player uses this item later. Leave null if not needed yet.")]
    public GameObject prefabAplicar;
}
