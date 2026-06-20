using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  AnimacoesBuilder  (Editor-only)
//  ───────────────────────────────
//  Generates the character animations from the Npcs_animations folder:
//
//   • NPCs  — ONE reusable base controller (NpcBase) with the five states the
//     NPC code plays (Velho_idle / Velho_baixo / Velho_lado / Velho_cima /
//     Velho_sentado). Each character gets an AnimatorOverrideController that
//     swaps in its own clips, so every NPC shares the same state machine but
//     looks like itself. The override is assigned to that character's prefab.
//
//   • Player (millie / "principal") — two controllers, one empty-handed and one
//     holding the tray, each with idle/esq/dir/cima/baixo. Controla_jogador
//     swaps between them when it picks up / drops a drink.
//
//  Sheets are re-sliced into a uniform square grid first so frames don't jitter.
//  Re-runnable. Run from:  MilesMugs ▸ Build Character Animations
// ─────────────────────────────────────────────────────────────────────────────

public static class AnimacoesBuilder
{
    const string Raiz = "Assets/Sprites/NPCS/Npcs_animations/npcs";
    const string Dir  = "Assets/Animacoes/Personagens";

    // NPC state names = exactly what NPCBase.AtualizarAnimacao plays.
    const string S_IDLE = "Velho_idle", S_BAIXO = "Velho_baixo", S_LADO = "Velho_lado",
                 S_LADOE = "Velho_lado_esq", S_CIMA = "Velho_cima", S_SENT = "Velho_sentado";

    // character folder  →  prefab it animates (best-guess; reassign in the Inspector if wrong)
    static readonly (string pasta, string prefab)[] Personagens =
    {
        ("alien",      "Alien"),
        ("arnold",     "Arnold"),
        ("camionista", "Roberto"),
        ("florista",   "Cherrie"),
        ("influencer", "Influencer"),
        ("npc1",       "Cliente_A"),
        ("npc2",       "Cliente_B"),
        ("npc3",       "Cliente_C"),
        ("npc4",       "Cliente_D"),
    };

    [MenuItem("MilesMugs/Build Character Animations")]
    public static void Build()
    {
        if (AssetDatabase.IsValidFolder(Dir)) AssetDatabase.DeleteAsset(Dir);
        if (!AssetDatabase.IsValidFolder("Assets/Animacoes")) AssetDatabase.CreateFolder("Assets", "Animacoes");
        AssetDatabase.CreateFolder("Assets/Animacoes", "Personagens");

        // One FULL AnimatorController per character (same approach as the player's,
        // which animates correctly). AnimatorOverrideControllers were resolving to
        // null at runtime here — full controllers are bulletproof.
        int npcsOk = 0;
        var relatorio = new List<string>();
        RuntimeAnimatorController ovrGenerico = null;   // npc1, used as a fallback
        foreach (var (pasta, prefab) in Personagens)
        {
            string dir = $"{Raiz}/{Pasta(pasta)}";
            Sprite[] frente = Frames(Tex(dir, "frente"));
            Sprite[] ladoD  = Frames(TexLado(dir, false));   // right-facing
            Sprite[] ladoE  = Frames(TexLado(dir, true));    // left-facing (the "_lado-Sheet 1")
            Sprite[] tras    = Frames(Tex(dir, "tras"));
            Sprite[] senta  = Frames(Tex(dir, "senta"));
            if (frente.Length == 0) { relatorio.Add($"  • {pasta}: no 'frente' sheet — skipped."); continue; }

            var idle = Clip($"{pasta}_idle",     new[] { frente[0] }, 1f,  false);
            var bx   = Clip($"{pasta}_baixo",    frente,             10f, true);
            var ld   = Clip($"{pasta}_lado",     ladoD,              10f, true);
            var lde  = Clip($"{pasta}_lado_esq", ladoE.Length > 0 ? ladoE : ladoD, 10f, true);
            var cm   = Clip($"{pasta}_cima",     tras,               10f, true);
            var st   = Clip($"{pasta}_sentado",  senta.Length > 0 ? senta : new[] { frente[0] }, 1f, false);

            var ovr = CtrlComEstados($"Npc_{pasta}",
                new[] { (S_IDLE, idle), (S_BAIXO, bx), (S_LADO, ld),
                        (S_LADOE, lde), (S_CIMA, cm), (S_SENT, st) }, S_IDLE);
            if (pasta == "npc1") ovrGenerico = ovr;

            if (AtribuirAoPrefab(prefab, ovr)) { npcsOk++; relatorio.Add($"  • {pasta} → {prefab}.prefab"); }
            else relatorio.Add($"  • {pasta} → {prefab}.prefab  (prefab/Animator not found)");
        }

        // ── Player (millie / principal): normal + tray controllers ────────────────
        string norm = $"{Raiz}/millie/normal";
        string tab  = $"{Raiz}/millie/tabuleiro";
        var ctrlSem = CtrlJogador("PlayerSemTabuleiro",
            Frames(Tex(norm, "idle")), Frames(Tex(norm, "frente")),
            Frames(Tex(norm, "tras")), Frames(TexLado(norm, false)), Frames(TexLado(norm, true)));
        var ctrlCom = CtrlJogador("PlayerComTabuleiro",
            Frames(Tex(tab, "idle")), Frames(Tex(tab, "frente")),
            Frames(Tex(tab, "tras")), Frames(TexLado(tab, false)), Frames(TexLado(tab, true)));

        var jogador = Object.FindObjectOfType<Controla_jogador>(true);
        bool playerOk = false;
        if (jogador != null && jogador.SpritePlayer != null)
        {
            var animP = jogador.SpritePlayer.GetComponent<Animator>();
            if (animP != null) { animP.runtimeAnimatorController = ctrlSem; EditorUtility.SetDirty(animP); }
            jogador.ctrlSemTabuleiro = ctrlSem;
            jogador.ctrlComTabuleiro = ctrlCom;
            EditorUtility.SetDirty(jogador);
            playerOk = animP != null;
        }

        // Safety net: cover prefabs/scene NPCs not in the map so nothing loads
        // without a controller ("Animator does not have an AnimatorController").
        int extra = 0;
        if (ovrGenerico != null)
        {
            foreach (var nome in new[] { "NPC", "Falante_template" })
                if (AtribuirAoPrefab(nome, ovrGenerico)) extra++;

            foreach (var nb in Object.FindObjectsByType<NPCBase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var a = nb.GetComponent<Animator>();
                if (a != null && a.runtimeAnimatorController == null)
                { a.runtimeAnimatorController = ovrGenerico; EditorUtility.SetDirty(a); extra++; }
            }
            if (jogador != null) EditorSceneManager.MarkSceneDirty(jogador.gameObject.scene);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"<color=green>[AnimacoesBuilder]</color> Built {npcsOk}/{Personagens.Length} full NPC controllers " +
                  $"+ player {(playerOk ? "normal & tray controllers" : "controllers (player Animator NOT found)")}" +
                  $"; {extra} fallback assignment(s) (NPC/Falante_template/scene NPCs).\n" +
                  "character → prefab map (reassign the Animator's controller in the Inspector if a pairing is wrong):\n" +
                  string.Join("\n", relatorio));
    }

