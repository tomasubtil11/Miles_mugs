using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
//  MenuPausa
//  ─────────
//  ESC opens a pause menu (Continue / Settings / Save / Back to Menu / Quit) and
//  freezes the game (Time.timeScale = 0). ESC again resumes.
//
//  Put this on an ALWAYS-ACTIVE object (the Canvas), NOT on the panel it toggles
//  — otherwise its Awake never runs when the panel starts hidden.
//
//  It won't open while a dialog is playing or while any "blocker" panel (a
//  minigame window, the shop, …) is active, so ESC keeps closing those first.
// ─────────────────────────────────────────────────────────────────────────────

public class MenuPausa : MonoBehaviour
{
    public static MenuPausa Instancia { get; private set; }

    [Header("Panels")]
    [Tooltip("The pause menu container (starts hidden).")]
    public GameObject painelPausa;
    [Tooltip("Optional settings sub-panel (starts hidden).")]
    public GameObject painelSettings;

    [Header("Buttons")]
    public Button botaoContinuar;
    public Button botaoSettings;
    public Button botaoSave;
    public Button botaoMenu;
    public Button botaoQuit;
    public Button botaoVoltarSettings;   // back button inside the settings sub-panel

    [Header("Volume")]
    [Tooltip("Volume slider (replaces the old Settings button). Drives AudioListener.volume.")]
    public Slider sliderVolume;

    [Header("Behaviour")]
    public bool pausarJogo = true;
    public Key  teclaPausa = Key.Escape;
    [Tooltip("ESC won't open the pause menu while any of these is active (minigame windows, shop, etc.).")]
    public GameObject[] bloqueadores;

    [Header("Scenes")]
    [Tooltip("Scene loaded by 'Back to Menu'. Must be in Build Settings.")]
    public string nomeCenaMenu = "MainMenu";

    public bool EstaAberto { get; private set; }

    // ═══════════════════════════════════════════════════════════════════════
    void Awake()
    {
        Instancia = this;

        if (botaoContinuar      != null) botaoContinuar.onClick.AddListener(Continuar);
        if (botaoSettings       != null) botaoSettings.onClick.AddListener(AbrirSettings);
        if (botaoSave           != null) botaoSave.onClick.AddListener(Guardar);
        if (botaoMenu           != null) botaoMenu.onClick.AddListener(VoltarAoMenu);
        if (botaoQuit           != null) botaoQuit.onClick.AddListener(Sair);
        if (botaoVoltarSettings != null) botaoVoltarSettings.onClick.AddListener(FecharSettings);

        if (painelPausa    != null) painelPausa.SetActive(false);
        if (painelSettings != null) painelSettings.SetActive(false);

        // Volume: restore the saved level and wire the slider.
        float vol = PlayerPrefs.GetFloat(ChaveVolume, 1f);
        AudioListener.volume = vol;
        if (sliderVolume != null)
        {
            sliderVolume.minValue = 0f;
            sliderVolume.maxValue = 1f;
            sliderVolume.SetValueWithoutNotify(vol);
            sliderVolume.onValueChanged.AddListener(DefinirVolume);
        }
    }

    const string ChaveVolume = "MM_Volume";

    public void DefinirVolume(float v)
    {
        AudioListener.volume = v;
        PlayerPrefs.SetFloat(ChaveVolume, v);
    }

    void Update()
    {
        if (Keyboard.current == null) return;
        if (!Keyboard.current[teclaPausa].wasPressedThisFrame) return;

        if (EstaAberto)        Continuar();      // ESC again = resume
        else if (PodeAbrir())  Abrir();
    }

    bool PodeAbrir()
    {
        if (Gestor_Dialogo.Instancia != null && Gestor_Dialogo.Instancia.EstaAtivo) return false;
        if (bloqueadores != null)
            foreach (var b in bloqueadores)
                if (b != null && b.activeInHierarchy) return false;
        return true;
    }

    // ── Open / close ──────────────────────────────────────────────────────────
    public void Abrir()
    {
        EstaAberto = true;
        if (painelSettings != null) painelSettings.SetActive(false);
        if (painelPausa    != null) painelPausa.SetActive(true);
        if (pausarJogo) Time.timeScale = 0f;
    }

    public void Continuar()
    {
        EstaAberto = false;
        if (painelSettings != null) painelSettings.SetActive(false);
        if (painelPausa    != null) painelPausa.SetActive(false);
        if (pausarJogo) Time.timeScale = 1f;
    }

    // ── Settings sub-panel ──────────────────────────────────────────────────
    void AbrirSettings()  { if (painelSettings != null) painelSettings.SetActive(true); }
    void FecharSettings() { if (painelSettings != null) painelSettings.SetActive(false); }

    // ── Save ──────────────────────────────────────────────────────────────────
    void Guardar()
    {
        // Shop ownership already auto-saves on purchase; flush everything now.
        // TODO: persist money / XP / reputation here once Gestor_HUD exposes loaders.
        PlayerPrefs.SetInt("MM_TemSave", 1);   // lets the main menu enable "Continue"
        PlayerPrefs.Save();
        Debug.Log("<color=green>[Pausa]</color> Jogo guardado.");
    }

    // ── Back to main menu ─────────────────────────────────────────────────────
    void VoltarAoMenu()
    {
        Time.timeScale = 1f;   // always unfreeze before changing scene
        if (Application.CanStreamedLevelBeLoaded(nomeCenaMenu))
            SceneManager.LoadScene(nomeCenaMenu);
        else
            Debug.LogWarning($"[Pausa] A cena '{nomeCenaMenu}' não está nas Build Settings. " +
                             "Adiciona-a (File ▸ Build Settings) ou muda 'Nome Cena Menu'.");
    }

    // ── Quit ────────────────────────────────────────────────────────────────
    void Sair()
    {
        Debug.Log("[Pausa] A sair do jogo.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
