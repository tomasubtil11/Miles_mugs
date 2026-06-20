using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  SombraJogadorBuilder  (Editor-only)
//  ───────────────────────────────────
//  Creates an editable "Sombra" object under the player's body and wires it into
//  Controla_jogador.sombra. After running, you can freely change the shadow's
//  size (scale), colour, sprite and resting position in the Inspector — the code
//  only moves it (opposite to movement; directly behind when idle).
//
//  Run from:  MilesMugs ▸ Add Player Shadow
// ─────────────────────────────────────────────────────────────────────────────

public static class SombraJogadorBuilder
{
    const string SpritePath = "Assets/Sprites/sombra_retangulo.png";

    [MenuItem("MilesMugs/Add Player Shadow")]
    public static void Build()
    {
        var p = Object.FindObjectOfType<Controla_jogador>(true);
        if (p == null || p.SpritePlayer == null)
        { EditorUtility.DisplayDialog("Sombra", "No Controla_jogador / SpritePlayer in the open scene.", "OK"); return; }

        Sprite spr = SpriteBranco();
        var body = p.SpritePlayer.transform;

        Transform existing = body.Find("Sombra");
        GameObject go = existing != null ? existing.gameObject : new GameObject("Sombra");
        go.transform.SetParent(body, false);

        var sr = go.GetComponent<SpriteRenderer>();
        if (sr == null) sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;

        if (existing == null)   // first creation → sensible, easy-to-tweak defaults
        {
            sr.color = new Color(0f, 0f, 0f, 0.35f);
            Vector3 ls = body.lossyScale;
            go.transform.localScale = new Vector3(0.32f / Max(ls.x), 0.20f / Max(ls.y), 1f);
        }

        // Above the floor, below furniture & characters. The code keeps it glued to the
        // sprite's bottom-centre, so its position is driven at runtime.
        sr.sortingLayerName = "Chao";
        sr.sortingOrder     = 10;

        p.sombra = go.transform;
        EditorUtility.SetDirty(p);
        EditorSceneManager.MarkSceneDirty(p.gameObject.scene);
        Debug.Log("<color=green>[Sombra]</color> Objeto 'Sombra' criado sob o corpo do jogador e ligado. " +
                  "Edita o tamanho (escala), cor, sprite e posição de repouso no Inspector — em idle fica " +
                  "diretamente atrás; em movimento desloca-se para o lado oposto.");
    }

    static float Max(float v) => Mathf.Max(0.0001f, v);

    // A 1×1 white sprite asset at 1 px-per-unit → scale = exact world size.
    static Sprite SpriteBranco()
    {
        if (AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath) == null)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(SpritePath) is TextureImporter ti)
            {
                ti.textureType        = TextureImporterType.Sprite;
                ti.spriteImportMode   = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 1;
                ti.filterMode         = FilterMode.Point;
                ti.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
    }
}
