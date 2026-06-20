using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  MenuPrincipal
//  ─────────────
//  Controller for the main-menu scene. Four options:
//
//    • New Game  — wipes the save and starts the game fresh.
//    • Continue  — loads the game keeping the existing save (greyed out if none).
//    • Options   — opens a (placeholder) options sub-panel.
//    • Quit      — exits the game.
//
//  The game scene is loaded by name, so both this scene and the game scene must
//  be in Build Settings (the builder adds them automatically).
// ─────────────────────────────────────────────────────────────────────────────

public class MenuPrincipal : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Game scene loaded by New Game / Continue.")]
    public string nomeCenaJogo = "Cafe";

    [Header("Panels")]
    public GameObject painelOpcoes;

    [Header("Buttons")]
    public Button botaoNovoJogo;
    public Button botaoContinuar;
    public Button botaoOpcoes;
    public Button botaoQuit;
    public Button botaoVoltarOpcoes;

    [Header("Save flag")]
    [Tooltip("PlayerPrefs key used to know if a save exists (enables Continue).")]
    public string chaveSave = "MM_TemSave";

    // ═══════════════════════════════════════════════════════════════════════
    void Awake()
    {
        Time.timeScale = 1f;   // in case we returned here from a paused game

        if (botaoNovoJogo     != null) botaoNovoJogo.onClick.AddListener(NovoJogo);
        if (botaoContinuar    != null) botaoContinuar.onClick.AddListener(Continuar);
        if (botaoOpcoes       != null) botaoOpcoes.onClick.AddListener(AbrirOpcoes);
        if (botaoQuit         != null) botaoQuit.onClick.AddListener(Sair);
        if (botaoVoltarOpcoes != null) botaoVoltarOpcoes.onClick.AddListener(FecharOpcoes);

        if (painelOpcoes != null) painelOpcoes.SetActive(false);

        // Continue is only available once a game has been started/saved.
        if (botaoContinuar != null)
            botaoContinuar.interactable = PlayerPrefs.GetInt(chaveSave, 0) == 1;
    }

    // ── Actions ──────────────────────────────────────────────────────────────
    void NovoJogo()
    {
        PlayerPrefs.DeleteAll();                 // fresh start
        PlayerPrefs.SetInt(chaveSave, 1);
        PlayerPrefs.SetInt("MM_PrimeiroArnold", 1);   // first customer of a new game = Arnold
        PlayerPrefs.Save();
        IntroCutscene.MostrarNoArranque = true;  // play the story intro in the game scene
        Carregar();
    }

    void Continuar() => Carregar();

    void Carregar()
    {
        if (Application.CanStreamedLevelBeLoaded(nomeCenaJogo))
            SceneManager.LoadScene(nomeCenaJogo);
        else
            Debug.LogWarning($"[Menu] A cena '{nomeCenaJogo}' não está nas Build Settings.");
    }

    void AbrirOpcoes()  { if (painelOpcoes != null) painelOpcoes.SetActive(true); }
    void FecharOpcoes() { if (painelOpcoes != null) painelOpcoes.SetActive(false); }

    void Sair()
    {
        Debug.Log("[Menu] A sair do jogo.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
