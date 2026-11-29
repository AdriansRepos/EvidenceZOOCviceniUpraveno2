using BarevneVypisyHelper;
using EvidenceZOOCviceniUpraveno2.KonzoleVstupy;
using EvidenceZOOCviceniUpraveno2.Logika;

namespace EvidenceZOOCviceniUpraveno2.Menu;

internal sealed class MenuPokladna(SpravcePokladny spravcePokladny)
{
    private readonly SpravcePokladny spravcePokladny = spravcePokladny;

    public void Zobraz()
    {
        char volba;
        do
        {
            VypisyDoKonzole.VypisHlavickuMenu("MENU POKLADNA");
            VypisyDoKonzole.VypisTeloMenu(
                "1. Prodat vstupenku",
                "2. Stornovat vstupenku",
                "3. Upravit ceník",
                "4. Denní uzávěrka",
                "5. Vypsat pohyby (dle data)",
                "n. Návrat do hlavního menu"
            );

            VypisyDoKonzole.VypisVyzvuKZadani();

            volba = char.ToLower(Console.ReadKey().KeyChar);
            Console.WriteLine();

            switch (volba)
            {
                case '1':
                    PokladnaKonzole.ProdatVstupenku(spravcePokladny);
                    break;
                case '2':
                    PokladnaKonzole.StornovatVstupenku(spravcePokladny);
                    break;
                case '3':
                    PokladnaKonzole.UpravitCenik(spravcePokladny);
                    break;
                case '4':
                    PokladnaKonzole.DenniUzaverka(spravcePokladny);
                    break;
                case '5':
                    PokladnaKonzole.VypisPohyby(spravcePokladny);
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
