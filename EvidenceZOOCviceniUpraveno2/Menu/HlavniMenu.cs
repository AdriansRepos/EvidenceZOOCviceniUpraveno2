using BarevneVypisyHelper;
using EvidenceZOOCviceniUpraveno2.Entity;
using EvidenceZOOCviceniUpraveno2.Vypisy;
using EvidenceZOOCviceniUpraveno2.Zaloha;

namespace EvidenceZOOCviceniUpraveno2.Menu;

internal sealed class HlavniMenu(
    Zoo zoo,
    AutomatickaZaloha automatickaZaloha,
    MenuZvirata menuZvirata,
    MenuZamestnanci menuZamestnanci,
    MenuSklad menuSklad,
    MenuPokladna menuPokladna,
    MenuStatistiky menuStatistiky)
{
    private readonly Zoo zoo = zoo;
    private readonly AutomatickaZaloha automatickaZaloha = automatickaZaloha;
    private readonly MenuZvirata menuZvirata = menuZvirata;
    private readonly MenuZamestnanci menuZamestnanci = menuZamestnanci;
    private readonly MenuSklad menuSklad = menuSklad;
    private readonly MenuPokladna menuPokladna = menuPokladna;
    private readonly MenuStatistiky menuStatistiky = menuStatistiky;

    public void Zobraz()
    {
        char volba;
        do
        {
            // Selhání automatické zálohy se ukáže až tady, aby nepřerušilo psaní uživatele
            string? upozorneni = automatickaZaloha.VyzvedniUpozorneni();
            if (upozorneni != null)
                VypisyDoKonzole.VypisVarovani(upozorneni);

            string stavAutomatickeZalohy = zoo.Konfigurace.AutomatickaZalohaZapnuta ? "zapnuta" : "vypnuta";

            VypisyDoKonzole.VypisHlavickuMenu("HLAVNÍ MENU");
            VypisyDoKonzole.VypisTeloMenu(
                "1. Zvířata",
                "2. Zaměstnanci",
                "3. Sklad",
                "4. Správce pokladny",
                "5. Statistiky",
                "6. Zálohovat teď",
                "7. Nastavit cestu k externí záloze",
                $"8. Automatická záloha na pozadí: {stavAutomatickeZalohy} (přepnout)",
                "k. Konec programu"
            );

            VypisyDoKonzole.VypisVyzvuKZadani();

            volba = char.ToLower(Console.ReadKey().KeyChar);
            Console.WriteLine();

            switch (volba)
            {
                case '1':
                    menuZvirata.Zobraz();
                    break;
                case '2':
                    menuZamestnanci.Zobraz();
                    break;
                case '3':
                    menuSklad.Zobraz();
                    break;
                case '4':
                    menuPokladna.Zobraz();
                    break;
                case '5':
                    menuStatistiky.Zobraz();
                    break;
                case '6':
                    ZpravyVypisy.VypisZpravy(new ZalohovaciSluzba(zoo).ProvedZalohu().Zpravy);
                    break;
                case '7':
                    NastavitExterniZalohu();
                    break;
                case '8':
                    PrepnoutAutomatickouZalohu();
                    break;
                case 'k':
                    break;
                default:
                    VypisyDoKonzole.VypisInformaci("Neplatná volba, opakujte zadání:");
                    break;
            }
        } while (volba != 'k');
    }

    private void NastavitExterniZalohu()
    {
        Console.Write("Zadej cestu k externí záloze (prázdné = vypnout): ");
        string cesta = (Console.ReadLine() ?? string.Empty).Trim();

        zoo.Konfigurace.NastavitExterniZalohuCestu(cesta);
        VypisyDoKonzole.VypisUspech("Nastavení uloženo.");
    }

    private void PrepnoutAutomatickouZalohu()
    {
        try
        {
            bool zapnuto = !zoo.Konfigurace.AutomatickaZalohaZapnuta;
            zoo.Konfigurace.NastavitAutomatickouZalohu(zapnuto);

            VypisyDoKonzole.VypisUspech(zapnuto
                ? "Automatická záloha na pozadí byla zapnuta."
                : "Automatická záloha na pozadí byla vypnuta.");
        }
        catch (Exception ex)
        {
            VypisyDoKonzole.VypisVarovani($"Nastavení se nepodařilo uložit: {ex.Message}");
        }
    }
}
