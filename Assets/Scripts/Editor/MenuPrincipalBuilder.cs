using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  MenuPrincipalBuilder  (Editor-only)
//  ───────────────────────────────────
//  Creates the MainMenu scene with background + logo + 4 buttons (New Game /
//  Continue / Options / Quit) using the sprites in Sprites/Menu_principal, wires
//  the MenuPrincipal controller, and registers MainMenu + SampleScene in Build
//  Settings so the scene transitions work.
//
//  Run it from:  MilesMugs ▸ Build Main Menu
//  (Saves any open scene first, then switches to the new MainMenu scene.)
// ─────────────────────────────────────────────────────────────────────────────

public static class MenuPrincipalBuilder
{
    const string Pasta       = "Assets/Sprites/Menu_principal/";
    const string CenaMenu    = "Assets/Scenes/MainMenu.unity";
    const string CenaJogo    = "Assets/Scenes/Cafe.unity";

    [MenuItem("MilesMugs/Build Main Menu")]
    public static void Build()
    {
        Sprite sFundo = LoadSprite(Pasta + "fundo.png");
        Sprite sLogo  = LoadSprite(Pasta + "logotipo.png");
        Sprite sBotao = LoadSprite(Pasta + "botaoo.png");

        // Don't lose work in the scene that's currently open.
        EditorSceneManager.SaveOpenScenes();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // ── Canvas + EventSystem ───────────────────────────────────────────────
        var canvasGO = new GameObject("Canvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        var es = new GameObject("EventSystem", typeof(EventSystem));
        es.AddComponent<InputSystemUIInputModule>();

        var menu = canvasGO.AddComponent<MenuPrincipal>();

        // ── Background ─────────────────────────────────────────────────────────
        Image fundo = NewImage("Fundo", canvasGO.transform, sFundo, Color.white);
        Stretch(fundo.rectTransform, 0, 0, 0, 0);
        if (sFundo == null) fundo.color = new Color(0.55f, 0.42f, 0.32f);   // placeholder tint

        // ── Logo ───────────────────────────────────────────────────────────────
        Image logo = NewImage("Logo", canvasGO.transform, sLogo, Color.white);
        logo.preserveAspect = true;
        Anchor(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
               new Vector2(0, -25), new Vector2(820, 270));
        if (sLogo == null) { logo.color = new Color(0.9f, 0.8f, 0.4f); AddCaption(logo.rectTransform, "Logo"); }

        // ── Buttons ────────────────────────────────────────────────────────────
        Button bNovo  = Botao("BotaoNovoJogo",  canvasGO.transform, sBotao, "New Game", new Vector2(0,  70));
        Button bCont  = Botao("BotaoContinuar", canvasGO.transform, sBotao, "Continue", new Vector2(0, -70));
        Button bOpc   = Botao("BotaoOpcoes",    canvasGO.transform, sBotao, "Options",  new Vector2(0, -210));
        Button bQuit  = Botao("BotaoQuit",      canvasGO.transform, sBotao, "Quit",     new Vector2(0, -350));

        // ── Options sub-panel (hidden) ─────────────────────────────────────────
        RectTransform opc = NewRect("PainelOpcoes", canvasGO.transform);
        Anchor(opc, Mid(), Mid(), Mid(), Vector2.zero, new Vector2(820, 520));
        var obg = opc.gameObject.AddComponent<Image>();
        obg.color = new Color(0.16f, 0.16f, 0.20f, 0.98f);
        TextMeshProUGUI ot = NewLabel("OpcoesTitulo", opc, "Options (placeholder)", 44);
        Anchor(ot.rectTransform, Mid(), Mid(), Mid(), new Vector2(0, 180), new Vector2(700, 80));
        Button bVoltar = Botao("BotaoVoltarOpcoes", opc, sBotao, "Back", new Vector2(0, -180));
        opc.gameObject.SetActive(false);

        // ── Wire the controller ────────────────────────────────────────────────
        menu.nomeCenaJogo      = "Cafe";
        menu.painelOpcoes      = opc.gameObject;
        menu.botaoNovoJogo     = bNovo;
        menu.botaoContinuar    = bCont;
        menu.botaoOpcoes       = bOpc;
        menu.botaoQuit         = bQuit;
        menu.botaoVoltarOpcoes = bVoltar;

        // ── Save + register scenes ─────────────────────────────────────────────
        EditorSceneManager.SaveScene(scene, CenaMenu);
        RegistarCenas();

        Debug.Log("<color=green>[MenuPrincipalBuilder]</color> MainMenu criado em " + CenaMenu +
                  " e adicionado às Build Settings. New Game / Continue carregam Cafe.");
    }

    // ── Build Settings ──────────────────────────────────────────────────────
    static void RegistarCenas()
    {
        var ordem = new List<string> { CenaMenu, CenaJogo };
        var lista = new List<EditorBuildSettingsScene>();
        foreach (var p in ordem)
            if (System.IO.File.Exists(p)) lista.Add(new EditorBuildSettingsScene(p, true));
        foreach (var s in EditorBuildSettings.scenes)
            if (!ordem.Contains(s.path)) lista.Add(s);
        EditorBuildSettings.scenes = lista.ToArray();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    static Sprite LoadSprite(string path)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite s) return s;
        Debug.LogWarning("[MenuPrincipalBuilder] Sprite não encontrado: " + path + " (usando placeholder).");
        return null;
    }

    static Vector2 Mid() => new Vector2(0.5f, 0.5f);

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color  = color;
        return img;
    }

    static TextMeshProUGUI NewLabel(string name, Transform parent, string text, int size)
    {
        var rt = NewRect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.22f, 0.13f, 0.06f, 1f);
        return tmp;
    }

    static Button Botao(string name, Transform parent, Sprite sprite, string label, Vector2 pos)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, Mid(), Mid(), Mid(), pos, new Vector2(470, 125));
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type   = Image.Type.Simple;
        img.color  = sprite != null ? Color.white : new Color(0.55f, 0.40f, 0.28f);
        var btn = rt.gameObject.AddComponent<Button>();
        rt.gameObject.AddComponent<BotaoAnimado>();    // hover-scale + idle bob
        var lbl = NewLabel(name + "_Label", rt, label, 36);
        Stretch(lbl.rectTransform, 20, 18, 20, 18);
        return btn;
    }

    static void AddCaption(RectTransform parent, string text)
    {
        var lbl = NewLabel(parent.name + "_caption", parent, text, 24);
        Stretch(lbl.rectTransform, 4, 4, 4, 4);
        lbl.color = new Color(0, 0, 0, 0.6f);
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
