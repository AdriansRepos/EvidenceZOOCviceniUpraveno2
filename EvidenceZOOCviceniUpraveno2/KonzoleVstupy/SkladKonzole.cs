using BarevneVypisyHelper;
using EvidenceZOOCviceniUpraveno2.DTO.SkladDTO;
using EvidenceZOOCviceniUpraveno2.Enumy;
using EvidenceZOOCviceniUpraveno2.Logika;
using EvidenceZOOCviceniUpraveno2.Vypisy.Sklad;
using PohybHelper;
using SelectHelper;
using TextHelper;

namespace EvidenceZOOCviceniUpraveno2.KonzoleVstupy;

internal static class SkladKonzole
{
    public static void Pridat(SpravceSkladu spravceSkladu)
    {
        try
        {
            Console.WriteLine("PŘIDÁNÍ NOVÉ SKLADOVÉ POLOŽKY");

            // Interaktivní načtení dat od uživatele s validací přes UpravaVstupu
            string nazev = UpravaVstupu.ZeptejSeAUprav("", "název položky", v => v, s => s, jeNove: true);

            Console.WriteLine("Kategorie: 1 = Krmivo, 2 = Pomůcky, 3 = Léky/veterinární materiál");
            KategoriePolozky kategorie = UpravaVstupu.ZeptejSeAUprav(
                KategoriePolozky.Krmivo, "kategorie",
                v => ((int)v + 1).ToString(),
                s => int.TryParse(s, out int parsed) ? (KategoriePolozky)(parsed - 1) : KategoriePolozky.Krmivo,
                jeNove: true);

            double mnozstvi = UpravaVstupu.ZeptejSeAUprav(
                0.0, "počáteční množství", v => v.ToString(), s => double.TryParse(s, out double d) ? d : 0.0, jeNove: true);

            string jednotka = UpravaVstupu.ZeptejSeAUprav(
                "", "jednotka (kg, l, ks...)", v => v, s => s, jeNove: true);

            double minimalniStav = UpravaVstupu.ZeptejSeAUprav(
                0.0, "minimální stav pro upozornění", v => v.ToString(), s => double.TryParse(s, out double d) ? d : 0.0, jeNove: true);

            NovaSkladPolozkaDto dto = new()
            {
                Nazev = nazev,
                Kategorie = kategorie,
                Mnozstvi = mnozstvi,
                Jednotka = jednotka,
                MinimalniStav = minimalniStav
            };

            var vysledek = spravceSkladu.Pridat(dto);
            if (vysledek.Uspech)
                VypisyDoKonzole.VypisUspech("Položka byla úspěšně přidána.");
            else
                VypisyDoKonzole.VypisVarovani(vysledek.Chyba);
        }
        catch (Exception ex)
        {
            VypisyDoKonzole.VypisVarovani($"Chyba při přidávání položky: {ex.Message}");
        }
    }

    public static void Vypis(SpravceSkladu spravceSkladu)
    {
        SkladVypisy.VypisHlavickuSkladu();

        foreach (var polozka in spravceSkladu.ZiskejPrehled())
        {
            SkladVypisy.VypisPolozku(polozka);
        }
    }

    public static void Naskladnit(SpravceSkladu spravceSkladu)
    {
        var polozka = SelectHelp.VybratPolozku(spravceSkladu.ZiskejPrehled(), p => $"{p.Cislo} - {p.Nazev}", "položky k naskladnění");
        if (polozka == null)
            return;

        try
        {
            double pridat = UpravaVstupu.ZeptejSeAUprav(
                0.0, "množství k naskladnění", v => v.ToString(), s => double.TryParse(s, out double d) ? d : 0.0, jeNove: true);

            var vysledek = spravceSkladu.Naskladnit(polozka.Cislo, pridat);
            if (vysledek.Uspech)
                VypisyDoKonzole.VypisUspech($"Naskladněno {pridat} {polozka.Jednotka} položky {polozka.Nazev}.");
            else
                VypisyDoKonzole.VypisVarovani(vysledek.Chyba);
        }
        catch (Exception ex)
        {
            VypisyDoKonzole.VypisVarovani($"Chyba při naskladnění: {ex.Message}");
        }
    }

