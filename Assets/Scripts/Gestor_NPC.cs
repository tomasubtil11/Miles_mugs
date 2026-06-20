using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
//  Gestor_NPC
//  ──────────
//  Spawns NPCs at the entrance and walks them to a free table.
//
//  Two pools:
//    • prefabsClientes — generic customers, picked at random each spawn
//    • prefabsFalantes — unique characters; each prefab is spawned at most once
//
//  A spawn picks a falante if available and "tocoFalante" rolls true; otherwise
//  it picks a random cliente.
// ─────────────────────────────────────────────────────────────────────────────

public class Gestor_NPC : MonoBehaviour
{
    [Header("Spawn Points")]
    public Transform   pontoEntrada;
    [Tooltip("Seat points (PontoMesa1..N) in unlock order: index 0 unlocks first.")]
    public Transform[] mesas;
    [Tooltip("Visual table objects (Mesa1..N), aligned 1:1 with 'mesas'. Locked tables are hidden until their level.")]
    public GameObject[] mesasVisuais;

    [Header("Cliente pool (generic, repeats)")]
    public GameObject[] prefabsClientes;

    [Header("Falante pool (unique talkers)")]
    public GameObject[] prefabsFalantes;
    [Range(0f, 1f)]
    [Tooltip("Chance that a spawn slot picks one of today's guest talkers (if any are still unspawned).")]
    public float chanceFalante = 0.25f;

    [Header("Daily talkers")]
    [Tooltip("Minimum talkers chosen as guests at the start of each day.")]
    public int falantesMinPorDia = 1;
    [Tooltip("Maximum talkers chosen as guests at the start of each day.")]
    public int falantesMaxPorDia = 2;

    [Header("Timing")]
    public float intervaloSpawn = 10f;
    public int   maxNPCs        = 6;

    [Header("Seating")]
    [Tooltip("Offset added to each seat point so NPCs line up on the table " +
             "(compensates for the NPC sprite pivot). Tune once; applies to all tables.")]
    public Vector2 offsetSentar = Vector2.zero;

    // ── Runtime ─────────────────────────────────────────────────────────────
    private readonly List<NPCBase>   npcsAtivos      = new List<NPCBase>();
    private readonly List<int>       convidadosDoDia = new List<int>();   // falante indices eligible today
    private readonly HashSet<int>    falantesUsados  = new HashSet<int>(); // already spawned today
    private Controla_jogador         jogador;
    private int                      mesasDesbloqueadas;
    private bool                     forcarArnold;   // first NPC of a brand-new game = Arnold

    void Start()
    {
        jogador = FindObjectOfType<Controla_jogador>();
        forcarArnold = PlayerPrefs.GetInt("MM_PrimeiroArnold", 0) == 1;
        Gestor_HUD.OnXPMudou += AoMudarNivel;
        AtualizarMesas();
        NovoDia();
        StartCoroutine(SpawnLoop());
    }

    void OnDestroy() => Gestor_HUD.OnXPMudou -= AoMudarNivel;

    void AoMudarNivel(int a, int b, int c) => AtualizarMesas();

    // Enable only the tables unlocked at the current level; hide the rest.
    void AtualizarMesas()
    {
        int total = mesas != null ? mesas.Length : 0;
        int desbloq = Gestor_HUD.Instancia != null ? Gestor_HUD.Instancia.GetMesasDesbloqueadas() : total;
        mesasDesbloqueadas = Mathf.Clamp(desbloq, 1, Mathf.Max(1, total));

        if (mesasVisuais != null)
            for (int i = 0; i < mesasVisuais.Length; i++)
                if (mesasVisuais[i] != null) mesasVisuais[i].SetActive(i < mesasDesbloqueadas);
    }

    /// <summary>True while any customer is still in the café (used by Gestor_Dia to end the day).</summary>
    public bool HaClientesAtivos()
    {
        npcsAtivos.RemoveAll(n => n == null);
        return npcsAtivos.Count > 0;
    }

    // ── Day cycle ─────────────────────────────────────────────────────────────
    /// <summary>Start a fresh day: pick 1–2 talkers as today's guests and reset
    /// who has already shown up. Call this from a day/time system.</summary>
    public void NovoDia()
    {
        convidadosDoDia.Clear();
        falantesUsados.Clear();

        if (prefabsFalantes == null || prefabsFalantes.Length == 0) return;

        // Build a shuffled list of valid falante indices (the Influencer is handled
        // separately — it spawns by star rating, not as a random daily guest).
        List<int> disponiveis = new List<int>();
        for (int i = 0; i < prefabsFalantes.Length; i++)
            if (prefabsFalantes[i] != null && i != IndiceFalante("influencer")) disponiveis.Add(i);

        for (int i = disponiveis.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (disponiveis[i], disponiveis[j]) = (disponiveis[j], disponiveis[i]);
        }

        int min     = Mathf.Max(0, falantesMinPorDia);
        int max     = Mathf.Max(min, falantesMaxPorDia);
        int quantos = Mathf.Min(Random.Range(min, max + 1), disponiveis.Count);

        for (int i = 0; i < quantos; i++) convidadosDoDia.Add(disponiveis[i]);

        if (convidadosDoDia.Count > 0)
        {
            string nomes = "";
            foreach (int idx in convidadosDoDia) nomes += prefabsFalantes[idx].name + " ";
            Debug.Log($"<color=magenta>[Dia]</color> Convidados de hoje: {nomes.Trim()}");
        }
    }

