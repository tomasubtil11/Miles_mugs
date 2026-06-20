using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
//  Controla_jogador
//  ────────────────
//  Top-down player controller: WASD movement, E to interact, sprite swap for
//  the drink they're carrying, opens minijogos at machines and delivers /
//  talks to NPCs (NPCBase covers both cliente and falante).
// ─────────────────────────────────────────────────────────────────────────────

public class Controla_jogador : MonoBehaviour
{
    [Header("Sprite & Movement")]
    public GameObject SpritePlayer;
    public float Velocidade;
    public float limiteEsquerda = -8f, limiteDireita = 8f;
    public float limiteCima     =  4f, limiteBaixo   = -4f;

    [Header("Shadow")]
    [Tooltip("Show / update the shadow.")]
    public bool      mostrarSombra   = true;
    [Tooltip("The shadow object in the scene (a child of the body). Edit its sprite/size/" +
             "colour freely — the code keeps it glued to the sprite's bottom. " +
             "Created by 'MilesMugs ▸ Add Player Shadow'.")]
    public Transform sombra;
    [Tooltip("Fine nudge from the sprite's bottom-centre (world units).")]
    public Vector2   offsetSombra    = Vector2.zero;
    [Tooltip("How far the shadow shifts OPPOSITE to where the player is facing " +
             "(facing down/idle → shadow up, and vice-versa).")]
    public float     distanciaSombra = 0.12f;
    [Header("Shadow — fallback only (if 'sombra' is empty)")]
    public Vector2   tamanhoSombra   = new Vector2(0.32f, 0.20f);
    public Color     corSombra       = new Color(0f, 0f, 0f, 0.35f);

    [Header("Interaction")]
    public Button     botaoInteragir;
    public float      distanciaMaxima = 1.5f;
    public float      fadeSpeed       = 5f;
    public float      offsetY         = 0.3f;
    public GameObject painelMinijogo;
    public GameObject overlay;

    [Header("Pancake Station (stove)")]
    [Tooltip("Panel opened when interacting with the stove instead of the coffee panel.")]
    public GameObject       painelPanquecas;
    public MinijogoPanquecas minijogoPanquecas;
    [Tooltip("Machine-name fragment that routes to the pancake panel. Matches 'fogão' / 'ponto_fogão'.")]
    public string           nomeMaquinaPanquecas = "fogão";

    [Header("Tea Station (kettle)")]
    [Tooltip("The tea-selection panel (with MenuCha). Opened when the kettle is idle.")]
    public GameObject painelCha;
    public MenuCha    menuCha;

    [Header("Smoothie Station (blender)")]
    [Tooltip("Panel opened when interacting with the blender instead of the coffee panel.")]
    public GameObject       painelBatidos;
    public MinijogoBatidos  minijogoBatidos;
    [Tooltip("Machine-name fragment that routes to the smoothie panel. Matches 'batedeira'.")]
    public string           nomeMaquinaBatidos = "batedeira";

    [Header("Inventory")]
    public SpriteRenderer spriteCarregado;
    public Sprite[]       spritesBebidasCarregadas;

    [Header("Animation (set by Build Character Animations)")]
    [Tooltip("Player animator controller used while empty-handed.")]
    public RuntimeAnimatorController ctrlSemTabuleiro;
    [Tooltip("Player animator controller used while carrying a drink (tray version).")]
    public RuntimeAnimatorController ctrlComTabuleiro;

    [Header("Debug")]
    [Tooltip("If checked: T = +25 XP, R = +10 Reputação, M = +20 Dinheiro. Turn off before shipping.")]
    public bool debugKeysAtivas = true;

    // ── Runtime ─────────────────────────────────────────────────────────────
    private bool       temBebida;
    private TipoBebida bebidaCarregada;
    private bool       janelaAberta;

    private List<Transform> maquinas       = new List<Transform>();
    private Transform       maquinaMaisProxima;
    // The "ponto_X" transform sits down where the player stands; the machine's own
    // trigger collider sits up on the counter, on the visible machine. We float the
    // E button over that collider's centre. Cached once per machine.
    private Dictionary<Transform, Collider2D> colisorMaquina = new Dictionary<Transform, Collider2D>();
    private List<NPCBase>   npcs           = new List<NPCBase>();
    private NPCBase         npcMaisProximo;
    private NPCBase         npcIconeOculto;   // NPC whose icon we hid for proximity
    private List<LugarInterativo> lugares  = new List<LugarInterativo>();
    private LugarInterativo lugarMaisProximo;

