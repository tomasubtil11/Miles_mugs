using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  AlinharHitboxes  (Editor-only)
//  ──────────────────────────────
//  Snaps every interaction point ("ponto_<nome>") onto the visible object it
//  belongs to ("<nome>"), in WORLD space. The floating "E" prompt and the
//  proximity check both use the point's position (see Controla_jogador), so when
//  a point drifts away from its machine the prompt shows up in empty space.
//
//  Pairs are matched purely by name:  ponto_fogão → fogão, ponto_batedeira →
//  batedeira, ponto_chaleira → chaleira, ponto_maquina_cafe → maquina_cafe, …
//  Re-runnable. Run from:  MilesMugs ▸ Align Machine Hitboxes
// ─────────────────────────────────────────────────────────────────────────────

public static class AlinharHitboxes
{
    const string Prefixo = "ponto_";

    [MenuItem("MilesMugs/Align Machine Hitboxes")]
    public static void Alinhar()
    {
        var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        // First transform found per name (visible objects, not the ponto_ points).
        var porNome = new Dictionary<string, Transform>();
        foreach (var t in todos)
        {
            if (t == null || t.name.StartsWith(Prefixo)) continue;
            if (!porNome.ContainsKey(t.name)) porNome[t.name] = t;
        }

        int alinhados = 0, semAlvo = 0;
        var relatorio = new List<string>();
        foreach (var t in todos)
        {
            if (t == null || !t.name.StartsWith(Prefixo)) continue;
            string alvoNome = t.name.Substring(Prefixo.Length);

            if (!porNome.TryGetValue(alvoNome, out var alvo) || alvo == null)
            {
                semAlvo++;
                relatorio.Add($"  • {t.name}: no visible '{alvoNome}' found — skipped.");
                continue;
            }

            // Match the machine's world x/y; keep the point's own z (sorting layer).
            Vector3 wp = alvo.position;
            wp.z = t.position.z;
            if ((t.position - wp).sqrMagnitude > 0.0000001f)
            {
                Undo.RecordObject(t, "Align Hitbox");
                t.position = wp;
                EditorUtility.SetDirty(t);
                alinhados++;
                relatorio.Add($"  • {t.name} → {alvoNome}  ({wp.x:0.00}, {wp.y:0.00})");
            }
        }

        if (alinhados > 0 && todos.Length > 0)
            EditorSceneManager.MarkSceneDirty(todos[0].gameObject.scene);

        Debug.Log($"<color=green>[AlinharHitboxes]</color> Aligned {alinhados} hitbox point(s) to their machines" +
                  (semAlvo > 0 ? $", {semAlvo} had no visible match" : "") + ".\n" +
                  string.Join("\n", relatorio));
    }
}
