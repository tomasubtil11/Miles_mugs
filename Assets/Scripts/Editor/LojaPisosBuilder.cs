using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  LojaPisosBuilder  (Editor-only)
//  ───────────────────────────────
//  Sets up the "Floors & Walls" (PisosParedes) shop category:
//
//   • The café STARTS with the rotten floor (chaopodre) and rotten wall
//     (parede_podre) — these are free and shown from the first frame.
//   • The nicer floors/walls are purchasable ItemLoja assets. Buying one swaps
//     the Chao / Paredes sprite via a RevestimentoLoja component (last owned in
//     the list wins).
//
//  Drives the existing `Chao` and `Paredes` objects (children of Sala). Sizes
//  each full-room "inteiro" sprite to the camera's room bounds so it fills the
//  floor/wall exactly. Forces the sprites to Single import mode so they load.
//
//  Re-runnable. Run from:  MilesMugs ▸ Build Shop Floors & Walls
// ─────────────────────────────────────────────────────────────────────────────

public static class LojaPisosBuilder
{
    const string Pasta       = "Assets/Sprites/Loja/";
    const string ItemsFolder = "Assets/Sprites/Loja/PisosParedes";

    // A surface (floor or walls): the object it drives, its free starting sprite,
    // and the purchasable options that swap it.
    struct Superficie
    {
        public string objeto;        // scene object name (Chao / Paredes)
        public string spriteInicial; // free starting look (file name, no ext)
        public Def[]  opcoes;        // purchasable swaps
    }

    struct Def { public string sprite, id, nome; public int preco; }

    [MenuItem("MilesMugs/Build Shop Floors & Walls")]
    public static void Build()
    {
        var superficies = new Superficie[]
        {
            new Superficie
            {
                objeto = "Chao",
                spriteInicial = "chaopodre_inteiro",
                opcoes = new[]
                {
                    new Def{ sprite="chao_madeira",        id="piso_madeira", nome="Wood Floor",   preco=80  },
                    new Def{ sprite="chao_normal_inteiro", id="piso_normal",  nome="Clean Floor",  preco=130 },
                }
            },
            new Superficie
            {
                objeto = "Paredes",
                spriteInicial = "parede_podre",
                opcoes = new[]
                {
                    new Def{ sprite="parede_normal", id="parede_normal", nome="Clean Walls", preco=90  },
                    new Def{ sprite="parede_pipi 1", id="parede_pipi",   nome="Patterned Walls", preco=140 },
                }
            },
        };

        var loja = Object.FindObjectOfType<Gestor_Loja>();
        var catalogo = loja != null ? new List<ItemLoja>(loja.todosItens) : new List<ItemLoja>();

        if (!AssetDatabase.IsValidFolder(ItemsFolder))
            AssetDatabase.CreateFolder("Assets/Sprites/Loja", "PisosParedes");

        Rect sala = BoundsDaSala();   // room rectangle in world units

        foreach (var s in superficies)
        {
            Sprite inicial = CarregarSpriteUnico(s.spriteInicial);
            if (inicial == null) { Debug.LogWarning($"[LojaPisos] Sprite inicial não encontrado: {s.spriteInicial}"); continue; }

            // ── Build the option list (creating ItemLoja assets as needed) ─────
            var opcoes = new List<RevestimentoLoja.Opcao>();
            foreach (var d in s.opcoes)
            {
                Sprite spr = CarregarSpriteUnico(d.sprite);
                if (spr == null) { Debug.LogWarning($"[LojaPisos] Sprite não encontrado: {d.sprite}"); continue; }

                string assetPath = $"{ItemsFolder}/{d.nome}.asset";
                var item = AssetDatabase.LoadAssetAtPath<ItemLoja>(assetPath);
                if (item == null)
                {
                    item = ScriptableObject.CreateInstance<ItemLoja>();
                    AssetDatabase.CreateAsset(item, assetPath);
                }
                item.id = d.id; item.nome = d.nome; item.preco = d.preco;
                item.categoria = CategoriaLoja.PisosParedes; item.icone = spr;
                item.descricao = "Novo acabamento para o café.";
                EditorUtility.SetDirty(item);

                if (!catalogo.Contains(item)) catalogo.Add(item);
                opcoes.Add(new RevestimentoLoja.Opcao { item = item, sprite = spr });
            }

            // ── Drive the existing surface object ──────────────────────────────
            Transform t = AcharObjeto(s.objeto);
            if (t == null)
            {
                Debug.LogWarning($"[LojaPisos] Objeto '{s.objeto}' não encontrado na cena — a saltar.");
                continue;
            }

            var sr = t.GetComponent<SpriteRenderer>();
            if (sr == null) sr = t.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = inicial;

            // Size the full-room sprite to cover the room rectangle exactly.
            AjustarParaSala(t, sr, sala);

            var rev = t.GetComponent<RevestimentoLoja>();
            if (rev == null) rev = t.gameObject.AddComponent<RevestimentoLoja>();
            rev.alvo          = sr;
            rev.spriteInicial = inicial;
            rev.opcoes        = opcoes.ToArray();
            EditorUtility.SetDirty(t);
        }

        if (loja != null) { loja.todosItens = catalogo.ToArray(); EditorUtility.SetDirty(loja); }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("<color=green>[LojaPisosBuilder]</color> Floors & Walls ready: café starts with " +
                  "chaopodre + parede_podre; 4 purchasable finishes added to the shop (PisosParedes). " +
                  "Buy one in-game to swap the floor/walls.");
    }

    // ── Room bounds from the gameplay camera's limits ──────────────────────────
    static Rect BoundsDaSala()
    {
        Camera_limite escolhido = null;
        foreach (var c in Object.FindObjectsByType<Camera_limite>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.GetComponent<Camera>() != null) { escolhido = c; break; }
            if (escolhido == null) escolhido = c;
        }
        if (escolhido == null)
        {
            Debug.LogWarning("[LojaPisos] Sem Camera_limite — a usar bounds por omissão (16×8).");
            return new Rect(-8, -4, 16, 8);
        }
        float l = escolhido.limiteEsquerda, r = escolhido.limiteDireita;
        float b = escolhido.limiteBaixo,    t = escolhido.limiteCima;
        return new Rect(l, b, r - l, t - b);
    }

    // Centre the surface on the room and scale its sprite to cover the rectangle.
    static void AjustarParaSala(Transform t, SpriteRenderer sr, Rect sala)
    {
        Vector2 nativo = sr.sprite.bounds.size;   // world size at scale 1 (PPU-based)
        if (nativo.x <= 0f || nativo.y <= 0f) return;

        float escala = Mathf.Max(sala.width / nativo.x, sala.height / nativo.y);
        t.localScale    = new Vector3(escala, escala, 1f);
        t.localPosition = new Vector3(sala.center.x, sala.center.y, t.localPosition.z);
    }

    // ── Helpers ────────────────────────────────────────────────────────────────
    static Transform AcharObjeto(string nome)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == nome) return t;
        return null;
    }

    // Force the sprite to Single import mode (the room art ships as Multiple, so a
    // plain LoadAssetAtPath<Sprite> would miss it) and return the sprite.
    static Sprite CarregarSpriteUnico(string nome)
    {
        string path = Pasta + nome + ".png";
        if (AssetImporter.GetAtPath(path) is TextureImporter ti &&
            ti.spriteImportMode != SpriteImportMode.Single)
        {
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