    private GameObject  painelAtivo;          // which minigame panel is currently open
    private CanvasGroup canvasGroup;
    private Vector3     ultimaPosicaoBotao;
    private Rigidbody2D rb;
    private Animator    animatorPlayer;

    // ═══════════════════════════════════════════════════════════════════════
    void Start()
    {
        rb              = GetComponent<Rigidbody2D>();
        animatorPlayer  = SpritePlayer.GetComponent<Animator>();

        foreach (GameObject m in GameObject.FindGameObjectsWithTag("Maquina"))
        {
            maquinas.Add(m.transform);
            // The machine's trigger collider (on the ponto or its parent) marks where
            // the machine actually is on the counter — that's where the E should float.
            colisorMaquina[m.transform] = m.GetComponentInParent<Collider2D>();
        }
        foreach (GameObject n in GameObject.FindGameObjectsWithTag("NPC"))
        {
            NPCBase nb = n.GetComponent<NPCBase>();
            if (nb != null) npcs.Add(nb);
        }
        foreach (GameObject l in GameObject.FindGameObjectsWithTag("Lugar"))
        {
            LugarInterativo li = l.GetComponent<LugarInterativo>();
            if (li != null) lugares.Add(li);
        }

        canvasGroup = botaoInteragir.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = botaoInteragir.gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        botaoInteragir.gameObject.SetActive(false);
        painelMinijogo.SetActive(false);
        overlay.SetActive(false);
        AtualizarSpriteCarregado();

        if (mostrarSombra && sombra == null && SpritePlayer != null) CriarSombra();   // fallback
    }

    // ── Shadow: glued to the sprite's bottom-centre, shifted OPPOSITE to facing
    //    (facing down / idle → up; up → down; left → right; right → left). ─────────
    private SpriteRenderer corpoSR;
    private Vector2        viradoPara = Vector2.down;   // idle defaults to facing down
    private bool           baseSombraOk;
    private Vector2        baseSombraOff;   // feet position relative to the body (captured once)
    static  Sprite         _spriteSombra;

    void LateUpdate()
    {
        if (sombra == null || SpritePlayer == null) return;
        if (corpoSR == null) corpoSR = SpritePlayer.GetComponent<SpriteRenderer>();
        if (corpoSR == null) return;

        // Capture the feet offset ONCE (from the idle sprite) and reuse it, so the
        // shadow doesn't drop when a taller/lower walk frame plays (e.g. side-walk).
        if (!baseSombraOk)
        {
            Vector3 bp = SpritePlayer.transform.position;
            Bounds  b0 = corpoSR.bounds;
            baseSombraOff = new Vector2(b0.center.x - bp.x, b0.min.y - bp.y);
            baseSombraOk = true;
        }

        // Update facing from input; keep last facing while idle.
        if (!janelaAberta && !DialogoBloqueia() && Keyboard.current != null)
        {
            if      (Keyboard.current.wKey.IsPressed()) viradoPara = Vector2.up;
            else if (Keyboard.current.sKey.IsPressed()) viradoPara = Vector2.down;
            else if (Keyboard.current.aKey.IsPressed()) viradoPara = Vector2.left;
            else if (Keyboard.current.dKey.IsPressed()) viradoPara = Vector2.right;
        }
        Vector2 dir = -viradoPara;   // shadow points opposite to facing

        Vector3 p = SpritePlayer.transform.position;
        sombra.position = new Vector3(
            p.x + baseSombraOff.x + offsetSombra.x + dir.x * distanciaSombra,
            p.y + baseSombraOff.y + offsetSombra.y + dir.y * distanciaSombra,
            sombra.position.z);
    }

    // Fallback: build a basic shadow at runtime if none is assigned in the inspector.
    void CriarSombra()
    {
        var go = new GameObject("Sombra");
        go.transform.SetParent(SpritePlayer.transform, false);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteSombra();
        sr.color  = corSombra;
        sr.sortingLayerName = "Chao";   // above the floor, below furniture & characters
        sr.sortingOrder     = 10;

        Vector3 ls = SpritePlayer.transform.lossyScale;
        go.transform.localScale = new Vector3(tamanhoSombra.x / Mathf.Max(0.0001f, ls.x),
                                              tamanhoSombra.y / Mathf.Max(0.0001f, ls.y), 1f);
        sombra = go.transform;
    }

