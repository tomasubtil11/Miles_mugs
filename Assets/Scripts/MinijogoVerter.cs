using UnityEngine;
using UnityEngine.InputSystem;

public class Minijogo_verter : MonoBehaviour
{
    [Header("Animation")]
    public Animator animacaoMaquina;
    public string   nomeEstado = "verter"; // must match the state name in your Animator Controller

    [Header("Timing")]
    public float tempoTotal = 3f;

    [Header("Reference")]
    public Minijogo_cafe minijogoCafe;

    [Header("Audio")]
    [Tooltip("Sound for this pour step (espresso = maquina_cafe, milk = por_leite). " +
             "Set by Build Audio.")]
    public AudioClip somVerter;

    private float tempoAtual = 0f;
    private bool  aVerter    = false;
    private bool  concluido  = false;
    private bool  aguardarSoltarP = false;   // ignore P until it's released once after enable

    void Start()
    {
        // Start paused at frame 0
        if (animacaoMaquina != null)
        {
            animacaoMaquina.speed = 0f;
        }
    }

    void OnEnable()
    {
        // When this pour's panel is switched on (e.g. the espresso step just finished
        // and the milk step is now active), the player may still be holding P from the
        // previous step. Require a fresh release+press so one keypress can't cascade
        // through two steps (which made Cappuccino skip the milk step → latte art).
        aguardarSoltarP = true;
    }

    void Update()
    {
        // P key — same as pressing the button. Gated so a press carried over from the
        // previous step doesn't auto-start this one.
        if (Keyboard.current != null)
        {
            if (aguardarSoltarP)
            {
                if (!Keyboard.current.pKey.isPressed) aguardarSoltarP = false;
            }
            else if (Keyboard.current.pKey.wasPressedThisFrame)
            {
                IniciarVerter();
            }
        }

        if (!aVerter || concluido) return;

        tempoAtual += Time.deltaTime;
        if (tempoAtual >= tempoTotal)
        {
            tempoAtual = tempoTotal;
            concluido  = true;
            aVerter    = false;
            if (animacaoMaquina != null) animacaoMaquina.speed = 0f;
            if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.PararLoop(somVerter);
            Debug.Log("[Verter] Etapa concluida!");
            minijogoCafe.EtapaConcluida();
        }
    }

    public void IniciarVerter()
    {
        if (concluido) return;
        aVerter = true;
        if (Gestor_Audio.Instancia != null)
            Gestor_Audio.Instancia.IniciarLoop(somVerter, Gestor_Audio.Instancia.volumeMaquinaCafe);
        if (animacaoMaquina != null)
        {
            animacaoMaquina.Play(nomeEstado, 0, 0f); // rewind to frame 0
            animacaoMaquina.speed = 1f;              // start playing
        }
    }

    public void Reset()
    {
        tempoAtual = 0f;
        aVerter    = false;
        concluido  = false;
        aguardarSoltarP = true;   // re-arm P gate (panel may already be active on a drink switch)
        if (Gestor_Audio.Instancia != null) Gestor_Audio.Instancia.PararLoop(somVerter);
        if (animacaoMaquina != null)
        {
            animacaoMaquina.speed = 0f;
            if (gameObject.activeInHierarchy)
            {
                animacaoMaquina.Play(nomeEstado, 0, 0f);
                animacaoMaquina.Update(0f);
            }
        }
    }
}
