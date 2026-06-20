using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  NPCFalante
//  ──────────
//  A unique, named character. Talks to the player FIRST (a branching conversation
//  that pauses the game), then orders a drink like any customer.
//
//  Each character has several conversations; a per-character counter advances one
//  every time they finish talking, so repeat visits show new dialogue and loop
//  back around once they're exhausted.
// ─────────────────────────────────────────────────────────────────────────────

public class NPCFalante : NPCCliente
{
    [Header("Dialog")]
    [Tooltip("This character's conversations, in order. Each visit plays the next one.")]
    public DialogoData[] conversas;
    [Tooltip("Fallback single conversation (used only if 'conversas' is empty).")]
    public DialogoData dialogo;

    // How many times each character has finished talking (keyed by character name),
    // kept across spawns/days so conversations progress between visits.
    private static readonly Dictionary<string, int> visitas = new Dictionary<string, int>();

    private bool jaFalou;

    // ═══════════════════════════════════════════════════════════════════════
    public override void Interagir()
    {
        DialogoData conversa = EscolherConversa();

        if (jaFalou || conversa == null || Gestor_Dialogo.Instancia == null)
        {
            base.Interagir();           // already talked this visit → order normally
            return;
        }
        if (estado != EstadoBase.AEsperar) return;

        EsconderIcone();
        estado = EstadoBase.AInteragindo;
        Gestor_Dialogo.Instancia.Iniciar(conversa, AoTerminarDialogo);
    }

    void AoTerminarDialogo()
    {
        jaFalou = true;
        MarcarVisita();                 // next time this character shows up → next conversation
        estado = EstadoBase.AEsperar;
        base.Interagir();
    }

    DialogoData EscolherConversa()
    {
        if (conversas != null && conversas.Length > 0)
        {
            int n = visitas.TryGetValue(Chave(), out int v) ? v : 0;
            return conversas[n % conversas.Length];
        }
        return dialogo;
    }

    void MarcarVisita()
    {
        if (conversas == null || conversas.Length == 0) return;
        visitas[Chave()] = (visitas.TryGetValue(Chave(), out int v) ? v : 0) + 1;
    }

    string Chave()
    {
        if (conversas != null && conversas.Length > 0 && conversas[0] != null)
            return conversas[0].nomePersonagem;
        return name;
    }
}