    // 1×1 white sprite at 1 px-per-unit (used only by the runtime fallback).
    static Sprite SpriteSombra()
    {
        if (_spriteSombra == null)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _spriteSombra = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
        return _spriteSombra;
    }

    // ── Movement (physics) ──────────────────────────────────────────────────
    void FixedUpdate()
    {
        if (janelaAberta || DialogoBloqueia()) { rb.linearVelocity = Vector2.zero; return; }

        Vector2 mov = Vector2.zero;
        if (Keyboard.current.aKey.IsPressed()) mov += Vector2.left;
        if (Keyboard.current.dKey.IsPressed()) mov += Vector2.right;
        if (Keyboard.current.wKey.IsPressed()) mov += Vector2.up;
        if (Keyboard.current.sKey.IsPressed()) mov += Vector2.down;

        rb.linearVelocity = mov * Velocidade;

        Vector2 pos = rb.position;
        pos.x = Mathf.Clamp(pos.x, limiteEsquerda, limiteDireita);
        pos.y = Mathf.Clamp(pos.y, limiteBaixo,    limiteCima);
        rb.position = pos;
    }

    // ── Per-frame logic ─────────────────────────────────────────────────────
    void Update()
    {
        if (janelaAberta)
        {
            if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.Passos(false);
            if (Keyboard.current.escapeKey.wasPressedThisFrame) FecharJanela();
            return;
        }

        // While a dialog is open, hide the interact button and do nothing else.
        if (DialogoBloqueia())
        {
            if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.Passos(false);
            if (botaoInteragir != null) botaoInteragir.gameObject.SetActive(false);
            return;
        }

        AtualizarAnimacao();
        AtualizarProximidade();
        GerirIconeNPCProximo();
        AtualizarBotaoInteragir();

        // E key fires LAST so it uses the proximity values from this same frame
        if (!DialogoBloqueia() && Keyboard.current.eKey.wasPressedThisFrame)
            AoInteragir();

        // ── DEBUG KEYS (toggle via the Inspector field above) ────────────────
        if (debugKeysAtivas)
        {
            if (Keyboard.current.tKey.wasPressedThisFrame && Gestor_HUD.Instancia != null)
            {
                Gestor_HUD.Instancia.AdicionarXP(25);
                Debug.Log("<color=magenta>[DEBUG]</color> +25 XP");
            }
            if (Keyboard.current.rKey.wasPressedThisFrame && Gestor_HUD.Instancia != null)
            {
                Gestor_HUD.Instancia.AdicionarReputacao(10);
                Debug.Log("<color=magenta>[DEBUG]</color> +10 Reputação");
            }
            if (Keyboard.current.mKey.wasPressedThisFrame && Gestor_HUD.Instancia != null)
            {
                Gestor_HUD.Instancia.AdicionarDinheiro(20);
                Debug.Log("<color=magenta>[DEBUG]</color> +20 Dinheiro");
            }
        }
    }

    bool DialogoBloqueia() => Gestor_Dialogo.Instancia != null && Gestor_Dialogo.Instancia.EstaAtivo;

    // ── Animation ───────────────────────────────────────────────────────────
    void AtualizarAnimacao()
    {
        Vector2 vel = rb.linearVelocity;
        if (vel.sqrMagnitude < 0.01f)
        {
            animatorPlayer.Play("idle");
            if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.Passos(false);
            return;
        }

        if      (Keyboard.current.aKey.IsPressed()) animatorPlayer.Play("esq");
        else if (Keyboard.current.dKey.IsPressed()) animatorPlayer.Play("dir");
        else if (Keyboard.current.wKey.IsPressed()) animatorPlayer.Play("cima");
        else if (Keyboard.current.sKey.IsPressed()) animatorPlayer.Play("baixo");

        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.Passos(true);
    }

