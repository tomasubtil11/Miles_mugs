using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
//  MenuCha
//  ───────
//  The tea-selection panel. Lists the three teas; the player clicks one, then
//  Confirm. On confirm we tell the target kettle (MaquinaCha) to start brewing
//  and close the window — the bar above the kettle takes over from there.
//
//  Put this on the tea panel root. The player opens it via Controla_jogador.
// ─────────────────────────────────────────────────────────────────────────────

public class MenuCha : MonoBehaviour
{
    [System.Serializable]
    public class Opcao
    {
        public Button     botao;
        public TipoBebida cha;
        [Tooltip("Highlight shown when this tea is selected (optional).")]
        public GameObject selecao;
    }

    public Opcao[] opcoes;
    public Button  botaoConfirmar;
    [Tooltip("Optional X button that closes the tea menu without brewing.")]
    public Button  botaoFechar;
    public Controla_jogador jogador;

    [Header("Selection look (cleaner than a highlight block)")]
    [Tooltip("Opacity of the tea cards that are NOT selected (the picked one stays at 1). " +
             "Dims the whole card — background, icon and label — so the choice is obvious.")]
    [Range(0.1f, 1f)] public float alphaNaoSelecionado = 0.4f;
    [Tooltip("How much bigger the selected card gets, for an extra pop. 1 = no scaling.")]
    public float escalaSelecionado = 1.08f;

    private TipoBebida    selecionado;
    private bool          temSelecao;
    private MaquinaCha    maquinaAlvo;
    private CanvasGroup[] grupos;   // one per card, so we can dim the WHOLE card

    void Awake()
    {
        if (opcoes != null)
        {
            grupos = new CanvasGroup[opcoes.Length];
            for (int i = 0; i < opcoes.Length; i++)
            {
                var alvo = opcoes[i];               // capture for the closure
                if (alvo.botao != null)
                {
                    alvo.botao.onClick.AddListener(() => Selecionar(alvo));
                    var go = alvo.botao.gameObject;
                    var cg = go.GetComponent<CanvasGroup>();
                    if (cg == null) cg = go.AddComponent<CanvasGroup>();
                    grupos[i] = cg;
                }
                if (alvo.selecao != null) alvo.selecao.SetActive(false);   // retire the yellow block
            }
        }
        if (botaoConfirmar != null) botaoConfirmar.onClick.AddListener(Confirmar);
        if (botaoFechar    != null) botaoFechar.onClick.AddListener(Fechar);
        AtualizarSelecao();
    }

    /// <summary>Close the tea menu without brewing (X button / cancel).</summary>
    public void Fechar()
    {
        if (jogador != null) jogador.FecharJanela();
    }

    /// <summary>Called by the player when opening the menu at a given kettle.</summary>
    public void Abrir(MaquinaCha maquina)
    {
        maquinaAlvo = maquina;
        temSelecao  = false;
        AtualizarSelecao();
        if (botaoConfirmar != null) botaoConfirmar.interactable = false;
    }

    void Selecionar(Opcao o)
    {
        selecionado = o.cha;
        temSelecao  = true;
        AtualizarSelecao();
        if (botaoConfirmar != null) botaoConfirmar.interactable = true;
    }

    void AtualizarSelecao()
    {
        if (opcoes == null) return;
        for (int i = 0; i < opcoes.Length; i++)
        {
            bool ativa = temSelecao && opcoes[i].cha == selecionado;
            // No selection yet → every card full. Otherwise the picked card stays
            // fully opaque (and slightly larger) while the rest fade right back.
            if (grupos != null && i < grupos.Length && grupos[i] != null)
                grupos[i].alpha = (!temSelecao || ativa) ? 1f : alphaNaoSelecionado;

            if (opcoes[i].botao != null)
                opcoes[i].botao.transform.localScale =
                    Vector3.one * (ativa ? escalaSelecionado : 1f);
        }
    }

    void Confirmar()
    {
        if (!temSelecao || maquinaAlvo == null) return;
        maquinaAlvo.Iniciar(selecionado);
        if (jogador != null) jogador.FecharJanela();
    }
}
