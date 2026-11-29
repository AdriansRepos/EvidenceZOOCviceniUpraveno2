using EvidenceZOOCviceniUpraveno2.Enumy;

namespace EvidenceZOOCviceniUpraveno2.DTO.SkladDTO;

/// <summary>
/// Data skladové položky určená pro výpis a výběr.
/// Položka je ve skladu jednoznačně určena číslem.
/// </summary>
internal sealed class SkladPolozkaPrehledDto
{
    public string Cislo { get; init; } = string.Empty;
    public string Nazev { get; init; } = string.Empty;
    public KategoriePolozky Kategorie { get; init; }
    public double Mnozstvi { get; init; }
    public string Jednotka { get; init; } = string.Empty;
    public double MinimalniStav { get; init; }
    public bool JeDochazejici { get; init; }
}