    // ── Proximity ───────────────────────────────────────────────────────────
    void AtualizarProximidade()
    {
        maquinaMaisProxima = null;
        float menor = distanciaMaxima;
        foreach (Transform m in maquinas)
        {
            // Measure to the machine's collider (the visible machine on the counter),
            // not the ponto transform — so the E appears for the machine the player is
            // actually standing next to.
            float d;
            if (colisorMaquina.TryGetValue(m, out var col) && col != null)
                d = Vector2.Distance(transform.position, col.ClosestPoint(transform.position));
            else
                d = Vector2.Distance(transform.position, m.position);
            if (d < menor) { menor = d; maquinaMaisProxima = m; }
        }

        npcMaisProximo = null;
        float menorN = distanciaMaxima;
        foreach (NPCBase n in npcs)
        {
            if (n == null) continue;
            float d = Vector2.Distance(transform.position, n.transform.position);
            if (d < menorN) { menorN = d; npcMaisProximo = n; }
        }

        lugarMaisProximo = null;
        float menorL = distanciaMaxima;
        foreach (LugarInterativo l in lugares)
        {
            if (l == null) continue;
            float d = Vector2.Distance(transform.position, l.transform.position);
            if (d < menorL) { menorL = d; lugarMaisProximo = l; }
        }
    }

    // Hide the nearest NPC's attention icon (exclamation / speech bubble) so only
    // the floating "E" shows over it; restore it on the NPC we just stepped away from.
    void GerirIconeNPCProximo()
    {
        if (npcMaisProximo == npcIconeOculto) return;
        if (npcIconeOculto != null) npcIconeOculto.DefinirJogadorPerto(false);
        if (npcMaisProximo != null) npcMaisProximo.DefinirJogadorPerto(true);
        npcIconeOculto = npcMaisProximo;
    }

