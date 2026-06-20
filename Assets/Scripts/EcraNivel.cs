using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  EcraNivel
//  ─────────
//  Two popups driven by Gestor_HUD progression events:
//    • Level-up screen  — on OnNivelSubiu (every level except the last).
//    • Congrats screen  — on OnNivelMaximo (reaching level 10).
//  Both pop in with an animation and pause the game until dismissed.
//
//  Put this on an always-active object (the Canvas), NOT on the panels it toggles.
// ─────────────────────────────────────────────────────────────────────────────

public class EcraNivel : MonoBehaviour
{
    [Header("Level-up popup")]
    public GameObject      painelNivel;
    public TextMeshProUGUI textoNivel;
    [Tooltip("Tables gained this level (overlaid on the table icon, e.g. \"+1\").")]
    public TextMeshProUGUI textoMesas;
    [Tooltip("Reward buff overlaid on the coin icon, e.g. \"+20%\". Scales every level.")]
    public TextMeshProUGUI textoBuff;
    public Button          botaoNivel;

    [Header("Congrats popup (max level)")]
    public GameObject      painelParabens;
    public Button          botaoParabens;

    public bool pausar = true;

    void Awake()
    {
        if (painelNivel    != null) painelNivel.SetActive(false);
        if (painelParabens != null) painelParabens.SetActive(false);
        if (botaoNivel     != null) botaoNivel.onClick.AddListener(FecharNivel);
        if (botaoParabens  != null) botaoParabens.onClick.AddListener(FecharParabens);
    }

    void OnEnable()
    {
        Gestor_HUD.OnNivelSubiu  += AoSubir;
        Gestor_HUD.OnNivelMaximo += AoMaximo;
    }
    void OnDisable()
    {
        Gestor_HUD.OnNivelSubiu  -= AoSubir;
        Gestor_HUD.OnNivelMaximo -= AoMaximo;
    }

    void AoSubir(int nivel)
    {
        // The final level is handled by the congrats screen instead.
        if (Gestor_HUD.Instancia != null && Gestor_HUD.Instancia.NoNivelMaximo()) return;
        if (textoNivel != null) textoNivel.text = $"Level {nivel}!";

        // Overlay the actual rewards onto the painted table + coin-buff art.
        var hud = Gestor_HUD.Instancia;
        if (textoMesas != null) textoMesas.text = "+" + (hud != null ? hud.GetMesasPorNivel() : 1);
        if (textoBuff  != null) textoBuff.text  = "+" + (hud != null ? hud.BonusRecompensaPercent() : 0);

        if (painelNivel != null) painelNivel.SetActive(true);
        if (pausar) Time.timeScale = 0f;
    }

    void AoMaximo()
    {
        if (painelNivel    != null) painelNivel.SetActive(false);
        if (painelParabens != null) painelParabens.SetActive(true);
        if (pausar) Time.timeScale = 0f;
    }

    void FecharNivel()    { if (painelNivel    != null) painelNivel.SetActive(false);    if (pausar) Time.timeScale = 1f; }
    void FecharParabens() { if (painelParabens != null) painelParabens.SetActive(false); if (pausar) Time.timeScale = 1f; }
}
