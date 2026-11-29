using BarevneVypisyHelper;
using EvidenceZOOCviceniUpraveno2.DTO;
using EvidenceZOOCviceniUpraveno2.Enumy;

namespace EvidenceZOOCviceniUpraveno2.Vypisy;

static class ZpravyVypisy
{
    /// <summary>
    /// Vypíše zprávy vrácené logikou barevně podle jejich závažnosti.
    /// </summary>
    public static void VypisZpravy(IEnumerable<ZpravaOperaceDto> zpravy)
    {
        foreach (var zprava in zpravy)
        {
            switch (zprava.Typ)
            {
                case TypZpravy.Uspech:
                    VypisyDoKonzole.VypisUspech(zprava.Text);
                    break;
                case TypZpravy.Varovani:
                    VypisyDoKonzole.VypisVarovani(zprava.Text);
                    break;
                default:
                    VypisyDoKonzole.VypisInformaci(zprava.Text);
                    break;
            }
        }
    }
}
