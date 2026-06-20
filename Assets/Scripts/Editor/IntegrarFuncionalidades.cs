using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  IntegrarFuncionalidades  (Editor-only)
//  ──────────────────────────────────────
//  One-click integrator for the latest batch of features:
//
//    • Pancake batter animation (massa_panqueca_parte1/parte2)  → PanquecasBuilder
//    • Tea menu + its new close (X) button                      → MenuChaBuilder
//    • Floors & Walls shop (chaopodre/parede_podre start)       → LojaPisosBuilder
//
//  It makes sure the Cafe gameplay scene is open (the builders operate on the
//  active scene), runs all three, then SAVES the scene + assets so the changes
//  stick without a manual Ctrl+S.
//
//  Run from:  MilesMugs ▸ Integrate New Features
// ─────────────────────────────────────────────────────────────────────────────

public static class IntegrarFuncionalidades
{
    const string CenaJogo = "Assets/Scenes/Cafe.unity";

    [MenuItem("MilesMugs/Integrate New Features", priority = 0)]
    public static void Tudo()
    {
        // The builders read the active scene (Gestor_Loja, Chao/Paredes, player,
        // canvas). Make sure that's the gameplay scene, saving any other open work.
        var ativa = EditorSceneManager.GetActiveScene();
        if (ativa.path != CenaJogo)
        {
            EditorSceneManager.SaveOpenScenes();
            if (!System.IO.File.Exists(CenaJogo))
            {
                EditorUtility.DisplayDialog("Integrate", "Cafe.unity not found at " + CenaJogo, "OK");
                return;
            }
            EditorSceneManager.OpenScene(CenaJogo, OpenSceneMode.Single);
        }

        CorrigirBalcao();              // raise the end-counter hitbox to line up

        Debug.Log("<color=cyan>[Integrar]</color> Running PanquecasBuilder…");
        PanquecasBuilder.Build();      // batter + pancake minigame

        Debug.Log("<color=cyan>[Integrar]</color> Running MenuChaBuilder…");
        MenuChaBuilder.Build();        // tea menu incl. the new close (X) button

        Debug.Log("<color=cyan>[Integrar]</color> Running LojaPisosBuilder…");
        LojaPisosBuilder.Build();      // floors & walls shop

        // Persist everything (the builders mark the scene dirty but don't save it).
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("<color=green>[Integrar]</color> Done — counter, batter, tea close button and floors/walls " +
                  "integrated into Cafe.unity and saved.");
    }

    // Raise the standalone end-counter hitbox (Balcao2) so it lines up with the
    // others. It's its own root object, so nothing else moves. Idempotent: applies
    // the offset to the in-memory scene so it survives the save below.
    const float BalcaoY = 0.06f;   // tweak here if it needs to sit a touch higher/lower
    static void CorrigirBalcao()
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name != "Balcao2") continue;
            var p = t.localPosition;
            if (!Mathf.Approximately(p.y, BalcaoY))
            {
                t.localPosition = new Vector3(p.x, BalcaoY, p.z);
                EditorUtility.SetDirty(t);
                Debug.Log($"<color=cyan>[Integrar]</color> Balcao2 hitbox raised to y={BalcaoY}.");
            }
            return;
        }
        Debug.LogWarning("<color=orange>[Integrar]</color> 'Balcao2' not found — counter offset skipped.");
    }
}
