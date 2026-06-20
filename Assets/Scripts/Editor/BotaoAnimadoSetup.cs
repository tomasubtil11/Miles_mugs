using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

// Adds the BotaoAnimado (hover-scale + idle bob) component to every Button in
// the currently open scene that doesn't already have it.
//   Run from:  MilesMugs ▸ Add Button Animations (open scene)
public static class BotaoAnimadoSetup
{
    [MenuItem("MilesMugs/Add Button Animations (open scene)")]
    public static void Aplicar()
    {
        int n = 0;
        foreach (var btn in Object.FindObjectsOfType<Button>(true))
        {
            if (btn.GetComponent<BotaoAnimado>() == null)
            {
                Undo.AddComponent<BotaoAnimado>(btn.gameObject);
                n++;
            }
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"<color=green>[BotaoAnimado]</color> Adicionado a {n} botão(ões) na cena aberta.");
    }
}