    // Some characters are nested one folder deeper (npc3/npc3, npc4/npc4).
    static string Pasta(string p) =>
        AssetDatabase.IsValidFolder($"{Raiz}/{p}/{p}") ? $"{p}/{p}" : p;

    // ── Player controller (idle/esq/dir/cima/baixo); esq mirrors `lado` unless an
    //    explicit left sheet is supplied (the tray set has one). ──────────────────
    static AnimatorController CtrlJogador(string nome, Sprite[] idle, Sprite[] frente,
                                          Sprite[] tras, Sprite[] lado, Sprite[] esquerda)
    {
        var cIdle  = ClipFlip($"{nome}_idle",  idle.Length > 0 ? idle : frente, 8f,  true,  false);
        var cBaixo = ClipFlip($"{nome}_baixo", frente, 10f, true, false);
        var cCima  = ClipFlip($"{nome}_cima",  tras,   10f, true, false);
        var cDir   = ClipFlip($"{nome}_dir",   lado,   10f, true, false);
        var cEsq   = esquerda != null && esquerda.Length > 0
                   ? ClipFlip($"{nome}_esq", esquerda, 10f, true, false)
                   : ClipFlip($"{nome}_esq", lado,     10f, true, true);   // mirror `lado`
        return CtrlComEstados(nome,
            new[] { ("idle", cIdle), ("baixo", cBaixo), ("cima", cCima), ("dir", cDir), ("esq", cEsq) }, "idle");
    }

