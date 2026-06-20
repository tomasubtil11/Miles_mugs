using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Minijogo_cafe : MonoBehaviour
{
    // ── Drink buttons (the 3 slots in the left column) ──────────────────────
    [Header("Drink Buttons")]
    public Button botaoEspresso;
    public Button botaoCappuccino;
    public Button botaoMocha;

    // Each array: [0] = unselected sprite, [1] = selected sprite
    public Sprite[] spritesEspresso;
    public Sprite[] spritesCappuccino;
    public Sprite[] spritesMocha;

    // ── Step panels (shown in the right / action area) ───────────────────────
    [Header("Step Panels")]
    public GameObject painelCafe;       // espresso pour  (Espresso step 1 / Cappuccino step 1)
    public GameObject painelLeite;      // milk pour       (Cappuccino step 2)
    public GameObject painelLatteArt;   // latte art auto  (Cappuccino step 3)
    public GameObject painelMocha;      // mocha auto-sequence (single step)

    // ── Step controllers ─────────────────────────────────────────────────────
    [Header("Step Controllers")]
    public Minijogo_verter minijogoverterCafe;   // attached inside painelCafe
    public Minijogo_verter minijogoverterLeite;  // attached inside painelLeite
    public MinijogoLatteArt minijogoLatteArt;    // attached inside painelLatteArt
    public MinijogoMocha    minijogoMocha;       // attached inside painelMocha

    // ── Optional step label (e.g. the wooden plank text) ────────────────────
    [Header("UI Label")]
    public TextMeshProUGUI textoEtapa;   // leave empty if you don't want a label

    [Header("Player Reference")]
    public Controla_jogador jogador;

    // ── Runtime state ────────────────────────────────────────────────────────
    private Receita[] receitas;
    private Receita   receitaAtual;
    private int       etapaAtual       = 0;
    private TipoBebida bebidaSelecionada = TipoBebida.Espresso;
    private bool      receitasIniciadas = false;
    private int       frameUltimaConclusao = -1;   // guards against a double step-advance in one frame

    // ═════════════════════════════════════════════════════════════════════════
    void Start()
    {
        InicializarReceitas();
    }

    void OnEnable()
    {
        if (!receitasIniciadas) return;  // Start() not yet called
        EsconderTodosPaineis();
        SelecionarBebida("Espresso");    // pre-select every time the panel opens
    }

    // ── Recipe definitions ───────────────────────────────────────────────────
    void InicializarReceitas()
    {
        receitas = new Receita[]
        {
            new Receita
            {
                bebida = TipoBebida.Espresso,
                etapas = new Etapa[] {
                    new Etapa { tipo = TipoEtapa.Cafe }
                }
            },
            new Receita
            {
                bebida = TipoBebida.Cappuccino,
                etapas = new Etapa[] {
                    new Etapa { tipo = TipoEtapa.Cafe    },   // 1 – pull espresso shot
                    new Etapa { tipo = TipoEtapa.Leite   },   // 2 – steam & pour milk
                    new Etapa { tipo = TipoEtapa.LatteArt }   // 3 – latte art (auto)
                }
            },
            new Receita
            {
                bebida = TipoBebida.Mocha,
                etapas = new Etapa[] {
                    // One press of P plays tirar → natas → chantilly → chocolate.
                    new Etapa { tipo = TipoEtapa.MochaSequencia }
                }
            }
        };
        receitasIniciadas = true;
    }

    // ── Called by each drink Button's OnClick ────────────────────────────────
    public void SelecionarBebida(string nomeBebida)
    {
        TipoBebida tipo = (TipoBebida)System.Enum.Parse(typeof(TipoBebida), nomeBebida);
        bebidaSelecionada = tipo;

        ResetarTodasEtapas();          // cancel whatever was in progress

        foreach (Receita r in receitas)
        {
            if (r.bebida == tipo)
            {
                receitaAtual = r;
                etapaAtual   = 0;
                AtualizarBotoesBebida();
                IniciarEtapa();
                return;
            }
        }
    }

    // ── Internal helpers ─────────────────────────────────────────────────────
    void EsconderTodosPaineis()
    {
        if (painelCafe     != null) painelCafe.SetActive(false);
        if (painelLeite    != null) painelLeite.SetActive(false);
        if (painelLatteArt != null) painelLatteArt.SetActive(false);
        if (painelMocha    != null) painelMocha.SetActive(false);
    }

    void ResetarTodasEtapas()
    {
        EsconderTodosPaineis();
        if (minijogoverterCafe  != null) minijogoverterCafe.Reset();
        if (minijogoverterLeite != null) minijogoverterLeite.Reset();
        if (minijogoLatteArt    != null) minijogoLatteArt.Reset();
        if (minijogoMocha       != null) minijogoMocha.Reset();
    }

    void AtualizarBotoesBebida()
    {
        SetSpriteBotao(botaoEspresso,   spritesEspresso,   bebidaSelecionada == TipoBebida.Espresso);
        SetSpriteBotao(botaoCappuccino, spritesCappuccino, bebidaSelecionada == TipoBebida.Cappuccino);
        SetSpriteBotao(botaoMocha,      spritesMocha,      bebidaSelecionada == TipoBebida.Mocha);
    }

    void SetSpriteBotao(Button botao, Sprite[] sprites, bool selecionado)
    {
        if (botao == null || sprites == null || sprites.Length < 2) return;
        Image img = botao.GetComponent<Image>();
        if (img != null) img.sprite = selecionado ? sprites[1] : sprites[0];
    }

    void IniciarEtapa()
    {
        if (receitaAtual == null) return;

        EsconderTodosPaineis();

        Etapa etapa = receitaAtual.etapas[etapaAtual];
        string label = "";
        Debug.Log($"<color=lime>[Minijogo]</color> IniciarEtapa: {receitaAtual.bebida} → etapa {etapaAtual} = {etapa.tipo}");

        switch (etapa.tipo)
        {
            case TipoEtapa.Cafe:
                if (painelCafe != null) painelCafe.SetActive(true);
                if (minijogoverterCafe != null) minijogoverterCafe.Reset();
                else Debug.LogWarning("[Minijogo] Minijogoverter Cafe não está atribuído!");
                label = "Espresso";
                break;

            case TipoEtapa.Leite:
                if (painelLeite != null) painelLeite.SetActive(true);
                if (minijogoverterLeite != null) minijogoverterLeite.Reset();
                else Debug.LogWarning("[Minijogo] Minijogoverter Leite não está atribuído!");
                label = "Leite";
                break;

            case TipoEtapa.LatteArt:
                if (painelLatteArt != null) painelLatteArt.SetActive(true);
                if (minijogoLatteArt != null) { minijogoLatteArt.Reset(); minijogoLatteArt.IniciarLatteArt(); }
                else Debug.LogWarning("[Minijogo] Minijogo Latte Art não está atribuído!");
                label = "Latte Art";
                break;

            case TipoEtapa.MochaSequencia:
                if (painelMocha != null) painelMocha.SetActive(true);
                if (minijogoMocha != null) minijogoMocha.Iniciar();
                else Debug.LogWarning("[Minijogo] Minijogo Mocha não está atribuído!");
                label = "Mocha";
                break;

            default:
                label = etapa.tipo.ToString();
                break;
        }

        if (textoEtapa != null) textoEtapa.text = label;
    }

    // ── Called by MinijogoVerter and MinijogoLatteArt when a step finishes ──
    public void EtapaConcluida()
    {
        if (receitaAtual == null) return;

        // A real step takes seconds of player input; two completions in the same frame
        // means two controllers fired at once (the bug that made Cappuccino jump
        // Café → Latte Art, skipping Milk). Ignore the duplicate.
        if (Time.frameCount == frameUltimaConclusao)
        {
            Debug.LogWarning($"<color=orange>[Minijogo]</color> EtapaConcluida dupla no mesmo frame " +
                             $"({receitaAtual.bebida}, etapa {etapaAtual}) — ignorada.");
            return;
        }
        frameUltimaConclusao = Time.frameCount;

        etapaAtual++;
        Debug.Log($"<color=cyan>[Minijogo]</color> {receitaAtual.bebida}: etapa concluída → próxima index {etapaAtual}" +
                  (etapaAtual < receitaAtual.etapas.Length ? $" ({receitaAtual.etapas[etapaAtual].tipo})" : " (entregar)"));

        if (etapaAtual >= receitaAtual.etapas.Length)
        {
            // All steps done — hand the drink to the player and close
            if (jogador != null)
            {
                jogador.RecolherBebida(receitaAtual.bebida);
                jogador.FecharJanela();
            }
            else Debug.LogWarning("[Minijogo] Jogador não está atribuído!");
        }
        else
        {
            IniciarEtapa();
        }
    }

    // ── Called by Player.cs when closing the window ──────────────────────────
    public void Reset()
    {
        receitaAtual      = null;
        etapaAtual        = 0;
        bebidaSelecionada = TipoBebida.Espresso;

        if (!receitasIniciadas) return;   // Start() not yet called – nothing to reset

        ResetarTodasEtapas();
    }
}
