## 🌐 Jazyk / Language Selection

*Klikněte na sekci níže pro zobrazení v češtině nebo angličtině.*
*Click on a section below to toggle between Czech and English.*

---

<details open>
<summary>🇨🇿 <strong>ČEŠTINA (Czech Version)</strong></summary>

# ZOO – Konzolová aplikace v C#

Tento projekt je jednoduchá, ale plně funkční konzolová aplikace pro správu ZOO.  
Umožňuje evidovat **zvířata**, **zaměstnance**, **sklad**, **pokladnu**, provádět **statistiky**, ukládat data do souborů a pracovat s uživatelskými vstupy.

---

## Funkce aplikace

### Zvířata

- Přidání nového zvířete  
- Výpis všech zvířat  
- Úprava existujícího zvířete
- Smazání zvířete
- Vyhledávání podle názvu
- Automatický výpočet aktuálního věku z data narození (roky, měsíce)
- Evidence data přijetí z jiné zoo
- Zdravotní záznamy zvířete (nemoci, léčba)
- Konfigurovatelné číslování zvířat

### Zaměstnanci

- Přidání zaměstnance
- Úprava zaměstnance
- Smazání zaměstnance
- Výpis všech zaměstnanců, včetně adresních a kontaktních údajů
- Vyhledávání podle příjmení
- Evidence adresy (město, ulice s číslem, PSČ) a kontaktů (telefon, e-mail)
- Automatické velké písmena v názvu města s ohledem na české předložky (např. "Ústí nad Labem")
- Základní formátová validace e-mailové adresy při zadání/úpravě
- Ukládání do souboru + automatická záloha
- Evidence rodinného a zdravotního stavu, doklad totožnosti
- Evidence dětí zaměstnance (jméno, datum narození, adresa, škola, invalidita, uplatnění daňového bonusu)
- Konfigurovatelné číslování zaměstnanců (formát upravitelný za běhu)
- Dokumentová složka pro každého zaměstnance (základ pro budoucí mzdové dokumenty)

### Sklad

- Evidence položek ve třech kategoriích: krmivo, pomůcky, léky/veterinární materiál
- Přidání nové položky (název, kategorie, množství, jednotka, minimální stav)
- Naskladnění a vyskladnění s kontrolou proti zápornému množství
- Upozornění na docházející položky (pokles na/pod minimální stav)
- Historie všech skladových pohybů (naskladnění/vyskladnění, množství, datum a čas)
- Výpis aktuálního stavu skladu i docházejících položek zvlášť
- Unikátní číslo každé položky; formát čísel (jen čísla, nebo písmena a čísla s prefixem, např. `S-0001`) lze nastavit za běhu
- Položky se vybírají podle čísla a historie pohybů ukládá číslo položky

### Pokladna

- Prodej vstupenek: dětská, dospělá, ZTP, důchodce (65+), rodinná (úplná/neúplná), skupinová
- U rodinných a skupinových vstupenek ruční zadání počtu dětí, případně i dospělých
- Každá prodaná vstupenka má vlastní unikátní číslo (10 znaků: písmeno a 9 číslic, např. `A000000001`; po vyčerpání řady se písmeno posune o jedno místo doprava, např. `0A00000001`)
- Storno jedné vstupenky podle jejího čísla; každou vstupenku lze stornovat jen jednou
- Konfigurovatelný ceník (základní ceny + procentuální slevy na rodinné a skupinové vstupenky), upravitelný za běhu aplikace
- Denní uzávěrka s rozpadem tržby podle kategorií vstupenek
- Filtrovaný výpis pohybů podle typu (prodej/storno) a rozmezí data – pro měsíční i roční uzávěrky

### Statistiky

- počet zvířat
- počet zaměstnanců
- součet mezd
- průměrná denní návštěvnost za zvolený měsíc

---

## Ukládání a zabezpečení dat

Aplikace ukládá data do dvou oddělených větví uvnitř uživatelem zvolené kořenové složky:

- `Data/` – aktuální pracovní soubory, rozdělené do podsložek podle modulu (Zamestnanci, Zvirata, Sklad, Účetnictví/Pokladna)
- `Zalohy/` – zálohy odpovídajících souborů se stejnou podsložkovou strukturou
- `Archiv/` – roční archivy dat

Konfigurační soubor `config.ini` (cesta ke kořenové složce) je uložen v `AppData` a slouží jako "ukazatel" při startu aplikace. Jeho záloha (`config.ini.bak`) je ale uložena přímo v datové složce uživatele (`Zalohy/config.ini.bak`), ne v `AppData` – díky tomu přežije i reinstalaci aplikace nebo operačního systému. Pokud aplikace při prvním spuštění na novém/přeinstalovaném počítači najde tuto zálohu v zadané složce, automaticky obnoví veškeré nastavení bez nutnosti cokoliv zadávat znovu.

**Bezpečný zápis (crash-safe)**  
Ukládání neprobíhá přímým přepsáním souboru, ale přes dočasný soubor (`.tmp`) a atomickou náhradu (`File.Replace`). Díky tomu nemůže při pádu aplikace nebo výpadku uprostřed zápisu dojít k poškození nebo ztrátě posledního platného souboru.

