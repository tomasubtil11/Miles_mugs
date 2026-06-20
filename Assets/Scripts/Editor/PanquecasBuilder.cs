using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  PanquecasBuilder  (Editor-only)
//  ───────────────────────────────
//  Builds the pancake minigame with the REAL art from the panquecas folder and
//  generates Animator Controllers + Animation clips for the moving parts:
//
//    • Phase 1 (Pour)  — animated kitchen background + static batter (massa) +
//                        a reused "Press P to pour" plank button.
//    • Phase 2 (Flip)  — animated background + frying pan with idle / flip clips.
//    • Phase 3 (Topp.) — toppings panel + pancake base + two topping buttons
//                        whose icons come from the toppings folder.
//
//  Also repairs sprites that ship un-sliced (so they don't render): banana and
//  manteiga are forced to Single sprite mode. The batter pour comes as two sheets
//  (massa_panqueca_parte1/parte2), sliced 11 frames each and played as one clip.
//
//  Re-runnable. Run from:  MilesMugs ▸ Build Pancake Menu
// ─────────────────────────────────────────────────────────────────────────────

public static class PanquecasBuilder
{
    const string AnimDir   = "Assets/Animacoes/Panquecas";

    // Batter overlay placement inside the pour panel (preserveAspect keeps it round).
    // Part 1 (ladle pour) and Part 2 (batter settling) are separate images so each can
    // be sized AND positioned independently — there's also a live scale gauge per part.
    // ⚠ These are the ONLY sizes/positions the massa routine touches — nothing else.
    const float MassaFps = 18f;
    static readonly Vector2 MassaP1Tam = new Vector2(450f, 258f);
    static readonly Vector2 MassaP1Pos = new Vector2(0f, -6f);
    static readonly Vector2 MassaP2Tam = new Vector2(450f, 258f);
    static readonly Vector2 MassaP2Pos = new Vector2(0f, -6f);   // "right under" part 1
    // Part 2's first frames still show the ladle — skip them so it starts on batter-only.
    const int MassaP2InicioFrame = 5;
    const string PlacaPath = "Assets/Sprites/fazercafecenas.png"; // shared pour-button plank
    const string PlacaNome = "fazercafecenas_7";
    const string FontGuid  = "0f2707dddae811042b8429d7a7a2a64f";   // Minecraft SDF

