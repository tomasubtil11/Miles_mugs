using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  EcrasBuilder  (Editor-only)
//  ───────────────────────────
//  Builds the day-cycle / progression UI and wires the managers:
//    • a HUD clock (08:00–20:00 + time-left bar)
//    • the end-of-day summary popup
//    • the level-up popup
//    • the max-level congrats popup
//  Also creates the Gestor_Dia manager and links it to Gestor_NPC.
//
//  Run from:  MilesMugs ▸ Build Day & Progression UI
// ─────────────────────────────────────────────────────────────────────────────

public static class EcrasBuilder
{
    [MenuItem("MilesMugs/Build Day & Progression UI")]
    public static void Build()
    {
        Canvas canvas = Achar("Canvas") ?? Object.FindObjectOfType<Canvas>();
        if (canvas == null) { EditorUtility.DisplayDialog("Build", "No Canvas in scene.", "OK"); return; }

        // ── Gestor_Dia manager ────────────────────────────────────────────────
        var diaGO = GameObject.Find("GestorDia");
        if (diaGO == null) diaGO = new GameObject("GestorDia");
        var dia = diaGO.GetComponent<Gestor_Dia>();
        if (dia == null) dia = diaGO.AddComponent<Gestor_Dia>();
        dia.gestorNpc = Object.FindObjectOfType<Gestor_NPC>();

        // ── Clock (top-centre of the HUD) ─────────────────────────────────────
        RectTransform relogio = NewRect("HUD_Relogio", canvas.transform);
        Anchor(relogio, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -34), new Vector2(190, 58));
        var rbg = relogio.gameObject.AddComponent<Image>();
        rbg.color = new Color(0.12f, 0.10f, 0.09f, 0.85f);
        TextMeshProUGUI horaTxt = NewLabel("Hora", relogio, "08:00", 30);
        Anchor(horaTxt.rectTransform, new Vector2(0,0), new Vector2(1,1), new Vector2(0.5f,0.5f), new Vector2(0, 6), new Vector2(-12, -14));
        Image barra = NewImage("BarraTempo", relogio, new Color(0.4f, 0.8f, 0.45f));
        Anchor(barra.rectTransform, new Vector2(0,0), new Vector2(1,0), new Vector2(0.5f,0), new Vector2(0, 6), new Vector2(-16, 8));
        barra.type = Image.Type.Filled; barra.fillMethod = Image.FillMethod.Horizontal; barra.fillAmount = 1f;
        var relogioCtrl = relogio.gameObject.AddComponent<HUD_Relogio>();
        relogioCtrl.texto = horaTxt; relogioCtrl.barra = barra;

        // ── End-of-day popup ──────────────────────────────────────────────────
        RectTransform fimRoot, fimCard;
        CriarPopup("PopupFimDoDia", canvas.transform, 110, new Vector2(620, 460), out fimRoot, out fimCard);
        Titulo(fimCard, "Day Over", 46, 175);
        TextMeshProUGUI vDin = LinhaStat(fimCard, "Money made", 70);
        TextMeshProUGUI vSer = LinhaStat(fimCard, "Served",      0);
        TextMeshProUGUI vPer = LinhaStat(fimCard, "Lost",       -70);
        Button btnFim = BotaoCard(fimCard, "New Day", -175);

        var fim = canvas.gameObject.AddComponent<EcraFimDoDia>();
        fim.painel = fimRoot.gameObject;
        fim.textoDinheiro = vDin; fim.textoServidos = vSer; fim.textoPerdidos = vPer;
        fim.botaoContinuar = btnFim;

        // ── Level-up popup ────────────────────────────────────────────────────
        RectTransform nivelRoot, nivelCard;
        CriarPopup("PopupNivel", canvas.transform, 115, new Vector2(560, 340), out nivelRoot, out nivelCard);
        Titulo(nivelCard, "LEVEL UP", 36, 100);
        TextMeshProUGUI nivelTxt = Titulo(nivelCard, "Level 2!", 60, 25);
        Button btnNivel = BotaoCard(nivelCard, "Nice!", -110);

        // ── Congrats popup ────────────────────────────────────────────────────
        RectTransform parabRoot, parabCard;
        CriarPopup("PopupParabens", canvas.transform, 120, new Vector2(640, 380), out parabRoot, out parabCard);
        Titulo(parabCard, "CONGRATULATIONS!", 40, 110);
        Titulo(parabCard, "You reached the max level!", 26, 35);
        Button btnParab = BotaoCard(parabCard, "🎉", -120);