**Číselné řady**  
Číselné řady zvířat, zaměstnanců, skladových položek a vstupenek se ukládají do samostatných souborů `cislovani.json` v podsložkách jednotlivých modulů. Při přidání nového záznamu se řada ukládá společně s daty v jedné transakci a nejdřív, takže při selhání zápisu může vzniknout nanejvýš mezera v číslech, nikdy duplicitní číslo.

**Automatická záloha na pozadí**  
Po změně dat aplikace sama potichu vytvoří verzovaný snímek celé datové složky: nejdřív do místního úložiště, potom na externí médium, pokud je nastaveno. Zálohuje se po klidové pauze (nejméně 15 minut od předchozí zálohy) a při ukončení aplikace. Uchovává se posledních 10 snímků a nejnovější snímek z každého z posledních 7 dní. Všechny operace, které mění data, běží pod společným datovým zámkem (`DatovyZamek`), takže záloha vždy zachytí konzistentní stav. Pomalá nebo nedostupná externí cesta záloze v práci nepřekáží. Selhání se zapíše do technického logu a ukáže v hlavním menu. Automatiku lze v hlavním menu zapnout a vypnout.

**Defenzivní zálohování**  
Kromě běžné crash-safe zálohy (`Zalohy/`) lze ručně spustit zálohu celé datové složky na dvě nezávislá místa – nouzovou zálohu v `LOCALAPPDATA` a volitelnou externí/síťovou cestu nastavenou v menu. Chrání proti ztrátě nebo poškození celé kořenové datové složky, ne jen jednotlivých souborů.

**Automatická obnova**  
Pokud je při načítání hlavní soubor poškozený nebo chybí, aplikace se automaticky pokusí obnovit data ze zálohy. Uživatel je o průběhu informován barevně odlišenými hláškami v konzoli. Datová vrstva sama nic nevypisuje, zprávy o obnově vrací a zobrazí je až konzolová vrstva po načtení dat.

**Roční archivace dat**  
Datové soubory jsou platné vždy jen do konce kalendářního roku. Při každém spuštění aplikace se zkontroluje, zda uplynul kalendářní rok od poslední archivace – pokud ano, vytvoří se kopie aktuálních souborů do složky `Archiv`. Pracovní soubory zůstávají nedotčené. Archivní soubory starší než 5 let jsou automaticky odstraněny.

---

## Struktura projektu

```text
ZOO/
├── Data/ (Repozitáře a bezpečné ukládání souborů)
│   ├── PomocneTridy/
│   │   ├── DatovyZamek.cs
│   │   └── SouborovyPomocnik.cs
│   └── Repozitare/
│       ├── KonfiguraceRepository.cs
│       ├── LogyRepository.cs
│       ├── PokladnaRepository.cs
│       ├── SkladRepository.cs
│       ├── ZamestnanciRepository.cs
│       └── ZvirataRepository.cs
├── DTO/ (Přenosové objekty mezi uživatelským rozhraním a logikou)
│   ├── PokladnaDTO/
│   │   ├── CenikDto.cs
│   │   ├── PokladniPohybPrehledDto.cs
│   │   └── ProdejVstupenkyDto.cs
│   ├── SkladDTO/
│   │   ├── NastaveniCislovaniSkladuDto.cs
│   │   ├── NovaSkladPolozkaDto.cs
│   │   ├── SkladovyPohybPrehledDto.cs
│   │   └── SkladPolozkaPrehledDto.cs
│   ├── ZamestnanciDTO/
│   │   ├── DitePrehledDto.cs
│   │   ├── DiteUpravaDto.cs
│   │   ├── DiteVytvoreniDto.cs
│   │   ├── NastaveniCislovaniZamestnancuDto.cs
│   │   ├── PartnerPrehledDto.cs
│   │   ├── PartnerUlozeniDto.cs
│   │   ├── ZamestnanecPrehledDto.cs
│   │   ├── ZamestnanecUpravaDto.cs
│   │   └── ZamestnanecVytvoreniDto.cs
│   ├── ZpravaOperaceDto.cs
│   └── ZvirataDTO/
│       ├── NoveZvireDto.cs
│       ├── UpravaZvireteDto.cs
│       └── ZvirePrehledDto.cs
├── Entity/ (Doménové entity)
│   ├── AuditZaznam.cs
│   ├── Cenik.cs
│   ├── CisloSkladovePolozkyKonfigurace.cs
│   ├── CisloVstupenkyKonfigurace.cs
│   ├── CisloZamestnanceKonfigurace.cs
│   ├── CisloZvireteKonfigurace.cs
│   ├── Dite.cs
│   ├── Partner.cs
│   ├── PokladniPohyb.cs
│   ├── SkladovaPolozka.cs
│   ├── SkladovyPohyb.cs
│   ├── TechnickyZaznam.cs
│   ├── Zamestnanec.cs
│   ├── ZdravotniZaznam.cs
│   ├── Zoo.cs
│   └── Zvire.cs
├── Enumy/
│   ├── KategoriePolozky.cs
│   ├── RodinnyStav.cs
│   ├── TypAkce.cs
│   ├── TypVstupenky.cs
│   ├── TypZpravy.cs
│   ├── UrovenLogu.cs
│   └── ZdravotniStav.cs
├── KonzoleVstupy/ (Jediné místo, kde se čte vstup od uživatele)
│   ├── NastaveniSlozkyKonzole.cs
│   ├── PokladnaKonzole.cs
│   ├── SkladKonzole.cs
│   ├── ZamestnanciKonzole.cs
│   └── ZvirataKonzole.cs
├── Logika/ (Správci a obchodní logika bez vstupu a výstupu)
│   ├── SpravcePokladny.cs
│   ├── SpravceSkladu.cs
│   ├── SpravceZamestnancu.cs
│   ├── SpravceZvirat.cs
│   ├── Statistiky.cs
│   ├── Transakce.cs
│   ├── VypocetCenyVstupenky.cs
│   └── VysledekOperace.cs
├── Menu/ (Interaktivní podmenu)
│   ├── HlavniMenu.cs
│   ├── MenuPokladna.cs
│   ├── MenuSklad.cs
│   ├── MenuStatistiky.cs
│   ├── MenuZamestnanci.cs
│   └── MenuZvirata.cs
├── Vypisy/ (Třídy pro zobrazení výsledků)
│   ├── Audity/
│   │   └── AuditVypisy.cs
│   ├── Pokladna/
│   │   └── PokladnaVypisy.cs
│   ├── Sklad/
│   │   └── SkladVypisy.cs
│   ├── Statistiky/
│   │   └── StatistikyVypisy.cs
│   ├── System/
│   │   └── TechnickyZaznamVypisy.cs
│   ├── Zamestnanci/
│   │   └── ZamestnanciVypisy.cs
│   ├── Zpravy/
│   │   └── ZpravyVypisy.cs
│   └── Zvirata/
│       └── ZvirataVypisy.cs
├── Zaloha/ (Zálohování a archivace)
│   ├── ArchivacniSluzba.cs
│   ├── AutomatickaZaloha.cs
│   ├── VysledekZalohy.cs
│   └── ZalohovaciSluzba.cs
├── Program.cs
├── DiagramTrid.cd
└── README.md
```

