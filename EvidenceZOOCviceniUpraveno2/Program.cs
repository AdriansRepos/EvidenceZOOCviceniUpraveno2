using EvidenceZOOCviceniUpraveno2.DTO;
using EvidenceZOOCviceniUpraveno2.Entity;
using EvidenceZOOCviceniUpraveno2.KonzoleVstupy;
using EvidenceZOOCviceniUpraveno2.Logika;
using EvidenceZOOCviceniUpraveno2.Menu;
using EvidenceZOOCviceniUpraveno2.Vypisy;
using EvidenceZOOCviceniUpraveno2.Zaloha;

// === INICIALIZACE ===
string korenovaSlozka = NastaveniSlozkyKonzole.ZiskejKorenovouSlozku();
Zoo zoo = new(korenovaSlozka);

// Zkontroluje a případně provede roční archivaci – musí proběhnout
// hned po vytvoření zoo, ještě před prvním použitím dat.
ZpravyVypisy.VypisZpravy(new ArchivacniSluzba(zoo).ZkontrolujRocniArchivaci());
zoo.Konfigurace.NactiNastaveniZalohy();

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

// === AUTOMATICKÁ ZÁLOHA NA POZADÍ ===
// Spouští se až po načtení dat. Nic nevypisuje, selhání se zobrazí v hlavním menu.
using AutomatickaZaloha automatickaZaloha = new(zoo);
automatickaZaloha.Spust();

// === SPUŠTĚNÍ APLIKACE ===
HlavniMenu hlavniMenu = new(zoo, automatickaZaloha, menuZvirata, menuZamestnanci, menuSklad, menuPokladna, menuStatistiky);
hlavniMenu.Zobraz();

// === UKONČENÍ ===
// Závěrečná záloha případných změn, které ještě nebyly zálohovány.
var zaverecnaZaloha = automatickaZaloha.ZalohujPriUkonceni();
if (zaverecnaZaloha != null)
    ZpravyVypisy.VypisZpravy(zaverecnaZaloha.Zpravy);