    IEnumerator SpawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(intervaloSpawn);
            npcsAtivos.RemoveAll(n => n == null);

            // Stop bringing in new customers once the café has closed for the day.
            if (Gestor_Dia.Instancia != null && !Gestor_Dia.Instancia.LojaAberta()) continue;

            int contagem = 0;
            foreach (NPCBase n in npcsAtivos)
                if (n.contaParaMax) contagem++;

            if (contagem < maxNPCs) SpawnNPC();
        }
    }

    // ── Spawn ───────────────────────────────────────────────────────────────
    void SpawnNPC()
    {
        Transform mesaLivre = EncontrarMesaLivre();
        if (mesaLivre == null) return;

        GameObject prefab = EscolherPrefab();
        if (prefab == null) { Debug.LogWarning("[Gestor_NPC] Sem prefabs configurados."); return; }

        GameObject npcObj = Instantiate(prefab, pontoEntrada.position, Quaternion.identity);
        NPCBase    npc    = npcObj.GetComponent<NPCBase>();
        if (npc == null) { Debug.LogWarning($"[Gestor_NPC] Prefab {prefab.name} não tem NPCBase."); Destroy(npcObj); return; }

        npc.mesaAtribuida = mesaLivre;
        npc.mesaOcupada   = true;
        npc.pontoSaida    = pontoEntrada;

        Mesa mesaScript = mesaLivre.GetComponent<Mesa>();
        npc.waypointsMesa = mesaScript != null ? mesaScript.waypoints : null;

        Debug.Log($"[Gestor_NPC] Spawn {prefab.name} → {mesaLivre.name}");

        Vector3 destinoSentar = mesaLivre.position + (Vector3)offsetSentar;
        npc.MoverComCaminho(npc.waypointsMesa, destinoSentar);
        npcsAtivos.Add(npc);

        if (jogador != null) jogador.AdicionarNPC(npc);
    }

    GameObject EscolherPrefab()
    {
        // 0) First customer of a brand-new game is always Arnold.
        if (forcarArnold)
        {
            forcarArnold = false;
            PlayerPrefs.DeleteKey("MM_PrimeiroArnold");
            PlayerPrefs.Save();
            int ia = IndiceFalante("arnold");
            if (ia >= 0) { falantesUsados.Add(ia); return prefabsFalantes[ia]; }
        }

        // 1) Influencer: chance = number of stars × 1% per spawn (so 1★ = 1%, 5★ = 5%),
        //    once per day.
        int iInf = IndiceFalante("influencer");
        if (iInf >= 0 && !falantesUsados.Contains(iInf))
        {
            int estrelas = Gestor_HUD.Instancia != null ? Gestor_HUD.Instancia.CalcularEstrelas() : 0;
            if (Random.value < estrelas * 0.01f)
            {
                falantesUsados.Add(iInf);
                return prefabsFalantes[iInf];
            }
        }

        // 2) One of today's guest talkers that hasn't shown up yet.
        bool temConvidadoLivre = false;
        foreach (int idx in convidadosDoDia)
            if (!falantesUsados.Contains(idx)) { temConvidadoLivre = true; break; }

        if (temConvidadoLivre && Random.value < chanceFalante)
        {
            List<int> porChegar = new List<int>();
            foreach (int idx in convidadosDoDia)
                if (!falantesUsados.Contains(idx)) porChegar.Add(idx);

            int escolhido = porChegar[Random.Range(0, porChegar.Count)];
            falantesUsados.Add(escolhido);
            return prefabsFalantes[escolhido];
        }

        // 3) Fall back to a random cliente (the standard non-speaking customer)
        if (prefabsClientes == null || prefabsClientes.Length == 0) return null;
        return prefabsClientes[Random.Range(0, prefabsClientes.Length)];
    }

    // Index of the falante prefab whose name contains `frag` (case-insensitive), or -1.
    int IndiceFalante(string frag)
    {
        if (prefabsFalantes == null) return -1;
        for (int i = 0; i < prefabsFalantes.Length; i++)
            if (prefabsFalantes[i] != null &&
                prefabsFalantes[i].name.ToLowerInvariant().Contains(frag))
                return i;
        return -1;
    }

    Transform EncontrarMesaLivre()
    {
        // Only seat customers at currently-unlocked tables.
        int limite = Mathf.Clamp(mesasDesbloqueadas > 0 ? mesasDesbloqueadas : mesas.Length, 0, mesas.Length);
        for (int m = 0; m < limite; m++)
        {
            Transform mesa = mesas[m];
            if (mesa == null) continue;

            bool ocupada = false;
            foreach (NPCBase npc in npcsAtivos)
            {
                if (npc == null) continue;
                if (npc.mesaAtribuida == mesa && npc.mesaOcupada) { ocupada = true; break; }
            }
            if (!ocupada) return mesa;
        }
        return null;
    }
}
