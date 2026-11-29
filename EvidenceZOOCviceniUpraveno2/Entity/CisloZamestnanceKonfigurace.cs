using System.Text.Json.Serialization;

namespace EvidenceZOOCviceniUpraveno2.Entity
{
    /// <summary>
    /// Konfigurace generování unikátních čísel zaměstnanců. Umožňuje
    /// upravit formát (prefix, počet číslic) i pokračovat v číslování
    /// od posledního vydaného čísla.
    /// </summary>
    class CisloZamestnanceKonfigurace
    {
        /// <summary>Volitelný prefix před číslem (např. "" nebo "Z").</summary>
        [JsonPropertyName("prefix")]
        public string Prefix { get; set; } = "";

        /// <summary>Počet číslic čísla, doplněných nulami zleva.</summary>
        [JsonPropertyName("pocetCislic")]
        public int PocetCislic { get; set; } = 8;

        /// <summary>Poslední vydané pořadové číslo (bez prefixu/nul).</summary>
        [JsonPropertyName("posledniCislo")]
        public long PosledniCislo { get; set; } = 00000001; // Další vydané bude 00000002

        /// <summary>
        /// Vygeneruje další unikátní číslo a zvýší interní počítadlo.
        /// </summary>
        public string DalsiCislo()
        {
            // Inkrementace číselníku před vystavením
            PosledniCislo++;
            return FormatujCislo(PosledniCislo);
        }

        /// <summary>
        /// Vrátí ukázku čísla, které bude vydáno jako další, aniž by změnila počítadlo.
        /// </summary>
        public string UkazkaDalsihoCisla()
        {
            return FormatujCislo(PosledniCislo + 1);
        }

        /// <summary>
        /// Naformátuje pořadové číslo s prefixem a doplněním úvodních nul podle zvoleného počtu číslic.
        /// </summary>
        private string FormatujCislo(long cislo)
        {
            return $"{Prefix}{cislo.ToString().PadLeft(PocetCislic, '0')}";
        }
    }
}