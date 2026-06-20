using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  PainelPedidosBuilder  (Editor-only)
//  ───────────────────────────────────
//  Adds the HUD "Orders" dropdown: a toggle button + a panel that lists order
//  tickets (drink / table / time left) cloned from a hidden template, and wires
//  the PainelPedidos controller.
//
//  Run from:  MilesMugs ▸ Build Orders Dropdown
// ─────────────────────────────────────────────────────────────────────────────

public static class PainelPedidosBuilder
{
    [MenuItem("MilesMugs/Build Orders Dropdown")]
    public static void Build()
    {
        Canvas hud = AcharCanvas("CanvasHUD") ?? AcharCanvas("Canvas") ?? Object.FindObjectOfType<Canvas>();
        if (hud == null)
        {
            EditorUtility.DisplayDialog("Orders Dropdown", "No Canvas found in the scene.", "OK");
            return;
        }

        // Remove any previous build so this menu item is re-runnable.
        foreach (var nome in new[] { "GestorPedidos", "BotaoPedidos", "DropdownPedidos" })
            foreach (var tr in Object.FindObjectsOfType<Transform>(true))
                if (tr != null && tr.name == nome) Object.DestroyImmediate(tr.gameObject);

        // Manager (always active so the counter stays live while closed).
        RectTransform mgr = NewRect("GestorPedidos", hud.transform);
        Anchor(mgr, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(10, 10));
        var ctrl = mgr.gameObject.AddComponent<PainelPedidos>();

        // ── Toggle button (top-left of the HUD) ────────────────────────────────
        Button botao = Botao("BotaoPedidos", hud.transform, "Orders", new Vector2(120, -42), new Vector2(200, 58));
        TextMeshProUGUI contador = NewLabel("Contador", botao.transform, "0", 24);
        Anchor(contador.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f),
               new Vector2(-14, 0), new Vector2(40, 40));
        contador.color = new Color(1f, 0.9f, 0.5f);

