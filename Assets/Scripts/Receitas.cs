using UnityEngine;

// Orderable items. The first three (0,1,2) are kept in their original slots so
// existing scene/prefab references stay valid; new items are appended.
public enum TipoBebida
{
    Espresso, Cappuccino, Mocha,
    Pancakes, HibiscusTea, CamomileTea, MintLemonTea, BananaSmoothie, BerrySmoothie
}

public enum TipoEtapa { Cafe, Leite, LatteArt, Creamer, ChantillyWhip, ChocolatePo, MochaSequencia }

// Helpers for displaying orders (pretty names, food vs. drink, etc.).
public static class Bebidas
{
    public static string Nome(TipoBebida b)
    {
        switch (b)
        {
            case TipoBebida.Espresso:       return "Espresso";
            case TipoBebida.Cappuccino:     return "Cappuccino";
            case TipoBebida.Mocha:          return "Mocha";
            case TipoBebida.Pancakes:       return "Pancakes";
            case TipoBebida.HibiscusTea:    return "Hibiscus Tea";
            case TipoBebida.CamomileTea:    return "Camomile Tea";
            case TipoBebida.MintLemonTea:   return "Mint & Lemon Tea";
            case TipoBebida.BananaSmoothie: return "Banana Smoothie";
            case TipoBebida.BerrySmoothie:  return "Berry Smoothie";
            default:                        return b.ToString();
        }
    }

    /// <summary>True for plated food that carries toppings (just pancakes for now).</summary>
    public static bool TemToppings(TipoBebida b) => b == TipoBebida.Pancakes;

    public static int Total => System.Enum.GetValues(typeof(TipoBebida)).Length;
}

[System.Serializable]
public class Etapa
{
    public TipoEtapa tipo;
    public string nomeMaquina; // which machine handles this step
}

[System.Serializable]
public class Receita
{
    public TipoBebida bebida;
    public Etapa[] etapas;
}