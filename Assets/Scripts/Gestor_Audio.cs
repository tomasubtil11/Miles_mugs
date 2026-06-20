using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  Gestor_Audio
//  ────────────
//  One singleton that owns every game sound (except dialogue voices, which the
//  Gestor_Dialogo plays itself).
//
//  • Momentary events (slice, flip, topping, interaction) are one-shots.
//  • Ongoing tasks (coffee/milk pour, kettle, blender, frying) LOOP while the
//    task runs and are stopped the moment it ends — so e.g. the coffee machine
//    goes quiet as soon as the pour finishes instead of playing the whole clip.
//  Per-sound volumes live below (the machines are dialled down).
//
//  Created/wired by:  MilesMugs ▸ Build Audio
// ─────────────────────────────────────────────────────────────────────────────

public class Gestor_Audio : MonoBehaviour
{
    public static Gestor_Audio Instancia { get; private set; }

    [Header("Ambience / Music")]
    public AudioClip somFundo;

    [Header("Player")]
    public AudioClip passos;
    public AudioClip interacao;

    [Header("Machines")]
    public AudioClip chaleira;
    public AudioClip batedeira;
    public AudioClip maquinaCafe;

    [Header("Pancakes")]
    public AudioClip panquecaCair;
    public AudioClip panquecaFritar;
    public AudioClip virarPanqueca;
    public AudioClip chantilly;

    [Header("Coffee")]
    public AudioClip porLeite;

    [Header("Smoothie")]
    public AudioClip facaCortar;

    [Header("Volumes")]
    [Range(0f, 1f)] public float volumeMusica      = 0.5f;
    [Range(0f, 1f)] public float volumeSFX         = 0.9f;   // one-shots
    [Range(0f, 1f)] public float volumeMaquinaCafe = 0.35f;  // coffee + milk pour (quieter)
    [Range(0f, 1f)] public float volumeChaleira    = 0.5f;
    [Range(0f, 1f)] public float volumeBatedeira   = 0.55f;
    [Range(0f, 1f)] public float volumeFritar      = 0.45f;

    // Sources are created at runtime so nothing extra needs wiring in the scene.
    private AudioSource fonteMusica, fonteSFX, fontePassos, fonteLoop, fonteCha;

    void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
        fonteMusica = Criar();
        fonteSFX    = Criar();
        fontePassos = Criar();
        fonteLoop   = Criar();   // modal minigame task loop (one task at a time)
        fonteCha    = Criar();   // kettle — may brew while the player does other things
    }

    AudioSource Criar() { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; return s; }

    void Start()
    {
        if (somFundo != null)
        {
            fonteMusica.clip = somFundo;
            fonteMusica.loop = true;
            fonteMusica.volume = volumeMusica;
            fonteMusica.Play();
        }
    }

    // ── One-shots (momentary) ───────────────────────────────────────────────────
    public void SFX(AudioClip c, float vol = -1f) { if (c != null) fonteSFX.PlayOneShot(c, vol < 0f ? volumeSFX : vol); }
    public void Interacao()     => SFX(interacao);
    public void Faca()          => SFX(facaCortar);
    public void VirarPanqueca() => SFX(virarPanqueca);
    public void PanquecaCair()  => SFX(panquecaCair);
    public void Chantilly()     => SFX(chantilly);

    // ── Footsteps loop ──────────────────────────────────────────────────────────
    public void Passos(bool aMover)
    {
        if (passos == null) return;
        if (aMover)
        {
            if (!fontePassos.isPlaying) { fontePassos.clip = passos; fontePassos.loop = true; fontePassos.volume = volumeSFX; fontePassos.Play(); }
        }
        else if (fontePassos.isPlaying) fontePassos.Stop();
    }

    // ── Modal task loop: coffee/milk pour, blender, frying ───────────────────────
    public void IniciarLoop(AudioClip c, float vol = 1f)
    {
        if (c == null) return;
        if (fonteLoop.isPlaying && fonteLoop.clip == c) { fonteLoop.volume = vol; return; }
        fonteLoop.clip = c; fonteLoop.loop = true; fonteLoop.volume = vol; fonteLoop.Play();
    }

    // Stop the loop. Pass a clip to only stop when THAT sound is the one playing
    // (so one task ending doesn't cut another); pass nothing to force-stop (e.g.
    // when a minigame window closes).
    public void PararLoop(AudioClip c = null)
    {
        if (fonteLoop.isPlaying && (c == null || fonteLoop.clip == c)) fonteLoop.Stop();
    }

    public void Batedeira()      => IniciarLoop(batedeira, volumeBatedeira);
    public void PararBatedeira() => PararLoop(batedeira);
    public void Fritar()         => IniciarLoop(panquecaFritar, volumeFritar);
    public void PararFritar()    => PararLoop(panquecaFritar);

    // ── Kettle (own source) ──────────────────────────────────────────────────────
    public void Chaleira()
    {
        if (chaleira == null) return;
        if (fonteCha.isPlaying && fonteCha.clip == chaleira) return;
        fonteCha.clip = chaleira; fonteCha.loop = true; fonteCha.volume = volumeChaleira; fonteCha.Play();
    }
    public void PararChaleira() { if (fonteCha.isPlaying) fonteCha.Stop(); }
}
