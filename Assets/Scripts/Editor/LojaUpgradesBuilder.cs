using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  LojaUpgradesBuilder  (Editor-only)
//  ──────────────────────────────────
//  • Re-slices upgrades.png into 3 clean icons (coffee bag / pancake / coin).
//  • Creates 3 money-upgrade ItemLoja assets in the "Maquinas" (upgrades) tab:
//        up_cafe     → +50% cash on coffee orders
//        up_panqueca → +50% cash on pancakes
//        up_geral    → +30% cash on everything
//  • Adds them to Gestor_Loja's catalog.
//  • Builds the hover description popup (TooltipLoja) on the shop canvas.
//
//  Run from:  MilesMugs ▸ Build Shop Upgrades
// ─────────────────────────────────────────────────────────────────────────────

public static class LojaUpgradesBuilder
{
    const string UpgradesPng  = "Assets/Sprites/upgrades.png";
    const string ItemsFolder  = "Assets/Sprites/Loja/Upgrades";

    // name, unity-rect (bottom-left origin, 3200×1800 sheet) — even cells over the icon band.
    static readonly (string nome, Rect rect)[] Cells =
    {
        ("up_cafe",     new Rect(270f,  1300f, 420f, 340f)),
        ("up_panqueca", new Rect(690f,  1300f, 420f, 340f)),
        ("up_geral",    new Rect(1114f, 1300f, 420f, 340f)),
    };

    struct Def { public string id, nome, descricao; public int preco; public string sprite; }

    [MenuItem("MilesMugs/Build Shop Upgrades")]
    public static void Build()
    {
        ReslicearUpgrades();

        var defs = new[]
        {
            new Def{ id=Gestor_Loja.UpgradeCafe,     nome="Barista's Blend",  sprite="up_cafe",
                     descricao="+50% cash on every coffee order (Espresso, Cappuccino, Mocha).", preco=200 },
            new Def{ id=Gestor_Loja.UpgradePanqueca, nome="Golden Griddle",   sprite="up_panqueca",
                     descricao="+50% cash on every pancake order.", preco=200 },
            new Def{ id=Gestor_Loja.UpgradeGeral,    nome="Lucky Register",   sprite="up_geral",
                     descricao="+30% cash on everything you serve.", preco=350 },
        };

        if (!AssetDatabase.IsValidFolder(ItemsFolder))
            AssetDatabase.CreateFolder("Assets/Sprites/Loja", "Upgrades");

        var loja = Object.FindObjectOfType<Gestor_Loja>(true);
        var catalogo = loja != null ? new List<ItemLoja>(loja.todosItens) : new List<ItemLoja>();

        int icons = 0;
        foreach (var d in defs)
        {
            Sprite spr = LoadSub(d.sprite);
            if (spr != null) icons++;

            string assetPath = $"{ItemsFolder}/{d.nome}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemLoja>(assetPath);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemLoja>();
                AssetDatabase.CreateAsset(item, assetPath);
            }
            item.id = d.id; item.nome = d.nome; item.preco = d.preco;
            item.categoria = CategoriaLoja.Maquinas; item.icone = spr;
            item.descricao = d.descricao;
            EditorUtility.SetDirty(item);

            if (!catalogo.Contains(item)) catalogo.Add(item);
        }

        if (loja != null) { loja.todosItens = catalogo.ToArray(); EditorUtility.SetDirty(loja); }

        ConstruirTooltip();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"<color=green>[LojaUpgradesBuilder]</color> 3 money upgrades added to the 'Maquinas' tab " +
                  $"(icons found: {icons}/3) + hover tooltip built.");
    }

    // ── Re-slice upgrades.png into 3 named sprites (Unity-6 data provider) ──────
    static void ReslicearUpgrades()
    {
        var importer = AssetImporter.GetAtPath(UpgradesPng) as TextureImporter;
        if (importer == null) { Debug.LogWarning("[Upgrades] upgrades.png importer not found."); return; }
        importer.textureType      = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.SaveAndReimport();

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var dp = factories.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();

        var rects = new List<SpriteRect>();
        foreach (var c in Cells)
            rects.Add(new SpriteRect { name = c.nome, rect = c.rect, alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) });
        dp.SetSpriteRects(rects.ToArray());
        dp.Apply();
        (dp.targetObject as AssetImporter).SaveAndReimport();
    }

    static Sprite LoadSub(string name)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(UpgradesPng))
            if (o is Sprite s && s.name == name) return s;
        return null;
    }

    // ── Hover description popup on the shop canvas ─────────────────────────────
    static void ConstruirTooltip()
    {
        var loja = Object.FindObjectOfType<PainelLoja>(true);
        Canvas canvas = loja != null ? loja.GetComponentInParent<Canvas>()
                                     : Object.FindObjectOfType<Canvas>();
        if (canvas == null) { Debug.LogWarning("[Upgrades] No canvas for tooltip."); return; }

        var old = GameObject.Find("TooltipLoja");
        if (old != null) Object.DestroyImmediate(old);

        var go = new GameObject("TooltipLoja", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        var tip = go.AddComponent<TooltipLoja>();

        // card
        var painel = NovoRect("PainelTooltip", go.transform);
        painel.anchorMin = painel.anchorMax = new Vector2(0.5f, 0.5f);
        painel.pivot = new Vector2(0f, 0.5f);            // grows to the right of the slot
        painel.sizeDelta = new Vector2(380f, 190f);
        var bg = painel.gameObject.AddComponent<Image>();
        bg.color = new Color(0.16f, 0.12f, 0.08f, 0.97f);
        bg.raycastTarget = false;

        var font = AchaFonte();

        var nome = NovoTexto("Nome", painel, 28, font);
        nome.fontStyle = FontStyles.Bold;
        nome.alignment = TextAlignmentOptions.TopLeft;
        nome.color = new Color(1f, 0.86f, 0.45f);
        Stretch(nome.rectTransform, new Vector2(16, -12), new Vector2(-16, -12), new Vector2(0,1), new Vector2(1,1));
        nome.rectTransform.sizeDelta = new Vector2(-32, 44);

        var desc = NovoTexto("Descricao", painel, 22, font);
        desc.alignment = TextAlignmentOptions.TopLeft;
        desc.color = new Color(0.95f, 0.92f, 0.86f);
        desc.enableWordWrapping = true;
        var drt = desc.rectTransform;
        drt.anchorMin = new Vector2(0,0); drt.anchorMax = new Vector2(1,1);
        drt.offsetMin = new Vector2(16, 14); drt.offsetMax = new Vector2(-16, -56);

        tip.painel = painel.gameObject;
        tip.textoNome = nome;
        tip.textoDescricao = desc;
        painel.gameObject.SetActive(false);
    }

    // ── tiny UI helpers ────────────────────────────────────────────────────────
    static RectTransform NovoRect(string n, Transform p)
    {
        var go = new GameObject(n, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>(); rt.SetParent(p, false); return rt;
    }
    static TextMeshProUGUI NovoTexto(string n, Transform p, int size, TMP_FontAsset font)
    {
        var rt = NovoRect(n, p);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size; t.color = Color.white; t.raycastTarget = false;
        return t;
    }
    static void Stretch(RectTransform rt, Vector2 offMin, Vector2 offMax, Vector2 aMin, Vector2 aMax)
    {
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = offMin; rt.offsetMax = offMax;
    }
    static TMP_FontAsset AchaFonte()
    {
        var gs = AssetDatabase.FindAssets("t:TMP_FontAsset");
        return gs.Length > 0 ? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(gs[0])) : null;
    }
}
