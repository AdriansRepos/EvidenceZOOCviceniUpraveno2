using EvidenceZOOCviceniUpraveno2.Enumy;
using PohybHelper;

namespace EvidenceZOOCviceniUpraveno2.DTO.PokladnaDTO;

/// <summary>
/// Data pokladního pohybu (prodej nebo storno) určená pro výpis a výběr.
/// Implementuje <see cref="IPohyb"/>, aby šlo pohyby filtrovat podle rozmezí dat pomocí SelectHelperu.
/// </summary>
internal sealed class PokladniPohybPrehledDto : IPohyb
{
    public PokladniTypPohybu TypPohybu { get; init; }
    public TypVstupenky TypVstupenky { get; init; }
    public int PocetKusu { get; init; }
    public int PocetDospelych { get; init; }
    public int PocetDeti { get; init; }
    public decimal Castka { get; init; }
    public DateTime DatumCas { get; init; }

    /// <summary> Unikátní čísla vstupenek, kterých se pohyb týká. </summary>
    public List<string> CislaVstupenek { get; init; } = [];

    /// <summary> Hotový textový popis pohybu (např. „Prodej: Dospělá (2×) – 300 Kč"). </summary>
    public string PopisPohybu { get; init; } = string.Empty;

    /// <summary> Textový popis pohybu pro rozhraní <see cref="IPohyb"/>. </summary>
    public string Popis() => PopisPohybu;
}
