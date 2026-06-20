using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  LojaScrollBuilder  (Editor-only)
//  ────────────────────────────────
//  Turns the shop's item grid into a proper scroll view and fixes squished icons.
//
//    • Wraps ContainerSlots in a ScrollRect + a masked Viewport (RectMask2D), so
//      nothing pokes out above/below the window — extra rows scroll instead.
//    • Re-anchors the grid to the top and adds a ContentSizeFitter so its height
//      grows with the number of items (what the ScrollRect scrolls through).
//    • Sets Preserve Aspect on the slot prefab's icon / price plaque so sprites
//      keep their proportions instead of stretching to the cell.
//
//  Idempotent — safe to run more than once.
//  Run from:  MilesMugs ▸ Fix Shop (scroll + sprites)
// ─────────────────────────────────────────────────────────────────────────────

public static class LojaScrollBuilder
{
    const string SlotPrefab = "Assets/Prefabs/LojaSlotsPrefab.prefab";

    [MenuItem("MilesMugs/Fix Shop (scroll + sprites)")]
    public static void Build()
    {
        var painel = Object.FindObjectOfType<PainelLoja>(true);
        if (painel == null || painel.containerSlots == null)
        { EditorUtility.DisplayDialog("Loja", "PainelLoja / containerSlots não encontrado na cena.", "OK"); return; }

        var grid = painel.containerSlots.GetComponent<RectTransform>();

        // ── Wrap the grid in ScrollRect + masked Viewport (once) ──────────────
        RectTransform viewport;
        if (grid.parent != null && grid.parent.name == "Viewport")
        {
            viewport = grid.parent as RectTransform;
        }
        else
        {
            Transform janela = grid.parent;
            Vector2 aMin = grid.anchorMin, aMax = grid.anchorMax, piv = grid.pivot;
            Vector2 aPos = grid.anchoredPosition, size = grid.sizeDelta;
            int sib = grid.GetSiblingIndex();

            var scrollRT = NewRect("ScrollLoja", janela);
            scrollRT.anchorMin = aMin; scrollRT.anchorMax = aMax; scrollRT.pivot = piv;
            scrollRT.anchoredPosition = aPos; scrollRT.sizeDelta = size;
            scrollRT.SetSiblingIndex(sib);

            viewport = NewRect("Viewport", scrollRT);
            Stretch(viewport);
            var vpImg = viewport.gameObject.AddComponent<Image>();   // catches wheel/drag over empty space
            vpImg.color = new Color(1f, 1f, 1f, 0f); vpImg.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();          // clips everything to the window

            grid.SetParent(viewport, false);

            var sr = scrollRT.gameObject.AddComponent<ScrollRect>();
            sr.content = grid; sr.viewport = viewport;
            sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 25f;
        }

        // ── Content (grid): anchored to the top, height driven by item count ──
        grid.anchorMin = new Vector2(0f, 1f);
        grid.anchorMax = new Vector2(1f, 1f);
        grid.pivot     = new Vector2(0.5f, 1f);
        grid.anchoredPosition = Vector2.zero;
        grid.sizeDelta = Vector2.zero;

        var fitter = grid.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = grid.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;

        var glg = grid.GetComponent<GridLayoutGroup>();
        if (glg != null)
        {
            glg.padding        = new RectOffset(12, 12, 12, 12);
            glg.cellSize       = new Vector2(192f, 210f);   // keeps the card's ~220:240 ratio, fits 3 across
            glg.spacing        = new Vector2(14f, 16f);
            glg.startCorner    = GridLayoutGroup.Corner.UpperLeft;
            glg.startAxis      = GridLayoutGroup.Axis.Horizontal;
            glg.childAlignment = TextAnchor.UpperCenter;
            glg.constraint     = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
        }

        FixarPrefab();

        EditorUtility.SetDirty(painel);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("<color=green>[LojaScrollBuilder]</color> Loja com scroll vertical + máscara (nada transborda) e ícones com Preserve Aspect.");
    }

    // Preserve Aspect on the slot's sprites; stretch the overlays to fill the card.
    static void FixarPrefab()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SlotPrefab);
        if (prefab == null) { Debug.LogWarning("[Loja] Prefab não encontrado em " + SlotPrefab); return; }

        var slot = prefab.GetComponent<LojaSlot>();
        if (slot != null)
        {
            if (slot.iconeItem     != null) slot.iconeItem.preserveAspect     = true;
            if (slot.fundoEtiqueta != null) slot.fundoEtiqueta.preserveAspect = true;
            if (slot.iconeMoeda    != null) slot.iconeMoeda.preserveAspect    = true;
            FillParent(slot.overlayVendido);
            FillParent(slot.overlayBloqueado);
        }
        EditorUtility.SetDirty(prefab);
        AssetDatabase.SaveAssets();
    }

    static void FillParent(GameObject go)
    {
        if (go == null) return;
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) return;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        return rt;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
}
