using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  LojaDecoracoesBuilder  (Editor-only)
//  ────────────────────────────────────
//  • Creates 4 decoration shop items (lojacenas_9..12), cheap, in Decoracoes.
//  • Adds them to Gestor_Loja's catalog.
//  • Places 4 decoration objects in the café that appear once bought.
//  • Fixes the squished shop icons (Preserve Aspect on the slot icon).
//
//  Run from:  MilesMugs ▸ Build Shop Decorations
// ─────────────────────────────────────────────────────────────────────────────

public static class LojaDecoracoesBuilder
{
    const string SpritesPath = "Assets/Sprites/Loja/lojacenas.png";
    const string ItemsFolder = "Assets/Sprites/Loja/Decoracoes";
    const string SlotPrefab  = "Assets/LojaSlotsPrefab.prefab";

    struct Def { public string sprite, id, nome; public int preco; public Vector3 pos; }

    [MenuItem("MilesMugs/Build Shop Decorations")]
    public static void Build()
    {
        var defs = new Def[]
        {
            new Def{ sprite="lojacenas_9",  id="deco_banco",  nome="Banco",        preco=40, pos=new Vector3(-2.6f, -1.25f, 0) },
            new Def{ sprite="lojacenas_10", id="deco_planta", nome="Planta alta",  preco=50, pos=new Vector3( 2.6f,  0.85f, 0) },
            new Def{ sprite="lojacenas_11", id="deco_candeeiro", nome="Candeeiro", preco=30, pos=new Vector3( 2.7f, -1.25f, 0) },
            new Def{ sprite="lojacenas_12", id="deco_quadro",  nome="Quadro",      preco=35, pos=new Vector3(-2.85f, 0.85f, 0) },
        };

        var loja = Object.FindObjectOfType<Gestor_Loja>();
        var catalogo = loja != null ? new List<ItemLoja>(loja.todosItens) : new List<ItemLoja>();

        var parent = GameObject.Find("DecoracoesLoja");
        if (parent == null) parent = new GameObject("DecoracoesLoja");

        foreach (var d in defs)
        {
            Sprite spr = LoadSub(d.sprite);
            if (spr == null) { Debug.LogWarning("[Loja] Sprite não encontrado: " + d.sprite); continue; }

            // ── ItemLoja asset ───────────────────────────────────────────────
            string assetPath = $"{ItemsFolder}/{d.nome}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemLoja>(assetPath);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemLoja>();
                AssetDatabase.CreateAsset(item, assetPath);
            }
            item.id = d.id; item.nome = d.nome; item.preco = d.preco;
            item.categoria = CategoriaLoja.Decoracoes; item.icone = spr;
            item.descricao = "Decoração para o café.";
            EditorUtility.SetDirty(item);

            if (!catalogo.Contains(item)) catalogo.Add(item);

            // ── World object (hidden until bought) ───────────────────────────
            string goName = "Deco_" + d.nome;
            var existing = parent.transform.Find(goName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(goName);
            go.transform.SetParent(parent.transform, true);
            go.transform.position    = d.pos;
            go.transform.localScale  = Vector3.one * 0.025f;   // PPU 16 → ~0.6u
            // NOTE: don't use ?? with Unity GetComponent — it ignores fake-null. Use explicit == null.
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingLayerName = "Mobilia";
            sr.sortingOrder = 0;
            var dc = go.GetComponent<DecoracaoComprada>();
            if (dc == null) dc = go.AddComponent<DecoracaoComprada>();
            dc.item = item; dc.alvo = sr;
        }

        if (loja != null) loja.todosItens = catalogo.ToArray();

        FixarIconeLoja();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (loja != null) EditorUtility.SetDirty(loja);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("<color=green>[LojaDecoracoesBuilder]</color> 4 decorações criadas, adicionadas à loja e colocadas no café (aparecem quando compradas). Ícones da loja com Preserve Aspect.");
    }

    // Preserve Aspect on the shop slot icon → counters (and everything) stop squishing.
    static void FixarIconeLoja()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SlotPrefab) == null)
        { Debug.LogWarning("[Loja] LojaSlotsPrefab não encontrado em " + SlotPrefab); return; }

        var root = PrefabUtility.LoadPrefabContents(SlotPrefab);
        var slot = root.GetComponent<LojaSlot>();
        if (slot != null && slot.iconeItem != null)
        {
            slot.iconeItem.preserveAspect = true;
            PrefabUtility.SavePrefabAsset(root);
            Debug.Log("[Loja] LojaSlot icon → Preserve Aspect ON.");
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    static Sprite LoadSub(string name)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(SpritesPath))
            if (o is Sprite s && s.name == name) return s;
        return null;
    }
}
