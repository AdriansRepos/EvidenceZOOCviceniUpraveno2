using PohybHelper;

namespace EvidenceZOOCviceniUpraveno2.DTO.SkladDTO;

/// <summary>
/// Data skladového pohybu určená pro výpis. Implementuje <see cref="IPohyb"/>,
/// aby šlo pohyby filtrovat podle rozmezí dat pomocí SelectHelperu.
/// </summary>
internal sealed class SkladovyPohybPrehledDto : IPohyb
{
    public string CisloPolozky { get; init; } = string.Empty;
    public string NazevPolozky { get; init; } = string.Empty;
    public SkladovyTypPohybu TypPohybu { get; init; }
    public double Mnozstvi { get; init; }
    public DateTime DatumCas { get; init; }

    /// <summary> Hotový textový popis pohybu (např. „Naskladnění: Seno (5)"). </summary>
    public string PopisPohybu { get; init; } = string.Empty;

    /// <summary> Textový popis pohybu pro rozhraní <see cref="IPohyb"/>. </summary>
    public string Popis() => PopisPohybu;
}