    [MenuItem("MilesMugs/Build Pancake Menu")]
    public static void Build()
    {
        Canvas canvas = EscolherCanvas();
        if (canvas == null) { EditorUtility.DisplayDialog("Pancake Builder", "No screen-space Canvas found.", "OK"); return; }

        // ── Re-slice every sheet into a UNIFORM grid (1 row, N equal columns) ──
        // The art ships auto-sliced with tight per-frame crops, so frames vary in
        // size — and a fixed Image + preserveAspect then balloons whichever frame
        // is cropped tightest (that's why the flipped pancake filled the screen).
        // Uniform cells keep every frame the same size, so the content stays put.
        // Counts derived from texture width ÷ native frame width:
        FatiarUniforme("fazerpanquecas_fundo",      4);   // 12800×1800
        // The batter pour now ships as two sheets (parte1 + parte2), 11 equal
        // frames each (21120×1080 ÷ 1920). Sliced uniform, then concatenated in
        // order so the pour animates parte1[0..10] → parte2[0..10] as one clip.
        FatiarUniforme("massa_panqueca_parte1",     11);  // 21120×1080
        FatiarUniforme("massa_panqueca_parte2",     11);  // 21120×1080
        FatiarUniforme("virarpanqueca_fundo",       13);  // 24960×1080
        FatiarUniforme("virarpanqueca_frigideira",  13);  // 24960×1080  (same length as fundo → overlays 1:1)
        FatiarUniforme("chantilly",                 7);   // 22400×1800
        FatiarUniforme("chocolate",                 6);   // 19200×1800
        FatiarUniforme("compota",                   10);  // 32000×1800
        FatiarUniforme("mel",                        20);  // 28800×1080
        ForcarSingle("banana");      // single static topping (3200×1800)
        ForcarSingle("manteiga");    // single static topping (3200×1800)
        AssetDatabase.Refresh();

        // ── Fix the stove/kettle interaction points ───────────────────────────
        // The stove's point sat far left while the kettle's point sat right under
        // the visible stove, so walking to the stove opened the tea menu. Snap each
        // interaction point onto its own machine sprite.
        CorrigirPontos();

        // ── (Re)create the generated-animation folder ─────────────────────────
        if (AssetDatabase.IsValidFolder(AnimDir)) AssetDatabase.DeleteAsset(AnimDir);
        if (!AssetDatabase.IsValidFolder("Assets/Animacoes")) AssetDatabase.CreateFolder("Assets", "Animacoes");
        AssetDatabase.CreateFolder("Assets/Animacoes", "Panquecas");

        // ── Build the animator controllers from the (now uniform) sprite sheets ─
        var ctrlFundoVerter = CtrlSimples("FundoVerter", "verter", Clip("fundo_verter", Frames("fazerpanquecas_fundo"), 8f, true));
        // The batter (Massa Part 1 + Part 2) is set up by CriarMassa — see below.
        var ctrlFundoFlip   = CtrlSimples("FundoFlip",   "loop",   Clip("fundo_flip",   Frames("virarpanqueca_fundo"),  10f, true));
        Sprite[] fri = Frames("virarpanqueca_frigideira");
        var clipIdle = Clip("frigideira_idle", fri.Length > 0 ? new[] { fri[0] } : fri, 1f, false);
        var clipFlip = Clip("frigideira_flip", fri, 14f, false);
        var ctrlFrigideira = CtrlFlip("Frigideira", clipIdle, clipFlip);

        AssetDatabase.SaveAssets();

        var font  = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
        var placa = SubSprite(PlacaPath, PlacaNome);

        // ── Root panel (re-runnable) ──────────────────────────────────────────
        // Destroy EVERY PainelPanquecas in the scene, not just the one directly
        // under this canvas. Older builder versions parented the panel onto the
        // stove point / tea bar (at scale 0.004), and those strays linger — the
        // player can even stay wired to one, so the real panel never opens.
        int removidos = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t != null && t.name == "PainelPanquecas") { Object.DestroyImmediate(t.gameObject); removidos++; }
        }

        RectTransform painel = NewRect("PainelPanquecas", canvas.transform);
        Anchor(painel, Half, Half, Half, Vector2.zero, new Vector2(980, 620));
        painel.gameObject.AddComponent<Image>().color = new Color(0.78f, 0.62f, 0.45f, 1f);

        var mini = painel.gameObject.AddComponent<MinijogoPanquecas>();

        TextMeshProUGUI etapa = NewLabel("TextoEtapa", painel, "Pour the batter", 28, font);
        Anchor(etapa.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
               new Vector2(0, -28), new Vector2(420, 50));

        // Every phase fills the panel below the header; the art carries its own
        // frame, so the layers just stretch edge-to-edge and stay aligned.
        const float topo = 64f;   // header strip height

        // ── PHASE 1 — Pour ────────────────────────────────────────────────────
        // Background (stove + empty pan) with the batter pour animating on top, at
        // the SAME full rect so the batter lands in the pan.
        RectTransform pVerter = NewRect("PainelVerter", painel);
        Stretch(pVerter, 12, topo, 12, 12);
        Image fundoV = FullImage("FundoVerter", pVerter, SpritePrim("fazerpanquecas_fundo"));
        fundoV.gameObject.AddComponent<Animator>().runtimeAnimatorController = ctrlFundoVerter;
        // Batter — the ONLY thing CriarMassa touches (Part 1 + Part 2). It's also the
        // exact same routine the massa-only menu item runs, so the batter can be redone
        // without rebuilding (and resizing) the rest of the panel.
        CriarMassa(mini, pVerter);
        Button btnVerter = PlacaBotao("BotaoVerter", pVerter, placa, font);

        // ── PHASE 2 — Flip ────────────────────────────────────────────────────
        // fundo (stove + flame) and frigideira (pan + flipping pancake) are the
        // same 13-frame animation as two layers — overlay both at the full rect.
        RectTransform pFlip = NewRect("PainelFlip", painel);
        Stretch(pFlip, 12, topo, 12, 12);
        Image fundoF = FullImage("FundoFlip", pFlip, SpritePrim("virarpanqueca_fundo"));
        fundoF.gameObject.AddComponent<Animator>().runtimeAnimatorController = ctrlFundoFlip;
        Image frigideira = FullImage("Frigideira", pFlip, fri.Length > 0 ? fri[0] : null);
        var animFlip = frigideira.gameObject.AddComponent<Animator>();
        animFlip.runtimeAnimatorController = ctrlFrigideira;

        Image trilho = NewBox("Trilho", pFlip, new Color(0.20f, 0.18f, 0.22f, 0.92f), new Vector2(640, 36), new Vector2(0, 70));
        Anchor(trilho.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 96), new Vector2(640, 36));
        Image zona   = NewBox("ZonaAlvo", trilho.rectTransform, new Color(0.3f, 0.85f, 0.4f, 1f), new Vector2(120, 36), Vector2.zero);
        Image marca  = NewBox("Marcador", trilho.rectTransform, new Color(0.95f, 0.3f, 0.3f, 1f), new Vector2(18, 48), Vector2.zero);
        Button btnFlip = TextoBotao("BotaoFlip", pFlip, "FLIP (Space)", new Color(0.85f, 0.6f, 0.3f, 1f), font);
        Anchor(btnFlip.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
               new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(240, 60));

        // ── PHASE 3 — Toppings ────────────────────────────────────────────────
        // Background IS the plated pancake (base_panqueca). Each topping animation
        // sheet is authored to the same framing, so overlaying it at the full rect
        // drops the topping straight onto the pancake. Layers stack per round.
        RectTransform pTop = NewRect("PainelToppings", painel);
        Stretch(pTop, 12, topo, 12, 12);
        FullImage("PancakeBase", pTop, SpritePrim("base_panqueca"));

        const int kRondas = 3;
        var camadas = new Image[kRondas];
        for (int i = 0; i < kRondas; i++)
        {
            var c = FullImage($"CamadaTopping{i}", pTop, null);
            c.enabled = false;
            camadas[i] = c;
        }

        TextMeshProUGUI ronda = NewLabel("TextoRonda", pTop, "Round 1 / 3", 24, font);
        Anchor(ronda.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
               new Vector2(0, -10), new Vector2(300, 40));

        // Buttons use the real topping icons from opcoestoppings (set per-round at
        // runtime from each ToppingArt.icone). The button graphic is invisible but
        // still catches clicks; the icon Image shows the art.
        Image iconA = IconeBotao("BotaoToppingA", pTop, new Vector2(-150, 30), out Button btnA);
        Image iconB = IconeBotao("BotaoToppingB", pTop, new Vector2( 150, 30), out Button btnB);

        // ── Wire the component ────────────────────────────────────────────────
        mini.painelVerter   = pVerter.gameObject;
        mini.painelFlip     = pFlip.gameObject;
        mini.painelToppings = pTop.gameObject;
        mini.animVerter     = fundoV.GetComponent<Animator>();
        mini.botaoVerter    = btnVerter;
        mini.animFlip       = animFlip;
        mini.marcador       = marca.rectTransform;
        mini.trilho         = trilho.rectTransform;
        mini.zonaAlvo       = zona.rectTransform;
        mini.botaoFlip      = btnFlip;
        mini.botaoToppingA  = btnA;
        mini.botaoToppingB  = btnB;
        mini.iconeToppingA  = iconA;
        mini.iconeToppingB  = iconB;
        mini.textoRonda     = ronda;
        mini.textoEtapa     = etapa;
        mini.numeroRondas   = kRondas;
        mini.camadasTopping = camadas;

        // Toppings come straight from the folder — each carries its full frame
        // sequence so it animates onto the pancake when chosen.
        // Round pairings (A / B): chocolate/manteiga, banana/compota, honey(mel)/chantilly.
        mini.toppingsA = new[] { ArtTopping("chocolate"), ArtTopping("banana"),  ArtTopping("mel") };
        mini.toppingsB = new[] { ArtTopping("manteiga"),  ArtTopping("compota"), ArtTopping("chantilly") };

        var jogador = Object.FindObjectOfType<Controla_jogador>(true);
        mini.jogador = jogador;
        if (jogador != null)
        {
            jogador.painelPanquecas   = painel.gameObject;
            jogador.minijogoPanquecas = mini;
            EditorUtility.SetDirty(jogador);
        }
        else Debug.LogWarning("<color=orange>[PanquecasBuilder]</color> No Controla_jogador found — the stove won't open the pancake panel until it's wired.");

        painel.gameObject.SetActive(false);
        EditorUtility.SetDirty(mini);
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Selection.activeGameObject = painel.gameObject;

        Debug.Log("<color=green>[PanquecasBuilder]</color> Pancake minigame built with real art + animators" +
                  (placa != null ? " (pour button reused)." : " — WARNING: plank sprite not found.") +
                  $" Removed {removidos} old PainelPanquecas (incl. strays). " +
                  $"Frigideira frames: {fri.Length}. Toppings animate onto the pancake and stack ({kRondas} layers).");
    }

    // ── Sprite loading (robust to the timestamped folder name) ─────────────────
    static readonly Vector2 Half = new Vector2(0.5f, 0.5f);

    static string CaminhoTextura(string nome)
    {
        foreach (var g in AssetDatabase.FindAssets(nome + " t:Texture2D"))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(p) == nome && p.Contains("panqueca"))
                return p;
        }
        return null;
    }

    static Sprite SpriteUnico(string nome)
    {
        var p = CaminhoTextura(nome);
        return p != null ? AssetDatabase.LoadAssetAtPath<Sprite>(p) : null;
    }

    static Sprite[] Frames(string nome)
    {
        var p = CaminhoTextura(nome);
        var list = new List<Sprite>();
        if (p != null)
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p))
                if (o is Sprite s) list.Add(s);
        list.Sort((a, b) => Idx(a.name).CompareTo(Idx(b.name)));
        return list.ToArray();
    }

    // First sliced frame (for sheets) or the single sprite — used for static fills.
    static Sprite SpritePrim(string nome)
    {
        var f = Frames(nome);
        return f.Length > 0 ? f[0] : SpriteUnico(nome);
    }

    // opcoestoppings.png is the 2×3 sheet of the REAL choose-buttons the user drew.
    // Already correctly sliced (don't re-slice). Verified mapping of cell → topping:
    static readonly Dictionary<string, int> IconeOpcao = new Dictionary<string, int>
    {
        { "compota",   0 }, { "banana",    1 }, { "chantilly", 2 },
        { "mel",       3 }, { "manteiga",  4 }, { "chocolate", 5 },
    };

    // Build a topping's art: every sliced frame (played onto the pancake) plus the
    // button icon (from opcoestoppings, the art the user provided). The fps is tuned
    // so the pour/spread animation runs in ~0.9s regardless of frame count.
    static MinijogoPanquecas.ToppingArt ArtTopping(string nome)
    {
        var frames = Frames(nome);
        if (frames.Length == 0)
        {
            var unico = SpriteUnico(nome);
            frames = unico != null ? new[] { unico } : new Sprite[0];
        }
        Sprite icone = IconeOpcao.TryGetValue(nome, out int idx)
            ? SubSprite(CaminhoTextura("opcoestoppings"), $"opcoestoppings_{idx}")
            : (frames.Length > 0 ? frames[frames.Length - 1] : null);
        float fps = frames.Length > 1 ? Mathf.Clamp(frames.Length / 0.9f, 8f, 30f) : 1f;
        return new MinijogoPanquecas.ToppingArt
        {
            nome   = nome,
            icone  = icone,
            frames = frames,
            fps    = fps,
        };
    }

    static Sprite SubSprite(string path, string nome)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite s && s.name == nome) return s;
        return null;
    }

    static int Idx(string n)
    {
        int i = n.LastIndexOf('_');
        return (i >= 0 && i < n.Length - 1 && int.TryParse(n.Substring(i + 1), out int v)) ? v : 0;
    }

    // Pick the main full-screen UI canvas — NOT a world-space sub-canvas. The
    // kettle's "BarraCha" is a World-Space canvas at scale 0.004; building the
    // panel under it made the whole minigame render tiny/invisible. Prefer the
    // canvas the existing coffee panel already lives on; otherwise take any
    // Screen-Space root canvas.
    static Canvas EscolherCanvas()
    {
        var jogador = Object.FindObjectOfType<Controla_jogador>(true);
        if (jogador != null && jogador.painelMinijogo != null)
        {
            var c = jogador.painelMinijogo.GetComponentInParent<Canvas>(true);
            if (c != null) return c.rootCanvas;
        }

        Canvas melhor = null;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.renderMode == RenderMode.WorldSpace) continue;   // skip the kettle's world-space bar
            var root = c.rootCanvas;
            if (root.renderMode == RenderMode.WorldSpace) continue;
            if (melhor == null) melhor = root;
        }
        return melhor;
    }

    // Snap the stove and kettle interaction points (the "Maquina"-tagged ponto_*
    // objects used for proximity) onto their visible machine sprites, so "walk to
    // the stove, press E" actually opens the stove and not the tea menu.
    static void CorrigirPontos()
    {
        Transform pontoFogao = null, pontoCha = null, visFogao = null, visCha = null;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string n = t.name;
            if      (n.StartsWith("ponto_fog")) pontoFogao = t;   // stove interaction point
            else if (n == "ponto_chaleira")     pontoCha   = t;   // kettle interaction point
            else if (n == "chaleira")           visCha     = t;   // visible kettle
            else if (n.StartsWith("fog"))       visFogao   = t;   // visible stove (not ponto_)
        }

        int movidos = 0;
        if (pontoFogao != null && visFogao != null && AlinharX(pontoFogao, visFogao)) movidos++;
        if (pontoCha   != null && visCha   != null && AlinharX(pontoCha,   visCha))   movidos++;

        Debug.Log("<color=green>[PanquecasBuilder]</color> Stove/kettle hitboxes aligned to their sprites " +
                  $"({movidos} point(s) moved). " +
                  (pontoFogao != null ? $"Stove pt x={pontoFogao.position.x:0.00}. " : "ponto_fogão not found. ") +
                  (pontoCha   != null ? $"Kettle pt x={pontoCha.position.x:0.00}."   : "ponto_chaleira not found."));
    }

    // Move `ponto` to the same world-x as `visual`, keeping its own y/z. Returns
    // true if it actually changed (so re-runs are quiet / idempotent).
    static bool AlinharX(Transform ponto, Transform visual)
    {
        Vector3 wp = ponto.position;
        if (Mathf.Approximately(wp.x, visual.position.x)) return false;
        wp.x = visual.position.x;
        ponto.position = wp;
        EditorUtility.SetDirty(ponto);
        return true;
    }

    static void ForcarSingle(string nome)
    {
        var p = CaminhoTextura(nome);
        if (p == null) return;
        if (AssetImporter.GetAtPath(p) is TextureImporter ti && ti.spriteImportMode != SpriteImportMode.Single)
        {
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.SaveAndReimport();
        }
    }

    // Re-slice a sheet into a UNIFORM grid: 1 row × `colunas` equal, full-height
    // cells named {nome}_0..{nome}_{n-1}. The art ships auto-sliced with tight crops
    // that vary per frame, which makes a fixed Image balloon the most-cropped frame.
    // Equal cells keep every frame the same size so overlays stay aligned 1:1.
    static void FatiarUniforme(string nome, int colunas)
    {
        var p = CaminhoTextura(nome);
        if (p == null) { Debug.LogWarning($"[PanquecasBuilder] FatiarUniforme: '{nome}' not found."); return; }
        if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) return;

        if (colunas <= 1)
        {
            if (ti.spriteImportMode != SpriteImportMode.Single)
            { ti.spriteImportMode = SpriteImportMode.Single; ti.SaveAndReimport(); }
            return;
        }

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        if (tex == null) return;
        int cw = tex.width / colunas;
        int h  = tex.height;

        var metas = new SpriteMetaData[colunas];
        for (int i = 0; i < colunas; i++)
        {
            metas[i] = new SpriteMetaData
            {
                name      = $"{nome}_{i}",
                rect      = new Rect(i * cw, 0, cw, h),
                alignment = (int)SpriteAlignment.Center,
                pivot     = Half,
            };
        }

        ti.spriteImportMode = SpriteImportMode.Multiple;