### Vrstvy a odpovědnosti

- **Entity** – doménové objekty a konfigurace číselných řad
- **Data** – repozitáře a bezpečné čtení/zápis souborů; vrací zprávy o průběhu načítání, nic nevypisuje
- **Logika** – správci (`SpravceZvirat`, `SpravceZamestnancu`, `SpravceSkladu`, `SpravcePokladny`), `Transakce`, `Statistiky`; vrací `VysledekOperace` a DTO
- **DTO** – přenosové objekty mezi uživatelským rozhraním a logikou (vstupy, přehledy, `ZpravaOperaceDto`)
- **KonzoleVstupy** – dialogy, které čtou vstup od uživatele a volají logiku
- **Vypisy** – formátované zobrazení výsledků a zpráv
- **Menu** – navigace v aplikaci
- **Zaloha** – ruční záloha a roční archivace; průběh vracejí jako seznam zpráv

Vrstvy Data, Logika, Entity a Zaloha neobsahují žádný vstup ani výstup do konzole, takže je půjde znovu použít ve WPF nebo webové aplikaci. Pouze vrstvy KonzoleVstupy, Vypisy a Menu jsou svázané s konzolí.

---

### Externí knihovny (samostatné projekty)

Část funkčnosti byla vyčleněna do samostatných, znovupoužitelných knihoven, aby šly nezávisle referencovat i v jiných projektech (např. v aplikaci Losovač, která používá vlastní, jednodušší verzi `InputHelper`):

- **TextHelper** – zpracování a validace uživatelských vstupů (`UpravaVstupu.ZeptejSeAUprav`), včetně zobrazení konkrétní chybové zprávy při neplatném vstupu

- **SelectHelper** – výběr položky ze seznamu (`SelectHelp.VybratPolozku`)

- **InputHelper** – převod textu na TitleCase (`TitleCase.ToTitleCase`), správné velké písmena v názvech měst s ohledem na české předložky (`MestoTitleCase.ZpracujNazevMesta`) a rozdělení celého jména na křestní jméno a příjmení (`OsobniJmeno.Rozdel`); metody vyhazují `ArgumentException` při neplatném vstupu, takže se automaticky napojí na opakovaný dotaz v `TextHelper`

- **DateConverterForJson** – JSON konvertor pro typ `DateOnly` (`DateOnlyConverter`)

- **VekZviratHelper** – výpočet aktuálního věku zvířete z data narození (`VypocetVeku.VypocitejVek`, `VypocetVeku.VypocitejVekTextove`), včetně skloňování slov "rok"/"měsíc"

- **PohybHelper** – sdílené rozhraní `IPohyb` a výčtové typy pohybů (`SkladovyTypPohybu`, `PokladniTypPohybu`, `FinancniTypPohybu`) pro sklad, pokladnu a budoucí účetnictví, včetně čitelných popisků (`PopiskyHelper`)

