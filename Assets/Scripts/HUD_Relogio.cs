using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  HUD_Relogio
//  ───────────
//  Shows the day clock (08:00 → 20:00) and a bar of how much of the day is left.
//  Subscribes to Gestor_Dia.OnHoraMudou.
// ─────────────────────────────────────────────────────────────────────────────

public class HUD_Relogio : MonoBehaviour
{
    public TextMeshProUGUI texto;
    [Tooltip("Optional fill bar (Image type = Filled). Shows time REMAINING.")]
    public Image barra;

    void OnEnable()  => Gestor_Dia.OnHoraMudou += Atualizar;
    void OnDisable() => Gestor_Dia.OnHoraMudou -= Atualizar;

    void Atualizar(float hora, float fraccaoDoDia)
    {
        int h = Mathf.FloorToInt(hora);
        int m = Mathf.FloorToInt((hora - h) * 60f);
        if (texto != null) texto.text = $"{h:00}:{m:00}";
        if (barra != null) barra.fillAmount = Mathf.Clamp01(1f - fraccaoDoDia);  // time left
    }
}
