using EvidenceZOOCviceniUpraveno2.Enumy;

namespace EvidenceZOOCviceniUpraveno2.DTO;

/// <summary>
/// Zpráva o průběhu operace, kterou logika vrací místo výpisu do konzole.
/// Zobrazení (konzole, okno WPF, web) je věcí volající vrstvy.
/// </summary>
internal sealed class ZpravaOperaceDto
{
    public TypZpravy Typ { get; init; }
    public string Text { get; init; } = string.Empty;

    public static ZpravaOperaceDto Informace(string text) => new() { Typ = TypZpravy.Informace, Text = text };
    public static ZpravaOperaceDto Uspech(string text) => new() { Typ = TypZpravy.Uspech, Text = text };
    public static ZpravaOperaceDto Varovani(string text) => new() { Typ = TypZpravy.Varovani, Text = text };
}