    // ── Sprite loading ─────────────────────────────────────────────────────────
    // Find the texture in `dir` whose file name contains `chave`, re-slice it into
    // a uniform square grid, and return its path.
    static string Tex(string dir, string chave)
    {
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetDirectoryName(p).Replace('\\', '/') != dir) continue;          // this folder only
            if (Path.GetFileName(p).ToLower().Contains(chave)) { FatiarQuadrado(p); return p; }
        }
        return null;
    }

    // The side sheets come in pairs: "<name>_lado-Sheet" (right) and
    // "<name>_lado-Sheet 1" (left); the tray set uses "lado_tabuleiro" (right) and
    // "esquerda_tabuleiro" (left). Pick the correct one for the requested direction.
    static string TexLado(string dir, bool esquerda)
    {
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetDirectoryName(p).Replace('\\', '/') != dir) continue;
            string fn = Path.GetFileNameWithoutExtension(p).ToLower();
            if (!fn.Contains("lado") && !fn.Contains("esquerda")) continue;
            bool isLeft = fn.Contains("lado-sheet 1") || fn.Contains("esquerda");
            if (esquerda == isLeft) { FatiarQuadrado(p); return p; }
        }
        return null;
    }

    static Sprite[] Frames(string path)
    {
        var list = new List<Sprite>();
        if (path != null)
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Sprite s) list.Add(s);
        list.Sort((a, b) => Idx(a.name).CompareTo(Idx(b.name)));
        return list.ToArray();
    }

    static int Idx(string n)
    {
        int i = n.LastIndexOf('_');
        return (i >= 0 && i < n.Length - 1 && int.TryParse(n.Substring(i + 1), out int v)) ? v : 0;
    }

    // Every character sheet must share one PPU or a character changes size between
    // directions (the user-added "_lado-Sheet 1" left sheets imported at 100 while
    // the rest are 25, which made everyone shrink to a quarter-size when walking left).
    const float PPU = 25f;

    // 1 row × (width/height) square cells, at the shared PPU.
    static void FatiarQuadrado(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null || tex.height <= 0) return;
        int cols = Mathf.Max(1, Mathf.RoundToInt((float)tex.width / tex.height));
        string nome = Path.GetFileNameWithoutExtension(path);

        ti.spritePixelsToUnits = PPU;   // normalise size across all sheets

        if (cols <= 1)
        {
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.SaveAndReimport();
            return;
        }
        int cw = tex.width / cols, h = tex.height;
        var metas = new SpriteMetaData[cols];
        for (int i = 0; i < cols; i++)
            metas[i] = new SpriteMetaData { name = $"{nome}_{i}", rect = new Rect(i * cw, 0, cw, h),
                                            alignment = (int)SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) };
        ti.spriteImportMode = SpriteImportMode.Multiple;
#pragma warning disable 618
        ti.spritesheet = metas;
#pragma warning restore 618
        ti.SaveAndReimport();
    }

    // ── Clips & controllers ────────────────────────────────────────────────────
    static AnimationClip ClipVazio(string nome) => Clip(nome, new Sprite[0], 1f, false);

    static AnimationClip Clip(string nome, Sprite[] frames, float fps, bool loop)
        => ClipFlip(nome, frames, fps, loop, false);

    static AnimationClip ClipFlip(string nome, Sprite[] frames, float fps, bool loop, bool flipX)
    {
        fps = Mathf.Max(1f, fps);
        var clip = new AnimationClip { frameRate = fps };
        var bind = new EditorCurveBinding { path = "", type = typeof(SpriteRenderer), propertyName = "m_Sprite" };
        var keys = new ObjectReferenceKeyframe[Mathf.Max(1, frames.Length)];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        if (frames.Length == 0) keys[0] = new ObjectReferenceKeyframe { time = 0, value = null };
        AnimationUtility.SetObjectReferenceCurve(clip, bind, keys);

        // Mirror left-facing strokes by driving SpriteRenderer.flipX.
        float dur = Mathf.Max(1, frames.Length) / fps;
        clip.SetCurve("", typeof(SpriteRenderer), "m_FlipX", AnimationCurve.Constant(0, dur, flipX ? 1f : 0f));

        var st = AnimationUtility.GetAnimationClipSettings(clip);
        st.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, st);
        AssetDatabase.CreateAsset(clip, $"{Dir}/{nome}.anim");
        return clip;
    }

    static AnimatorController CtrlComEstados(string nome, (string nome, AnimationClip clip)[] estados, string padrao)
    {
        var c  = AnimatorController.CreateAnimatorControllerAtPath($"{Dir}/{nome}.controller");
        var sm = c.layers[0].stateMachine;
        AnimatorState def = null;
        foreach (var (st, clip) in estados)
        {
            var s = sm.AddState(st);
            s.motion = clip;
            if (st == padrao) def = s;
        }
        if (def != null) sm.defaultState = def;
        return c;
    }

    // ── Prefab assignment ──────────────────────────────────────────────────────
    static bool AtribuirAoPrefab(string prefabNome, RuntimeAnimatorController ctrl)
    {
        var guids = AssetDatabase.FindAssets($"{prefabNome} t:Prefab");
        foreach (var g in guids)
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) != prefabNome) continue;

            var root = PrefabUtility.LoadPrefabContents(p);
            var anim = root.GetComponent<Animator>() ?? root.GetComponentInChildren<Animator>(true);
            bool ok = anim != null;
            if (ok) anim.runtimeAnimatorController = ctrl;
            PrefabUtility.SaveAsPrefabAsset(root, p);
            PrefabUtility.UnloadPrefabContents(root);
            return ok;
        }
        return false;
    }
}
