using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  BatidosBuilder  (Editor-only)
//  ─────────────────────────────
//  Builds the smoothie (batido) minigame from the art in the "batidos" folder and
//  generates the Animators that drive the board through every step:
//
//    • Selection screen (escolher_batido) with banana / berry pick buttons.
//    • Step backdrop (fundo_batidos) hosting one board Image that plays, by name:
//        descascar → corte0..corteN → liquidificar → pronto
//      via one AnimatorController per smoothie.
//    • A Done button (Pronto phase) and an always-present X to leave.
//
//  Panel size matches the coffee panel (1050×700). Re-runnable.
//  Run from:  MilesMugs ▸ Build Smoothie Menu
// ─────────────────────────────────────────────────────────────────────────────

public static class BatidosBuilder
{
    const string AnimDir  = "Assets/Animacoes/Batidos";
    const string FontGuid = "0f2707dddae811042b8429d7a7a2a64f";   // Minecraft SDF
    static readonly Vector2 Half = new Vector2(0.5f, 0.5f);

    const float DurDescascar    = 1.3f;
    const float DurLiquidificar = 1.6f;

    [MenuItem("MilesMugs/Build Smoothie Menu")]
    public static void Build()
    {
        Canvas canvas = EscolherCanvas();
        if (canvas == null) { EditorUtility.DisplayDialog("Smoothie Builder", "No screen-space Canvas found.", "OK"); return; }

        // ── Generated-animation folder ────────────────────────────────────────
        if (AssetDatabase.IsValidFolder(AnimDir)) AssetDatabase.DeleteAsset(AnimDir);
        if (!AssetDatabase.IsValidFolder("Assets/Animacoes")) AssetDatabase.CreateFolder("Assets", "Animacoes");
        AssetDatabase.CreateFolder("Assets/Animacoes", "Batidos");

        // ── Build the two controllers (one per smoothie) ──────────────────────
        var ctrlBanana  = ConstruirControlador("Banana", "cortar_banana", "banana_liquidificadort",
                                                "ready_banana", "descascar_banana");
        var ctrlMorango = ConstruirControlador("Morango", "cortar_morangos", "morangos_liquidificador",
                                                "ready_frutosv", null);
        AssetDatabase.SaveAssets();

        Sprite[] facaFrames = Frames("cortar_banana");
        Sprite   facaSprite = facaFrames.Length > 0 ? facaFrames[0] : null;   // _0 is the knife
        Sprite   tabuaDefault = Board("cortar_banana", 0);                    // first board state
        var font  = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));

        // ── Root panel (re-runnable) ──────────────────────────────────────────
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t != null && t.name == "PainelBatidos") Object.DestroyImmediate(t.gameObject);

        RectTransform painel = NewRect("PainelBatidos", canvas.transform);
        Anchor(painel, Half, Half, Half, Vector2.zero, new Vector2(1050, 700));   // matches the coffee panel
        var mini = painel.gameObject.AddComponent<MinijogoBatidos>();

        // ── Selection screen ──────────────────────────────────────────────────
        RectTransform tSel = NewRect("TelaSelecao", painel);
        Stretch(tSel, 0, 0, 0, 0);
        Fundo("FundoSelecao", tSel, Prim("escolher_batido"));
        Button btBanana = BotaoInvisivel("BotaoBanana", tSel, new Vector2(0.33f, 0.135f), new Vector2(300, 90));
        Button btBerry  = BotaoInvisivel("BotaoBerry",  tSel, new Vector2(0.67f, 0.135f), new Vector2(300, 90));

        // ── Step screen ───────────────────────────────────────────────────────
        RectTransform tPas = NewRect("TelaPassos", painel);
        Stretch(tPas, 0, 0, 0, 0);
        Fundo("FundoPassos", tPas, Prim("fundo_batidos"));

        // Board / action area — fills the whole panel (the cutting scene IS the
        // screen, like the selection art and the coffee panel).
        RectTransform tabuaRT = NewRect("Tabua", tPas);
        Stretch(tabuaRT, 0, 0, 0, 0);
        var tabua = tabuaRT.gameObject.AddComponent<Image>();
        tabua.sprite = tabuaDefault; tabua.color = Color.white; tabua.raycastTarget = false; tabua.preserveAspect = false;
        var animTabua = tabuaRT.gameObject.AddComponent<Animator>();
        animTabua.runtimeAnimatorController = ctrlBanana;   // default; swapped at runtime per choice

        // Knife cursor (follows the mouse while slicing).
        RectTransform facaRT = NewRect("Faca", tPas);
        Anchor(facaRT, Half, Half, new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(46, 150));
        var faca = facaRT.gameObject.AddComponent<Image>();
        faca.sprite = facaSprite; faca.color = Color.white; faca.raycastTarget = false;
        faca.preserveAspect = true; faca.enabled = false;

        // Done button (shown only in the Pronto phase).
        RectTransform grpDone = NewRect("GrupoDone", tPas);
        Anchor(grpDone, new Vector2(0.635f, 0f), new Vector2(0.635f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(280, 84));
        Button btDone = TextoBotao("BotaoDone", grpDone, "Done", new Color(0.30f, 0.72f, 0.40f, 1f), font);
        Stretch(btDone.GetComponent<RectTransform>(), 0, 0, 0, 0);
        grpDone.gameObject.SetActive(false);

        // ── X button (always on top) ──────────────────────────────────────────
        Button btX = TextoBotao("BotaoFechar", painel, "X", new Color(0.75f, 0.28f, 0.26f, 1f), font);
        Anchor(btX.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
               new Vector2(-14, -14), new Vector2(54, 54));

        // ── Wire the controller ───────────────────────────────────────────────
        mini.telaSelecao    = tSel.gameObject;
        mini.telaPassos     = tPas.gameObject;
        mini.botaoBanana    = btBanana;
        mini.botaoBerry     = btBerry;
        mini.tabua          = tabua;
        mini.animTabua      = animTabua;
        mini.ctrlBanana     = ctrlBanana;
        mini.ctrlMorango    = ctrlMorango;
        mini.faca           = faca;
        mini.grupoBotaoDone = grpDone.gameObject;
        mini.botaoDone      = btDone;
        mini.botaoFechar    = btX;
        mini.numCortes      = 3;
        mini.fracaoCorte    = 0.30f;
        mini.toleranciaX    = 0.16f;
        // Dashed-line X positions read from the art (fractions of the board width).
        mini.linhasBananaX  = new[] { 0.36f, 0.51f, 0.66f };
        mini.linhasMorangoX = new[] { 0.22f, 0.51f, 0.72f };
        mini.duracaoDescascar    = DurDescascar;
        mini.duracaoLiquidificar = DurLiquidificar;

        var jogador = Object.FindObjectOfType<Controla_jogador>(true);
        mini.jogador = jogador;
        if (jogador != null)
        {
            jogador.painelBatidos   = painel.gameObject;
            jogador.minijogoBatidos = mini;
            EditorUtility.SetDirty(jogador);
        }
        else Debug.LogWarning("<color=orange>[BatidosBuilder]</color> No Controla_jogador found — the blender won't open the smoothie panel until it's wired.");

        painel.gameObject.SetActive(false);
        EditorUtility.SetDirty(mini);
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Selection.activeGameObject = painel.gameObject;

        Debug.Log("<color=green>[BatidosBuilder]</color> Smoothie minigame built (selection → peel → slice → blend → done). " +
                  "Tune the dashed-line X positions on MinijogoBatidos if the cuts don't land on the art.");
    }

    // ── Controller: descascar / corte0..3 / liquidificar / pronto, played by name ─
    static AnimatorController ConstruirControlador(string nome, string sheetCortar, string sheetBlend,
                                                   string ready, string sheetDescascar)
    {
        var estados = new List<(string, AnimationClip)>();

        if (!string.IsNullOrEmpty(sheetDescascar))
        {
            Sprite[] peel = Frames(sheetDescascar);
            estados.Add(("descascar", Clip($"{nome}_descascar", peel, peel.Length / DurDescascar, false)));
        }

        // 4 board states (whole + 3 cuts) — single-frame clips swapped per cut.
        for (int i = 0; i <= 3; i++)
        {
            Sprite b = Board(sheetCortar, i);
            estados.Add(($"corte{i}", Clip($"{nome}_corte{i}", b != null ? new[] { b } : new Sprite[0], 1f, false)));
        }

        Sprite[] blend = Frames(sheetBlend);
        estados.Add(("liquidificar", Clip($"{nome}_liquidificar", blend, blend.Length / DurLiquidificar, false)));

        Sprite pronto = Prim(ready);
        estados.Add(("pronto", Clip($"{nome}_pronto", pronto != null ? new[] { pronto } : new Sprite[0], 1f, false)));

        var c  = AnimatorController.CreateAnimatorControllerAtPath($"{AnimDir}/Batido{nome}.controller");
        var sm = c.layers[0].stateMachine;
        AnimatorState defState = null;
        foreach (var (st, clip) in estados)
        {
            var s = sm.AddState(st);
            s.motion = clip;
            if (st == "corte0") defState = s;
        }
        if (defState != null) sm.defaultState = defState;
        return c;
    }

    // ── Sprite loading (batidos folder, timestamped name) ──────────────────────
    static string TexPath(string nome)
    {
        foreach (var g in AssetDatabase.FindAssets(nome + " t:Texture2D"))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) == nome && p.Contains("batido")) return p;
        }
        return null;
    }

    static Sprite[] Frames(string nome)
    {
        var p = TexPath(nome);
        var list = new List<Sprite>();
        if (p != null)
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p))
                if (o is Sprite s) list.Add(s);
        list.Sort((a, b) => Idx(a.name).CompareTo(Idx(b.name)));
        return list.ToArray();
    }

    static Sprite Prim(string nome)
    {
        var f = Frames(nome);
        return f.Length > 0 ? f[0] : null;
    }

    // Board state `n` of a cortar_* sheet. Cells alternate knife(even)/board(odd),
    // so board n lives at sub-sprite index 2n+1.
    static Sprite Board(string sheet, int n)
    {
        var f = Frames(sheet);
        int idx = 2 * n + 1;
        return idx < f.Length ? f[idx] : (f.Length > 0 ? f[f.Length - 1] : null);
    }

    static int Idx(string n)
    {
        int i = n.LastIndexOf('_');
        return (i >= 0 && i < n.Length - 1 && int.TryParse(n.Substring(i + 1), out int v)) ? v : 0;
    }

    // ── Animation clip (drives the board Image's sprite) ───────────────────────
    static AnimationClip Clip(string nome, Sprite[] frames, float fps, bool loop)
    {
        fps = Mathf.Max(1f, fps);
        var clip = new AnimationClip { frameRate = fps };
        var bind = new EditorCurveBinding { path = "", type = typeof(Image), propertyName = "m_Sprite" };
        var keys = new ObjectReferenceKeyframe[Mathf.Max(1, frames.Length)];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        if (frames.Length == 0) keys[0] = new ObjectReferenceKeyframe { time = 0, value = null };
        AnimationUtility.SetObjectReferenceCurve(clip, bind, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, $"{AnimDir}/{nome}.anim");
        return clip;
    }

    // ── Canvas pick (skip world-space sub-canvases) ────────────────────────────
    static Canvas EscolherCanvas()
    {
        var jogador = Object.FindObjectOfType<Controla_jogador>(true);
        if (jogador != null && jogador.painelMinijogo != null)
        {
            var c = jogador.painelMinijogo.GetComponentInParent<Canvas>(true);
            if (c != null && c.rootCanvas.renderMode != RenderMode.WorldSpace) return c.rootCanvas;
        }
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var root = c.rootCanvas;
            if (root.renderMode != RenderMode.WorldSpace) return root;
        }
        return null;
    }

    // ── UI helpers ─────────────────────────────────────────────────────────────
    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        int ui = LayerMask.NameToLayer("UI");
        go.layer = ui >= 0 ? ui : 0;
        return rt;
    }

    static Image Fundo(string name, Transform parent, Sprite sprite)
    {
        var rt = NewRect(name, parent);
        Stretch(rt, 0, 0, 0, 0);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.color = Color.white; img.raycastTarget = true;   // blocks clicks behind
        img.preserveAspect = false;
        return img;
    }

    static Button BotaoInvisivel(string name, Transform parent, Vector2 anchor, Vector2 size)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, anchor, anchor, Half, Vector2.zero, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(1, 1, 1, 0);   // invisible but still raycasts
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        return btn;
    }

    static Button TextoBotao(string name, Transform parent, string label, Color color, TMP_FontAsset font)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, Half, Half, Half, Vector2.zero, new Vector2(120, 60));
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var lbl = NewRect(name + "_Label", rt).gameObject.AddComponent<TextMeshProUGUI>();
        Stretch(lbl.rectTransform, 0, 0, 0, 0);
        if (font != null) lbl.font = font;
        lbl.text = label; lbl.fontSize = 30; lbl.alignment = TextAlignmentOptions.Center; lbl.color = Color.white;
        return btn;
    }

    static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot; rt.sizeDelta = size; rt.anchoredPosition = pos;
    }

    static void Stretch(RectTransform rt, float l, float t, float r, float b)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = Half;
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
    }
}