- **FileNameHelper** – čištění textu pro bezpečné použití jako název souboru/složky (`NazevSouboru.OcistiProNazevSouboru`)

- **BarevneVypisyHelper** - barevné rozlišení zpráv v konzoli podle stupně závažnosti, nebo určení zprávy/výpisu (`VypisInformaci`)

---

## Použité techniky

- OOP (třídy, vlastnosti, zapouzdření)
- Primární konstruktory
- **Čistá architektura a modulární struktura** – Důsledné oddělení odpovědností (SoC) do vrstev Entity, Data (repozitáře), Logika, DTO, KonzoleVstupy, Vypisy a Menu. Logika ani datová vrstva neobsahují žádný vstup ani výstup do konzole.
- DTO (Data Transfer Objects) pro přenos dat mezi uživatelským rozhraním a logikou
- Výsledek operace (`VysledekOperace`) – správce vrací úspěch, nebo důvod selhání; neplatné vstupní hodnoty hlásí výjimka
- Zprávy z datové vrstvy a služeb (načítání, záloha, archivace) se vracejí jako `ZpravaOperaceDto` a zobrazuje je konzolová vrstva
- Událost `ZapisSelhal` – selhání zápisu logu nepřeruší hlavní operaci, jen se oznámí odběrateli
- Partial třídy a metody se zdrojově generovaným regulárním výrazem (`GeneratedRegex`)
- Enumy (kategorie skladových položek, typ skladového pohybu)
- Jednorázové načtení všech dat při startu aplikace (`Program.cs`)
- Společný datový zámek (`DatovyZamek`) a automatická záloha na pozadí (`AutomatickaZaloha`), která nikdy nevypisuje do konzole
- Práce se soubory (`File.ReadAllText`, `File.WriteAllText`, `File.Copy`, `File.Replace`, `File.Move`, `File.Delete`)
- Crash-safe zápis přes dočasný soubor a atomickou náhradu
- Automatická obnova dat ze zálohy při poškození nebo ztrátě souboru
- Automatizovaná roční archivace dat s retenční politikou (uchování 5 let)
- Transakční zpracování s rollbackem v paměti při selhání zápisu (`Transakce.ProvedSUlozenim`), které vrací `VysledekOperace` s důvodem selhání
- Unikátní čísla: konfigurovatelný prefix a počet číslic u zaměstnanců, zvířat a skladových položek; pevný 10znakový formát s posouvajícím se písmenem u vstupenek
- Append-only auditní log s ochranou proti přepisu, vyjmutý z retenční politiky archivace
- Validace vstupů, včetně formátové validace e-mailu
- Try-catch bloky
- DateOnly, DateTime
- Dynamicky počítané vlastnosti (výpočet věku a stavu "dochází" za běhu, bez ukládání zastaralé hodnoty)
- LINQ (`Where`, `OrderByDescending`, `Sum`)
- Kolekce (`List<T>`)
- Serializace/deserializace do JSON souborů (`System.Text.Json`)
- Zadání cest k adresáři a souborům jenom při prvním spuštění aplikace – nastavení a jejich uložení do konfiguračního souboru
- Barevný konzolový výstup pro přehlednost (úspěch/chyba/varování/menu)
- Úprava formátování výpisů do tabulek

---

## Ukázka kódu

Konzolová vrstva čte vstup a zobrazuje výsledek, logika dostane DTO a vrátí `VysledekOperace`.

```csharp
// KonzoleVstupy/ZamestnanciKonzole.cs (zkráceno)
public static void PridatZamestnance(SpravceZamestnancu spravceZamestnancu)
{
    try
    {
        var (jmeno, prijmeni) = UpravaVstupu.ZeptejSeAUprav(
            (jmeno: string.Empty, prijmeni: string.Empty),
            "celé jméno (Jméno Příjmení)",
            v => $"{v.jmeno} {v.prijmeni}".Trim(),
            s => OsobniJmeno.Rozdel(s),
            jeNove: true);

        // ... další údaje (datum narození, rodné číslo, mzda, adresa, e-mail)

        ZamestnanecVytvoreniDto dto = new() { Jmeno = jmeno, Prijmeni = prijmeni /* ... */ };

        var vysledek = spravceZamestnancu.Pridat(dto);
        if (vysledek.Uspech)
            VypisyDoKonzole.VypisUspech("Zaměstnanec byl úspěšně přidán.");
        else
            VypisyDoKonzole.VypisVarovani(vysledek.Chyba);
    }
    catch (Exception ex)
    {
        VypisyDoKonzole.VypisVarovani($"Chyba při přidávání zaměstnance: {ex.Message}");
    }
}
```