    public static void Vyskladnit(SpravceSkladu spravceSkladu)
    {
        var polozka = SelectHelp.VybratPolozku(spravceSkladu.ZiskejPrehled(), p => $"{p.Cislo} - {p.Nazev}", "položky k vyskladnění");
        if (polozka == null)
            return;

        try
        {
            double odebrat = UpravaVstupu.ZeptejSeAUprav(
                0.0, "množství k vyskladnění", v => v.ToString(), s => double.TryParse(s, out double d) ? d : 0.0, jeNove: true);

            var vysledek = spravceSkladu.Vyskladnit(polozka.Cislo, odebrat);
            if (!vysledek.Uspech)
            {
                VypisyDoKonzole.VypisVarovani(vysledek.Chyba);
                return;
            }

            VypisyDoKonzole.VypisUspech($"Vyskladněno {odebrat} {polozka.Jednotka} položky {polozka.Nazev}.");

            // Upozornění na nízký stav po odebrání
            var aktualni = spravceSkladu.NajdiPolozku(polozka.Cislo);
            if (aktualni is { JeDochazejici: true })
            {
                VypisyDoKonzole.VypisInformaci(
                    $"Pozor: položka {aktualni.Nazev} dosáhla minimálního stavu ({aktualni.Mnozstvi:0.##} / min. {aktualni.MinimalniStav:0.##}).");
            }
        }
        catch (Exception ex)
        {
            VypisyDoKonzole.VypisVarovani($"Chyba při vyskladnění: {ex.Message}");
        }
    }

    public static void Smazat(SpravceSkladu spravceSkladu)
    {
        var polozka = SelectHelp.VybratPolozku(spravceSkladu.ZiskejPrehled(), p => $"{p.Cislo} - {p.Nazev}", "položky ke smazání");
        if (polozka == null)
            return;

        var vysledek = spravceSkladu.Smazat(polozka.Cislo);
        if (vysledek.Uspech)
            VypisyDoKonzole.VypisInformaci($"Položka {polozka.Nazev} byla smazána.");
        else
            VypisyDoKonzole.VypisVarovani(vysledek.Chyba);
    }

    public static void VypisDochazejici(SpravceSkladu spravceSkladu)
    {
        var dochazejici = spravceSkladu.ZiskejDochazejici();

        if (dochazejici.Count == 0)
        {
            VypisyDoKonzole.VypisUspech("Žádné položky momentálně nedochází.");
            return;
        }

        VypisyDoKonzole.VypisVarovani("DOCHÁZEJÍCÍ POLOŽKY:");

        foreach (var polozka in dochazejici)
        {
            SkladVypisy.VypisDochazejiciPolozku(polozka);
        }
    }

    public static void NastavitCislovani(SpravceSkladu spravceSkladu)
    {
        Console.WriteLine("NASTAVENÍ ČÍSLOVÁNÍ SKLADOVÝCH POLOŽEK");

        var aktualni = spravceSkladu.VratNastaveniCislovani();
        Console.WriteLine($"Aktuální ukázka dalšího čísla: {spravceSkladu.UkazkaDalsihoCisla()}");

        try
        {
            string prefix = UpravaVstupu.ZeptejSeAUprav(
                aktualni.Prefix,
                "prefix (prázdný = jen čísla, např. S- = písmena a čísla)",
                v => v,
                s => s);

            int pocetCislic = UpravaVstupu.ZeptejSeAUprav(
                aktualni.PocetCislic,
                "počet číslic",
                v => v.ToString(),
                s => int.Parse(s));

            long posledniCislo = UpravaVstupu.ZeptejSeAUprav(
                aktualni.PosledniCislo,
                "poslední vydané číslo (další položka dostane o 1 vyšší)",
                v => v.ToString(),
                s => long.Parse(s));

            NastaveniCislovaniSkladuDto dto = new()
            {
                Prefix = prefix,
                PocetCislic = pocetCislic,
                PosledniCislo = posledniCislo
            };

            string dalsiCislo = spravceSkladu.UlozNastaveniCislovani(dto);
            VypisyDoKonzole.VypisUspech($"Nastavení uloženo. Další vydané číslo bude: {dalsiCislo}");
        }
        catch (Exception ex)
        {
            VypisyDoKonzole.VypisVarovani($"Chyba při ukládání nastavení číslování: {ex.Message}");
        }
    }

    public static void VypisPohyby(SpravceSkladu spravceSkladu)
    {
        Console.WriteLine("VÝPIS SKLADOVÝCH POHYBŮ (inventura)");

        var typFiltr = SelectHelp.VybratTypNeboVse<SkladovyTypPohybu>();
        var vysledek = SelectHelp.VybratRozmeziData(spravceSkladu.ZiskejVsechnyPohyby());

        if (typFiltr != null)
            vysledek = [.. vysledek.Where(p => p.TypPohybu == typFiltr)];

        if (vysledek.Count == 0)
        {
            VypisyDoKonzole.VypisInformaci("Žádné pohyby neodpovídají zadaným kritériím.");
            return;
        }

        SkladVypisy.VypisHlavickuPohybu();

        foreach (var pohyb in vysledek.OrderByDescending(p => p.DatumCas))
        {
            SkladVypisy.VypisPohyb(pohyb);
        }
    }
}
