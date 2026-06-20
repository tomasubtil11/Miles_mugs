using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  UIEcrasBuilder  (Editor-only)
//  ─────────────────────────────
//  Swaps the procedurally-drawn end-of-day and level-up popups for the painted
//  art in Assets/Sprites/UI (dia.png / levelup.png).
//
//    • End-of-day  → "dia" art (banner, icons, labels and CONTINUE are baked in).
//      We overlay three count-up numbers in the empty slots, coloured per row,
//      and an invisible button over the painted CONTINUE.
//    • Level-up    → "levelup" art (self-contained). Just an invisible button
//      over its painted button.
//
//  Re-wires the existing EcraFimDoDia / EcraNivel managers. The congrats
//  (PopupParabens) screen is left untouched.
//
//  Run from:  MilesMugs ▸ Rebuild Day & Level Screens (art)
// ─────────────────────────────────────────────────────────────────────────────

public static class UIEcrasBuilder
{
    const string DiaPng     = "Assets/Sprites/UI/dia.png";
    const string LevelupPng = "Assets/Sprites/UI/levelup.png";
    const string FontGuid   = "0f2707dddae811042b8429d7a7a2a64f"; // Minecraft SDF (pixel font)

    const float CardAltura  = 560f;   // both cards are sized to this height

    // Number colours, matching the painted labels (olive / dark / dark-red).
    static readonly Color CorDinheiro = new Color(0.62f, 0.60f, 0.20f);
    static readonly Color CorServidos = new Color(0.20f, 0.13f, 0.07f);
    static readonly Color CorPerdidos = new Color(0.52f, 0.14f, 0.10f);
    // Dark brown for the level-up reward numbers, against the light tan box.
    static readonly Color CorRotulo   = new Color(0.20f, 0.12f, 0.05f);

