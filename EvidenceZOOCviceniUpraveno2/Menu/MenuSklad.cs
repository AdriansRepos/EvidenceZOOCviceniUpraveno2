using BarevneVypisyHelper;
using EvidenceZOOCviceniUpraveno2.KonzoleVstupy;
using EvidenceZOOCviceniUpraveno2.Logika;

namespace EvidenceZOOCviceniUpraveno2.Menu;

internal sealed class MenuSklad(SpravceSkladu spravceSkladu)
{
    private readonly SpravceSkladu spravceSkladu = spravceSkladu;

    public void Zobraz()
    {
        char volba;
        do
        {
            VypisyDoKonzole.VypisHlavickuMenu("MENU SKLAD");
            VypisyDoKonzole.VypisTeloMenu(
                "1. Přidat novou položku",
                "2. Vypsat sklad",
                "3. Naskladnit (přidat množství)",
                "4. Vyskladnit (odebrat množství)",
                "5. Smazat položku",
                "6. Vypsat docházející položky",
                "7. Vypsat pohyby (inventura)",
                "8. Nastavení číslování položek",
                "n. Návrat do hlavního menu"
            );

            VypisyDoKonzole.VypisVyzvuKZadani();

            volba = char.ToLower(Console.ReadKey().KeyChar);
            Console.WriteLine();

            switch (volba)
            {
                case '1':
                    SkladKonzole.Pridat(spravceSkladu);
                    break;
                case '2':
                    SkladKonzole.Vypis(spravceSkladu);
                    break;
                case '3':
                    SkladKonzole.Naskladnit(spravceSkladu);
                    break;
                case '4':
                    SkladKonzole.Vyskladnit(spravceSkladu);
                    break;
                case '5':
                    SkladKonzole.Smazat(spravceSkladu);
                    break;
                case '6':
                    SkladKonzole.VypisDochazejici(spravceSkladu);
                    break;
                case '7':
                    SkladKonzole.VypisPohyby(spravceSkladu);
                    break;
                case '8':
                    SkladKonzole.NastavitCislovani(spravceSkladu);
                    break;
                case 'n':
                    break;
                default:
                    VypisyDoKonzole.VypisInformaci("Neplatná volba, opakujte zadání:");
                    break;
            }
        } while (volba != 'n');
    }
}
