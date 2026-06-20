using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  PedidosScrollBuilder  (Editor-only)
//  ───────────────────────────────────
//  Turns the Orders dropdown into a fixed-size, scrollable panel: inserts a masked
//  Viewport, reparents the ticket Container into it as scroll content, adds a
//  ScrollRect + a slim vertical scrollbar. The panel no longer stretches to fit
//  orders — they scroll inside it instead.
//
//  Run from:  MilesMugs ▸ Make Orders Scrollable
// ─────────────────────────────────────────────────────────────────────────────

public static class PedidosScrollBuilder
{
    [MenuItem("MilesMugs/Make Orders Scrollable")]
    public static void Build()
    {
        var ctrl = Object.FindFirstObjectByType<PainelPedidos>(FindObjectsInactive.Include);
        if (ctrl == null) { Debug.LogError("[PedidosScroll] No PainelPedidos found. Run Build Orders Dropdown first."); return; }
        if (ctrl.painel == null || ctrl.container == null) { Debug.LogError("[PedidosScroll] PainelPedidos panel/container not wired."); return; }

        RectTransform painel    = ctrl.painel.transform as RectTransform;
        RectTransform container = ctrl.container as RectTransform;

        const float topo = 48f;   // space reserved at the top for the title
        const float pad  = 10f;
        const float sbW  = 14f;   // scrollbar width

        // ── Viewport (masked) ──────────────────────────────────────────────────
        Transform vpT = painel.Find("Viewport");
        RectTransform vp = vpT as RectTransform;
        if (vp == null)
        {
            vp = NewRect("Viewport", painel);
            vp.SetSiblingIndex(0);
        }
        vp.anchorMin = new Vector2(0, 0); vp.anchorMax = new Vector2(1, 1);
        vp.offsetMin = new Vector2(pad, pad);
        vp.offsetMax = new Vector2(-(pad + sbW), -topo);
        var vpImg = vp.GetComponent<Image>();
        if (vpImg == null) vpImg = vp.gameObject.AddComponent<Image>();
        vpImg.color = new Color(0, 0, 0, 0.001f);   // transparent, but a raycast target for drag
        if (vp.GetComponent<RectMask2D>() == null) vp.gameObject.AddComponent<RectMask2D>();

        // ── Content = the existing ticket container ────────────────────────────
        container.SetParent(vp, false);
        container.anchorMin = container.anchorMax = new Vector2(0.5f, 1f);
        container.pivot = new Vector2(0.5f, 1f);
        container.anchoredPosition = Vector2.zero;

        // ── Slim vertical scrollbar on the right ───────────────────────────────
        Scrollbar scrollbar = ConstruirScrollbar(painel, topo, pad, sbW);

        // ── ScrollRect on the panel ────────────────────────────────────────────
        var sr = painel.GetComponent<ScrollRect>();
        if (sr == null) sr = painel.gameObject.AddComponent<ScrollRect>();
        sr.content          = container;
        sr.viewport         = vp;
        sr.horizontal       = false;
        sr.vertical         = true;
        sr.movementType     = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 24f;
        sr.verticalScrollbar = scrollbar;
        sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        EditorUtility.SetDirty(ctrl);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("<color=green>[PedidosScroll]</color> Orders panel is now fixed-size and scrollable (Viewport + ScrollRect + scrollbar).");
    }

    static Scrollbar ConstruirScrollbar(RectTransform painel, float topo, float pad, float sbW)
    {
        Transform sbT = painel.Find("ScrollbarPedidos");
        RectTransform sb = sbT as RectTransform;
        if (sb == null) sb = NewRect("ScrollbarPedidos", painel);
        sb.anchorMin = new Vector2(1, 0); sb.anchorMax = new Vector2(1, 1);
        sb.pivot = new Vector2(1, 1);
        sb.sizeDelta = new Vector2(sbW, -(topo + pad));
        sb.anchoredPosition = new Vector2(-4, -topo);

        var track = sb.GetComponent<Image>();
        if (track == null) track = sb.gameObject.AddComponent<Image>();
        track.color = new Color(1, 1, 1, 0.10f);

        var bar = sb.GetComponent<Scrollbar>();
        if (bar == null) bar = sb.gameObject.AddComponent<Scrollbar>();
        bar.direction = Scrollbar.Direction.BottomToTop;

        Transform area = sb.Find("SlidingArea");
        RectTransform sa = area as RectTransform;
        if (sa == null) sa = NewRect("SlidingArea", sb);
        sa.anchorMin = Vector2.zero; sa.anchorMax = Vector2.one;
        sa.offsetMin = Vector2.zero; sa.offsetMax = Vector2.zero;

        Transform h = sa.Find("Handle");
        RectTransform handle = h as RectTransform;
        if (handle == null) handle = NewRect("Handle", sa);
        handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.one;
        handle.offsetMin = Vector2.zero; handle.offsetMax = Vector2.zero;
        var hImg = handle.GetComponent<Image>();
        if (hImg == null) hImg = handle.gameObject.AddComponent<Image>();
        hImg.color = new Color(1f, 0.9f, 0.6f, 0.55f);

        bar.targetGraphic = hImg;
        bar.handleRect    = handle;
        return bar;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        return rt;
    }
}
