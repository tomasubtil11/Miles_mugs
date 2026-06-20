using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  DialogoData
//  ───────────
//  ScriptableObject describing a unique NPC's conversation, visual-novel style.
//
//  The screen always shows TWO characters:
//    • LEFT  = the player (shared sprite/name, set on Gestor_Dialogo)
//    • RIGHT = this NPC   (retrato + nomePersonagem below)
//
//  Each line says WHO is speaking (Esquerda = player, Direita = this NPC). The
//  dialog manager uses that to highlight the speaker, move the nameplate, and
//  align the text to the correct side.
//
//  Make new ones via: Right-click in Project → Create → MilesMugs → Dialogo
// ─────────────────────────────────────────────────────────────────────────────

public enum Falante { Esquerda, Direita }   // Esquerda = player, Direita = NPC

[System.Serializable]
public class LinhaDialogo
{
    [Tooltip("Who says this line. Esquerda = player (left), Direita = this NPC (right).")]
    public Falante falante = Falante.Direita;

    [TextArea(2, 4)]
    public string texto;

    [Tooltip("Optional: swap this speaker's portrait for this one line (e.g. a different expression). Leave empty to use the default portrait.")]
    public Sprite expressao;

    [Tooltip("If set (length > 0) this line is a CHOICE point: the player's options are " +
             "shown as buttons instead of advancing. The chosen option's reply lines play, " +
             "then the conversation continues with the next line.")]
    public Opcao[] opcoes;
}

// A reply line inside an option. Deliberately does NOT contain `opcoes` — that
// keeps the serialized chain finite (LinhaDialogo → Opcao → LinhaResp), which
// Unity needs (a self-referential class trips the depth-10 serializer limit).
[System.Serializable]
public class LinhaResp
{
    public Falante falante = Falante.Direita;
    [TextArea(2, 4)]
    public string texto;
    public Sprite expressao;
}

[System.Serializable]
public class Opcao
{
    [Tooltip("The button label — what the player (Millie) chooses to say.")]
    [TextArea(1, 3)]
    public string textoOpcao;

    [Tooltip("Lines played when this option is picked (usually Millie's line + the NPC's reply).")]
    public LinhaResp[] resposta;
}

[CreateAssetMenu(fileName = "Novo_Dialogo", menuName = "MilesMugs/Dialogo", order = 0)]
public class DialogoData : ScriptableObject
{
    [Header("NPC (right side)")]
    public string nomePersonagem = "Stranger";
    [Tooltip("Default portrait for this NPC (the right character).")]
    public Sprite retrato;
    [Tooltip("This character's voice. Played (started at a random point, looping) " +
             "whenever this NPC speaks a line.")]
    public AudioClip voz;

    [Header("Conversation")]
    public LinhaDialogo[] linhas;

    [Header("Repetition")]
    [Tooltip("If true, talking again after finishing replays the whole conversation.")]
    public bool repetivel = true;
}
