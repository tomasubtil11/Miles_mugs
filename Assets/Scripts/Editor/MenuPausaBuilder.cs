using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  MenuPausaBuilder  (Editor-only)
//  ───────────────────────────────
//  Builds the pause menu (full-screen dim + Continue / Settings / Save /
//  Back to Menu / Quit) plus a placeholder Settings sub-panel, and wires the
//  MenuPausa controller onto the Canvas.
//
//  Run it from:  MilesMugs ▸ Build Pause Menu
//  Placeholders are plain coloured buttons — restyle with real art later.
// ─────────────────────────────────────────────────────────────────────────────

public static class MenuPausaBuilder
{
    const string PausedPath = "Assets/Sprites/paused.png";

    [MenuItem("MilesMugs/Build Pause Menu")]
    public static void Build()
    {
        // Prefer the main "Canvas" (not the HUD canvas).
        Canvas canvas = null;
        foreach (var c in Object.FindObjectsOfType<Canvas>(true))
            if (c.gameObject.name == "Canvas") { canvas = c; break; }
        if (canvas == null) canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Pause Menu Builder", "No Canvas found in the scene.", "OK");
            return;
        }

        // Controller lives on the always-active Canvas.
        var menu = canvas.GetComponent<MenuPausa>();
        if (menu == null) menu = canvas.gameObject.AddComponent<MenuPausa>();

        // Art from paused.png: board + three plank buttons (icons baked in).
        Sprite sBoard = Sub("paused_1");   // PAUSED board (title baked in)
        Sprite sCont  = Sub("paused_0");   // back arrow  → resume
        Sprite sSave  = Sub("paused_2");   // floppy      → save
        Sprite sMenu  = Sub("paused_3");   // door        → back to menu

        // Remove any previous pause panel (re-runnable).
        foreach (var t in Object.FindObjectsOfType<Transform>(true))
            if (t != null && t.name == "PainelPausa") Object.DestroyImmediate(t.gameObject);

