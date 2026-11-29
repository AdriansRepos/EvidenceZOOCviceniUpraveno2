
namespace EvidenceZOOCviceniUpraveno2.DTO.ZvirataDTO;

/// <summary>
/// Data zvířete určená pro výpis a vyhledávání.
/// </summary>
internal sealed class ZvirePrehledDto
{
    public string Id { get; init; } = string.Empty;
    public string Nazev { get; init; } = string.Empty;
    public DateOnly DatumNarozeni { get; init; }
    public string Vek { get; init; } = string.Empty;
    public double Vaha { get; init; }
}