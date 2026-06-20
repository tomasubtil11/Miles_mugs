using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  MenuChaBuilder  (Editor-only)
//  ─────────────────────────────
//  Builds the tea-selection menu (3 teas + Confirm), sets up the kettle
//  (ponto_chaleira) with a MaquinaCha + a world-space brewing bar above it, and
//  wires it all into the player.
//
//  Flow: E at the kettle → pick a tea → Confirm → a bar fills above the kettle →
//  when full, E again to collect the tea.
//
//  Run from:  MilesMugs ▸ Build Tea Menu
// ─────────────────────────────────────────────────────────────────────────────

public static class MenuChaBuilder
{
    const string IconesPath = "Assets/Sprites/UI/bolha pedidos/icones.png";

    // (display name, sub-sprite, tea type)
    static readonly (string nome, string icone, TipoBebida cha)[] Teas =
    {
        ("Hibiscus",     "icones_1", TipoBebida.HibiscusTea),
        ("Camomile",     "icones_2", TipoBebida.CamomileTea),
        ("Mint & Lemon", "icones_3", TipoBebida.MintLemonTea),
    };

    [MenuItem("MilesMugs/Build Tea Menu")]
    public static void Build()
    {
        var jogador = Object.FindObjectOfType<Controla_jogador>(true);
        if (jogador == null) { EditorUtility.DisplayDialog("Tea Menu", "No Controla_jogador in the scene.", "OK"); return; }

        Canvas canvas = jogador.painelMinijogo != null
                      ? jogador.painelMinijogo.GetComponentInParent<Canvas>()
                      : Object.FindObjectOfType<Canvas>();
        if (canvas == null) { EditorUtility.DisplayDialog("Tea Menu", "No Canvas found.", "OK"); return; }

        // Re-runnable: drop the old panel.
        foreach (var tr in Object.FindObjectsOfType<Transform>(true))
            if (tr != null && tr.name == "PainelCha") Object.DestroyImmediate(tr.gameObject);

        Sprite[] icones = CarregarIcones();

        // ── Panel ───────────────────────────────────────────────────────────
        RectTransform painel = NewRect("PainelCha", canvas.transform);
        Anchor(painel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
               Vector2.zero, new Vector2(640, 440));
        var bg = painel.gameObject.AddComponent<Image>();
        bg.color = new Color(0.80f, 0.64f, 0.47f, 1f);

        TextMeshProUGUI titulo = NewLabel("Titulo", painel, "Choose a Tea", 34);
        Anchor(titulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
               new Vector2(0, -34), new Vector2(560, 56));
        titulo.color = new Color(0.20f, 0.12f, 0.05f);

        var menu = painel.gameObject.AddComponent<MenuCha>();
        var opcoes = new MenuCha.Opcao[Teas.Length];

        // ── Three tea options in a row ────────────────────────────────────────
        float largura = 170f, espaco = 30f;
        float total   = Teas.Length * largura + (Teas.Length - 1) * espaco;
        float x0      = -total / 2f + largura / 2f;
        for (int i = 0; i < Teas.Length; i++)
        {
            RectTransform card = NewRect("Op_" + Teas[i].cha, painel);
            Anchor(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                   new Vector2(x0 + i * (largura + espaco), 20), new Vector2(largura, 250));

            // selection highlight (behind the button content)
            Image sel = NewImage("Selecao", card, new Color(1f, 0.85f, 0.35f, 1f));
            Anchor(sel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                   Vector2.zero, new Vector2(largura + 12, 262));
            sel.gameObject.SetActive(false);

            // clickable button (also the card background)
            var btnImg = card.gameObject.AddComponent<Image>();
            btnImg.color = new Color(0.94f, 0.88f, 0.74f, 1f);
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnImg;

            Image icone = NewImage("Icone", card, Color.white);
            icone.preserveAspect = true;
            if (icones != null && i < icones.Length) icone.sprite = icones[i];
            Anchor(icone.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                   new Vector2(0, -18), new Vector2(132, 132));

            TextMeshProUGUI nome = NewLabel("Nome", card, Teas[i].nome, 24);
            Anchor(nome.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                   new Vector2(0, 20), new Vector2(largura - 10, 70));
            nome.color = new Color(0.22f, 0.13f, 0.06f);
            nome.enableWordWrapping = true;

            opcoes[i] = new MenuCha.Opcao { botao = btn, cha = Teas[i].cha, selecao = sel.gameObject };
        }

        // ── Confirm ───────────────────────────────────────────────────────────
        Button confirmar = Botao("BotaoConfirmar", painel, "Confirm",
                                 new Vector2(0, -188), new Vector2(240, 60),
                                 new Color(0.45f, 0.62f, 0.30f));

        // ── Close (X) in the top-right corner ─────────────────────────────────
        Button fechar = Botao("BotaoFechar", painel, "X",
                              Vector2.zero, new Vector2(48, 48),
                              new Color(0.72f, 0.32f, 0.26f));
        Anchor(fechar.GetComponent<RectTransform>(),
               new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
               new Vector2(-30, -30), new Vector2(48, 48));

        // ── Wire MenuCha ──────────────────────────────────────────────────────
        menu.opcoes         = opcoes;
        menu.botaoConfirmar = confirmar;
        menu.botaoFechar    = fechar;
        menu.jogador        = jogador;

        painel.gameObject.SetActive(false);

        // ── Kettle + brewing bar ──────────────────────────────────────────────
        MaquinaCha maquina = ConfigurarChaleira();

        // ── Wire player ───────────────────────────────────────────────────────
        jogador.painelCha = painel.gameObject;
        jogador.menuCha   = menu;

        // Ensure the player has a carried-drink sprite for every order (the array
        // shipped with only the 3 coffees). Reuse the existing tray for the rest
        // so teas/smoothies/pancakes still show in-hand when carried.
        var atuais  = jogador.spritesBebidasCarregadas;
        int nDrinks = Bebidas.Total;
        if (atuais == null || atuais.Length < nDrinks)
        {
            Sprite tray = (atuais != null && atuais.Length > 0) ? atuais[atuais.Length - 1] : null;
            var novo = new Sprite[nDrinks];
            for (int i = 0; i < nDrinks; i++)
                novo[i] = (atuais != null && i < atuais.Length) ? atuais[i] : tray;
            jogador.spritesBebidasCarregadas = novo;
        }
        EditorUtility.SetDirty(jogador);

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("<color=green>[MenuChaBuilder]</color> Tea menu built and wired" +
                  (maquina != null ? " (kettle ready)." : " — but 'ponto_chaleira' was not found in the scene."));
        Selection.activeGameObject = painel.gameObject;
    }