        // ── Root panel: full-screen dim, on its own top sorting layer ──────────
        RectTransform painel = NewRect("PainelPausa", canvas.transform);
        Stretch(painel, 0, 0, 0, 0);
        Image dim = painel.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.6f);
        var cv = painel.gameObject.AddComponent<Canvas>();
        cv.overrideSorting = true;
        cv.sortingOrder    = 100;                       // above HUD
        painel.gameObject.AddComponent<GraphicRaycaster>();

        // ── Board (PAUSED art) — holds the buttons + volume slider ──────────────
        RectTransform board = NewRect("Board", painel);
        Anchor(board, Mid(), Mid(), Mid(), Vector2.zero, new Vector2(772, 640));
        Image boardImg = board.gameObject.AddComponent<Image>();
        boardImg.sprite = sBoard; boardImg.preserveAspect = true;
        boardImg.color  = sBoard != null ? Color.white : new Color(0.72f, 0.62f, 0.47f);
        if (sBoard == null)   // fallback title if the art isn't found
        {
            var t = NewLabel("Titulo", board, "PAUSED", 48);
            Anchor(t.rectTransform, Mid(), Mid(), Mid(), new Vector2(0, 200), new Vector2(400, 70));
        }

        // ── Plank buttons (icon planks, no text) — left column ──────────────────
        Button bContinuar = BotaoSprite("BotaoContinuar", board, sCont, new Vector2(-150,  70), new Vector2(300, 78));
        Button bSave      = BotaoSprite("BotaoSave",      board, sSave, new Vector2(-150, -20), new Vector2(300, 78));
        Button bMenu      = BotaoSprite("BotaoMenu",      board, sMenu, new Vector2(-150, -110), new Vector2(300, 78));

        // ── Volume slider (replaces the old Settings button) — right side ───────
        TextMeshProUGUI volLbl = NewLabel("VolumeLabel", board, "Volume", 26);
        Anchor(volLbl.rectTransform, Mid(), Mid(), Mid(), new Vector2(185, 5), new Vector2(200, 44));
        volLbl.color = new Color(0.141f, 0.133f, 0.133f);   // #242222
        Slider sld = SliderSimples("SliderVolume", board, new Vector2(185, -45), new Vector2(230, 30));

        // ── Wire the controller (Settings/Quit removed) ─────────────────────────
        menu.painelPausa         = painel.gameObject;
        menu.painelSettings      = null;
        menu.botaoContinuar      = bContinuar;
        menu.botaoSettings       = null;
        menu.botaoSave           = bSave;
        menu.botaoMenu           = bMenu;
        menu.botaoQuit           = null;
        menu.botaoVoltarSettings = null;
        menu.sliderVolume        = sld;

        // Don't open over the minigame windows (read from the player).
        var blk = new List<GameObject>();
        var player = Object.FindObjectOfType<Controla_jogador>(true);
        if (player != null)
        {
            if (player.painelMinijogo  != null) blk.Add(player.painelMinijogo);
            if (player.painelPanquecas != null) blk.Add(player.painelPanquecas);
        }
        menu.bloqueadores = blk.ToArray();

        painel.gameObject.SetActive(false);

        Selection.activeGameObject = painel.gameObject;
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("<color=green>[MenuPausaBuilder]</color> Menu de pausa reconstruído com a arte 'paused': " +
                  "board + 3 planks (Continuar / Guardar / Voltar ao Menu) + slider de volume à direita. " +
                  "Settings e Quit removidos.");
    }

    // Load a sub-sprite from paused.png by name.
    static Sprite Sub(string nome)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(PausedPath))
            if (o is Sprite s && s.name == nome) return s;
        Debug.LogWarning("[MenuPausaBuilder] sprite não encontrado em paused.png: " + nome);
        return null;
    }

    // A button whose graphic is a plank sprite (icon baked in), no text label.
    static Button BotaoSprite(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, Mid(), Mid(), Mid(), pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.type = Image.Type.Simple; img.preserveAspect = true;
        img.color  = sprite != null ? Color.white : new Color(0.5f, 0.35f, 0.2f);
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        return btn;
    }

    // A minimal horizontal Slider (0..1) with background / fill / handle.
    static Slider SliderSimples(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, Mid(), Mid(), Mid(), pos, size);
        var slider = rt.gameObject.AddComponent<Slider>();

        var bgRt = NewRect("Background", rt);
        Stretch(bgRt, 0, 0, 0, 0);
        var bg = bgRt.gameObject.AddComponent<Image>();
        bg.color = new Color(0.30f, 0.22f, 0.14f, 1f);

        var faRt = NewRect("Fill Area", rt);
        Stretch(faRt, 6, 4, 6, 4);
        var fillRt = NewRect("Fill", faRt);
        fillRt.anchorMin = new Vector2(0f, 0f); fillRt.anchorMax = new Vector2(1f, 1f);
        fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
        var fill = fillRt.gameObject.AddComponent<Image>();
        fill.color = new Color(0.55f, 0.78f, 0.42f, 1f);

        var hsaRt = NewRect("Handle Slide Area", rt);
        Stretch(hsaRt, 8, 0, 8, 0);
        var handleRt = NewRect("Handle", hsaRt);
        handleRt.sizeDelta = new Vector2(22, 0);
        handleRt.anchorMin = new Vector2(0f, 0f); handleRt.anchorMax = new Vector2(0f, 1f);
        var handle = handleRt.gameObject.AddComponent<Image>();
        handle.color = new Color(0.96f, 0.93f, 0.85f, 1f);

        slider.fillRect      = fillRt;
        slider.handleRect    = handleRt;
        slider.targetGraphic = handle;
        slider.direction     = Slider.Direction.LeftToRight;
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 1f;
        return slider;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    static Vector2 Mid() => new Vector2(0.5f, 0.5f);

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        return rt;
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

    static Button Botao(string name, Transform parent, string label, Vector2 pos, Color color)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, Mid(), Mid(), Mid(), pos, new Vector2(300, 60));
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        var btn = rt.gameObject.AddComponent<Button>();
        var lbl = NewLabel(name + "_Label", rt, label, 24);
        Stretch(lbl.rectTransform, 0, 0, 0, 0);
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

    static void Stretch(RectTransform rt, float left, float top, float right, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }
}
