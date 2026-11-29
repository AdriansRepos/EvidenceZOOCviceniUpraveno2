using System.Text.Json.Serialization;

namespace EvidenceZOOCviceniUpraveno2.Entity
{
    /// <summary>
    /// Konfigurace generování unikátních čísel vstupenek. Každá vstupenka má číslo o 10 znacích:
    /// jedno písmeno a 9 číslic. Ukládá se jen počítadlo, samotné číslo se z něj vždy odvodí
    /// pevným pravidlem, takže se nemůže zopakovat.
    ///
    /// Pravidlo: číslice se počítají od 1 do 999 999 999 a pak začíná nová řada.
    /// Řada určuje písmeno (A–Z) a jeho pozici. Pozice písmene začíná vlevo a po vyčerpání
    /// písmen A–Z se posune o jedno místo doprava. Například:
    /// A000000001 … A999999999, B000000001 … Z999999999, 0A00000001 … 0Z99999999 (a tak dále).
    /// Celková kapacita je 260 řad po 999 999 999 vstupenkách.
    /// </summary>
    class CisloVstupenkyKonfigurace
    {
        private const int PocetCislic = 9;
        private const int PocetPismen = 26;
        private const long VelikostRady = 999_999_999;

        /// <summary>Pořadí poslední vydané vstupenky (první vydaná vstupenka má pořadí 1).</summary>
        [JsonPropertyName("posledniPoradi")]
        public long PosledniPoradi { get; set; } = 0;

        /// <summary>
        /// Vydá číslo další vstupenky a zvýší interní počítadlo.
        /// </summary>
        /// <exception cref="InvalidOperationException">Číselná řada je vyčerpána.</exception>
        public string DalsiCislo()
        {
            string cislo = FormatujCislo(PosledniPoradi + 1);
            PosledniPoradi++;
            return cislo;
        }

        /// <summary>
        /// Vrátí ukázku čísla, které bude vydáno jako další, aniž by změnila počítadlo.
        /// </summary>
        public string UkazkaDalsihoCisla()
        {
            return FormatujCislo(PosledniPoradi + 1);
        }

        /// <summary>
        /// Převede pořadí vstupenky na její číslo (např. 2523 → A000002523).
        /// </summary>
        public static string FormatujCislo(long poradi)
        {
            if (poradi < 1)
                throw new ArgumentOutOfRangeException(nameof(poradi), "Pořadí vstupenky musí být alespoň 1.");

            long index = poradi - 1;
            long rada = index / VelikostRady;
            long hodnota = index % VelikostRady + 1;

            long pozicePismene = rada / PocetPismen;
            if (pozicePismene > PocetCislic)
                throw new InvalidOperationException("Číselná řada vstupenek je vyčerpána.");

            char pismeno = (char)('A' + (int)(rada % PocetPismen));
            string cislice = hodnota.ToString().PadLeft(PocetCislic, '0');
            int pozice = (int)pozicePismene;

            return cislice[..pozice] + pismeno + cislice[pozice..];
        }
    }
}
