using UnityEngine;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  TextoFlutuante
//  ──────────────
//  Tiny self-destroying animation for a world-space TextMeshPro: a quick pop-in,
//  a gentle rise, and a fade-out over the back half of its life. Spawned by
//  PopupRecompensa whenever the player nails a delivery.
// ─────────────────────────────────────────────────────────────────────────────

public class TextoFlutuante : MonoBehaviour
{
    private float    subida;
    private float    duracao;
    private float    t;
    private Vector3  inicio;
    private Vector3  escalaFinal;
    private TMP_Text txt;

    public void Iniciar(float subida, float duracao)
    {
        this.subida  = subida;
        this.duracao = Mathf.Max(0.01f, duracao);
        inicio       = transform.position;
        escalaFinal  = transform.localScale;
        txt          = GetComponent<TMP_Text>();
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / duracao);

        // Rise, easing out toward the top.
        transform.position = inicio + Vector3.up * (subida * Mathf.SmoothStep(0f, 1f, k));

        // Pop-in over the first 15%, settle to final scale.
        float pop = Mathf.SmoothStep(0.6f, 1f, Mathf.Clamp01(k / 0.15f));
        transform.localScale = escalaFinal * pop;

        // Fully opaque until 50%, then fade out.
        if (txt != null)
        {
            Color c = txt.color;
            c.a = k < 0.5f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (k - 0.5f) / 0.5f);
            txt.color = c;
        }

        if (k >= 1f) Destroy(gameObject);
    }
}
