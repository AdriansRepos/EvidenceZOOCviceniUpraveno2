namespace EvidenceZOOCviceniUpraveno2.Data.PomocneTridy
{
    /// <summary>
    /// Jediný zámek pro všechny operace, které mění data v paměti nebo na disku.
    /// Díky němu nikdy nevidí jiné vlákno (např. záloha na pozadí) rozpracovaný stav,
    /// a změny dat se nepřekrývají. Zámek je reentrantní, takže ho může zachytit
    /// i kód, který už uvnitř zámku běží (např. uložení uvnitř transakce).
    ///
    /// Pravidla pro používání:
    /// - Držet zámek jen po dobu rychlých lokálních operací, nikdy ne při práci se sítí
    ///   nebo s výměnnými médii.
    /// - Uvnitř zámku nebrat žádný jiný zámek (kromě reentrantního vstupu do tohoto).
    /// </summary>
    static class DatovyZamek
    {
        private static readonly object zamek = new();

        /// <summary>
        /// Událost vyvolaná po úspěšné změně dat (např. po uložení transakce). Obsluha musí být rychlá
        /// a nesmí brát žádný zámek, protože se volá uvnitř datového zámku.
        /// </summary>
        public static event Action? DataZmenena;

        /// <summary>Provede akci pod datovým zámkem.</summary>
        public static void Proved(Action akce)
        {
            lock (zamek)
            {
                akce();
            }
        }

        /// <summary>Provede funkci pod datovým zámkem a vrátí její výsledek.</summary>
        public static T Proved<T>(Func<T> akce)
        {
            lock (zamek)
            {
                return akce();
            }
        }

        /// <summary>Oznámí odběratelům (např. automatické záloze), že se data změnila.</summary>
        public static void OznamZmenu()
        {
            DataZmenena?.Invoke();
        }
    }
}