```csharp
// Logika/SpravceZamestnancu.cs (zkráceno) – žádný vstup ani výstup do konzole
public VysledekOperace Pridat(ZamestnanecVytvoreniDto dto)
{
    var konfigurace = zoo.Zamestnanci.CisloKonfigurace;
    long puvodniPosledniCislo = konfigurace.PosledniCislo;
    string osobniCislo = konfigurace.DalsiCislo();

    Zamestnanec novy = new(osobniCislo, dto.Jmeno, dto.Prijmeni /* ... */);

    var vysledek = Transakce.ProvedSUlozenim(
        akce: () => zoo.Zamestnanci.Zamestnanci.Add(novy),
        rollback: () =>
        {
            zoo.Zamestnanci.Zamestnanci.Remove(novy);
            konfigurace.PosledniCislo = puvodniPosledniCislo;
        },
        ulozeni: () =>
        {
            zoo.Zamestnanci.UlozCisloKonfiguraci();
            zoo.Zamestnanci.Uloz();
        },
        popisOperace: "přidání zaměstnance");

    if (vysledek.Uspech)
    {
        zoo.Zamestnanci.VytvorSlozkuZamestnance(novy);
        zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(/* ... */));
    }

    return vysledek;
}
```

---

## Plánované funkce

- Základ účetnictví
- Mzdové účetnictví
- Export statistik
- Automatické testy
- GUI verze (WPF) a webová aplikace nad stejnou logikou
- Tisk vstupenek s čárovým kódem a QR kódem

---

## Release

**v1.0.0** – První vydaná spustitelná verze  

**v1.1.0** – Spustitelná verze se zapracovanými novými features  

**v1.2.0** – Úprava kódu, odebrání tříd `Vstupy` a `DataConverterJson`; funkce přesunuty do samostatných knihoven a zapracovány zpět do aplikace  

**v1.3.0** – Barevné odlišení výstupů v konzoli – zelená pro úspěšné akce, červená pro chyby a varování, modrá pro menu, žlutá pro neplatné volby. Oprava chyby ve vyhledávání (chybějící složené závorky u podmínky) způsobující nesprávné zobrazení hlášky "nenalezeno".  

**v1.4.0** – Přidána nová knihovna `VekZviratHelper` pro automatický výpočet věku zvířat. Třída `Zvire` nahrazuje ruční zadávání věku (`int Vek`) datem narození (`DateOnly DatumNarozeni`) – věk se nyní počítá dynamicky při každém zobrazení a je vždy aktuální bez nutnosti ruční aktualizace.  

**v1.5.0** – Přidán modul Sklad (krmivo, pomůcky, léky/veterinární materiál) včetně naskladnění, vyskladnění, upozornění na docházející položky a historie pohybů. Přidána automatizovaná roční archivace všech datových souborů do složky `Archiv` s retenční politikou 5 let.  

**v1.6.0** – Rozšířena evidence zaměstnanců o adresní a kontaktní údaje (město, ulice s číslem, PSČ, telefon, e-mail). Přidána nová třída `MestoTitleCase` v knihovně `InputHelper` pro správné velké písmena v názvech měst s předložkami (např. "Ústí nad Labem", ne "Ústí Nad Labem"). Validace e-mailu přes zdrojově generovaný regulární výraz (`GeneratedRegex`). Vylepšena knihovna `TextHelper` – při neplatném vstupu se nyní zobrazí konkrétní chybová zpráva a výzva k zadání se opakuje.  

**v1.7.0** – Přidán modul Pokladna s prodejem a stornem vstupenek (dětská, dospělá, ZTP, důchodce, rodinná úplná/neúplná, skupinová), konfigurovatelným ceníkem včetně rodinných a skupinových slev, denní uzávěrkou s rozpadem podle kategorií a filtrovaným výpisem pohybů podle typu a rozmezí data (měsíční/roční uzávěrky). Přidána nová knihovna `PohybHelper` sjednocující typy pohybů (sklad, pokladna) přes společné rozhraní `IPohyb`. Rozšířeny Statistiky o průměrnou denní návštěvnost počítanou z prodaných vstupenek za zvolený měsíc. Kompletně přepracována struktura ukládání dat – oddělené složky `Data/` a `Zalohy/` s podsložkami po modulech, záloha `config.ini` uložená v datové složce uživatele (přežije reinstalaci aplikace i systému).  

**v1.8.0** – Přidáno transakční ukládání s rollbackem v paměti při selhání zápisu na disk (`Transakce.ProvedSUlozenim`), zajišťující konzistenci mezi daty v paměti a na disku napříč zaměstnanci, skladem a pokladnou. Přidán auditní log (`AuditZaznam`) zaznamenávající důležité změny – mzdy, ceník, skladové a pokladní pohyby, smazání záznamů – včetně původní a nové hodnoty, času a přihlášeného uživatele; log je koncipován jako append-only a vyjmutý z retenční politiky archivace. Přidán technický log (`TechnickyZaznam`) pro diagnostiku na úrovni IT podpory. Ošetřena konzistence mezi souborem skladu a historií skladových pohybů při selhání dílčího zápisu.  

**v1.8.1** – Odstranění duplicitního kódu a sjednocení metod pro práci s konfiguračním souborem a jeho zálohou.