    // ── Kettle: add MaquinaCha + a world-space bar above it ────────────────────
    static MaquinaCha ConfigurarChaleira()
    {
        GameObject ponto = null;
        foreach (var t in Object.FindObjectsOfType<Transform>(true))
            if (t.name == "ponto_chaleira") { ponto = t.gameObject; break; }
        if (ponto == null) return null;

        var maquina = ponto.GetComponent<MaquinaCha>();
        if (maquina == null) maquina = ponto.AddComponent<MaquinaCha>();

        // Reuse or create the bar.
        Transform barraT = ponto.transform.Find("BarraCha");
        if (barraT == null)
        {
            var go = new GameObject("BarraCha");
            go.transform.SetParent(ponto.transform, false);
            go.AddComponent<Canvas>();
            barraT = go.transform;
        }
        var barraRoot = barraT.gameObject;

        var cv = barraRoot.GetComponent<Canvas>();
        cv.renderMode       = RenderMode.WorldSpace;
        cv.overrideSorting  = true;
        cv.sortingLayerName = "Frente";
        cv.sortingOrder     = 100;

        var rt = (RectTransform)barraT;
        rt.sizeDelta = new Vector2(150, 26);

        // The kettle sits under a scaled parent, so counteract that world scale to
        // keep the bar a small, fixed real-world size right above the kettle.
        float pai = Mathf.Max(0.0001f, ponto.transform.lossyScale.y);
        rt.localScale    = Vector3.one * (0.6f / 150f / pai);   // ~0.6 world unit wide ("little bar")
        rt.localPosition = new Vector3(0f, 0.45f / pai, 0f);    // ~0.45 units above the kettle

        Sprite caixa = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        Image fundo = FindOrAddImage(barraT, "Fundo");
        fundo.sprite = caixa; fundo.type = Image.Type.Sliced;
        fundo.color  = new Color(0.12f, 0.10f, 0.09f, 0.95f);
        StretchUI((RectTransform)fundo.transform);

        Image fill = FindOrAddImage(barraT, "Fill");
        fill.sprite = caixa; fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        fill.color = new Color(0.85f, 0.55f, 0.25f);
        var fillRt = (RectTransform)fill.transform;
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one; fillRt.pivot = new Vector2(0.5f, 0.5f);
        fillRt.offsetMin = new Vector2(4, 4); fillRt.offsetMax = new Vector2(-4, -4);

        maquina.barraRaiz = barraRoot;
        maquina.barraFill = fill;
        barraRoot.SetActive(false);
        EditorUtility.SetDirty(maquina);
        return maquina;
    }

    // ── Helpers ────────────────────────────────────────────────────────────────
    static Sprite[] CarregarIcones()
    {
        var todos = AssetDatabase.LoadAllAssetsAtPath(IconesPath);
        var res = new Sprite[Teas.Length];
        for (int i = 0; i < Teas.Length; i++)
            foreach (var o in todos)
                if (o is Sprite s && s.name == Teas[i].icone) { res[i] = s; break; }
        return res;
    }

    static Image FindOrAddImage(Transform parent, string nome)
    {
        Transform t = parent.Find(nome);
        if (t == null) return NewImage(nome, parent, Color.white);
        var img = t.GetComponent<Image>();
        if (img == null) img = t.gameObject.AddComponent<Image>();
        return img;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>(); rt.SetParent(parent, false);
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
        tmp.text = text; tmp.fontSize = size; tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        return tmp;
    }

    static Button Botao(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color cor)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = cor;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var lbl = NewLabel(name + "_Label", rt, label, 26);
        StretchUI(lbl.rectTransform);
        return btn;
    }

    static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot; rt.sizeDelta = size; rt.anchoredPosition = pos;
    }

    static void StretchUI(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
}
