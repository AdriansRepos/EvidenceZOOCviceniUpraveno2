using BarevneVypisyHelper;
using EvidenceZOOCviceniUpraveno2.DTO.SkladDTO;
using PohybHelper;

namespace EvidenceZOOCviceniUpraveno2.Vypisy.Sklad
{
    internal static class SkladVypisy
    {
        public static void VypisHlavickuSkladu()
        {
            Console.WriteLine("STAV SKLADU");
            Console.WriteLine($"\n{"Číslo",-10} {"Název",-20} {"Kategorie",-25} {"Množství",8} {"Jednotka",-8}");
            Console.WriteLine(new string('-', 81));
        }

        public static void VypisPolozku(SkladPolozkaPrehledDto polozka)
        {
            Console.WriteLine(
                $"{polozka.Cislo,-10} {polozka.Nazev,-20} {polozka.Kategorie,-25} {polozka.Mnozstvi,8:0.##} {polozka.Jednotka,-8}");
        }

        public static void VypisDochazejiciPolozku(SkladPolozkaPrehledDto polozka)
        {
            VypisyDoKonzole.VypisVarovani(
                $"{polozka.Cislo,-10} {polozka.Nazev,-20} {polozka.Kategorie,-25} {polozka.Mnozstvi,8:0.##} {polozka.Jednotka,-8} " +
                $"(min. {polozka.MinimalniStav:0.##})"
            );
        }

        public static void VypisHlavickuPohybu()
        {
            Console.WriteLine($"{"Datum a čas",-20} {"Popis",-45}");
            Console.WriteLine(new string('-', 65));
        }

        public static void VypisPohyb(SkladovyPohybPrehledDto pohyb)
        {
            Console.ForegroundColor = pohyb.TypPohybu == SkladovyTypPohybu.Naskladneni
                ? ConsoleColor.Green
                : ConsoleColor.Yellow;

            Console.WriteLine($"{pohyb.DatumCas,-20:g} {pohyb.PopisPohybu,-45}");
            Console.ResetColor();
        }
    }
}
