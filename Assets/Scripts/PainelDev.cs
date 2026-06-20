using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// ─────────────────────────────────────────────────────────────────────────────
//  PainelDev
//  ─────────
//  A developer menu for resetting parts of the game during testing.
//  Open it with the dev button (or the F1 key). Each button wipes one system.
//
//  Wire the buttons in the Inspector; leave any you don't need empty.
// ─────────────────────────────────────────────────────────────────────────────

public class PainelDev : MonoBehaviour
{
    public static PainelDev Instancia { get; private set; }

    [Header("Panel (the content to show/hide)")]
    [Tooltip("The menu container that toggles on/off. Defaults to this GameObject.")]
    public GameObject painel;

    [Header("Open / Close")]
    public Button     botaoAbrir;     // the small dev button on the HUD
    public Button     botaoFechar;    // X inside the menu
    [Tooltip("Key that also toggles the menu (handy if the button is hidden).")]
    public Key        teclaToggle = Key.F1;

    [Header("Reset Buttons")]
    public Button botaoResetDinheiro;
    public Button botaoResetNivel;
    public Button botaoResetReputacao;
    public Button botaoResetUpgrades;
    public Button botaoResetTudo;

    [Header("Quick Add (optional)")]
    public Button botaoMaisDinheiro;
    public Button botaoMaisXP;
    public int    quantiaDinheiro = 100;
    public int    quantiaXP       = 50;

    // ═══════════════════════════════════════════════════════════════════════
    void Awake()
    {
        Instancia = this;
        if (painel == null) painel = gameObject;

        if (botaoAbrir       != null) botaoAbrir.onClick.AddListener(Abrir);
        if (botaoFechar      != null) botaoFechar.onClick.AddListener(Fechar);

        if (botaoResetDinheiro  != null) botaoResetDinheiro.onClick.AddListener(ResetDinheiro);
        if (botaoResetNivel     != null) botaoResetNivel.onClick.AddListener(ResetNivel);
        if (botaoResetReputacao != null) botaoResetReputacao.onClick.AddListener(ResetReputacao);
        if (botaoResetUpgrades  != null) botaoResetUpgrades.onClick.AddListener(ResetUpgrades);
        if (botaoResetTudo      != null) botaoResetTudo.onClick.AddListener(ResetTudo);

        if (botaoMaisDinheiro != null) botaoMaisDinheiro.onClick.AddListener(MaisDinheiro);
        if (botaoMaisXP       != null) botaoMaisXP.onClick.AddListener(MaisXP);

        Fechar();   // start hidden
    }

    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current[teclaToggle].wasPressedThisFrame)
            Alternar();
    }

    // ── Open / close ────────────────────────────────────────────────────────
    public void Abrir()    { if (painel != null) painel.SetActive(true); }
    public void Fechar()   { if (painel != null) painel.SetActive(false); }
    public void Alternar() { if (painel != null) painel.SetActive(!painel.activeSelf); }

    // ── Resets ──────────────────────────────────────────────────────────────
    public void ResetDinheiro()
    {
        if (Gestor_HUD.Instancia != null) Gestor_HUD.Instancia.ResetDinheiro();
        Debug.Log("<color=red>[DEV]</color> Dinheiro reposto a 0.");
    }

    public void ResetNivel()
    {
        if (Gestor_HUD.Instancia != null) Gestor_HUD.Instancia.ResetXPNivel();
        Debug.Log("<color=red>[DEV]</color> Nível/XP reposto.");
    }

    public void ResetReputacao()
    {
        if (Gestor_HUD.Instancia != null) Gestor_HUD.Instancia.ResetReputacao();
        Debug.Log("<color=red>[DEV]</color> Reputação/estrelas reposta.");
    }

    public void ResetUpgrades()
    {
        if (Gestor_Loja.Instancia != null) Gestor_Loja.Instancia.LimparTudo();
        Debug.Log("<color=red>[DEV]</color> Compras/upgrades apagados.");
    }

    public void ResetTudo()
    {
        if (Gestor_HUD.Instancia  != null) Gestor_HUD.Instancia.ResetTudo();
        if (Gestor_Loja.Instancia != null) Gestor_Loja.Instancia.LimparTudo();
        Debug.Log("<color=red>[DEV]</color> TUDO reposto (dinheiro, nível, reputação, upgrades).");
    }

    // ── Quick add ───────────────────────────────────────────────────────────
    public void MaisDinheiro()
    {
        if (Gestor_HUD.Instancia != null) Gestor_HUD.Instancia.AdicionarDinheiro(quantiaDinheiro);
    }

    public void MaisXP()
    {
        if (Gestor_HUD.Instancia != null) Gestor_HUD.Instancia.AdicionarXP(quantiaXP);
    }
}
