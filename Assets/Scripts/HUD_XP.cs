using System.Collections;
using UnityEngine;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  HUD_XP
//  ──────
//  Listens to Gestor_HUD.OnXPMudou and updates:
//    • a "Nível N" label
//    • an XP bar (RectTransform whose localScale.x is driven 0 → 1)
//
//  On level-up: bar lerps to 100%, holds briefly, snaps to 0, then lerps to
//  the new XP value. Looks like a satisfying "completion" pulse.
// ─────────────────────────────────────────────────────────────────────────────

public class HUD_XP : MonoBehaviour
{
    [Header("Level Label")]
    public TextMeshProUGUI textoNivel;
    public string formatoNivel = "Lv. {0}";

    [Header("XP Bar (pivot must be 0, 0.5)")]
    public RectTransform barraFill;

    [Header("Animation")]
    [Tooltip("How fast the bar lerps to the new value (0 = instant).")]
    public float velocidadeLerp = 6f;

    [Header("Level-Up Pulse")]
    [Tooltip("How close the bar must get to 1.0 before the level-up pulse 'completes'.")]
    [Range(0.9f, 0.999f)] public float limiarCompleto = 0.97f;
    [Tooltip("Seconds the bar stays full before snapping back to 0.")]
    public float pausaNoTopo = 0.18f;
    [Tooltip("Safety cap so the pulse can't get stuck if the lerp never reaches 1.")]
    public float tempoMaxPulse = 1.5f;

    private float    alvoFill   = 0f;
    private int      ultimoNivel = -1;
    private Coroutine pulseAtual;

    void OnEnable()
    {
        Gestor_HUD.OnXPMudou += AoMudarXP;
        if (Gestor_HUD.Instancia != null)
            AoMudarXP(Gestor_HUD.Instancia.GetXP(),
                      Gestor_HUD.Instancia.xpPorNivel,
                      Gestor_HUD.Instancia.GetNivel());
    }

    void OnDisable() => Gestor_HUD.OnXPMudou -= AoMudarXP;

    void Update()
    {
        if (barraFill == null) return;
        Vector3 sc = barraFill.localScale;
        sc.x = velocidadeLerp <= 0f
            ? alvoFill
            : Mathf.Lerp(sc.x, alvoFill, velocidadeLerp * Time.deltaTime);
        barraFill.localScale = sc;
    }

    void AoMudarXP(int xp, int xpPorNivel, int nivel)
    {
        if (textoNivel != null) textoNivel.text = string.Format(formatoNivel, nivel);
        float novoAlvo = xpPorNivel > 0 ? Mathf.Clamp01((float)xp / xpPorNivel) : 0f;

        // First-ever event (script startup) — just set without animating.
        if (ultimoNivel < 0)
        {
            ultimoNivel = nivel;
            alvoFill    = novoAlvo;
            return;
        }

        bool subiuNivel = nivel > ultimoNivel;
        ultimoNivel = nivel;

        if (subiuNivel)
        {
            if (pulseAtual != null) StopCoroutine(pulseAtual);
            pulseAtual = StartCoroutine(PulseLevelUp(novoAlvo));
        }
        else
        {
            alvoFill = novoAlvo;
        }
    }

    IEnumerator PulseLevelUp(float alvoFinal)
    {
        if (barraFill == null) yield break;

        // 1) Push the bar toward 100%
        alvoFill = 1f;

        // 2) Wait until it's visually near full (or safety timeout)
        float t = 0f;
        while (barraFill.localScale.x < limiarCompleto && t < tempoMaxPulse)
        {
            t += Time.deltaTime;
            yield return null;
        }

        // 3) Brief celebratory pause at full
        Vector3 sc = barraFill.localScale;
        sc.x = 1f;
        barraFill.localScale = sc;
        yield return new WaitForSeconds(pausaNoTopo);

        // 4) Snap to empty so the new level's lerp starts cleanly from 0
        sc.x = 0f;
        barraFill.localScale = sc;

        // 5) Lerp to the actual new XP fraction
        alvoFill   = alvoFinal;
        pulseAtual = null;
    }
}
