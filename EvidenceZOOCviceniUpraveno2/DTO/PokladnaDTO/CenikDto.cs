namespace EvidenceZOOCviceniUpraveno2.DTO.PokladnaDTO;

/// <summary>
/// Ceník vstupenek – používá se pro zobrazení aktuálního ceníku i pro jeho úpravu.
/// </summary>
internal sealed class CenikDto
{
    public decimal CenaDetska { get; init; }
    public decimal CenaDospela { get; init; }
    public decimal CenaZTP { get; init; }
    public decimal CenaDuchodce { get; init; }
    public decimal SlevaRodinaProcenta { get; init; }
    public decimal SlevaSkupinaProcenta { get; init; }
}
