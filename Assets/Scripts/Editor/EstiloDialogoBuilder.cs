using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  EstiloDialogoBuilder  (Editor-only)
//  ───────────────────────────────────
//  Surgical styling for the dialogue UI — touches ONLY the speaker name:
//    • adds a button-sprite plank behind the name (a "nameplate"), and
//    • sets the dialogue text colour to #242222.
//  It does NOT rebuild the dialogue panel, so nothing else moves or resizes.
//
//  Run from:  MilesMugs ▸ Style Dialogue (nameplate + colour)
// ─────────────────────────────────────────────────────────────────────────────

public static class EstiloDialogoBuilder
{
    const string PlankPath = "Assets/Sprites/Menu_principal/botaoo.png";   // blank wooden button
    static readonly Color CorTexto = new Color(0.141f, 0.133f, 0.133f, 1f); // #242222

    [MenuItem("MilesMugs/Style Dialogue (nameplate + colour)")]
    public static void Build()
    {
        var g = Object.FindObjectOfType<Gestor_Dialogo>(true);
        if (g == null) { EditorUtility.DisplayDialog("Dialogue", "No Gestor_Dialogo in the open scene.", "OK"); return; }
        if (g.textoNome == null) { EditorUtility.DisplayDialog("Dialogue", "Gestor_Dialogo has no 'Texto Nome' wired.", "OK"); return; }

        var nomeRT = g.textoNome.rectTransform;
        var parent = nomeRT.parent;

        // Reuse or create the nameplate behind the name.
        Transform existing = parent.Find("FundoNome");
        GameObject go = existing != null ? existing.gameObject
                                         : new GameObject("FundoNome", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);

        // Centre the plank on the name's box (centre pivot/anchor), so the name sits
        // dead-centre on it. Also centre the name text itself.
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(280f, 70f);
        rt.position  = nomeRT.TransformPoint(nomeRT.rect.center);
        g.textoNome.alignment = TMPro.TextAlignmentOptions.Center;

        var img = go.GetComponent<Image>();
        Sprite plank = LoadSprite(PlankPath);
        img.sprite = plank;
        img.type   = Image.Type.Simple;
        img.color  = plank != null ? Color.white : new Color(0.5f, 0.35f, 0.2f);
        img.raycastTarget = false;

        // Render BEHIND the name: place FundoNome immediately before TextoNome
        // (robust whether it's currently before or after it).
        int target = nomeRT.GetSiblingIndex();
        if (rt.GetSiblingIndex() < target) target--;   // account for the shift when moving up
        rt.SetSiblingIndex(target);

        // Wire + colour the dialogue text (the runtime also enforces corTexto).
        g.fundoNome  = img;
        g.corTexto   = CorTexto;
        g.textoNome.color  = CorTexto;
        if (g.textoLinha != null) g.textoLinha.color = CorTexto;

        EditorUtility.SetDirty(g);
        EditorSceneManager.MarkSceneDirty(g.gameObject.scene);
        Debug.Log("<color=green>[EstiloDialogo]</color> Nameplate (botaoo) colocado atrás do nome e ligado; " +
                  "texto das conversas a #242222. Nada mais foi tocado.");
    }

    static Sprite LoadSprite(string path)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite s) return s;
        Debug.LogWarning("[EstiloDialogo] sprite de botão não encontrado: " + path);
        return null;
    }
}
