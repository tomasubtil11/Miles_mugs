using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  AudioBuilder  (Editor-only)
//  ───────────────────────────
//  Wires every sound in Assets/pf_sons to the game:
//    • Creates a Gestor_Audio object and fills its clip fields (music + SFX).
//    • Sets the player's dialogue voice (millie30) on Gestor_Dialogo.
//    • Sets each DialogoData.voz by matching the character name to its *30 clip.
//    • Sets the two coffee pour sounds (espresso = maquina_cafe, milk = por_leite).
//
//  Run from:  MilesMugs ▸ Build Audio
// ─────────────────────────────────────────────────────────────────────────────

public static class AudioBuilder
{
    const string Pasta = "Assets/pf_sons";

    static AudioClip Clip(string nome) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Pasta}/{nome}.wav");

    // character-name fragment → voice clip
    static readonly (string chave, string ficheiro)[] Vozes =
    {
        ("alien", "alien30"), ("arlindo", "arlindo30"),
        ("camionista", "camionista30"), ("florista", "florista30"),
    };

    [MenuItem("MilesMugs/Build Audio")]
    public static void Build()
    {
        // ── Gestor_Audio (create if missing) ──────────────────────────────────
        var ga = Object.FindObjectOfType<Gestor_Audio>(true);
        if (ga == null)
        {
            var go = new GameObject("Gestor_Audio");
            ga = go.AddComponent<Gestor_Audio>();
        }
        ga.somFundo       = Clip("som_fundo");
        ga.passos         = Clip("passos");
        ga.interacao      = Clip("interacao");
        ga.chaleira       = Clip("chaleira");
        ga.batedeira      = Clip("batedeira");
        ga.maquinaCafe    = Clip("maquina_cafe");
        ga.panquecaCair   = Clip("panqueca_cair");
        ga.panquecaFritar = Clip("panqueca_fritar");
        ga.virarPanqueca  = Clip("virar_panqueca");
        ga.chantilly      = Clip("chantilly");
        ga.porLeite       = Clip("por_leite");
        ga.facaCortar     = Clip("faca_cortar");
        EditorUtility.SetDirty(ga);

        // ── Player voice on the dialogue manager ──────────────────────────────
        var dlg = Object.FindObjectOfType<Gestor_Dialogo>(true);
        if (dlg != null)
        {
            dlg.vozJogador = Clip("millie30");
            EditorUtility.SetDirty(dlg);
        }

        // ── NPC voices on each DialogoData (by character name) ─────────────────
        int vozesOk = 0;
        var relatorio = new System.Collections.Generic.List<string>();
        foreach (var g in AssetDatabase.FindAssets("t:DialogoData"))
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var d    = AssetDatabase.LoadAssetAtPath<DialogoData>(path);
            if (d == null) continue;
            string nome = (d.nomePersonagem ?? "").ToLower();
            foreach (var (chave, ficheiro) in Vozes)
                if (nome.Contains(chave))
                {
                    d.voz = Clip(ficheiro);
                    EditorUtility.SetDirty(d);
                    vozesOk++;
                    relatorio.Add($"  • {d.nomePersonagem} → {ficheiro}");
                    break;
                }
        }

        // ── Coffee pour sounds (espresso vs milk) ─────────────────────────────
        var cafe = Object.FindObjectOfType<Minijogo_cafe>(true);
        if (cafe != null)
        {
            if (cafe.minijogoverterCafe  != null) { cafe.minijogoverterCafe.somVerter  = ga.maquinaCafe; EditorUtility.SetDirty(cafe.minijogoverterCafe); }
            if (cafe.minijogoverterLeite != null) { cafe.minijogoverterLeite.somVerter = ga.porLeite;    EditorUtility.SetDirty(cafe.minijogoverterLeite); }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        Debug.Log("<color=green>[AudioBuilder]</color> Audio wired: background music, footsteps, interaction, " +
                  "machine & minigame SFX, and dialogue voices (random start + loop). " +
                  $"Player voice: {(dlg != null ? "millie30" : "Gestor_Dialogo NOT found")}. " +
                  $"NPC voices set on {vozesOk} DialogoData asset(s):\n" + string.Join("\n", relatorio) +
                  "\n(Any new character dialogue just needs its DialogoData.voz set.)");
    }
}
