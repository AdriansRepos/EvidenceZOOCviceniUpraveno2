namespace EvidenceZOOCviceniUpraveno2.DTO.SkladDTO;

/// <summary>
/// Nastavení formátu čísel skladových položek. Prázdný prefix znamená čísla jen z číslic.
/// </summary>
internal sealed class NastaveniCislovaniSkladuDto
{
    public string Prefix { get; set; } = string.Empty;
    public int PocetCislic { get; set; }
    public long PosledniCislo { get; set; }
}