        // ── Dropdown panel (hangs below the button) ────────────────────────────
        RectTransform painel = NewRect("DropdownPedidos", hud.transform);
        Anchor(painel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -108), new Vector2(360, 430));
        var bg = painel.gameObject.AddComponent<Image>();
        bg.color = new Color(0.12f, 0.10f, 0.09f, 0.95f);

        TextMeshProUGUI titulo = NewLabel("TituloPedidos", painel, "Active Orders", 22);
        Anchor(titulo.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
               new Vector2(0, -22), new Vector2(0, 36));
        titulo.color = Color.white;

        // list container — a top-left point; PainelPedidos positions tickets in a grid.
        RectTransform container = NewRect("Container", painel);
        Anchor(container, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -44), Vector2.zero);

        GameObject aviso = NewLabel("AvisoVazio", painel, "No active orders", 18).gameObject;
        Anchor((RectTransform)aviso.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
               Vector2.zero, new Vector2(300, 40));

        // ── Ticket template (hidden) ───────────────────────────────────────────
        TicketPedido tpl = CriarTicketTemplate(container);

        // ── Wire ───────────────────────────────────────────────────────────────
        ctrl.botaoToggle    = botao;
        ctrl.painel         = painel.gameObject;
        ctrl.container      = container;
        ctrl.ticketTemplate = tpl;
        ctrl.avisoVazio     = aviso;
        ctrl.textoContador  = contador;

        // Compact tickets that fit a single scrollable column inside the panel.
        ctrl.celulaLargura  = 290f;
        ctrl.celulaAltura   = 82f;
        ctrl.espacamento    = 6f;
        ctrl.maxPorColuna   = 4;

        // Order icons, indexed by TipoBebida (see enum order in Receitas.cs).
        ctrl.iconesBebida   = CarregarIconesBebida();
        ctrl.iconesTopping  = new Sprite[0];   // topping art pending

        tpl.gameObject.SetActive(false);
        painel.gameObject.SetActive(false);

        Selection.activeGameObject = painel.gameObject;
        EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        Debug.Log("<color=green>[PainelPedidosBuilder]</color> Dropdown de pedidos criado na HUD e ligado.");
    }

    const int NUM_SLOTS_TOPPING = 6;   // max topping icons a ticket can show

    // ── Ticket template layout (compact, 290 × 82) ────────────────────────────
    static TicketPedido CriarTicketTemplate(Transform parent)
    {
        RectTransform rt = NewRect("TicketTemplate", parent);
        rt.sizeDelta = new Vector2(290, 82);
        var card = rt.gameObject.AddComponent<Image>();
        card.color = new Color(0.92f, 0.86f, 0.72f, 1f);
        var le = rt.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 82; le.preferredHeight = 82;

        var ticket = rt.gameObject.AddComponent<TicketPedido>();

        // Order icon, top-left.
        Image icone = NewImage("IconeBebida", rt, Color.white);
        icone.preserveAspect = true;
        Anchor(icone.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
               new Vector2(8, -8), new Vector2(44, 44));

        TextMeshProUGUI bebida = NewLabel("TextoBebida", rt, "Drink", 18);
        Anchor(bebida.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1),
               new Vector2(58, -6), new Vector2(-126, 24));
        bebida.alignment = TextAlignmentOptions.Left;
        bebida.color = new Color(0.2f, 0.12f, 0.05f);
        bebida.enableAutoSizing = true; bebida.fontSizeMin = 12; bebida.fontSizeMax = 18;

        TextMeshProUGUI mesa = NewLabel("TextoMesa", rt, "Table -", 13);
        Anchor(mesa.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1),
               new Vector2(58, -30), new Vector2(-126, 18));
        mesa.alignment = TextAlignmentOptions.Left;
        mesa.color = new Color(0.35f, 0.25f, 0.15f);

        TextMeshProUGUI tempo = NewLabel("TextoTempo", rt, "0s", 18);
        Anchor(tempo.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
               new Vector2(-8, -6), new Vector2(58, 26));
        tempo.alignment = TextAlignmentOptions.Right;
        tempo.color = new Color(0.2f, 0.12f, 0.05f);

        // Topping row (food orders only) — small icon slots above the timer bar.
        RectTransform linha = NewRect("LinhaToppings", rt);
        Anchor(linha, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0),
               new Vector2(58, 14), new Vector2(-66, 16));
        var slots = new Image[NUM_SLOTS_TOPPING];
        float sz = 16f, gap = 4f;
        for (int i = 0; i < NUM_SLOTS_TOPPING; i++)
        {
            Image s = NewImage("Topping" + i, linha, new Color(1, 1, 1, 0.18f));
            s.preserveAspect = true;
            Anchor(s.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                   new Vector2(i * (sz + gap), 0), new Vector2(sz, sz));
            slots[i] = s;
        }

        Image barra = NewImage("BarraTempo", rt, new Color(0.3f, 0.8f, 0.4f));
        Anchor(barra.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
               new Vector2(0, 5), new Vector2(-12, 6));
        barra.type        = Image.Type.Filled;
        barra.fillMethod  = Image.FillMethod.Horizontal;
        barra.fillAmount  = 1f;

        ticket.iconeBebida   = icone;
        ticket.textoBebida   = bebida;
        ticket.textoMesa     = mesa;
        ticket.textoTempo    = tempo;
        ticket.barraTempo    = barra;
        ticket.linhaToppings = linha.gameObject;
        ticket.slotsTopping  = slots;
        return ticket;
    }

    // Order icons mapped to the TipoBebida enum order:
    //   Espresso, Cappuccino, Mocha, Pancakes, HibiscusTea, CamomileTea,
    //   MintLemonTea, BananaSmoothie, BerrySmoothie
    static readonly string[] NomesIcones =
    {
        "icones_4", "icones_0", "icones_5", "icones_8", "icones_1",
        "icones_2", "icones_3", "icones_6", "icones_7"
    };

    static Sprite[] CarregarIconesBebida()
    {
        const string path = "Assets/Sprites/UI/bolha pedidos/icones.png";
        var todos = AssetDatabase.LoadAllAssetsAtPath(path);
        var res = new Sprite[NomesIcones.Length];
        for (int i = 0; i < NomesIcones.Length; i++)
            foreach (var o in todos)
                if (o is Sprite s && s.name == NomesIcones[i]) { res[i] = s; break; }
        return res;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    static Canvas AcharCanvas(string nome)
    {
        foreach (var c in Object.FindObjectsOfType<Canvas>(true))
            if (c.name == nome) return c;
        return null;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        return rt;
    }

    static Image NewImage(string name, Transform parent, Color color)
    {
        var rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static TextMeshProUGUI NewLabel(string name, Transform parent, string text, int size)
    {
        var rt = NewRect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        return tmp;
    }

    static Button Botao(string name, Transform parent, string label, Vector2 pos, Vector2 size)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0.55f, 0.40f, 0.28f);
        var btn = rt.gameObject.AddComponent<Button>();
        var lbl = NewLabel(name + "_Label", rt, label, 22);
        Anchor(lbl.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f),
               new Vector2(-18, 0), new Vector2(-40, 0));
        lbl.alignment = TextAlignmentOptions.Left;
        return btn;
    }

    static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot     = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }
}
