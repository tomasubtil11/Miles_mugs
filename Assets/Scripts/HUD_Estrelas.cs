using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
//  HUD_Estrelas
//  ────────────
//  Listens to Gestor_HUD.OnEstrelasMudou and renders the rating in one of
//  three modes:
//    • Texto   — single TMP label with ★ / ☆ characters
//    • Imagens — array of GameObjects toggled active/inactive per star earned
//    • Sprites — array of Image components, all stay visible, sprite is swapped
//                between "cheia" (full) and "vazia" (empty)
// ─────────────────────────────────────────────────────────────────────────────

public class HUD_Estrelas : MonoBehaviour
{
    public enum Modo { Texto, Imagens, Sprites }

    [Header("Mode")]
    public Modo modo = Modo.Sprites;

    [Header("Texto Mode")]
    public TextMeshProUGUI texto;
    public char estrelaCheia = '★';
    public char estrelaVazia = '☆';

    [Header("Imagens Mode (toggle active)")]
    [Tooltip("Children in order. Each one is enabled/disabled depending on stars earned.")]
    public GameObject[] iconesEstrela;

    [Header("Sprites Mode (swap sprite)")]
    [Tooltip("All Image entries stay visible; sprite swaps between cheia/vazia.")]
    public Image[] imagensEstrela;
    public Sprite spriteCheia;
    public Sprite spriteVazia;

    void OnEnable()
    {
        Gestor_HUD.OnEstrelasMudou += AoMudarEstrelas;
        if (Gestor_HUD.Instancia != null)
            AoMudarEstrelas(Gestor_HUD.Instancia.CalcularEstrelas(),
                            Gestor_HUD.LimiaresEstrela.Length);
    }

    void OnDisable() => Gestor_HUD.OnEstrelasMudou -= AoMudarEstrelas;

    void AoMudarEstrelas(int num, int max)
    {
        switch (modo)
        {
            case Modo.Texto:
                if (texto == null) return;
                var s = new System.Text.StringBuilder(max);
                for (int i = 0; i < max; i++) s.Append(i < num ? estrelaCheia : estrelaVazia);
                texto.text = s.ToString();
                break;

            case Modo.Imagens:
                if (iconesEstrela == null) return;
                for (int i = 0; i < iconesEstrela.Length; i++)
                    if (iconesEstrela[i] != null) iconesEstrela[i].SetActive(i < num);
                break;

            case Modo.Sprites:
                if (imagensEstrela == null) return;
                for (int i = 0; i < imagensEstrela.Length; i++)
                {
                    if (imagensEstrela[i] == null) continue;
                    imagensEstrela[i].sprite  = i < num ? spriteCheia : spriteVazia;
                    imagensEstrela[i].enabled = true;
                }
                break;
        }
    }
}
