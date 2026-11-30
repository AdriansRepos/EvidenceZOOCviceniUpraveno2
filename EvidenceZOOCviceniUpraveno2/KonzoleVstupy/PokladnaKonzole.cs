using BarevneVypisyHelper;
using EvidenceZOOCviceniUpraveno2.DTO.PokladnaDTO;
using EvidenceZOOCviceniUpraveno2.Enumy;
using EvidenceZOOCviceniUpraveno2.Logika;
using EvidenceZOOCviceniUpraveno2.Vypisy.Pokladna;
using PohybHelper;
using SelectHelper;
using TextHelper;

namespace EvidenceZOOCviceniUpraveno2.KonzoleVstupy;

internal static class PokladnaKonzole
{
    public static void ProdatVstupenku(SpravcePokladny spravcePokladny)
    {
        Console.WriteLine("PRODEJ VSTUPENKY");
        Console.WriteLine("Vyber kategorii vstupenky:");
        var typVstupenky = SelectHelp.VybratTypNeboVse<TypVstupenky>();

        if (typVstupenky == null)
        {
            VypisyDoKonzole.VypisInformaci("Musíte vybrat konkrétní typ vstupenky.");
            return;
        }

        try
        {
            TypVstupenky typ = typVstupenky.Value;
            int pocetKusu = 0;
            int pocetDospelych = 0;
            int pocetDeti = 0;

            switch (typ)
            {
                case TypVstupenky.Detska:
                case TypVstupenky.Dospela:
                case TypVstupenky.ZTP:
                case TypVstupenky.Duchodce:
                    pocetKusu = UpravaVstupu.ZeptejSeAUprav(
                        1, "počet kusů", v => v.ToString(), s => int.Parse(s), jeNove: true);
                    break;

                case TypVstupenky.RodinaUplna:
                case TypVstupenky.RodinaNeuplna:
                    pocetKusu = 1;
                    pocetDospelych = typ == TypVstupenky.RodinaUplna ? 2 : 1;
                    pocetDeti = UpravaVstupu.ZeptejSeAUprav(
                        0, "počet dětí", v => v.ToString(), s => int.Parse(s), jeNove: true);
                    break;

                case TypVstupenky.Skupina:
                    pocetKusu = 1;
                    pocetDospelych = UpravaVstupu.ZeptejSeAUprav(
                        0, "počet dospělých ve skupině", v => v.ToString(), s => int.Parse(s), jeNove: true);
                    pocetDeti = UpravaVstupu.ZeptejSeAUprav(
                        0, "počet dětí ve skupině", v => v.ToString(), s => int.Parse(s), jeNove: true);
                    break;
            }

            ProdejVstupenkyDto dto = new()
            {
                Typ = typ,
                PocetKusu = pocetKusu,
                PocetDospelych = pocetDospelych,
                PocetDeti = pocetDeti
            };

            var vysledek = spravcePokladny.ProdatVstupenku(dto);

            if (vysledek.Uspech)
            {
                var prodej = vysledek.Data!;
                VypisyDoKonzole.VypisUspech($"Prodáno. Celková částka: {prodej.Castka:0.##} Kč");

                Console.WriteLine("Čísla vstupenek:");
                foreach (string cislo in prodej.CislaVstupenek)
                {
                    Console.WriteLine($"  {cislo}");
                }
            }
            else
                VypisyDoKonzole.VypisVarovani(vysledek.Chyba);
        }
        catch (Exception ex)
        {
            VypisyDoKonzole.VypisVarovani($"Chyba při prodeji vstupenky: {ex.Message}");
        }
    }

    public static void StornovatVstupenku(SpravcePokladny spravcePokladny)
    {
        Console.WriteLine("STORNO VSTUPENKY");

        try
        {
            string cisloVstupenky = UpravaVstupu.ZeptejSeAUprav(
                "", "číslo vstupenky", v => v, s => s.Trim(), jeNove: true);

            var vysledek = spravcePokladny.StornovatVstupenku(cisloVstupenky);

            if (vysledek.Uspech)
                VypisyDoKonzole.VypisInformaci($"Stornováno: {vysledek.Data!.PopisPohybu}");
            else
                VypisyDoKonzole.VypisVarovani(vysledek.Chyba);
        }
        catch (Exception ex)
        {
            VypisyDoKonzole.VypisVarovani($"Chyba při stornu vstupenky: {ex.Message}");
        }
    }

