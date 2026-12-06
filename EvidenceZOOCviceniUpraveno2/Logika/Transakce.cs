using EvidenceZOOCviceniUpraveno2.Data.PomocneTridy;

namespace EvidenceZOOCviceniUpraveno2.Logika
{
    /// <summary>
    /// Provede operaci nad daty drženými v paměti a jejich uložení jako
    /// jednu logickou jednotku. Pokud uložení selže, změna v paměti se
    /// vrátí zpět (rollback), aby stav v paměti odpovídal stavu na disku.
    /// Celá transakce běží pod datovým zámkem, takže ji žádné jiné vlákno nevidí rozpracovanou.
    /// </summary>
    static class Transakce
    {
        /// <summary>
        /// Provede akci a následné uložení. Při selhání uložení vrátí
        /// data do stavu před akcí pomocí rollback a důvod selhání vrátí ve výsledku.
        /// Po úspěšném uložení oznámí změnu dat (<see cref="DatovyZamek.OznamZmenu"/>).
        /// </summary>
        /// <param name="akce">Změna prováděná nad daty v paměti (např. přidání položky do seznamu).</param>
        /// <param name="rollback">Akce vracející data do stavu před provedením akce.</param>
        /// <param name="ulozeni">Uložení dat na disk.</param>
        /// <param name="popisOperace">Popis operace pro chybovou hlášku.</param>
        /// <returns>Úspěšný výsledek, nebo neúspěšný s textem chyby, pokud se uložení nezdařilo.</returns>
        public static VysledekOperace ProvedSUlozenim(Action akce, Action rollback, Action ulozeni, string popisOperace)
        {
            return DatovyZamek.Proved(() =>
            {
                // 1. Krok: Aplikace změny v operační paměti
                akce.Invoke();

                try
                {
                    // 2. Krok: Pokus o zapsání dat na pevný disk
                    ulozeni.Invoke();
                    DatovyZamek.OznamZmenu();
                    return VysledekOperace.Ok();
                }
                catch (Exception ex)
                {
                    // Pokud zápis selže, vrátí paměťový stav zpět do původního stavu
                    rollback.Invoke();
                    return VysledekOperace.Selhani(
                        $"Operace '{popisOperace}' se nezdařila a byla vrácena zpět: {ex.Message}");
                }
            });
        }
    }
}