    void AtualizarBotaoInteragir()
    {
        if (botaoInteragir == null) return;

        // Recover the CanvasGroup if it was lost (e.g. button was swapped at runtime).
        if (canvasGroup == null)
        {
            canvasGroup = botaoInteragir.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = botaoInteragir.gameObject.AddComponent<CanvasGroup>();
        }

        Vector3? alvo = null;
        if      (npcMaisProximo     != null) alvo = npcMaisProximo.transform.position;
        else if (maquinaMaisProxima != null)
        {
            // Centre the button on the machine's collider (up on the counter), not on
            // the ponto transform (down where the player stands).
            alvo = (colisorMaquina.TryGetValue(maquinaMaisProxima, out var col) && col != null)
                 ? (Vector3)col.bounds.center
                 : maquinaMaisProxima.position;
        }
        else if (lugarMaisProximo   != null) alvo = lugarMaisProximo.transform.position;

        Camera cam = Camera.main;

        if (alvo.HasValue && cam != null)
        {
            botaoInteragir.gameObject.SetActive(true);
            ultimaPosicaoBotao = cam.WorldToScreenPoint(alvo.Value + Vector3.up * offsetY);
            botaoInteragir.transform.position = ultimaPosicaoBotao;
            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, 1f, fadeSpeed * Time.deltaTime);
        }
        else
        {
            botaoInteragir.transform.position = ultimaPosicaoBotao;
            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, 0f, fadeSpeed * Time.deltaTime);
            if (canvasGroup.alpha < 0.01f) botaoInteragir.gameObject.SetActive(false);
        }
    }

    // ── Interactions ────────────────────────────────────────────────────────
    public void AoInteragir()
    {
        // Click/clack when the player actually engages something nearby.
        if (Gestor_Audio.Instancia != null &&
            (npcMaisProximo != null || maquinaMaisProxima != null || lugarMaisProximo != null))
            Gestor_Audio.Instancia.Interacao();

        if (npcMaisProximo != null)
        {
            // Try delivery first if the NPC is waiting for one
            if (temBebida && npcMaisProximo.EstaAEsperarEntrega())
            {
                TipoBebida entregue = bebidaCarregada;
                if (npcMaisProximo.TentarReceber(entregue))
                {
                    Vector3 posCliente = npcMaisProximo.transform.position;
                    LimparInventario();
                    if (Gestor_HUD.Instancia != null)
                    {
                        int ganho = Gestor_HUD.Instancia.RegistarEntregaCorreta(entregue);
                        PopupRecompensa.Mostrar(posCliente, "+$" + ganho);
                    }
                }
                return;
            }
            npcMaisProximo.Interagir();
        }
        else if (maquinaMaisProxima != null)
        {
            // The kettle (MaquinaCha) is state-driven, not a one-shot minigame.
            MaquinaCha cha = maquinaMaisProxima.GetComponent<MaquinaCha>();
            if (cha != null)
            {
                if (cha.EstaPronta())      RecolherBebida(cha.Recolher()); // collect the brewed tea
                else if (cha.EstaVazia())  AbrirMenuCha(cha);              // pick a tea
                // while brewing: nothing to do
                return;
            }
            AbrirJanela(maquinaMaisProxima.name);
        }
        else if (lugarMaisProximo != null)
        {
            lugarMaisProximo.Interagir();
        }
    }

    // ── Inventory ───────────────────────────────────────────────────────────
    public void RecolherBebida(TipoBebida bebida)
    {
        bebidaCarregada = bebida;
        temBebida       = true;
        AtualizarSpriteCarregado();
    }

    public void LimparInventario()
    {
        temBebida = false;
        AtualizarSpriteCarregado();
    }

    void AtualizarSpriteCarregado()
    {
        // Swap the player to the tray animations while carrying a drink.
        if (animatorPlayer != null)
        {
            var alvo = temBebida ? ctrlComTabuleiro : ctrlSemTabuleiro;
            if (alvo != null && animatorPlayer.runtimeAnimatorController != alvo)
                animatorPlayer.runtimeAnimatorController = alvo;   // AtualizarAnimacao re-Plays next frame
        }

        if (spriteCarregado == null) return;

        bool valido = temBebida && spritesBebidasCarregadas != null &&
                      (int)bebidaCarregada < spritesBebidasCarregadas.Length;
        spriteCarregado.enabled = valido;
        if (valido) spriteCarregado.sprite = spritesBebidasCarregadas[(int)bebidaCarregada];
    }

    // ── Minijogo window ─────────────────────────────────────────────────────
    void AbrirJanela(string nomeMaquina)
    {
        janelaAberta      = true;
        rb.linearVelocity = Vector2.zero;
        overlay.SetActive(true);
        botaoInteragir.gameObject.SetActive(false);

        // Stove → pancakes; blender → smoothies; everything else → coffee.
        bool ehFogao = painelPanquecas != null &&
                       !string.IsNullOrEmpty(nomeMaquinaPanquecas) &&
                       nomeMaquina.Contains(nomeMaquinaPanquecas);
        bool ehBatedeira = painelBatidos != null &&
                           !string.IsNullOrEmpty(nomeMaquinaBatidos) &&
                           nomeMaquina.Contains(nomeMaquinaBatidos);

        if (ehFogao)
        {
            painelAtivo = painelPanquecas;
            painelPanquecas.SetActive(true);
            if (minijogoPanquecas != null) minijogoPanquecas.Reiniciar();
        }
        else if (ehBatedeira)
        {
            painelAtivo = painelBatidos;
            painelBatidos.SetActive(true);
            if (minijogoBatidos != null) minijogoBatidos.Reiniciar();
        }
        else
        {
            painelAtivo = painelMinijogo;
            if (painelMinijogo != null) painelMinijogo.SetActive(true);
        }

        Debug.Log($"Abrindo minijogo para: {nomeMaquina}");
    }

    // Tea station: open the selection menu for the given kettle.
    void AbrirMenuCha(MaquinaCha maquina)
    {
        janelaAberta      = true;
        rb.linearVelocity = Vector2.zero;
        overlay.SetActive(true);
        botaoInteragir.gameObject.SetActive(false);

        painelAtivo = painelCha;
        if (painelCha != null) painelCha.SetActive(true);
        if (menuCha   != null) menuCha.Abrir(maquina);
    }

    public void FecharJanela()
    {
        janelaAberta = false;
        overlay.SetActive(false);
        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.PararLoop();   // silence any ongoing task sound

        if (painelAtivo == painelPanquecas && painelPanquecas != null)
        {
            painelPanquecas.SetActive(false);   // Reiniciar() runs again on next open
        }
        else if (painelAtivo == painelBatidos && painelBatidos != null)
        {
            painelBatidos.SetActive(false);
        }
        else if (painelAtivo == painelCha && painelCha != null)
        {
            painelCha.SetActive(false);
        }
        else if (painelMinijogo != null)
        {
            painelMinijogo.SetActive(false);
            var minijogo = painelMinijogo.GetComponent<Minijogo_cafe>();
            if (minijogo != null) minijogo.Reset();
        }

        painelAtivo = null;
    }

    // ── External NPC registration (called by Gestor_NPC) ────────────────────
    public void AdicionarNPC(NPCBase npc) => npcs.Add(npc);
}