**v1.9.0** – Rozšířena evidence zaměstnanců o rodinný a zdravotní stav, evidenci dětí (včetně uplatnění daňového bonusu) a doklad totožnosti. Rozšířena evidence zvířat o datum přijetí z jiné zoo a zdravotní záznamy (nemoci, léčba). Kompletně přepracována struktura ukládání dat – zvířata se nyní ukládají po jednom do vlastního souboru (`Zvirata/Nazev_Id.json`), zaměstnanci mají vlastní dokumentovou složku (`Zamestnanci/Prijmeni_OsobniCislo/`) připravenou pro budoucí mzdové dokumenty (výplatní pásky, roční zúčtování, srážky). Přidáno konfigurovatelné číslování zaměstnanců a zvířat s možností upravit formát za běhu. Retenční politika archivace nyní rozlišuje 30 let u zaměstnaneckých/mzdových dat (zákonná lhůta) a 5 let u ostatních dat. Přidáno třívrstvé zálohování – crash-safe zápis, běžná záloha a nová ruční nouzová záloha (LOCALAPPDATA + volitelná externí/síťová cesta), chránící proti ztrátě nebo poškození celé datové složky.  

**v1.9.1** – Oprava formátování zdrojového kódu.

**v1.9.2** – Začátek velkého refaktoringu celé aplikace: třída `ZOO` rozdělena na partial soubory podle domény (`ZOO.Konfigurace.cs`, `ZOO.Zamestnanci.cs`, `ZOO.Zvirata.cs`, `ZOO.Sklad.cs`, `ZOO.Pokladna.cs`, `ZOO.Logy.cs`, `ZOO.Archivace.cs`, `ZOO.Zalohovani.cs`, `ZOO.Statistiky.cs`) pro lepší čitelnost a snazší budoucí rozšiřování. Žádná změna funkčnosti pro uživatele.  

**v2.0.0** - Dokončení velkého refaktoringu celé aplikace: Rozšíření evidence zaměstnanců o rodné číslo a úprava údajů o dětech (odebrány přebytečné údaje jako škola či adresa, zjednodušeno zadávání invalidity přes výběr ano/ne). Přidána možnost uplatnění daňového bonusu na manžela/manželku. Dokončení ozsáhlého refaktoringu a reorganizace projektu – vytvořena čistá architektura s oddělením odpovědností (SoC). Všechny třídy roztříděny do odpovídajících vrstev a složek (Entity, Data/Repozitare, Logika, Menu, Vypisy, Zaloha). Vyčlenění všech konzolových výpisů z datových entit i logiky do samostatných statických tříd ve složce Vypisy, čímž došlo k úplnému očištění biznis logiky i datových modelů.

**v2.1.0** – Dokončení očisty logiky a datové vrstvy od konzole: přibyla vrstva DTO a `KonzoleVstupy`, správci i `Transakce` vracejí `VysledekOperace` s důvodem selhání a zálohování, archivace i načítání dat vracejí zprávy (`ZpravaOperaceDto`), které zobrazuje konzolová vrstva. Zvířata se vybírají a upravují podle ID, zaměstnanci podle osobního čísla. Přidáno unikátní číslování skladových položek (formát nastavitelný za běhu) a jednotlivých vstupenek (10 znaků s posouvajícím se písmenem); storno vstupenky podle čísla, každou vstupenku lze stornovat jen jednou. Číselné řady se ukládají společně s daty v jedné transakci.

**v2.2.0** - Přidána automatická záloha na pozadí s verzovanými snímky, chráněná společným datovým zámkem. Opraven rollback ukládání zaměstnanců, skladu a pokladny – selhání zápisu se dřív neprojevilo a data v paměti se nevrátila do původního stavu.

