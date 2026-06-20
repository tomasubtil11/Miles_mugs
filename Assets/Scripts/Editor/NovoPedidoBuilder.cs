using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  NovoPedidoBuilder  (Editor-only)
//  ────────────────────────────────
//  Builds the "NEW ORDER!" card (neworder.png) that pops up when a customer
//  places an order, with the ordered item's icon in the centre square and an
//  invisible OK button over the painted OK plaque. Wires a NovoPedidoPopup.
//
//  Run from:  MilesMugs ▸ Build New Order Popup
// ─────────────────────────────────────────────────────────────────────────────

public static class NovoPedidoBuilder
{
    const string CardPng = "Assets/Sprites/neworder.png";

    [MenuItem("MilesMugs/Build New Order Popup")]
    public static void Build()
    {
        Canvas canvas = null;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { canvas = c; break; }
        if (canvas == null) { Debug.LogError("[NovoPedido] No Screen-Space-Overlay Canvas."); return; }

        var old = GameObject.Find("GestorNovoPedido");
        if (old != null) Object.DestroyImmediate(old);

        Sprite frame = LoadSprite(CardPng);

        var go = new GameObject("GestorNovoPedido", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        var pop = go.AddComponent<NovoPedidoPopup>();

        // ── Card ──────────────────────────────────────────────────────────────
        var card = NovoRect("PainelNovoPedido", go.transform);
        card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
        float h = 600f, w = h * (1362f / 1407f);     // match the sprite's aspect
        card.sizeDelta = new Vector2(w, h);
        card.anchoredPosition = Vector2.zero;
        card.SetAsLastSibling();
        var bg = card.gameObject.AddComponent<Image>();
        if (frame != null) bg.sprite = frame;
        bg.preserveAspect = true;
        bg.raycastTarget = true;                      // also blocks clicks to gameplay behind

        // ── Ordered-item icon (centre square) ───────────────────────────────────
        var ico = NovoRect("Icone", card);
        ico.anchorMin = ico.anchorMax = ico.pivot = new Vector2(0.5f, 0.5f);
        ico.sizeDelta = new Vector2(w * 0.34f, w * 0.34f);
        ico.anchoredPosition = new Vector2(0f, h * 0.02f);
        var icoImg = ico.gameObject.AddComponent<Image>();
        icoImg.preserveAspect = true;
        icoImg.raycastTarget = false;

        // ── OK button (invisible — the plaque is painted into the frame) ────────
        var ok = NovoRect("BotaoOk", card);
        ok.anchorMin = ok.anchorMax = ok.pivot = new Vector2(0.5f, 0.5f);
        ok.sizeDelta = new Vector2(w * 0.24f, h * 0.10f);
        ok.anchoredPosition = new Vector2(0f, -h * 0.42f);
        var okImg = ok.gameObject.AddComponent<Image>();
        okImg.color = new Color(1f, 1f, 1f, 0f);      // invisible but clickable
        var okBtn = ok.gameObject.AddComponent<Button>();
        okBtn.targetGraphic = okImg;

        pop.painel  = card.gameObject;
        pop.icone   = icoImg;
        pop.botaoOk = okBtn;
        card.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("<color=green>[NovoPedidoBuilder]</color> NEW ORDER popup built and wired" +
                  (frame != null ? "." : " — but neworder.png sprite was not found."));
    }

    static RectTransform NovoRect(string n, Transform p)
    {
        var go = new GameObject(n, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>(); rt.SetParent(p, false); return rt;
    }

    static Sprite LoadSprite(string path)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite s) return s;
        return null;
    }
}
