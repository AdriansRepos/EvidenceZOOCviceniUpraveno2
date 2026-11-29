using System.Text.Json.Serialization;

namespace EvidenceZOOCviceniUpraveno2.Entity
{
    /// <summary>
    /// Konfigurace generování unikátních čísel skladových položek. Uživatel si volí,
    /// zda budou čísla jen číselná (prázdný prefix), nebo kombinovaná s písmeny (např. prefix "S-").
    /// </summary>
    class CisloSkladovePolozkyKonfigurace
    {
        /// <summary>Volitelný prefix před číslem (např. "" nebo "S-").</summary>
        [JsonPropertyName("prefix")]
        public string Prefix { get; set; } = "";

        /// <summary>Počet číslic čísla, doplněných nulami zleva.</summary>
        [JsonPropertyName("pocetCislic")]
        public int PocetCislic { get; set; } = 4;

        /// <summary>Poslední vydané pořadové číslo (bez prefixu/nul).</summary>
        [JsonPropertyName("posledniCislo")]
        public long PosledniCislo { get; set; } = 0;

        /// <summary>
        /// Vygeneruje další číslo a zvýší interní počítadlo.
        /// </summary>
        public string DalsiCislo()
        {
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
