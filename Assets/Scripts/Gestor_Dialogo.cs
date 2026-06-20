using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  Gestor_Dialogo
//  ──────────────
//  Visual-novel dialog screen with branching choices. One singleton in the scene.
//
//  Lines play from a working list. A line that carries `opcoes` is a CHOICE point:
//  option buttons appear (built at runtime), and the picked option's reply lines
//  are spliced in before the conversation continues. Each speaker's voice plays
//  from a random point and loops while they talk.
// ─────────────────────────────────────────────────────────────────────────────

public class Gestor_Dialogo : MonoBehaviour
{
    public static Gestor_Dialogo Instancia { get; private set; }

    [Header("Panel")]
    public GameObject painel;
    public Button     botaoAvancar;          // optional — Avancar() also works via key

    [Header("Characters")]
    public Image retratoEsquerda;            // player (left)
    public Image retratoDireita;             // NPC (right)

    [Header("Box + Nameplate + Text")]
    public TextMeshProUGUI textoNome;
    public TextMeshProUGUI textoLinha;
    [Tooltip("Background image behind the speaker's name (a button sprite). Follows the name.")]
    public Image fundoNome;
    [Tooltip("Colour applied to the dialogue text (name + line).")]
    public Color corTexto = new Color(0.141f, 0.133f, 0.133f, 1f);   // #242222

    [Header("Nameplate position (optional)")]
    public RectTransform ancoraNomeEsquerda;
    public RectTransform ancoraNomeDireita;

    [Header("Player identity (left side, shared)")]
    public string nomeJogador = "Millie";
    public Sprite retratoJogador;
    [Tooltip("The player's voice, played while the left character speaks. " +
             "Each NPC's voice lives on its DialogoData.voz.")]
    public AudioClip vozJogador;

    [Header("Choice buttons")]
    [Tooltip("Background sprite for the option buttons (e.g. opcao1). Optional.")]
    public Sprite spriteOpcao;
    [Tooltip("Font for the option buttons. Falls back to the line text's font.")]
    public TMP_FontAsset fonteOpcoes;
    [Tooltip("Where the option buttons stack (anchored position inside the panel).")]
    public Vector2 posicaoOpcoes = new Vector2(0f, -40f);
    public Vector2 tamanhoOpcao  = new Vector2(820f, 66f);

    [Header("Portrait sizing")]
    public bool  normalizarRetratos = true;
    public float alturaRetrato = 500f;

    [Header("Speaker emphasis")]
    public Color corAtivo   = Color.white;
    public Color corInativo = new Color(0.45f, 0.45f, 0.45f, 1f);
    public float realceAltura = 0f;

    [Header("Behaviour")]
    public bool aceitarTeclas = true;
    public bool pausarJogo = true;
    public bool alinharTextoPorFalante = false;

    [Header("Voice timing (talk lasts ∝ line length)")]
    [Tooltip("Seconds of voice per character of the line.")]
    public float tempoPorLetra = 0.045f;
    [Tooltip("Shortest a line ever talks for.")]
    public float tempoVozMin = 0.5f;
    [Tooltip("Longest a line ever talks for.")]
    public float tempoVozMax = 4f;

    public bool EstaAtivo { get; private set; }

    // ── Runtime ──────────────────────────────────────────────────────────────
    private DialogoData          dialogoAtual;
    private List<LinhaDialogo>   pendentes = new List<LinhaDialogo>();
    private System.Action        onComplete;
    private Vector2              baseNomePos;
    private float               baseYEsquerda, baseYDireita;
    private bool                basesCapturadas;
    private int                 frameIniciado = -1;
    private AudioSource         fonteVoz;
    private float               vozPararEm;          // unscaled time to stop the voice

    private RectTransform       containerOpcoes;
    private readonly List<GameObject> botoesOpcao = new List<GameObject>();
    private bool                opcoesVisiveis;

