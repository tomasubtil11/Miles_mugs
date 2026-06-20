using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  MinijogoMochaBuilder  (Editor-only)
//  ───────────────────────────────────
//  Builds PainelMocha — a single Image (masked to the panel so it fills the
//  window) plus a wooden "Press P" button reusing the same plank sprite as the
//  espresso/cappuccino pour button (BotaoPour → fazercafecenas_7) — and wires a
//  MinijogoMocha that plays the four build animations (tirar → natas →
//  chantilly → chocolate) loaded from the Mocha sprite sheets.
//
//  Per-clip scale/offset defaults keep the cup the same size across all four
//  sheets (tirar/natas are short frames; chantilly/chocolate are ~1.85× taller),
//  so the later parts no longer shrink and sink down leaving empty space.
//
//  Re-runnable: rebuilds PainelMocha from scratch each time.
//
//  Run from:  MilesMugs ▸ Build Mocha Sequence
// ─────────────────────────────────────────────────────────────────────────────

public static class MinijogoMochaBuilder
{
    const string FontGuid = "0f2707dddae811042b8429d7a7a2a64f"; // Minecraft SDF

    const string TirarPath     = "Assets/Sprites/Mocha/tirar_mocha-Sheet.png";
    const string NatasPath     = "Assets/Sprites/Mocha/natas_mocha-Sheet.png";
    // The "(1)" versions are pre-cut to sit right on the panel (dispensers overhang
    // the border) and need no scale tweak — see the neutral ajustes below.
    const string ChantillyPath = "Assets/Sprites/Mocha/chantilly_mocha(1).png";
    const string ChocolatePath = "Assets/Sprites/Mocha/chocolate_mocha(1).png";

    // The wooden pour-button plank shared with the espresso/cappuccino step.
    const string PlacaPath = "Assets/Sprites/fazercafecenas.png";
    const string PlacaNome = "fazercafecenas_7";

    [MenuItem("MilesMugs/Build Mocha Sequence")]
    public static void Build()
    {
        var cafe = Object.FindObjectOfType<Minijogo_cafe>(true);
        if (cafe == null) { EditorUtility.DisplayDialog("Mocha", "No Minijogo_cafe in the scene.", "OK"); return; }
        if (cafe.painelCafe == null)
        { EditorUtility.DisplayDialog("Mocha", "Minijogo_cafe.painelCafe is not set — needed to place the mocha panel.", "OK"); return; }

        var refCafe   = (RectTransform)cafe.painelCafe.transform;
        Transform pai = refCafe.parent;

        // Re-runnable: clear any previous panel.
        var antigo = pai.Find("PainelMocha");
        if (antigo != null) Object.DestroyImmediate(antigo.gameObject);

        // ── Panel (clone the espresso panel's placement) ──────────────────────
        RectTransform painel = NovoRect("PainelMocha", pai);
        painel.anchorMin        = refCafe.anchorMin;
        painel.anchorMax        = refCafe.anchorMax;
        painel.pivot            = refCafe.pivot;
        painel.anchoredPosition = refCafe.anchoredPosition;
        painel.sizeDelta        = refCafe.sizeDelta;
        painel.localScale       = refCafe.localScale;
        painel.SetSiblingIndex(refCafe.GetSiblingIndex() + 1);
        // Clip the (scaled-up) image to the panel so it fills the window cleanly.
        painel.gameObject.AddComponent<RectMask2D>();

        // ── The image the frames play into (fills the panel, keeps aspect) ────
        RectTransform imgRt = NovoRect("ImagemMocha", painel);
        Esticar(imgRt);
        var imagem = imgRt.gameObject.AddComponent<Image>();
        imagem.color          = Color.white;
        imagem.preserveAspect = true;
        imagem.raycastTarget  = false;

        // ── "Press P" button (reuse the espresso plank sprite) ────────────────
        var font  = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
        var placa = CarregarSubSprite(PlacaPath, PlacaNome);

        RectTransform botaoRt = NovoRect("BotaoPourMocha", painel);
        botaoRt.anchorMin        = new Vector2(0.5f, 0f);
        botaoRt.anchorMax        = new Vector2(0.5f, 0f);
        botaoRt.pivot            = new Vector2(0.5f, 0f);
        botaoRt.anchoredPosition = new Vector2(0f, 50f);
        botaoRt.sizeDelta        = new Vector2(876.9999f, 172f);
        botaoRt.localScale       = new Vector3(0.5f, 0.5f, 1f);
        var botaoImg = botaoRt.gameObject.AddComponent<Image>();
        botaoImg.sprite         = placa;
        botaoImg.color          = Color.white;
        botaoImg.preserveAspect = true;
        var botao = botaoRt.gameObject.AddComponent<Button>();
        botao.targetGraphic = botaoImg;

        RectTransform lblRt = NovoRect("Text (TMP)", botaoRt);
        Esticar(lblRt);
        var lbl = lblRt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) lbl.font = font;
        lbl.text             = "Press P";
        lbl.alignment        = TextAlignmentOptions.Center;
        lbl.enableAutoSizing = true;
        lbl.fontSizeMin      = 10;
        lbl.fontSizeMax      = 90;
        lbl.color            = new Color(0.96f, 0.93f, 0.85f);
        lbl.raycastTarget    = false;