    public static void UpravitCenik(SpravcePokladny spravcePokladny)
    {
        Console.WriteLine("ÚPRAVA CENÍKU");
        var cenik = spravcePokladny.ZiskejCenik();

        try
        {
            decimal novaDetska = UpravaVstupu.ZeptejSeAUprav(
                cenik.CenaDetska, "cena dětské vstupenky", v => v.ToString(), s => decimal.Parse(s));

            decimal novaDospela = UpravaVstupu.ZeptejSeAUprav(
                cenik.CenaDospela, "cena dospělé vstupenky", v => v.ToString(), s => decimal.Parse(s));

            decimal novaZTP = UpravaVstupu.ZeptejSeAUprav(
                cenik.CenaZTP, "cena ZTP vstupenky", v => v.ToString(), s => decimal.Parse(s));

            decimal novaDuchodce = UpravaVstupu.ZeptejSeAUprav(
                cenik.CenaDuchodce, "cena vstupenky pro důchodce", v => v.ToString(), s => decimal.Parse(s));

            decimal novaSlevaRodina = UpravaVstupu.ZeptejSeAUprav(
                cenik.SlevaRodinaProcenta, "sleva na rodinnou vstupenku (%)", v => v.ToString(), s => decimal.Parse(s));

            decimal novaSlevaSkupina = UpravaVstupu.ZeptejSeAUprav(
                cenik.SlevaSkupinaProcenta, "sleva na skupinovou vstupenku (%)", v => v.ToString(), s => decimal.Parse(s));

            CenikDto dto = new()
            {
                CenaDetska = novaDetska,
                CenaDospela = novaDospela,
                CenaZTP = novaZTP,
                CenaDuchodce = novaDuchodce,
                SlevaRodinaProcenta = novaSlevaRodina,
                SlevaSkupinaProcenta = novaSlevaSkupina
            };

            var vysledek = spravcePokladny.UpravCenik(dto);
            if (vysledek.Uspech)
                VypisyDoKonzole.VypisUspech("Ceník byl upraven.");
            else
                VypisyDoKonzole.VypisVarovani(vysledek.Chyba);
        }
        catch (Exception ex)
        {
            VypisyDoKonzole.VypisVarovani($"Chyba při úpravě ceníku: {ex.Message}");
        }
    }

    public static void DenniUzaverka(SpravcePokladny spravcePokladny)
    {
        Console.WriteLine("DENNÍ UZÁVĚRKA");

        var dnesniPohyby = spravcePokladny.ZiskejDnesniPohyby();

        if (dnesniPohyby.Count == 0)
        {
            VypisyDoKonzole.VypisInformaci("Dnes zatím neproběhly žádné pokladní pohyby.");
            return;
        }

        PokladnaVypisy.VypisUzaverku(dnesniPohyby, $"Uzávěrka za {DateTime.Today:d.M.yyyy}");
    }

    public static void VypisPohyby(SpravcePokladny spravcePokladny)
    {
        Console.WriteLine("VÝPIS POKLADNÍCH POHYBŮ");

        var typFiltr = SelectHelp.VybratTypNeboVse<PokladniTypPohybu>();
        var vsechnyPohyby = spravcePokladny.ZiskejVsechnyPohyby();
        var vysledek = SelectHelp.VybratRozmeziData(vsechnyPohyby);

        // Aplikace volitelného filtru dle typu pohybu (Prodej/Storno)
        if (typFiltr != null)
            vysledek = [.. vysledek.Where(p => p.TypPohybu == typFiltr)];

        if (vysledek.Count == 0)
        {
            VypisyDoKonzole.VypisInformaci("Žádné pohyby neodpovídají zadaným kritériím.");
            return;
        }

        // Výpis agregovaného souhrnu
        PokladnaVypisy.VypisUzaverku(vysledek, "Souhrn za zvolené období");

        // Detailní řádkový výpis jednotlivých pohybů
        Console.WriteLine();
        VypisyDoKonzole.VypisZvyrazneni("PODROBNÝ VÝPIS:");
        foreach (var pohyb in vysledek.OrderByDescending(p => p.DatumCas))
        {
            PokladnaVypisy.VypisJedenPohyb(pohyb);
        }
    }
}
