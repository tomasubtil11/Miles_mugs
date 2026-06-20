using UnityEngine;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  HUD_Dinheiro
//  ────────────
//  Standalone widget that listens to Gestor_HUD.OnDinheiroMudou and updates
//  its TextMeshPro label. Drop it on any GameObject with a TMP component.
//
//  The font size shrinks in discrete steps as the number grows, so the text
//  always fits the wooden plaque slot.
// ─────────────────────────────────────────────────────────────────────────────

public class HUD_Dinheiro : MonoBehaviour
{
    [Header("Display")]
    public TextMeshProUGUI texto;
    public string formato = "${0}";

    [Header("Font Size by Digit Count")]
    [Tooltip("Font size used when the formatted text has 1-3 characters (e.g. \"$5\", \"$99\").")]
    public float tamanhoCurto  = 24f;
    [Tooltip("Font size used for 4-character text (e.g. \"$999\").")]
    public float tamanhoMedio  = 20f;
    [Tooltip("Font size used for 5-character text (e.g. \"$9999\").")]
    public float tamanhoLongo  = 16f;
    [Tooltip("Font size used for 6+ character text (e.g. \"$99999+\").")]
    public float tamanhoEnorme = 12f;

    void Awake() { if (texto == null) texto = GetComponent<TextMeshProUGUI>(); }

    void OnEnable()
    {
        Gestor_HUD.OnDinheiroMudou += AtualizarTexto;
        if (Gestor_HUD.Instancia != null) AtualizarTexto(Gestor_HUD.Instancia.GetDinheiro());
    }

    void OnDisable() => Gestor_HUD.OnDinheiroMudou -= AtualizarTexto;

    void AtualizarTexto(int valor)
    {
        if (texto == null) return;

        string str = string.Format(formato, valor);
        texto.text = str;

        // Pick a size bucket based on how many characters wide the text is.
        // We use character count rather than digit count so the prefix/suffix
        // in `formato` ("$", "€", " coins", etc.) is properly accounted for.
        int len = str.Length;
        if      (len <= 3) texto.fontSize = tamanhoCurto;
        else if (len == 4) texto.fontSize = tamanhoMedio;
        else if (len == 5) texto.fontSize = tamanhoLongo;
        else               texto.fontSize = tamanhoEnorme;
    }
}
