using EvidenceZOOCviceniUpraveno2.Data.Repozitare;
using EvidenceZOOCviceniUpraveno2.DTO;
using EvidenceZOOCviceniUpraveno2.Entity;
using EvidenceZOOCviceniUpraveno2.Logika;
using EvidenceZOOCviceniUpraveno2.Menu;
using EvidenceZOOCviceniUpraveno2.Vypisy;
using EvidenceZOOCviceniUpraveno2.Zaloha;

// === INICIALIZACE ===
string korenovaSlozka = KonfiguraceRepository.NactiNeboSeZeptejNaCesty();
Zoo zoo = new(korenovaSlozka);

// Zkontroluje a případně provede roční archivaci – musí proběhnout
// hned po vytvoření zoo, ještě před prvním použitím dat.
ZpravyVypisy.VypisZpravy(new ArchivacniSluzba(zoo).ZkontrolujRocniArchivaci());
zoo.Konfigurace.NactiExterniZalohuCestu();

// Selhání zápisu logu nesmí přerušit hlavní operaci, jen se zobrazí varování.
zoo.Logy.ZapisSelhal += text => ZpravyVypisy.VypisZpravy([ZpravaOperaceDto.Varovani(text)]);

// === NAČTENÍ DAT ===
// Jediné místo, kde se data načítají z disku. Správci ani menu už nenačítají nic sama.
// Zprávy o obnově ze záloh a o poškozených souborech se zobrazí až po načtení všech modulů.
ZpravyVypisy.VypisZpravy(
[
    .. zoo.Zvirata.Nacti(),
    .. zoo.Zamestnanci.Nacti(),
    .. zoo.Sklad.Nacti(),
    .. zoo.Pokladna.Nacti(),
    .. zoo.Logy.Nacti()
]);

// === LOGIKA ===
SpravceZvirat spravceZvirat = new(zoo);
SpravceZamestnancu spravceZamestnancu = new(zoo);
SpravceSkladu spravceSkladu = new(zoo);
SpravcePokladny spravcePokladny = new(zoo);
Statistiky statistiky = new(zoo);

// === MENU ===
MenuZvirata menuZvirata = new(spravceZvirat);
MenuZamestnanci menuZamestnanci = new(spravceZamestnancu);
MenuSklad menuSklad = new(spravceSkladu);
MenuPokladna menuPokladna = new(spravcePokladny);
MenuStatistiky menuStatistiky = new(statistiky);

// === SPUŠTĚNÍ APLIKACE ===
HlavniMenu hlavniMenu = new(zoo, menuZvirata, menuZamestnanci, menuSklad, menuPokladna, menuStatistiky);
hlavniMenu.Zobraz();
