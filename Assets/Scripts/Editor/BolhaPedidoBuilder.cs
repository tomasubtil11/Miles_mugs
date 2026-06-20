using UnityEngine;
using UnityEditor;

// ─────────────────────────────────────────────────────────────────────────────
//  BolhaPedidoBuilder  (Editor-only)
//  ─────────────────────────────────
//  Wires the in-world order bubble on every customer prefab:
//    • Assigns the 9 order icons (icones.png) to NPCCliente.spritesBebidas,
//      in TipoBebida enum order, so the bubble shows the right drink.
//    • Clears bebidasPermitidas so EVERY item can be ordered.
//    • Adds the "balaopedido" speech-bubble background behind the drink icon
//      (creating it if missing) and sizes both to a readable world height.
//    • Fixes the drink icon's tint (it shipped at alpha 0, so it never showed).
//
//  Run from:  MilesMugs ▸ Wire Order Bubbles & Icons
// ─────────────────────────────────────────────────────────────────────────────

public static class BolhaPedidoBuilder
{
    const string IconesPath = "Assets/Sprites/UI/bolha pedidos/icones.png";
    const string BalaoPath  = "Assets/Sprites/UI/bolha pedidos/balaopedido.png";

    // icones.png sub-sprites mapped to the TipoBebida enum order.
    static readonly string[] NomesIcones =
    {
        "icones_4", "icones_0", "icones_5", "icones_8", "icones_1",
        "icones_2", "icones_3", "icones_6", "icones_7"
    };

    static readonly string[] PrefabsClientes =
    {
        "Assets/Prefabs/Cliente_A.prefab",
        "Assets/Prefabs/Cliente_B.prefab",
        "Assets/Prefabs/NPC.prefab",
        "Assets/Prefabs/Falante_template.prefab",   // talkers order too
    };

    const float AlturaBalaoMundo = 0.72f;  // target world height of the bubble
    const float AlturaIconeMundo = 0.46f;  // target world height of the drink icon
    const int   OrdemFundo       = 20;
    const int   OrdemIcone       = 21;

    [MenuItem("MilesMugs/Wire Order Bubbles & Icons")]
    public static void Build()
    {
        Sprite[] icones = CarregarIcones();
        Sprite   balao  = CarregarBalao();
        if (icones == null || balao == null)
        {
            EditorUtility.DisplayDialog("Order Bubbles", "Could not load icones.png / balaopedido.png sprites.", "OK");
            return;
        }

        int feitos = 0;
        foreach (string path in PrefabsClientes)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) continue;

            var npc = root.GetComponent<NPCCliente>();
            if (npc != null)
            {
                npc.spritesBebidas     = icones;
                npc.bebidasPermitidas  = new TipoBebida[0];   // allow every item

                ConfigurarBolha(npc, balao);
                feitos++;
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"<color=green>[BolhaPedidoBuilder]</color> Wired {feitos} customer prefab(s): " +
                  "9 order icons, all items orderable, speech-bubble background added.");
    }

    static void ConfigurarBolha(NPCCliente npc, Sprite balao)
    {
        // Some prefabs (e.g. duplicated ones) ship with these references blank,
        // which means the order bubble is never hidden/filled at runtime. Resolve
        // them by name so the wiring is self-healing.
        if (npc.bolhaPedido == null)
        {
            var t = EncontrarFilho(npc.transform, "BolhaPedido");
            if (t != null) npc.bolhaPedido = t.gameObject;
        }
        if (npc.iconeBebida == null)
        {
            var t = EncontrarFilho(npc.transform, "IconeBebida");
            if (t != null) npc.iconeBebida = t.GetComponent<SpriteRenderer>();
        }
        if (npc.bolhaPedido == null || npc.iconeBebida == null) return;

        Transform bolha = npc.bolhaPedido.transform;
        float escalaPai = Mathf.Max(0.0001f, bolha.lossyScale.y);

        // ── Background bubble (create or reuse "BalaoFundo") ──────────────────
        Transform fundoT = bolha.Find("BalaoFundo");
        bool novaBolha = fundoT == null;
        SpriteRenderer fundo;
        if (novaBolha)
        {
            var go = new GameObject("BalaoFundo");
            go.transform.SetParent(bolha, false);
            go.transform.SetAsFirstSibling();            // draw behind the icon
            fundo = go.AddComponent<SpriteRenderer>();
        }
        else fundo = fundoT.GetComponent<SpriteRenderer>();

        fundo.sprite       = balao;
        fundo.color        = Color.white;
        fundo.sortingOrder = OrdemFundo;
        // Only size/position a freshly-created bubble — never clobber a hand-tuned one.
        if (novaBolha)
        {
            EscalarParaAltura(fundo.transform, balao, AlturaBalaoMundo, escalaPai);
            fundo.transform.localPosition = Vector3.zero;
        }

        // ── Drink icon: just make it visible + on top. Its scale and position are
        //    handled at runtime (NPCCliente.AjustarIconeNaBolha) so every order
        //    icon ends up centred and inside the bubble regardless of its size.
        var icone = npc.iconeBebida;
        icone.color        = Color.white;               // shipped at alpha 0
        icone.sortingOrder = OrdemIcone;
    }

    // Depth-first search for a descendant by name.
    static Transform EncontrarFilho(Transform raiz, string nome)
    {
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            if (t.name == nome) return t;
        return null;
    }

    // Set localScale so the sprite renders at `alturaMundo` world units,
    // given the parent's lossy scale.
    static void EscalarParaAltura(Transform t, Sprite sprite, float alturaMundo, float escalaPai)
    {
        float alturaSprite = Mathf.Max(0.0001f, sprite.bounds.size.y); // units at scale 1
        float s = alturaMundo / (alturaSprite * escalaPai);
        t.localScale = new Vector3(s, s, 1f);
    }

    static Sprite[] CarregarIcones()
    {
        var todos = AssetDatabase.LoadAllAssetsAtPath(IconesPath);
        var res = new Sprite[NomesIcones.Length];
        for (int i = 0; i < NomesIcones.Length; i++)
            foreach (var o in todos)
                if (o is Sprite s && s.name == NomesIcones[i]) { res[i] = s; break; }
        foreach (var s in res) if (s == null) return null;
        return res;
    }

    static Sprite CarregarBalao()
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(BalaoPath))
            if (o is Sprite s) return s;
        return null;
    }
}
