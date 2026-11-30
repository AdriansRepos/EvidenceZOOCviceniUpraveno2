using BarevneVypisyHelper;
using EvidenceZOOCviceniUpraveno2.Data.Repozitare;

namespace EvidenceZOOCviceniUpraveno2.KonzoleVstupy;

internal static class NastaveniSlozkyKonzole
{
    /// <summary>
    /// Zjistí kořenovou složku s daty. Pokud ještě není uložena (první spuštění),
    /// zeptá se uživatele a nabídne obnovení konfigurace ze zálohy v zadané složce.
    /// </summary>
    public static string ZiskejKorenovouSlozku()
    {
        // Pokud je uložená cesta k datům, použije se
        string? ulozena = KonfiguraceRepository.NactiUlozenouKorenovouSlozku();
        if (ulozena != null)
        {
            VypisyDoKonzole.VypisUspech($"Načtena uložená složka dat z: {KonfiguraceRepository.CestaKonfigSouboru}");
            return ulozena;
        }

        // První spuštění – výzva uživateli k zadání cesty k datům
        VypisyDoKonzole.VypisHlavickuMenu("NASTAVENÍ SLOŽKY PRO DATA");
        string slozka = ZeptejSeNaSlozku();

        // Kontrola, zda v zadané složce neexistuje záloha konfigurace
        if (KonfiguraceRepository.ObnovKonfiguraciZeZalohy(slozka))
        {
            VypisyDoKonzole.VypisUspech("V zadané složce byla nalezena záloha nastavení – config.ini obnoven, nic nebylo ztraceno.");
            return slozka;
        }

        KonfiguraceRepository.UlozKorenovouSlozku(slozka);
        VypisyDoKonzole.VypisUspech($"Nastaveno. Data budou ukládána do: {slozka}");

        return slozka;
    }

    private static string ZeptejSeNaSlozku()
    {
        while (true)
        {
            Console.Write("\nZadej cestu ke složce pro ukládání dat: ");
            string? vstup = Console.ReadLine();

            if (vstup == null)
                throw new InvalidOperationException("Nebyla zadána cesta ke složce pro data.");

            vstup = vstup.Trim();
            if (vstup.Length > 0)
                return vstup;

            VypisyDoKonzole.VypisVarovani("Cesta nesmí být prázdná.");
        }
    }
}