    // ═══════════════════════════════════════════════════════════════════════
    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Debug.LogWarning("[Dialogo] Já existe um Gestor_Dialogo. A remover este componente duplicado.");
            Destroy(this);
            return;
        }
        Instancia = this;

        fonteVoz = gameObject.AddComponent<AudioSource>();
        fonteVoz.playOnAwake = false;

        if (painel != null) painel.SetActive(false);
        if (botaoAvancar != null) botaoAvancar.onClick.AddListener(Avancar);
    }

    void CapturarBases()
    {
        if (basesCapturadas) return;
        if (textoNome  != null) textoNome.color  = corTexto;   // #242222 by default
        if (textoLinha != null) textoLinha.color = corTexto;
        if (textoNome != null) baseNomePos = textoNome.rectTransform.anchoredPosition;
        if (retratoEsquerda != null) baseYEsquerda = retratoEsquerda.rectTransform.anchoredPosition.y;
        if (retratoDireita  != null) baseYDireita  = retratoDireita.rectTransform.anchoredPosition.y;
        basesCapturadas = true;
    }

    void Update()
    {
        // Talking lasts only as long as the line's text — stop the voice once the
        // computed time is up (unscaled, because the game is paused during dialog).
        if (fonteVoz != null && fonteVoz.isPlaying && Time.unscaledTime >= vozPararEm)
            fonteVoz.Stop();

        if (!EstaAtivo || !aceitarTeclas || opcoesVisiveis) return;   // choices must be clicked
        if (Time.frameCount == frameIniciado) return;

        bool tecla = Keyboard.current != null &&
                    (Keyboard.current.eKey.wasPressedThisFrame ||
                     Keyboard.current.spaceKey.wasPressedThisFrame ||
                     Keyboard.current.enterKey.wasPressedThisFrame);
        bool clique = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (tecla || clique) Avancar();
    }

    // ── Public API ─────────────────────────────────────────────────────────
    public void Iniciar(DialogoData data, System.Action concluido = null)
    {
        if (data == null || data.linhas == null || data.linhas.Length == 0)
        {
            Debug.LogWarning("[Dialogo] Dados inválidos (sem linhas).");
            concluido?.Invoke();
            return;
        }

        CapturarBases();

        dialogoAtual  = data;
        pendentes.Clear();
        pendentes.AddRange(data.linhas);
        onComplete    = concluido;
        EstaAtivo     = true;
        frameIniciado = Time.frameCount;

        if (painel != null) painel.SetActive(true);
        else
        {
            Debug.LogError("[Dialogo] O campo 'painel' não está atribuído no Gestor_Dialogo!");
            EstaAtivo = false;
            onComplete?.Invoke();
            return;
        }

        if (pausarJogo) Time.timeScale = 0f;

        if (retratoEsquerda != null)
        {
            retratoEsquerda.sprite  = retratoJogador;
            retratoEsquerda.enabled = retratoJogador != null;
        }

        MostrarProxima();
    }

    public void Avancar()
    {
        if (!EstaAtivo || opcoesVisiveis) return;
        MostrarProxima();
    }

    public void Fechar()
    {
        EstaAtivo = false;
        EsconderOpcoes();
        if (painel != null) painel.SetActive(false);
        if (fonteVoz != null) fonteVoz.Stop();

        if (pausarJogo) Time.timeScale = 1f;

        var cb       = onComplete;
        onComplete   = null;
        dialogoAtual = null;
        pendentes.Clear();
        cb?.Invoke();
    }

    // ── Flow ───────────────────────────────────────────────────────────────
    void MostrarProxima()
    {
        if (pendentes.Count == 0) { Fechar(); return; }

        LinhaDialogo linha = pendentes[0];
        pendentes.RemoveAt(0);

        if (linha.opcoes != null && linha.opcoes.Length > 0)
        {
            MostrarOpcoes(linha.opcoes);   // wait for the player to pick
            return;
        }

        AtualizarUI(linha);
    }

    void EscolherOpcao(int i, Opcao[] ops)
    {
        EsconderOpcoes();
        if (i >= 0 && i < ops.Length && ops[i].resposta != null)
        {
            var conv = new List<LinhaDialogo>(ops[i].resposta.Length);
            foreach (var r in ops[i].resposta)
                conv.Add(new LinhaDialogo { falante = r.falante, texto = r.texto, expressao = r.expressao });
            pendentes.InsertRange(0, conv);   // splice the reply in next
        }
        MostrarProxima();
    }

    // ── Per-line UI ──────────────────────────────────────────────────────────
    void AtualizarUI(LinhaDialogo linha)
    {
        bool falaJogador = linha.falante == Falante.Esquerda;

        if (retratoDireita != null)
        {
            Sprite sprNpc = (linha.expressao != null && !falaJogador) ? linha.expressao : dialogoAtual.retrato;
            retratoDireita.sprite  = sprNpc;
            retratoDireita.enabled = sprNpc != null;
            AjustarRetrato(retratoDireita);
        }

        if (retratoEsquerda != null && falaJogador && linha.expressao != null)
            retratoEsquerda.sprite = linha.expressao;
        else if (retratoEsquerda != null && falaJogador)
            retratoEsquerda.sprite = retratoJogador;
        AjustarRetrato(retratoEsquerda);

        if (textoNome != null)
            textoNome.text = falaJogador ? nomeJogador : dialogoAtual.nomePersonagem;

        if (textoLinha != null)
        {
            textoLinha.text = linha.texto;
            if (alinharTextoPorFalante)
                textoLinha.alignment = falaJogador ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.TopRight;
        }

        PosicionarNome(falaJogador);
        AplicarRealce(falaJogador);
        TocarVoz(falaJogador ? vozJogador : dialogoAtual.voz, linha.texto);
    }

    void TocarVoz(AudioClip c, string texto)
    {
        if (fonteVoz == null) return;
        if (c == null) { fonteVoz.Stop(); return; }
        fonteVoz.clip = c;
        fonteVoz.loop = true;
        fonteVoz.time = Random.Range(0f, Mathf.Max(0.01f, c.length * 0.85f));
        fonteVoz.Play();

        // Talk only for as long as the line is — proportional to its text length.
        int n = string.IsNullOrEmpty(texto) ? 0 : texto.Length;
        vozPararEm = Time.unscaledTime + Mathf.Clamp(n * tempoPorLetra, tempoVozMin, tempoVozMax);
    }

    // ── Choice buttons (built at runtime) ──────────────────────────────────────
    void MostrarOpcoes(Opcao[] ops)
    {
        opcoesVisiveis = true;
        if (fonteVoz != null) fonteVoz.Stop();   // quiet while the player decides

        if (containerOpcoes == null)
        {
            var go = new GameObject("OpcoesDialogo", typeof(RectTransform));
            containerOpcoes = go.GetComponent<RectTransform>();
            containerOpcoes.SetParent(painel.transform, false);
            containerOpcoes.anchorMin = containerOpcoes.anchorMax = new Vector2(0.5f, 0.5f);
            containerOpcoes.pivot = new Vector2(0.5f, 0.5f);
            containerOpcoes.anchoredPosition = posicaoOpcoes;
            var vlg = go.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10; vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false; vlg.childForceExpandHeight = false;
            var fit = go.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;
        }
        containerOpcoes.gameObject.SetActive(true);

        var font = fonteOpcoes != null ? fonteOpcoes : (textoLinha != null ? textoLinha.font : null);
        for (int i = 0; i < ops.Length; i++)
        {
            int idx = i;
            var bt = new GameObject("Opcao" + i, typeof(RectTransform));
            bt.transform.SetParent(containerOpcoes, false);
            var le = bt.AddComponent<LayoutElement>();
            le.preferredWidth = tamanhoOpcao.x; le.preferredHeight = tamanhoOpcao.y;
            var img = bt.AddComponent<Image>();
            if (spriteOpcao != null) { img.sprite = spriteOpcao; img.type = Image.Type.Sliced; img.color = Color.white; }
            else img.color = new Color(0.20f, 0.16f, 0.12f, 0.96f);
            var btn = bt.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => EscolherOpcao(idx, ops));

            var lblGO = new GameObject("Label", typeof(RectTransform));
            lblGO.transform.SetParent(bt.transform, false);
            var lblRT = (RectTransform)lblGO.transform;
            lblRT.anchorMin = Vector2.zero; lblRT.anchorMax = Vector2.one;
            lblRT.offsetMin = new Vector2(24, 4); lblRT.offsetMax = new Vector2(-24, -4);
            var lbl = lblGO.AddComponent<TextMeshProUGUI>();
            if (font != null) lbl.font = font;
            lbl.text = ops[i].textoOpcao;
            lbl.fontSize = 28; lbl.alignment = TextAlignmentOptions.Center;
            lbl.color = new Color(0.96f, 0.93f, 0.85f);
            lbl.enableAutoSizing = true; lbl.fontSizeMin = 16; lbl.fontSizeMax = 30;

            botoesOpcao.Add(bt);
        }
    }

    void EsconderOpcoes()
    {
        opcoesVisiveis = false;
        for (int i = 0; i < botoesOpcao.Count; i++) if (botoesOpcao[i] != null) Destroy(botoesOpcao[i]);
        botoesOpcao.Clear();
        if (containerOpcoes != null) containerOpcoes.gameObject.SetActive(false);
    }

    // ── Portrait / nameplate / emphasis (unchanged) ─────────────────────────────
    void AjustarRetrato(Image img)
    {
        if (!normalizarRetratos || img == null || img.sprite == null) return;
        Rect r = img.sprite.rect;
        if (r.height <= 0f) return;
        float aspect = r.width / r.height;
        img.rectTransform.sizeDelta = new Vector2(alturaRetrato * aspect, alturaRetrato);
    }

    void PosicionarNome(bool falaJogador)
    {
        if (textoNome == null) return;
        RectTransform alvo = falaJogador ? ancoraNomeEsquerda : ancoraNomeDireita;
        if (alvo != null) textoNome.rectTransform.anchoredPosition = alvo.anchoredPosition;

        // Centre the nameplate on the name's box, wherever the name moves.
        if (fundoNome != null)
            fundoNome.rectTransform.position =
                textoNome.rectTransform.TransformPoint(textoNome.rectTransform.rect.center);
    }

    void AplicarRealce(bool falaJogador)
    {
        if (retratoEsquerda != null)
        {
            retratoEsquerda.color = falaJogador ? corAtivo : corInativo;
            NudgeY(retratoEsquerda.rectTransform, baseYEsquerda, falaJogador);
        }
        if (retratoDireita != null)
        {
            retratoDireita.color = falaJogador ? corInativo : corAtivo;
            NudgeY(retratoDireita.rectTransform, baseYDireita, !falaJogador);
        }
    }

    void NudgeY(RectTransform rt, float baseY, bool ativo)
    {
        if (realceAltura == 0f) return;
        Vector2 p = rt.anchoredPosition;
        p.y = baseY + (ativo ? realceAltura : 0f);
        rt.anchoredPosition = p;
    }
}
