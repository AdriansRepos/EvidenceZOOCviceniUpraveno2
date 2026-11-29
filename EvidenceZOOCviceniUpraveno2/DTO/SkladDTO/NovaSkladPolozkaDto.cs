using EvidenceZOOCviceniUpraveno2.Enumy;

namespace EvidenceZOOCviceniUpraveno2.DTO.SkladDTO;

/// <summary>
/// Data potřebná k založení nové skladové položky.
/// </summary>
internal sealed class NovaSkladPolozkaDto
{
    public string Nazev { get; init; } = string.Empty;
    public KategoriePolozky Kategorie { get; init; }
    public double Mnozstvi { get; init; }
    public string Jednotka { get; init; } = string.Empty;
    public double MinimalniStav { get; init; }
}