        // ── Component + wiring ────────────────────────────────────────────────
        var mocha = painel.gameObject.AddComponent<MinijogoMocha>();
        mocha.imagem       = imagem;
        mocha.prompt       = botaoRt.gameObject;
        mocha.botao        = botao;
        mocha.minijogoCafe = cafe;

        // Generate ONE Unity AnimationClip with the whole build (tirar → natas →
        // chantilly → chocolate, with the inter-step pauses baked in as held frames),
        // non-looping so it cleanly holds the finished mocha — then drive it with an
        // Animator. Replaces the old hand-rolled frame-by-frame coroutine.
        const float fps = 12f, atraso = 0.8f;
        Sprite[][] fases =
        {
            CarregarFrames(TirarPath),
            CarregarFrames(NatasPath),
            CarregarFrames(ChantillyPath),
            CarregarFrames(ChocolatePath),
        };
        mocha.animador     = GerarAnimator(imgRt.gameObject, fases, fps, atraso, out float duracao);
        mocha.estado       = "mocha";
        mocha.duracaoTotal = duracao;

        cafe.painelMocha   = painel.gameObject;
        cafe.minijogoMocha = mocha;

        painel.gameObject.SetActive(false);

        EditorUtility.SetDirty(cafe);
        EditorUtility.SetDirty(mocha);
        EditorSceneManager.MarkSceneDirty(cafe.gameObject.scene);
        Selection.activeGameObject = painel.gameObject;

        Debug.Log($"<color=green>[MinijogoMochaBuilder]</color> PainelMocha built — clip 'mocha_completo' generated " +
                  $"(frames: tirar {Len(fases[0])}, natas {Len(fases[1])}, chantilly {Len(fases[2])}, chocolate {Len(fases[3])}; " +
                  $"length {mocha.duracaoTotal:F2}s, non-looping) + Animator wired; " +
                  (placa != null ? "pour button wired." : "WARNING: plank sprite not found."));
    }

    // ── Generate the mocha clip + controller, add an Animator to the image ────
    static Animator GerarAnimator(GameObject imgGO, Sprite[][] fases, float fps, float atraso, out float duracao)
    {
        const string raiz = "Assets/Animacoes";
        const string dir  = raiz + "/Mocha";
        if (!AssetDatabase.IsValidFolder(raiz)) AssetDatabase.CreateFolder("Assets", "Animacoes");
        if (!AssetDatabase.IsValidFolder(dir))  AssetDatabase.CreateFolder(raiz, "Mocha");

        float dt = fps > 0f ? 1f / fps : 0.08f;
        var keys = new List<ObjectReferenceKeyframe>();
        float t = 0f;
        for (int p = 0; p < fases.Length; p++)
        {
            var frames = fases[p];
            if (frames == null || frames.Length == 0) continue;
            foreach (var fr in frames)
            {
                keys.Add(new ObjectReferenceKeyframe { time = t, value = fr });
                t += dt;
            }
            // hold the phase's last frame as a pause before the next (not after the last)
            if (p < fases.Length - 1) t += Mathf.Max(0f, atraso - dt);
        }
        duracao = t;

        // Sprite-swap clip on the Image's m_Sprite, non-looping (holds the last frame).
        var clip = new AnimationClip { frameRate = fps };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string clipPath = dir + "/mocha_completo.anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (existing != null) { EditorUtility.CopySerialized(clip, existing); clip = existing; EditorUtility.SetDirty(clip); }
        else AssetDatabase.CreateAsset(clip, clipPath);

        string ctrlPath = dir + "/Mocha.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        var state = ctrl.layers[0].stateMachine.AddState("mocha");
        state.motion = clip;
        ctrl.layers[0].stateMachine.defaultState = state;

        var anim = imgGO.GetComponent<Animator>();
        if (anim == null) anim = imgGO.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        AssetDatabase.SaveAssets();
        return anim;
    }

    // ── Frame loading: all sub-sprites of a sheet, sorted by trailing index ──
    static Sprite[] CarregarFrames(string path)
    {
        var sprites = new List<Sprite>();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite s) sprites.Add(s);

        sprites.Sort((a, b) => IndiceDoNome(a.name).CompareTo(IndiceDoNome(b.name)));
        return sprites.ToArray();
    }

    static Sprite CarregarSubSprite(string path, string nome)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite s && s.name == nome) return s;
        return null;
    }

    // Parse the integer after the final '_' (e.g. "tirar_mocha-Sheet_10" → 10).
    static int IndiceDoNome(string nome)
    {
        int corte = nome.LastIndexOf('_');
        if (corte >= 0 && corte < nome.Length - 1 &&
            int.TryParse(nome.Substring(corte + 1), out int n))
            return n;
        return 0;
    }

    static int Len(Sprite[] a) => a != null ? a.Length : 0;

    // ── UI helpers ────────────────────────────────────────────────────────────
    static RectTransform NovoRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        return rt;
    }

    static void Esticar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
}
