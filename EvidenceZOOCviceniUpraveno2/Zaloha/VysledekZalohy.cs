using EvidenceZOOCviceniUpraveno2.DTO;

namespace EvidenceZOOCviceniUpraveno2.Zaloha
{
    /// <summary>
    /// Výsledek zálohy: zda proběhla celá úspěšně a zprávy o průběhu k zobrazení volající vrstvou.
    /// </summary>
    internal sealed record VysledekZalohy(bool Uspech, List<ZpravaOperaceDto> Zpravy);
}