    [MenuItem("MilesMugs/Rebuild Day & Level Screens (art)")]
    public static void Build()
    {
        Canvas canvas = Achar("Canvas") ?? Object.FindObjectOfType<Canvas>(true);
        if (canvas == null) { EditorUtility.DisplayDialog("UI", "Nenhum Canvas na cena.", "OK"); return; }

        Sprite spDia = LoadSub(DiaPng, "dia_0");
        Sprite spLvl = LoadSub(LevelupPng, "levelup_1");
        if (spDia == null || spLvl == null)
        { EditorUtility.DisplayDialog("UI", "Sprites dia_0 / levelup_1 não encontrados.", "OK"); return; }

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));

        // Remove the old procedural popups so we can rebuild them cleanly.
        Apagar("PopupFimDoDia");
        Apagar("PopupNivel");

        // ── End-of-day ────────────────────────────────────────────────────────
        RectTransform fimCard;
        var fimRoot = CriarPopup("PopupFimDoDia", canvas.transform, 110, spDia, out fimCard);

        TextMeshProUGUI nDin = Numero(fimCard, "NumDinheiro", new Vector2(-90,   13), CorDinheiro, font);
        TextMeshProUGUI nSer = Numero(fimCard, "NumServidos", new Vector2(-90,  -69), CorServidos, font);
        TextMeshProUGUI nPer = Numero(fimCard, "NumPerdidos", new Vector2(-90, -156), CorPerdidos, font);
        Button btnFim = BotaoInvisivel(fimCard, "BotaoContinuar", new Vector2(0, -248), new Vector2(242, 50));

        var fim = Object.FindObjectOfType<EcraFimDoDia>(true);
        if (fim != null)
        {
            fim.painel = fimRoot.gameObject;
            fim.textoDinheiro = nDin; fim.textoServidos = nSer; fim.textoPerdidos = nPer;
            fim.botaoContinuar = btnFim;
            EditorUtility.SetDirty(fim);
        }

        // ── Level-up ──────────────────────────────────────────────────────────
        RectTransform lvlCard;
        var lvlRoot = CriarPopup("PopupNivel", canvas.transform, 115, spLvl, out lvlCard);
        Button btnLvl = BotaoInvisivel(lvlCard, "BotaoNivel", new Vector2(0, -181), new Vector2(230, 62));

        // Overlay numbers onto the painted reward icons:
        //   • "+1"   on the table  (one table unlocked per level)
        //   • "+x%"  on the coin   (reward buff, scales every level)
        TextMeshProUGUI nMesas = Rotulo(lvlCard, "NumMesas", new Vector2(-200, -30), 34, CorRotulo, font, "+1");
        TextMeshProUGUI nBuff  = Rotulo(lvlCard, "NumBuff",  new Vector2( 132, -92), 34, CorRotulo, font, "+20%");

        var ecraNivel = Object.FindObjectOfType<EcraNivel>(true);
        if (ecraNivel != null)
        {
            ecraNivel.painelNivel = lvlRoot.gameObject;
            ecraNivel.textoNivel  = null;          // art is self-contained, no level number overlay
            ecraNivel.textoMesas  = nMesas;
            ecraNivel.textoBuff   = nBuff;
            ecraNivel.botaoNivel  = btnLvl;
            EditorUtility.SetDirty(ecraNivel);
        }

        fimRoot.gameObject.SetActive(false);
        lvlRoot.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("<color=green>[UIEcrasBuilder]</color> Ecrãs de fim-de-dia e nível trocados pela arte em Sprites/UI. " +
                  "Números contam de 0 até ao valor.");
    }

    // ── Popup scaffold: dim fullscreen root + art card (animated) ──────────────
    static RectTransform CriarPopup(string nome, Transform parent, int sortOrder, Sprite arte, out RectTransform card)
    {
        var root = NewRect(nome, parent);
        Stretch(root);
        var dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0, 0, 0, 0.55f);
        var cv = root.gameObject.AddComponent<Canvas>();
        cv.overrideSorting = true; cv.sortingOrder = sortOrder;
        root.gameObject.AddComponent<GraphicRaycaster>();

        float w = CardAltura * (arte.rect.width / arte.rect.height);
        card = NewRect("Card", root);
        Anchor(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
               Vector2.zero, new Vector2(w, CardAltura));
        var img = card.gameObject.AddComponent<Image>();
        img.sprite = arte; img.preserveAspect = true; img.color = Color.white;
        card.gameObject.AddComponent<CanvasGroup>();
        card.gameObject.AddComponent<AnimacaoPopup>();
        return root;
    }

    static TextMeshProUGUI Numero(RectTransform card, string nome, Vector2 pos, Color cor, TMP_FontAsset font)
    {
        var rt = NewRect(nome, card);
        Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(170, 60));
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = "000"; t.fontSize = 36; t.alignment = TextAlignmentOptions.Center;
        t.color = cor; t.enableWordWrapping = false;
        if (font != null) t.font = font;
        return t;
    }

    // Free-form label (used for the level-up reward overlays).
    static TextMeshProUGUI Rotulo(RectTransform card, string nome, Vector2 pos, int tamanho, Color cor, TMP_FontAsset font, string texto)
    {
        var rt = NewRect(nome, card);
        Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(150, 56));
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = texto; t.fontSize = tamanho; t.alignment = TextAlignmentOptions.Center;
        t.color = cor; t.enableWordWrapping = false;
        if (font != null) t.font = font;
        return t;
    }

    static Button BotaoInvisivel(RectTransform card, string nome, Vector2 pos, Vector2 size)
    {
        var rt = NewRect(nome, card);
        Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(1, 1, 1, 0f); img.raycastTarget = true;   // invisible but clickable
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        return btn;
    }

    // ── Helpers ────────────────────────────────────────────────────────────────
    static void Apagar(string nome)
    {
        foreach (var tr in Object.FindObjectsOfType<Transform>(true))
            if (tr != null && tr.name == nome) Object.DestroyImmediate(tr.gameObject);
    }

    static Canvas Achar(string nome)
    {
        foreach (var c in Object.FindObjectsOfType<Canvas>(true)) if (c.name == nome) return c;
        return null;
    }

    static Sprite LoadSub(string path, string name)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite s && s.name == name) return s;
        return null;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>(); rt.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        return rt;
    }
    static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot; rt.sizeDelta = size; rt.anchoredPosition = pos;
    }
    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
}
