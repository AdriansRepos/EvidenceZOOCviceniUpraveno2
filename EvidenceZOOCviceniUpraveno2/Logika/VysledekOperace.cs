namespace EvidenceZOOCviceniUpraveno2.Logika
{
    /// <summary>
    /// Výsledek operace správce. Při neúspěchu nese důvod, který zobrazí volající vrstva (konzole, WPF, web).
    /// Neplatné vstupní hodnoty se hlásí výjimkou, očekávané neúspěchy (nenalezeno, selhání uložení) výsledkem.
    /// </summary>
    internal sealed record VysledekOperace(bool Uspech, string Chyba)
    {
        public static VysledekOperace Ok() => new(true, string.Empty);

        public static VysledekOperace Selhani(string chyba) => new(false, chyba);
    }

    /// <summary>
    /// Výsledek operace, která při úspěchu vrací data.
    /// </summary>
    internal sealed record VysledekOperace<T>(bool Uspech, T? Data, string Chyba)
    {
        public static VysledekOperace<T> Ok(T data) => new(true, data, string.Empty);

        public static VysledekOperace<T> Selhani(string chyba) => new(false, default, chyba);
    }
}
