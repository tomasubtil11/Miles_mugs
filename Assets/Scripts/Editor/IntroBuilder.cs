using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  IntroBuilder  (Editor-only)
//  ───────────────────────────
//  Builds the New-Game story intro overlay in the gameplay scene: a dark backdrop,
//  a centred image that slides the pairs (1e2, 3e4) up from below, a "Next" button
//  (reusing the menu button sprite), and a full-screen black fade. Wires it all to
//  an IntroCutscene component.
//
//  Run from:  MilesMugs ▸ Build Intro
// ─────────────────────────────────────────────────────────────────────────────

public static class IntroBuilder
{
    [MenuItem("MilesMugs/Build Intro")]
    public static void Build()
    {
        Canvas canvas = null;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { canvas = c; break; }
        if (canvas == null) { Debug.LogError("[IntroBuilder] No Screen-Space-Overlay Canvas found in the scene."); return; }

        // Clean previous build.
        foreach (var n in new[] { "GestorIntro", "PainelIntro", "FadeIntro" })
        {
            var old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        var crt = canvas.GetComponent<RectTransform>();
        float cw = crt.rect.width  > 1f ? crt.rect.width  : 1920f;
        float ch = crt.rect.height > 1f ? crt.rect.height : 1080f;

        // ── Backdrop + image ─────────────────────────────────────────────────
        RectTransform painel = Full("PainelIntro", canvas.transform);
        painel.SetAsLastSibling();
        var fundo = painel.gameObject.AddComponent<Image>();
        fundo.color = new Color(0.07f, 0.06f, 0.08f, 1f);   // opaque — hides gameplay

        // Two side-by-side slots so each illustration of a pair slides in separately.
        Image imagemEsq = NovaImagem("ImagemEsq", painel, new Vector2(-cw * 0.235f, 0f), new Vector2(cw * 0.46f, ch * 0.9f));
        Image imagemDir = NovaImagem("ImagemDir", painel, new Vector2( cw * 0.235f, 0f), new Vector2(cw * 0.46f, ch * 0.9f));

        // ── Next button (reuse the menu button sprite) ───────────────────────
        Sprite sBotao = Spr("botaoo");
        RectTransform bt = NovoRect("BotaoNext", painel);
        bt.anchorMin = bt.anchorMax = bt.pivot = new Vector2(1f, 0f);   // bottom-right
        bt.sizeDelta = new Vector2(240f, 96f);
        bt.anchoredPosition = new Vector2(-48f, 48f);
        var btImg = bt.gameObject.AddComponent<Image>();
        if (sBotao != null) { btImg.sprite = sBotao; btImg.type = Image.Type.Sliced; }
        else btImg.color = new Color(0.2f, 0.16f, 0.12f, 0.95f);
        var botaoNext = bt.gameObject.AddComponent<Button>();
        botaoNext.targetGraphic = btImg;

        var lblRT = NovoRect("Label", bt);
        lblRT.anchorMin = Vector2.zero; lblRT.anchorMax = Vector2.one;
        lblRT.offsetMin = Vector2.zero; lblRT.offsetMax = Vector2.zero;
        var lbl = lblRT.gameObject.AddComponent<TextMeshProUGUI>();
        var font = AchaFonte();
        if (font != null) lbl.font = font;
        lbl.text = "Next";
        lbl.alignment = TextAlignmentOptions.Center;
        lbl.fontSize = 34;
        lbl.color = new Color(0.96f, 0.93f, 0.85f);

        // ── Black fade (separate, survives the panel being hidden) ───────────
        RectTransform fadeRT = Full("FadeIntro", canvas.transform);
        fadeRT.SetAsLastSibling();
        var fade = fadeRT.gameObject.AddComponent<Image>();
        fade.color = new Color(0f, 0f, 0f, 0f);
        fade.raycastTarget = false;

        // ── Controller ───────────────────────────────────────────────────────
        var go = new GameObject("GestorIntro");
        var intro = go.AddComponent<IntroCutscene>();
        intro.painel    = painel.gameObject;
        intro.imagemEsq = imagemEsq;
        intro.imagemDir = imagemDir;
        intro.botaoNext = botaoNext;
        intro.fade      = fade;
        intro.pares     = new[] { Sub("1e2", "1e2_0"), Sub("1e2", "1e2_1"),
                                  Sub("3e4", "3e4_0"), Sub("3e4", "3e4_1") };

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        int ok = 0; foreach (var s in intro.pares) if (s != null) ok++;
        Debug.Log("<color=green>[IntroBuilder]</color> Intro overlay built — pair 1 (1e2_0→1e2_1), pair 2 (3e4_0→3e4_1), " +
                  $"slide-up left-to-right + Next + fade. Illustrations found: {ok}/4. " +
                  "Click New Game in the main menu to play it.");
    }

    static Image NovaImagem(string nome, Transform parent, Vector2 pos, Vector2 size)
    {
        var rt = NovoRect(nome, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        var img = rt.gameObject.AddComponent<Image>();
        img.preserveAspect = true;
        return img;
    }

    static Sprite Sub(string file, string sub)
    {
        foreach (var g in AssetDatabase.FindAssets(file + " t:Sprite"))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(p) != file) continue;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p))
                if (o is Sprite s && s.name == sub) return s;
        }
        return null;
    }

    // ── helpers ──────────────────────────────────────────────────────────────
    static RectTransform Full(string name, Transform parent)
    {
        var rt = NovoRect(name, parent);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    static RectTransform NovoRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    static Sprite Spr(string nome)
    {
        foreach (var g in AssetDatabase.FindAssets(nome + " t:Sprite"))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(p) != nome) continue;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p)) if (o is Sprite s) return s;
        }
        // fallback: first sprite whose file name merely contains the query
        foreach (var g in AssetDatabase.FindAssets(nome + " t:Sprite"))
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)))
                if (o is Sprite s) return s;
        return null;
    }

    static TMP_FontAsset AchaFonte()
    {
        var gs = AssetDatabase.FindAssets("t:TMP_FontAsset");
        return gs.Length > 0 ? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(gs[0])) : null;
    }
}
