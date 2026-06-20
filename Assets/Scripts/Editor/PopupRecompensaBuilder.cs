using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  PopupRecompensaBuilder  (Editor-only)
//  ─────────────────────────────────────
//  Drops a single PopupRecompensa spawner into the scene and wires the game font
//  (Minecraft SDF). Re-runnable: reuses the existing object if present.
//
//  Run from:  MilesMugs ▸ Build Reward Popup
// ─────────────────────────────────────────────────────────────────────────────

public static class PopupRecompensaBuilder
{
    const string FontGuid = "0f2707dddae811042b8429d7a7a2a64f"; // Minecraft SDF (pixel font)

    [MenuItem("MilesMugs/Build Reward Popup")]
    public static void Build()
    {
        var existente = Object.FindObjectOfType<PopupRecompensa>(true);
        PopupRecompensa pop = existente;
        if (pop == null)
        {
            var go = new GameObject("PopupRecompensa");
            pop = go.AddComponent<PopupRecompensa>();
        }

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
        if (font != null) pop.fonte = font;

        EditorUtility.SetDirty(pop);
        EditorSceneManager.MarkSceneDirty(pop.gameObject.scene);
        Selection.activeGameObject = pop.gameObject;

        Debug.Log("<color=green>[PopupRecompensaBuilder]</color> Reward popup ready" +
                  (font != null ? " (font wired)." : " — but Minecraft SDF font was not found."));
    }
}