[Aktuální verze ke stažení zde](https://github.com/AdriansRepos/EvidenceZOOCviceniUpraveno2/releases)

</details>

---

<details>
<summary>🇺🇸 <strong>ENGLISH (English Version)</strong></summary>

# ZOO Management System (C# Console Application)

A robust, feature-rich console application built in **C# (.NET)** for comprehensive ZOO management. It handles **animals**, **employees**, **warehouse inventory**, **cash register/ticketing**, **statistics**, crash-safe file persistence, and robust input validation.

---

## Features

### Animals
- Add, list, update, and delete animal records.
- Search animals by name.
- Automatic age calculation (years and months) derived dynamically from birth dates (`DateOnly`).
- Tracking acquisition dates from other zoos and comprehensive medical records (illnesses, treatments).
- Configurable animal numbering system.

### Employees
- Add, update, and delete employee records.
- Detailed listing including address and contact info (city, street, postal code, phone, email).
- Search by surname.
- Automated TitleCase formatting for city names considering Czech prepositions (e.g., "Ústí nad Labem").
- Formatted email validation using source-generated regular expressions (`GeneratedRegex`).
- Family and health status tracking, ID document records, and dependent children management (including school, disability, and tax bonus applications).
- Configurable employee numbering and dedicated document directories for future payroll files.

### Warehouse (Sklad)
- Inventory management across three categories: feed, supplies, and veterinary medicine/materials.
- Restocking and dispensing with negative inventory prevention.
- Low-stock alerts (dropping to or below minimum threshold).
- Full history of all warehouse movements with timestamps and quantities.
- Unique item numbers with a user-configurable format (digits only, or letters and digits via a prefix such as `S-0001`).

### Cash Register (Pokladna)
- Ticketing system: child, adult, ZTP (disabled), senior (65+), family (full/single-parent), and group tickets.
- Manual entry for child/adult counts on family and group tickets.
- Every ticket carries a unique 10-character number (one letter and nine digits, e.g. `A000000001`; once a series is exhausted the letter moves one position to the right, e.g. `0A00000001`). A ticket is cancelled (storno) by its number and can be cancelled only once.
- Configurable pricing model with percentage-based family and group discounts adjustable at runtime.
- Daily revenue closing reports broken down by ticket categories, plus filtered movement queries for monthly/yearly closings.

### Statistics
- Total animal and employee counts.
- Total payroll sum.
- Average daily attendance for selected months.

---

## Data Security & Persistence

Data is isolated into dedicated root folders inside the user's chosen directory:
- `Data/` – Active working files segregated by module.
- `Zalohy/` – Corresponding file backups with matching folder structures.
- `Archiv/` – Yearly historical data archives.

The `config.ini` file stores the root directory path in `AppData`, while its backup (`config.ini.bak`) resides safely inside the user's data folder (`Zalohy/`), allowing seamless environment restoration after OS reinstalls or hardware changes.

- **Crash-Safe Persistence:** Writes are executed via temporary `.tmp` files followed by atomic replacement (`File.Replace`) to prevent data corruption during power outages or application crashes.
- **Number Series:** Counters for animals, employees, warehouse items and tickets are stored in separate `cislovani.json` files and saved together with the data in one transaction, so a failed write can leave at most a gap in the numbers, never a duplicate.
- **Automatic Background Backup:** After data changes the app silently creates a versioned snapshot of the whole data folder, first to local storage and then to the external medium if configured. It runs after a quiet period (at least 15 minutes since the previous backup) and on exit, keeping the latest 10 snapshots plus the newest one from each of the last 7 days. All data-changing operations run under one shared data lock (`DatovyZamek`), so a backup always captures a consistent state, and a slow or unavailable external path never blocks normal work. Failures go to the technical log and are shown in the main menu; the automation can be switched on or off there.
- **Defensive Backups & Recovery:** Automatic restoration from backups if primary files are missing or corrupted. Supports emergency local/network backups in `LOCALAPPDATA`.
- **Year-End Archiving & Retention:** Automatically freezes past year data into `Archive/`. Enforces a retention policy (e.g., 5 years for general records, up to 30 years for employee/payroll records complying with statutory laws).

---

## Project Structure

```text
ZOO/
├── Data/ (Repozitáře a bezpečné ukládání souborů)
│   ├── PomocneTridy/
│   │   ├── DatovyZamek.cs
│   │   └── SouborovyPomocnik.cs
│   └── Repozitare/
│       ├── KonfiguraceRepository.cs
│       ├── LogyRepository.cs
│       ├── PokladnaRepository.cs
│       ├── SkladRepository.cs
│       ├── ZamestnanciRepository.cs
│       └── ZvirataRepository.cs
├── DTO/ (Přenosové objekty mezi uživatelským rozhraním a logikou)
│   ├── PokladnaDTO/
│   │   ├── CenikDto.cs
│   │   ├── PokladniPohybPrehledDto.cs
│   │   └── ProdejVstupenkyDto.cs
│   ├── SkladDTO/
│   │   ├── NastaveniCislovaniSkladuDto.cs
│   │   ├── NovaSkladPolozkaDto.cs
│   │   ├── SkladovyPohybPrehledDto.cs
│   │   └── SkladPolozkaPrehledDto.cs
│   ├── ZamestnanciDTO/
│   │   ├── DitePrehledDto.cs
│   │   ├── DiteUpravaDto.cs
│   │   ├── DiteVytvoreniDto.cs
│   │   ├── NastaveniCislovaniZamestnancuDto.cs
│   │   ├── PartnerPrehledDto.cs
│   │   ├── PartnerUlozeniDto.cs
│   │   ├── ZamestnanecPrehledDto.cs
│   │   ├── ZamestnanecUpravaDto.cs
│   │   └── ZamestnanecVytvoreniDto.cs
│   ├── ZpravaOperaceDto.cs
│   └── ZvirataDTO/
│       ├── NoveZvireDto.cs
│       ├── UpravaZvireteDto.cs
│       └── ZvirePrehledDto.cs
├── Entity/ (Doménové entity)
│   ├── AuditZaznam.cs
│   ├── Cenik.cs
│   ├── CisloSkladovePolozkyKonfigurace.cs
│   ├── CisloVstupenkyKonfigurace.cs
│   ├── CisloZamestnanceKonfigurace.cs
│   ├── CisloZvireteKonfigurace.cs
│   ├── Dite.cs
│   ├── Partner.cs
│   ├── PokladniPohyb.cs
│   ├── SkladovaPolozka.cs
│   ├── SkladovyPohyb.cs
│   ├── TechnickyZaznam.cs
│   ├── Zamestnanec.cs
│   ├── ZdravotniZaznam.cs
│   ├── Zoo.cs
│   └── Zvire.cs
├── Enumy/
│   ├── KategoriePolozky.cs
│   ├── RodinnyStav.cs
│   ├── TypAkce.cs
│   ├── TypVstupenky.cs
│   ├── TypZpravy.cs
│   ├── UrovenLogu.cs
│   └── ZdravotniStav.cs
├── KonzoleVstupy/ (Jediné místo, kde se čte vstup od uživatele)
│   ├── NastaveniSlozkyKonzole.cs
│   ├── PokladnaKonzole.cs
│   ├── SkladKonzole.cs
│   ├── ZamestnanciKonzole.cs
│   └── ZvirataKonzole.cs
├── Logika/ (Správci a obchodní logika bez vstupu a výstupu)
│   ├── SpravcePokladny.cs
│   ├── SpravceSkladu.cs
│   ├── SpravceZamestnancu.cs
│   ├── SpravceZvirat.cs
│   ├── Statistiky.cs
│   ├── Transakce.cs
│   ├── VypocetCenyVstupenky.cs
│   └── VysledekOperace.cs
├── Menu/ (Interaktivní podmenu)
│   ├── HlavniMenu.cs
│   ├── MenuPokladna.cs
│   ├── MenuSklad.cs
│   ├── MenuStatistiky.cs
│   ├── MenuZamestnanci.cs
│   └── MenuZvirata.cs
├── Vypisy/ (Třídy pro zobrazení výsledků)
│   ├── Audity/
│   │   └── AuditVypisy.cs
│   ├── Pokladna/
│   │   └── PokladnaVypisy.cs
│   ├── Sklad/
│   │   └── SkladVypisy.cs
│   ├── Statistiky/
│   │   └── StatistikyVypisy.cs
│   ├── System/
│   │   └── TechnickyZaznamVypisy.cs
│   ├── Zamestnanci/
│   │   └── ZamestnanciVypisy.cs
│   ├── Zpravy/
│   │   └── ZpravyVypisy.cs
│   └── Zvirata/
│       └── ZvirataVypisy.cs
├── Zaloha/ (Zálohování a archivace)
│   ├── ArchivacniSluzba.cs
│   ├── AutomatickaZaloha.cs
│   ├── VysledekZalohy.cs
│   └── ZalohovaciSluzba.cs
├── Program.cs
├── DiagramTrid.cd
└── README.md
```

---

## External Shared Libraries
- **TextHelper** – User input validation and prompting (UpravaVstupu.ZeptejSeAUprav).

- **SelectHelper** – Interactive list item selection component.

- **InputHelper** – TitleCase text conversion, preposition-aware city formatting, and name parsing.

- **DateConverterForJson** – Custom JSON converter for DateOnly.

- **VekZviratHelper** – Dynamic animal age calculation and string formatting.

- **PohybHelper** – Unified IPohyb interface and movement types for warehouse and cash register.

- **FileNameHelper** – Secure string sanitation for file/folder names.

- **BarevneVypisyHelper** – Color-coded console severity logging and output rendering.

---

## Core Techniques & Patterns
- OOP Principles, Primary Constructors, and Enums.
- **Clean Architecture & SoC:** Strict separation of concerns across Entity, Data (repositories), Logic, DTO, console input (`KonzoleVstupy`), presentation (`Vypisy`) and Menu layers. The logic and data layers contain no console input or output, so they can be reused in WPF or a web application.
- DTOs between the UI and the logic; managers return `VysledekOperace` (success or the reason for failure), while invalid input values raise exceptions.
- A shared data lock (`DatovyZamek`) and a background backup (`AutomatickaZaloha`) that never prints to the console.
- Messages from the data layer and services (loading, backup, archiving) are returned as `ZpravaOperaceDto` and rendered by the console layer; log write failures are reported through the `ZapisSelhal` event.
- Crash-Safe & Transactional Updates: In-memory rollbacks on write failures (Transakce.ProvedSUlozenim), returning a result with the failure reason. Number series are saved first, then the data.
- Append-Only Audit Logging: Immutable tracking of critical domain changes exempt from standard archiving retention purging.
- Modern C# features: GeneratedRegex, LINQ, and System.Text.Json serialization.

---

## Planned Features

- Basic & Payroll Accounting module
- Statistical data exports
- Automated Unit Tests
- Graphical User Interface (WPF) and a web application on top of the same logic
- Ticket printing with barcode and QR code

---

## Release History

**v1.0.0 – v1.5.0:** Core domain foundation, external shared libraries, colored console formatting, animal age calculations, and Warehouse module with yearly archiving.

**v1.6.0 – v1.8.1:** Extended employee data, regex email validation, Ticketing Cash Register module, transactional rollbacks, and append-only audit logging.

**v1.9.0 – v2.0.0:** Comprehensive refactoring into partial domain files, segmented single-file entity persistence, statutory retention policies, and complete separation of UI rendering into dedicated presentation classes (Vypisy).

**v2.1.0:** Finished removing console I/O from the logic and data layers (DTO and console-input layers, `VysledekOperace`, message-returning services), unique numbering for warehouse items and individual tickets, and per-ticket cancellation. 

**v2.2.0** - Added versioned automatic background backups guarded by a shared data lock.

[Downolad latest release here](https://github.com/AdriansRepos/EvidenceZOOCviceniUpraveno2/releases)

</details>