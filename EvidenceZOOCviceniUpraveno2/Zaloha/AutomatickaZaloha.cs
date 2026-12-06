using EvidenceZOOCviceniUpraveno2.Data.PomocneTridy;
using EvidenceZOOCviceniUpraveno2.DTO;
using EvidenceZOOCviceniUpraveno2.Entity;
using EvidenceZOOCviceniUpraveno2.Enumy;

namespace EvidenceZOOCviceniUpraveno2.Zaloha
{
    /// <summary>
    /// Automatická záloha na pozadí. Po změně dat počká na klidovou pauzu a nejméně po zadaném odstupu
    /// od poslední zálohy provede snímek dat. Při souvislé práci zálohuje nejpozději po delším čekání.
    /// Nikdy nic nevypisuje, výsledky se zapisují do technického logu a selhání se předá k zobrazení
    /// přes <see cref="VyzvedniUpozorneni"/>. Při ukončení aplikace se zálohuje případná neuložená změna.
    /// </summary>
    sealed class AutomatickaZaloha : IDisposable
    {
        private static readonly TimeSpan PeriodaKontroly = TimeSpan.FromSeconds(30);

        /// <summary>Jak dlouho se po poslední změně nesmí nic dít, aby se zálohovalo.</summary>
        private static readonly TimeSpan KlidovaPauza = TimeSpan.FromMinutes(2);

        /// <summary>Nejkratší odstup mezi dvěma pokusy o zálohu.</summary>
        private static readonly TimeSpan MinimalniOdstup = TimeSpan.FromMinutes(15);

        /// <summary>Po jak dlouhé době od poslední zálohy se zálohuje i bez klidové pauzy.</summary>
        private static readonly TimeSpan NejdelsiCekani = TimeSpan.FromMinutes(30);

        private readonly Zoo zoo;
        private readonly ZalohovaciSluzba sluzba;

        // Chrání stavové proměnné níže. Nikdy se neberou uvnitř něj jiné zámky.
        private readonly object stavZamek = new();
        private bool zmeneno;
        private bool probihaZaloha;
        private DateTime posledniZmena;
        private DateTime posledniPokus = DateTime.MinValue;
        private string? neprectenaChyba;

        private Timer? casovac;

        public AutomatickaZaloha(Zoo zoo)
        {
            this.zoo = zoo;
            sluzba = new ZalohovaciSluzba(zoo);
        }

        /// <summary>
        /// Spustí sledování změn dat a pravidelnou kontrolu na pozadí.
        /// </summary>
        public void Spust()
        {
            DatovyZamek.DataZmenena += OznamZmenuDat;
            casovac = new Timer(_ => Kontrola(), null, PeriodaKontroly, PeriodaKontroly);
        }

        private void OznamZmenuDat()
        {
            lock (stavZamek)
            {
                zmeneno = true;
                posledniZmena = DateTime.Now;
            }
        }

        /// <summary>
        /// Vrátí text posledního selhání automatické zálohy, který ještě nebyl zobrazen, jinak null.
        /// </summary>
        public string? VyzvedniUpozorneni()
        {
            lock (stavZamek)
            {
                string? chyba = neprectenaChyba;
                neprectenaChyba = null;
                return chyba;
            }
        }

        /// <summary>
        /// Ukončí sledování a pokud jsou nezálohované změny, provede závěrečnou zálohu.
        /// </summary>
        /// <returns>Výsledek závěrečné zálohy, nebo null, pokud nebylo co zálohovat.</returns>
        public VysledekZalohy? ZalohujPriUkonceni()
        {
            Dispose();

            bool zalohovat;
            lock (stavZamek)
            {
                zalohovat = zmeneno;
            }

            if (!zoo.Konfigurace.AutomatickaZalohaZapnuta || !zalohovat)
                return null;

            // Na dokončení případné běžící zálohy se čeká jen krátce, aby se ukončení nezablokovalo
            return sluzba.ProvedZalohu(TimeSpan.FromSeconds(10));
        }

        public void Dispose()
        {
            DatovyZamek.DataZmenena -= OznamZmenuDat;
            casovac?.Dispose();
            casovac = null;
        }

        /// <summary>
        /// Periodická kontrola na vlákně časovače. Nesmí vyhodit výjimku, jinak by spadl celý proces.
        /// </summary>
        private void Kontrola()
        {
            bool spusteno = false;

            try
            {
                if (!MaSeZalohovat())
                    return;

                spusteno = true;
                ProvedAZaznamenej();
            }
            catch (Exception ex)
            {
                ZaznamenejSelhani($"Neočekávaná chyba automatické zálohy: {ex.Message}", zalohuZopakovat: true);
            }
            finally
            {
                if (spusteno)
                {
                    lock (stavZamek)
                    {
                        probihaZaloha = false;
                    }
                }
            }
        }

        /// <summary>
        /// Rozhodne, zda je čas na zálohu. Pokud ano, označí zálohu jako probíhající a příznak změny vynuluje
        /// (změny během zálohy ho nastaví znovu).
        /// </summary>
        private bool MaSeZalohovat()
        {
            if (!zoo.Konfigurace.AutomatickaZalohaZapnuta)
                return false;

            lock (stavZamek)
            {
                if (probihaZaloha || !zmeneno)
                    return false;

                DateTime ted = DateTime.Now;
                bool uplynulOdstup = ted - posledniPokus >= MinimalniOdstup;
                bool jeKlid = ted - posledniZmena >= KlidovaPauza;
                bool cekaPrilisDlouho = ted - posledniPokus >= NejdelsiCekani;

                if (!uplynulOdstup || !(jeKlid || cekaPrilisDlouho))
                    return false;

                probihaZaloha = true;
                zmeneno = false;
                posledniPokus = ted;
                return true;
            }
        }

        private void ProvedAZaznamenej()
        {
            // Pokud právě běží ruční záloha, nečeká se, zkusí se to při další kontrole
            var vysledek = sluzba.ProvedZalohu(TimeSpan.Zero);

            if (vysledek.Uspech)
            {
                string text = string.Join(" ", vysledek.Zpravy
                    .Where(z => z.Typ == TypZpravy.Uspech)
                    .Select(z => z.Text));

                zoo.Logy.ZapisTechnickyLog(UrovenLogu.Info, $"Automatická záloha dokončena. {text}".Trim());
                return;
            }

            string chyby = string.Join(" ", vysledek.Zpravy
                .Where(z => z.Typ == TypZpravy.Varovani)
                .Select(z => z.Text));

            // Bez varování jen běžela jiná záloha – není co hlásit, zkusí se to znovu
            if (chyby.Length == 0)
            {
                lock (stavZamek)
                {
                    zmeneno = true;
                }
                return;
            }

            ZaznamenejSelhani(chyby, zalohuZopakovat: true);
        }

        private void ZaznamenejSelhani(string text, bool zalohuZopakovat)
        {
            lock (stavZamek)
            {
                neprectenaChyba = $"Automatická záloha selhala: {text} Zkusí se to znovu později.";

                if (zalohuZopakovat)
                    zmeneno = true;
            }

            try
            {
                zoo.Logy.ZapisTechnickyLog(UrovenLogu.Chyba, $"Automatická záloha selhala: {text}");
            }
            catch
            {
                // Selhání logu na vlákně časovače nesmí shodit aplikaci
            }
        }
    }
}