#pragma warning disable 618
        ti.spritesheet = metas;   // deprecated but the only built-in programmatic grid slicer
#pragma warning restore 618
        ti.SaveAndReimport();
    }

    // ── Animation generation ───────────────────────────────────────────────────
    static AnimationClip Clip(string nome, Sprite[] frames, float fps, bool loop)
    {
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

    static AnimatorController CtrlSimples(string nome, string estado, AnimationClip clip)
    {
        var c  = AnimatorController.CreateAnimatorControllerAtPath($"{AnimDir}/{nome}.controller");
        var sm = c.layers[0].stateMachine;
        var s  = sm.AddState(estado);
        s.motion = clip;
        sm.defaultState = s;
        return c;
    }

    static AnimatorController CtrlFlip(string nome, AnimationClip idle, AnimationClip flip)
    {
        var c  = AnimatorController.CreateAnimatorControllerAtPath($"{AnimDir}/{nome}.controller");
        var sm = c.layers[0].stateMachine;
        var i  = sm.AddState("idle");        i.motion = idle; sm.defaultState = i;
        var ce = sm.AddState("flip_certo");  ce.motion = flip;
        var er = sm.AddState("flip_errado"); er.motion = flip;
        return c;
    }

    // Controller with a static "idle" default state (so nothing autoplays on enable)
    // and a "verter" state holding the pour clip. The minigame plays "verter" on P.
    static AnimatorController CtrlIdleVerter(string nome, AnimationClip idle, AnimationClip verter)
    {
        var c  = AnimatorController.CreateAnimatorControllerAtPath($"{AnimDir}/{nome}.controller");
        var sm = c.layers[0].stateMachine;
        var i  = sm.AddState("idle");   i.motion = idle;   sm.defaultState = i;
        var v  = sm.AddState("verter"); v.motion = verter;
        return c;
    }

    // ── Toppings order — pure data, touches NO objects or sizes ──────────────────
    // Reassigns only the toppingsA / toppingsB arrays on the minigame. Round pairings
    // (A / B): chocolate/manteiga, banana/compota, honey(mel)/chantilly.
    [MenuItem("MilesMugs/Fix Toppings Order (toppings only)")]
    public static void FixToppingsOrder()
    {
        var mini = Object.FindObjectOfType<MinijogoPanquecas>(true);
        if (mini == null) { EditorUtility.DisplayDialog("Toppings", "No MinijogoPanquecas in the open scene.", "OK"); return; }
        mini.toppingsA = new[] { ArtTopping("chocolate"), ArtTopping("banana"),  ArtTopping("mel") };
        mini.toppingsB = new[] { ArtTopping("manteiga"),  ArtTopping("compota"), ArtTopping("chantilly") };
        EditorUtility.SetDirty(mini);
        EditorSceneManager.MarkSceneDirty(mini.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("<color=green>[Toppings]</color> Order set — R1 chocolate/manteiga, R2 banana/compota, " +
                  "R3 honey/chantilly. Only the topping arrays changed; no objects or sizes touched.");
    }

    // ── Batter (Massa) — the ONLY thing the massa-only menu item touches ─────────
    // Rebuild JUST the batter under the pour panel (Part 1 = ladle pour, Part 2 =
    // poured batter) without recreating — or resizing — anything else in the panel.
    [MenuItem("MilesMugs/Fix Pancake Batter (massa only)")]
    public static void FixMassa()
    {
        FatiarUniforme("massa_panqueca_parte1", 11);   // only the two batter sheets
        FatiarUniforme("massa_panqueca_parte2", 11);
        AssetDatabase.Refresh();

        var mini = Object.FindObjectOfType<MinijogoPanquecas>(true);
        if (mini == null) { EditorUtility.DisplayDialog("Massa", "No MinijogoPanquecas in the open scene.", "OK"); return; }
        if (mini.painelVerter == null) { EditorUtility.DisplayDialog("Massa", "MinijogoPanquecas has no 'Painel Verter' wired.", "OK"); return; }
        var pVerter = mini.painelVerter.GetComponent<RectTransform>();
        if (pVerter == null) { EditorUtility.DisplayDialog("Massa", "'Painel Verter' has no RectTransform.", "OK"); return; }

        if (!AssetDatabase.IsValidFolder("Assets/Animacoes")) AssetDatabase.CreateFolder("Assets", "Animacoes");
        if (!AssetDatabase.IsValidFolder(AnimDir))            AssetDatabase.CreateFolder("Assets/Animacoes", "Panquecas");

        CriarMassa(mini, pVerter);

        EditorUtility.SetDirty(mini);
        EditorSceneManager.MarkSceneDirty(mini.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("<color=green>[Massa]</color> Batter rebuilt (Part 1 + Part 2) — ONLY the massa objects were " +
                  $"touched. Part 2 trims its first {MassaP2InicioFrame} ladle frames; it starts under Part 1 on " +
                  "Part 1's 2nd-to-last frame. No autoplay (plays on P / click).");
    }

    // Sets up ONLY the batter (Massa Part 1 + Part 2) under `pVerter` and wires it into
    // the minigame. Does not create or modify any other panel element. Each Part has an
    // Animator with an "idle" default state (so nothing autoplays) and a "verter" pour
    // state. Part 2 renders UNDER Part 1 and uses only the batter-only frames.
    static void CriarMassa(MinijogoPanquecas mini, RectTransform pVerter)
    {
        foreach (var n in new[] { "Massa", "MassaParte1", "MassaParte2" })
        {
            var t = pVerter.Find(n);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        Sprite[] p1     = Frames("massa_panqueca_parte1");
        Sprite[] p2full = Frames("massa_panqueca_parte2");
        int ini = Mathf.Clamp(MassaP2InicioFrame, 0, Mathf.Max(0, p2full.Length - 1));
        Sprite[] p2 = new Sprite[Mathf.Max(0, p2full.Length - ini)];
        System.Array.Copy(p2full, ini, p2, 0, p2.Length);

        // Recreate only the massa animation assets (delete old ones first, no pile-up).
        foreach (var a in new[] { "MassaParte1.controller", "MassaParte2.controller",
                                  "massa_p1_idle.anim", "massa_p1_verter.anim",
                                  "massa_p2_idle.anim", "massa_p2_verter.anim" })
        {
            string path = $"{AnimDir}/{a}";
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
        }
        var ctrlP1 = CtrlIdleVerter("MassaParte1",
            Clip("massa_p1_idle",   p1.Length > 0 ? new[] { p1[0] } : p1, 1f, false),
            Clip("massa_p1_verter", p1, MassaFps, false));
        var ctrlP2 = CtrlIdleVerter("MassaParte2",
            Clip("massa_p2_idle",   p2.Length > 0 ? new[] { p2[0] } : p2, 1f, false),
            Clip("massa_p2_verter", p2, MassaFps, false));

        Image massaP1 = NewImage("MassaParte1", pVerter, MassaP1Tam, MassaP1Pos, p1.Length > 0 ? p1[0] : null);
        Image massaP2 = NewImage("MassaParte2", pVerter, MassaP2Tam, MassaP2Pos, p2.Length > 0 ? p2[0] : null);
        massaP1.gameObject.AddComponent<Animator>().runtimeAnimatorController = ctrlP1;
        massaP2.gameObject.AddComponent<Animator>().runtimeAnimatorController = ctrlP2;

        // Part 2 sits UNDER Part 1, both just above the background (button stays on top).
        var fundo = pVerter.Find("FundoVerter");
        int baseIdx = fundo != null ? fundo.GetSiblingIndex() : 0;
        massaP2.transform.SetSiblingIndex(baseIdx + 1);
        massaP1.transform.SetSiblingIndex(baseIdx + 2);

        mini.massaParte1   = massaP1;
        mini.massaParte2   = massaP2;
        mini.animMassaP1   = massaP1.GetComponent<Animator>();
        mini.animMassaP2   = massaP2.GetComponent<Animator>();
        mini.duracaoParte1 = Mathf.Max(0, p1.Length - 2) / MassaFps;   // → Part 1's 2nd-to-last frame
        mini.duracaoParte2 = Mathf.Max(1, p2.Length) / MassaFps;
        mini.sobreposicaoParte1 = 2f / MassaFps;                        // brief ladle overlap
    }

    // ── UI helpers ─────────────────────────────────────────────────────────────
    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        return rt;
    }

    static Image FullImage(string name, Transform parent, Sprite sprite)
    {
        var rt = NewRect(name, parent);
        Stretch(rt, 0, 0, 0, 0);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.color = Color.white; img.raycastTarget = false;
        return img;
    }

    static Image NewImage(string name, Transform parent, Vector2 size, Vector2 pos, Sprite sprite)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, Half, Half, Half, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.color = Color.white; img.preserveAspect = true; img.raycastTarget = false;
        return img;
    }

    static Image NewBox(string name, Transform parent, Color color, Vector2 size, Vector2 pos)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, Half, Half, Half, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static TextMeshProUGUI NewLabel(string name, Transform parent, string text, int size, TMP_FontAsset font)
    {
        var rt = NewRect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text; tmp.fontSize = size; tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.15f, 0.1f, 0.05f, 1f);
        return tmp;
    }

    static Button TextoBotao(string name, Transform parent, string label, Color color, TMP_FontAsset font)
    {
        var rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        if (!string.IsNullOrEmpty(label))
        {
            var lbl = NewLabel(name + "_Label", rt, label, 22, font);
            Stretch(lbl.rectTransform, 0, 0, 0, 0);
            lbl.color = Color.white;
        }
        return btn;
    }

    // Reused "Press P to pour" plank button (matches espresso / cappuccino).
    static Button PlacaBotao(string name, Transform parent, Sprite placa, TMP_FontAsset font)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
               new Vector2(0, 16), new Vector2(877f, 172f));
        rt.localScale = new Vector3(0.45f, 0.45f, 1f);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = placa; img.color = Color.white; img.preserveAspect = true;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var lbl = NewLabel(name + "_Label", rt, "Press P to pour", 60, font);
        Stretch(lbl.rectTransform, 0, 0, 0, 0);
        lbl.color = new Color(0.96f, 0.93f, 0.85f);
        return btn;
    }

    // A topping choose-button that shows an icon from opcoestoppings. The button's
    // own graphic is transparent (but still catches clicks); a child Image draws the
    // icon (set per-round at runtime from each ToppingArt.icone). Returns the icon.
    static Image IconeBotao(string name, Transform parent, Vector2 pos, out Button btn)
    {
        var rt = NewRect(name, parent);
        Anchor(rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
               new Vector2(pos.x, pos.y), new Vector2(150, 150));
        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0f);   // invisible, still raycasts for clicks
        btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;

        var iconRt = NewRect(name + "_Icon", rt);
        Stretch(iconRt, 6, 6, 6, 6);
        var icon = iconRt.gameObject.AddComponent<Image>();
        icon.color = Color.white; icon.preserveAspect = true; icon.raycastTarget = false;
        return icon;
    }

    static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot; rt.sizeDelta = size; rt.anchoredPosition = pos;
    }

    static void Stretch(RectTransform rt, float left, float top, float right, float bottom)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = Half;
        rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
    }
}
