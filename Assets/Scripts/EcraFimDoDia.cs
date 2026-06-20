using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  EcraFimDoDia
//  ────────────
//  Shows the end-of-day summary (money made, customers served, customers lost)
//  when Gestor_Dia.OnFimDoDia fires. Pops in with an animation, pauses the game,
//  and the Continue button starts the next day.
//
//  The three numbers count up from 0 to their value. Uses unscaled time so the
//  count animates even though the game is paused (Time.timeScale = 0).
//
//  Put this on an always-active object (the Canvas), NOT on the panel it toggles.
// ─────────────────────────────────────────────────────────────────────────────

public class EcraFimDoDia : MonoBehaviour
{
    public GameObject      painel;
    public TextMeshProUGUI textoDinheiro;
    public TextMeshProUGUI textoServidos;
    public TextMeshProUGUI textoPerdidos;
    public Button          botaoContinuar;
    public bool            pausar = true;

    [Tooltip("Seconds the numbers take to count up from 0 to their value.")]
    public float duracaoContagem = 0.8f;

    void Awake()
    {
        if (painel != null) painel.SetActive(false);
        if (botaoContinuar != null) botaoContinuar.onClick.AddListener(Continuar);
    }

    void OnEnable()  => Gestor_Dia.OnFimDoDia += Mostrar;
    void OnDisable() => Gestor_Dia.OnFimDoDia -= Mostrar;

    void Mostrar(int dinheiroFeito, int servidos, int perdidos)
    {
        if (painel != null) painel.SetActive(true);
        if (pausar) Time.timeScale = 0f;

        StopAllCoroutines();
        StartCoroutine(ContarTudo(dinheiroFeito, servidos, perdidos));
    }

    IEnumerator ContarTudo(int dinheiro, int servidos, int perdidos)
    {
        // Reset to zero immediately so the count always starts from 000.
        Definir(textoDinheiro, 0);
        Definir(textoServidos, 0);
        Definir(textoPerdidos, 0);

        float t = 0f;
        float dur = Mathf.Max(0.01f, duracaoContagem);
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            Definir(textoDinheiro, Mathf.RoundToInt(Mathf.Lerp(0, dinheiro, k)));
            Definir(textoServidos, Mathf.RoundToInt(Mathf.Lerp(0, servidos, k)));
            Definir(textoPerdidos, Mathf.RoundToInt(Mathf.Lerp(0, perdidos, k)));
            yield return null;
        }

        // Land exactly on the final values.
        Definir(textoDinheiro, dinheiro);
        Definir(textoServidos, servidos);
        Definir(textoPerdidos, perdidos);
    }

    // Zero-padded to 3 digits to match the "000" slots in the art.
    static void Definir(TextMeshProUGUI campo, int valor)
    {
        if (campo != null) campo.text = valor.ToString("D3");
    }

    void Continuar()
    {
        StopAllCoroutines();
        if (pausar) Time.timeScale = 1f;
        if (painel != null) painel.SetActive(false);
        if (Gestor_Dia.Instancia != null) Gestor_Dia.Instancia.IniciarDia();   // next day
    }
}
