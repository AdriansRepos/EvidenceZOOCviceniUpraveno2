using EvidenceZOOCviceniUpraveno2.Enumy;

namespace EvidenceZOOCviceniUpraveno2.DTO.PokladnaDTO;

/// <summary>
/// Data potřebná k prodeji vstupenky. U jednoduchých kategorií se používá PocetKusu,
/// u rodinných a skupinových vstupenek PocetDospelych a PocetDeti.
/// </summary>
internal sealed class ProdejVstupenkyDto
{
    public TypVstupenky Typ { get; init; }
    public int PocetKusu { get; init; }
    public int PocetDospelych { get; init; }
    public int PocetDeti { get; init; }
}
