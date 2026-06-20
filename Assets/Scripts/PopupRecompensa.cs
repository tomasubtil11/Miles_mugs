using UnityEngine;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  PopupRecompensa
//  ───────────────
//  Spawns a floating "+$X" label in world space when a delivery pays out, so the
//  player gets a satisfying payoff right at the customer instead of a silent HUD
//  tick. One of these lives in the scene (placed by PopupRecompensaBuilder); the
//  player calls PopupRecompensa.Mostrar(...) at delivery.
// ─────────────────────────────────────────────────────────────────────────────

public class PopupRecompensa : MonoBehaviour
{
    public static PopupRecompensa Instancia { get; private set; }

    [Header("Font")]
    [Tooltip("Game font for the popup (Minecraft SDF). Wired by the builder.")]
    public TMP_FontAsset fonte;

    [Header("Look")]
    public Color cor       = new Color(1f, 0.85f, 0.2f);   // coin gold
    [Tooltip("TMP font size of the popup mesh.")]
    public float tamanho   = 10f;
    [Tooltip("World-space scale of the text object. Tweak to taste.")]
    public float escala    = 0.12f;

    [Header("Motion")]
    [Tooltip("World units the text rises before vanishing.")]
    public float subida    = 0.9f;
    [Tooltip("How long the popup lives, in seconds.")]
    public float duracao   = 1.1f;
    [Tooltip("World-space Y offset above the spawn point.")]
    public float offsetY   = 0.4f;

    [Header("Sorting")]
    public string camadaOrdenacao = "Frente";
    public int    ordem           = 200;

    void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(this); return; }
        Instancia = this;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    /// <summary>Spawn a floating label at a world position (no-op if no instance).</summary>
    public static void Mostrar(Vector3 mundo, string texto)
    {
        if (Instancia != null) Instancia.Spawn(mundo, texto);
    }

    void Spawn(Vector3 mundo, string texto)
    {
        var go = new GameObject("PopupRecompensa_Texto");
        go.transform.position   = mundo + Vector3.up * offsetY;
        go.transform.localScale = Vector3.one * escala;

        var tmp = go.AddComponent<TextMeshPro>();
        if (fonte != null) tmp.font = fonte;
        tmp.text                 = texto;
        tmp.fontSize             = tamanho;
        tmp.color                = cor;
        tmp.alignment            = TextAlignmentOptions.Center;
        tmp.enableWordWrapping   = false;
        tmp.raycastTarget        = false;

        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sortingLayerName = camadaOrdenacao;
            mr.sortingOrder     = ordem;
        }

        go.AddComponent<TextoFlutuante>().Iniciar(subida, duracao);
    }
}
