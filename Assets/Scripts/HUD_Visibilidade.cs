using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  HUD_Visibilidade
//  ────────────────
//  Drop this on the HUD container (CanvasHUD or PainelHUD). It fades the
//  whole HUD out whenever any of the listed menu panels is active, and back
//  in when they all close. Also auto-hides during NPC dialog if enabled.
//
//  The script uses a CanvasGroup so it can fade smoothly without disabling
//  the GameObject (which would also stop the children's scripts).
// ─────────────────────────────────────────────────────────────────────────────

public class HUD_Visibilidade : MonoBehaviour
{
    [Header("Menus that hide the HUD when active")]
    [Tooltip("Any GameObject here that is active in the hierarchy will hide the HUD.")]
    public GameObject[] painelsQueEscondem;

    [Header("Dialog")]
    [Tooltip("Also hide the HUD whenever Gestor_Dialogo is active.")]
    public bool esconderDuranteDialogo = true;

    [Header("Fade")]
    [Tooltip("How fast the HUD fades in/out. 0 = instant.")]
    public float velocidadeFade = 10f;

    private CanvasGroup grupo;

    void Awake()
    {
        grupo = GetComponent<CanvasGroup>();
        if (grupo == null) grupo = gameObject.AddComponent<CanvasGroup>();
    }

    void Update()
    {
        bool esconder = DeveEsconder();
        float alvo    = esconder ? 0f : 1f;

        // Use UNSCALED time: dialogs pause the game (Time.timeScale = 0), and we
        // still want the HUD to fade out while paused.
        grupo.alpha = velocidadeFade <= 0f
            ? alvo
            : Mathf.MoveTowards(grupo.alpha, alvo, velocidadeFade * Time.unscaledDeltaTime);

        bool visivel = grupo.alpha > 0.5f;
        grupo.blocksRaycasts = visivel;
        grupo.interactable   = visivel;
    }

    bool DeveEsconder()
    {
        if (painelsQueEscondem != null)
            foreach (var p in painelsQueEscondem)
                if (p != null && p.activeInHierarchy) return true;

        if (esconderDuranteDialogo &&
            Gestor_Dialogo.Instancia != null &&
            Gestor_Dialogo.Instancia.EstaAtivo) return true;

        return false;
    }
}