        var ecraNivel = canvas.gameObject.AddComponent<EcraNivel>();
        ecraNivel.painelNivel = nivelRoot.gameObject; ecraNivel.textoNivel = nivelTxt; ecraNivel.botaoNivel = btnNivel;
        ecraNivel.painelParabens = parabRoot.gameObject; ecraNivel.botaoParabens = btnParab;

        fimRoot.gameObject.SetActive(false);
        nivelRoot.gameObject.SetActive(false);
        parabRoot.gameObject.SetActive(false);

        Selection.activeGameObject = diaGO;
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("<color=green>[EcrasBuilder]</color> Relógio + ecrãs de fim-de-dia / nível / parabéns criados e ligados. " +
                  "GestorDia adicionado (liga ao Gestor_NPC).");
    }

    // ── Popup scaffold: dim fullscreen root (top sorting) + animated card ──────
    static void CriarPopup(string name, Transform parent, int sortOrder, Vector2 cardSize,
                           out RectTransform root, out RectTransform card)
    {
        root = NewRect(name, parent);
        Stretch(root, 0, 0, 0, 0);
        var dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0, 0, 0, 0.55f);
        var cv = root.gameObject.AddComponent<Canvas>();
        cv.overrideSorting = true; cv.sortingOrder = sortOrder;
        root.gameObject.AddComponent<GraphicRaycaster>();

        card = NewRect("Card", root);
        Anchor(card, new Vector2(0.5f,0.5f), new Vector2(0.5f,0.5f), new Vector2(0.5f,0.5f), Vector2.zero, cardSize);
        var bg = card.gameObject.AddComponent<Image>();
        bg.color = new Color(0.96f, 0.90f, 0.78f, 1f);
        card.gameObject.AddComponent<CanvasGroup>();
        card.gameObject.AddComponent<AnimacaoPopup>();
    }

    static TextMeshProUGUI Titulo(RectTransform card, string txt, int size, float y)
    {
        var t = NewLabel("Titulo", card, txt, size);
        // centre horizontally, place at y offset from the card's centre
        Anchor(t.rectTransform, new Vector2(0.5f,0.5f), new Vector2(0.5f,0.5f), new Vector2(0.5f,0.5f), new Vector2(0, y), new Vector2(card.sizeDelta.x - 40, size + 24));
        t.color = new Color(0.22f, 0.13f, 0.05f);
        return t;
    }

    static TextMeshProUGUI LinhaStat(RectTransform card, string etiqueta, float y)
    {
        var lbl = NewLabel(etiqueta + "_lbl", card, etiqueta, 26);
        Anchor(lbl.rectTransform, new Vector2(0.5f,0.5f), new Vector2(0.5f,0.5f), new Vector2(1,0.5f), new Vector2(-20, y), new Vector2(260, 40));
        lbl.alignment = TextAlignmentOptions.Right; lbl.color = new Color(0.35f, 0.25f, 0.15f);
        var val = NewLabel(etiqueta + "_val", card, "0", 30);
        Anchor(val.rectTransform, new Vector2(0.5f,0.5f), new Vector2(0.5f,0.5f), new Vector2(0,0.5f), new Vector2(30, y), new Vector2(220, 40));
        val.alignment = TextAlignmentOptions.Left; val.color = new Color(0.22f, 0.13f, 0.05f);
        return val;
    }

    static Button BotaoCard(RectTransform card, string label, float y)
    {
        var rt = NewRect("Botao", card);
        Anchor(rt, new Vector2(0.5f,0.5f), new Vector2(0.5f,0.5f), new Vector2(0.5f,0.5f), new Vector2(0, y), new Vector2(240, 64));
        var img = rt.gameObject.AddComponent<Image>(); img.color = new Color(0.55f, 0.40f, 0.28f);
        var btn = rt.gameObject.AddComponent<Button>();
        var lbl = NewLabel("Botao_Label", rt, label, 26); Stretch(lbl.rectTransform, 0,0,0,0); lbl.color = Color.white;
        return btn;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    static Canvas Achar(string nome)
    {
        foreach (var c in Object.FindObjectsOfType<Canvas>(true)) if (c.name == nome) return c;
        return null;
    }
    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>(); rt.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI"); return rt;
    }
    static Image NewImage(string name, Transform parent, Color color)
    {
        var rt = NewRect(name, parent); var img = rt.gameObject.AddComponent<Image>(); img.color = color; return img;
    }
    static TextMeshProUGUI NewLabel(string name, Transform parent, string text, int size)
    {
        var rt = NewRect(name, parent); var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = Color.white; return t;
    }
    static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot; rt.sizeDelta = size; rt.anchoredPosition = pos;
    }
    static void Stretch(RectTransform rt, float l, float t, float r, float b)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f,0.5f);
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
    }
}
