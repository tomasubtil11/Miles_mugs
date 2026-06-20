using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  LigarPedidosHUDBuilder  (Editor-only)
//  ─────────────────────────────────────
//  The orders UI (the "ORDERS" toggle + its dropdown) lived outside the faded HUD,
//  so it stayed on screen during dialog / minigames / shop / popups. This wraps
//  those two objects in a full-screen group with the SAME HUD_Visibilidade config
//  as PainelHUD, so the orders menu now hides exactly when the rest of the HUD does.
//
//  Run from:  MilesMugs ▸ Wire Orders Into HUD
// ─────────────────────────────────────────────────────────────────────────────

public static class LigarPedidosHUDBuilder
{
    [MenuItem("MilesMugs/Wire Orders Into HUD")]
    public static void Build()
    {
        var botao    = GameObject.Find("BotaoPedidos");
        var dropdown = GameObject.Find("DropdownPedidos");
        if (botao == null) { Debug.LogError("[OrdersHUD] BotaoPedidos not found."); return; }

        Transform canvasHud = botao.transform.parent;   // CanvasHUD

        // Copy the existing HUD visibility config from PainelHUD.
        HUD_Visibilidade fonte = null;
        foreach (var v in Object.FindObjectsByType<HUD_Visibilidade>(FindObjectsSortMode.None))
            if (v.gameObject.name == "PainelHUD") { fonte = v; break; }
        if (fonte == null) fonte = Object.FindObjectOfType<HUD_Visibilidade>(true);

        // Build (or reuse) a full-screen wrapper next to PainelHUD.
        var wrapperGO = GameObject.Find("OrdersHUD");
        RectTransform wrapper;
        if (wrapperGO != null) wrapper = wrapperGO.transform as RectTransform;
        else
        {
            wrapperGO = new GameObject("OrdersHUD", typeof(RectTransform));
            wrapper = wrapperGO.GetComponent<RectTransform>();
            wrapper.SetParent(canvasHud, false);
            wrapper.anchorMin = Vector2.zero; wrapper.anchorMax = Vector2.one;
            wrapper.offsetMin = Vector2.zero; wrapper.offsetMax = Vector2.zero;
        }
        wrapper.SetSiblingIndex(botao.transform.GetSiblingIndex());

        // Move the orders visuals in, preserving their on-screen position.
        botao.transform.SetParent(wrapper, true);
        if (dropdown != null) dropdown.transform.SetParent(wrapper, true);

        // Same fade behaviour as the main HUD, plus hide for the new popups.
        var cg = wrapperGO.GetComponent<CanvasGroup>();
        if (cg == null) cg = wrapperGO.AddComponent<CanvasGroup>();

        var vis = wrapperGO.GetComponent<HUD_Visibilidade>();
        if (vis == null) vis = wrapperGO.AddComponent<HUD_Visibilidade>();

        var lista = new List<GameObject>();
        if (fonte != null && fonte.painelsQueEscondem != null)
            lista.AddRange(fonte.painelsQueEscondem);
        AddIfMissing(lista, AcharIncluindoInativos("PainelNovoPedido"));
        AddIfMissing(lista, AcharIncluindoInativos("PainelIntro"));
        vis.painelsQueEscondem    = lista.ToArray();
        vis.esconderDuranteDialogo = fonte == null || fonte.esconderDuranteDialogo;
        vis.velocidadeFade        = fonte != null ? fonte.velocidadeFade : 10f;

        EditorUtility.SetDirty(wrapperGO);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"<color=green>[OrdersHUD]</color> Orders menu wrapped in '{wrapperGO.name}' and now hides with the HUD " +
                  $"({vis.painelsQueEscondem.Length} hide-panels, dialog={vis.esconderDuranteDialogo}).");
    }

    static void AddIfMissing(List<GameObject> list, GameObject go)
    {
        if (go != null && !list.Contains(go)) list.Add(go);
    }

    // GameObject.Find ignores inactive objects; the popups start inactive, so search all.
    static GameObject AcharIncluindoInativos(string nome)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == nome) return t.gameObject;
        return null;
    }
}
