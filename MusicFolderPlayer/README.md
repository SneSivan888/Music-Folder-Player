# MusicFolder 1.9.0 pro Windows

## Co je nového

- Hlavní přehrávač má nyní dole obal, název, interpreta, časovou osu, ovládání přehrávání a hlasitosti. Vpravo nahoře najdeš **Otevřít soubory**, **Mini** a nabídku **⋯**. V ní změníš světlý a tmavý vzhled i mátové a fialové zvýraznění.
- Vlevo přepínáš **Knihovnu** a **Oblíbené**. Tlačítko vedle **+** přepne seznam složek na velké dlaždice. Při hledání se zobrazí i odpovídající podsložky. Po vymazání dotazu zůstanou rozbalené původní složky.
- Ikonou posuvníků vpravo dole otevřeš nebo skryješ desetipásmový **ekvalizér** a vyvážení kanálů. Skrytí panelu nemění zvuk. Tlačítko **Vypnuto** ekvalizér zapne. Výběr předvolby ho zapne také. **Vynulovat** srovná pásma a předzesílení. Dvojklik vrátí jednotlivý posuvník na nulu.
- Kliknutí na čas vlevo od posuvníku přepíná uplynulý a zbývající čas. Kliknutí na vizualizaci vedle čtvercového tlačítka Stop střídá spektrum, křivku a vypnutí. Během pauzy a minimalizace se vizualizace zastaví.
- V mini okně přepneš ikonou obrázku dostupný obal. Špendlík připne okno nahoru, šipka nebo **Esc** vrátí knihovnu. Křížek ukončí přehrávač.
- Oblíbené skladby uložíš do M3U8 přes **Oblíbené → Uložit playlist**. Výchozí aplikaci pro hudbu nastavíš přes **⋯ → Výchozí přehrávač ve Windows…**.
- Při přechodu z verze 1.8.0 stačí zavřít starší přehrávač a spustit nové EXE. Obě verze používají stejné uložené nastavení a oblíbené skladby.

## Spuštění

Po rozbalení ZIPu spusť **MusicFolderPlayer.exe**. V projektu ho najdeš ve složce `artifacts/win-x64-1.9.0`. Přenosná verze obsahuje .NET, nevyžaduje jeho samostatnou instalaci. EXE můžeš přesunout do vlastní složky. Doprovodné licence ponech u aplikace.

1. Klikni na **+** vlevo a vyber jeden nebo více adresářů s hudbou. Stejně funguje přetažení složek z Průzkumníka.
2. Rozbaluj adresáře šipkami. Jedním kliknutím otevřeš složku, dvojklikem spustíš její skladby.
3. **Přehrát** přehraje její přímé soubory. **I s podsložkami** sestaví dočasnou frontu ze všech potomků. Počty u složek znamenají počet přímých hudebních souborů.
4. Dvojklik na skladbu ji spustí a pokračuje aktuálně seřazeným seznamem. Ikona šipek otevírá řazení podle názvu, interpreta, čísla nebo délky. Opakovaný výběr přepíná směr.
5. Procházení a obnovení seznamu hudbu nepřeruší. Již spuštěná fronta zůstává stabilní i při změnách souborů; pro novou frontu znovu spusť složku.

## Ovládání

- Mezerník: přehrát / pozastavit (mimo vyhledávací pole a posuvníky).
- Enter v seznamu: spustit vybranou skladbu.
- Předchozí: po třech sekundách vrací začátek skladby, jinak předchozí položku.
- Časový posuvník: kliknutí, tažení nebo šipky na klávesnici.
- Náhodně: nevybírá znovu již přehrané skladby v jednom průchodu; předchozí skladba respektuje historii.
- Opakování: vypnuto / celá fronta / jedna skladba. Ruční Další přeskakuje i v režimu opakování jedné skladby.
- Multimediální klávesy používají Windows System Media Transport Controls. Pokud Windows integraci odmítne, aplikace zpracuje WM_APPCOMMAND jako náhradu, když ji systém do okna doručí.
- **Změnit barvu zvýraznění** přepíná mezi mátovou a fialovou. Výchozí prostředí je tmavé.
- Vyhledávání projde také dosud nerozbalené složky, asynchronně a bez sledování adresářových junctionů / symbolických odkazů. Ruční rozbalení používá lazy loading.

## Formáty a obaly

MP3 a WAV dekóduje NAudio, OGG Vorbis dekóduje NVorbis. FLAC, AAC a M4A dekóduje Windows Media Foundation. Standardní Windows 11 tyto kodeky poskytují; edice Windows N vyžaduje Media Feature Pack. Soubory chráněné DRM a OGG s jiným kodekem než Vorbis nejsou podporované.

Metadata zahrnují název, interpreta, album, rok, číslo a délku. Přednost má vložený obal první skladby; následují `folder.jpg`, `cover.jpg`, `album.jpg`, `folder.png`, `cover.png`. Složky bez obalu mají automaticky přiřazenou ilustraci, která se do hudby neukládá. Poškozená metadata nezabrání zobrazení souboru. Poškozené audio se přeskočí; počet pokusů je omezený, aby nefunkční složka nezpůsobila nekonečnou smyčku.

## Ukládání a výkon

Nastavení je v `%LOCALAPPDATA%\MusicFolderPlayer\settings.json`, diagnostika v `errors.log`. Ukládají se kořenové adresáře, otevřená složka, hlasitost, Shuffle, Repeat, geometrie okna, barva vzhledu a rozehraná fronta s přesnou pozicí. Při spuštění se hudba obnoví pozastavená. Přehrávač ukládá pozici při změně skladby, při pozastavení, při posunu, při zavření a každých pět sekund během přehrávání.

Adresáře a metadata se čtou na pozadí, seznam skladeb je virtualizovaný. Cache metadat je omezená na 10 000 záznamů a zneplatňuje se podle času i velikosti souboru. Cache obalů má nejvýše 100 obrázků se zmenšením na 384 px. Změny souborů sleduje FileSystemWatcher s odloženým obnovením. K dispozici je také ruční Obnovit. U velkých síťových adresářů může Windows události ztratit; pak použij ruční obnovení.

Složky mimo obrazovku se při otevírání nadřazeného adresáře neprocházejí kvůli počtu skladeb. Seznam složek a galerie sdílejí načtené obaly. Při zaplnění mezipaměti uvolní přehrávač místo postupně. Zvukové vlákno nepočítá spektrum. Při vypnuté vizualizaci se vzorky pro zobrazení ani nesbírají.

WPF standardně využívá hardwarovou akceleraci podle ovladače a renderovací úrovně systému. Aplikace nevynucuje softwarové vykreslování. Otevírání dalšího dekodéru probíhá mimo UI; mezi soubory může zůstat krátká prodleva. Sample-accurate gapless a crossfade nejsou implementované.

V multimediálním panelu Windows se zobrazují textová metadata a stav; obal a systémová časová osa v této verzi nejsou publikované. Posun v aplikaci funguje. Žádný instalátor ani automatické aktualizace nejsou součástí. EXE není digitálně podepsané.

## Sestavení ze zdrojů

Nainstaluj stabilní .NET 10 SDK pro Windows. V adresáři projektu spusť:

```powershell
dotnet build MusicFolderPlayer.csproj -c Release
.\Publish.ps1
```

Nebo přímo:

```powershell
dotnet publish MusicFolderPlayer.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -p:DebugType=None -o artifacts/win-x64-1.9.0
```

WPF se nesmí trimovat. Jediné EXE obsahuje spravované i nativní závislosti; nativní části se při prvním spuštění rozbalí do dočasného adresáře .NET. `Publish.ps1 -Runtime win-arm64` vytvoří ARM64 variantu; přiložený a testovaný build je x64.

Testy jsou v sousedním projektu `MusicFolderPlayer.Tests`. Testovací hudba vzniká ze syntetického tónu. Její generátor potřebuje Python, Pillow a imageio-ffmpeg:

```powershell
Set-Location ..
python MusicFolderPlayer.Tests/make-fixtures.py MusicFolderPlayer.Tests/fixtures
dotnet run --project MusicFolderPlayer.Tests -c Release -- MusicFolderPlayer.Tests/fixtures
dotnet run --project MusicFolderPlayer.Tests -c Release -- --resume
dotnet run --project MusicFolderPlayer.Tests -c Release -- --favorites
dotnet run --project MusicFolderPlayer.Tests -c Release -- --layout
dotnet run --project MusicFolderPlayer.Tests -c Release -- --classic
```

Pro oddělené testovací nebo přenosné nastavení lze nastavit proměnnou `MUSIC_FOLDER_PLAYER_DATA` na vlastní adresář. Testy ji nastavují pouze pro svůj proces. Testování zvukového výstupu vyžaduje dostupné zvukové zařízení a interaktivní Windows relaci.

## Historie předchozích verzí

### Klasický vzhled ve stylu roku 1997

Při prvním spuštění verze 1.8 se zobrazí tmavé panely a zelený displej. Světlou variantu a jinou barvu displeje vybereš v nabídce **☰** vlevo nahoře. Přetažením horní lišty posuneš okno.

- **Čas** přepneš kliknutím na číslice mezi uplynulým a zbývajícím časem. Kliknutím na spektrum pod časem přepneš křivku nebo vizualizaci vypneš.
- **Ovládání** zleva obsahuje předchozí skladbu, přehrávání, pauzu, zastavení, další skladbu a otevření souborů. Pauza podrží pozici. Stop vrátí skladbu na začátek. **Ctrl+O** otevře soubory i v mini okně.
- **Ekvalizér** se aktivuje tlačítkem **OFF** nebo výběrem předvolby. K dispozici je deset pásem a předzesílení od −12 do +12 dB. Dvojklik vrátí jednotlivý posuvník na nulu. **RESET** vyrovná všechna pásma a předzesílení. Tlačítko **ON** zpracování vypne a zapamatuje si nastavené hodnoty.
- **L / R** upravuje vyvážení stereo kanálů. Dvojklik vrátí posuvník na střed.
- **MINI** otevře samostatný přehrávač. **ART** zobrazí nebo schová dostupný obal. **PIN** drží okno nahoře. **PL** nebo **Esc** vrátí knihovnu a playlist. Křížek ukončí přehrávač.
- **Playlist** zobrazí aktuální skladbu bíle. Celý název, album a rok najdeš v bublině nad názvem skladby. Srdíčkem označíš oblíbené skladby pro export do M3U8.


### Oprava ve verzi 1.7.1

Zavři starší přehrávač a jednou spusť novou verzi z jejího trvalého umístění. Pokud už máš přehrávač registrovaný, při spuštění aktualizuje cestu pro otevření skladeb. Při dvojkliku dostane přednost vybraný soubor. Hudební dokumenty mají v Průzkumníku modrou notu na listu papíru. Pokud Windows stále používá starší přiřazení, otevři **☰ → Výchozí přehrávač ve Windows…** a znovu vyber Music Folder Player pro příslušnou příponu.

### Novinky ve verzi 1.7

Otevři jednu nebo více skladeb tlačítkem **Otevřít soubory…**, zkratkou **Ctrl+O** nebo přetažením do hlavního okna. Přehrávač přehraje vybrané soubory v jedné frontě. Dvojklik v Průzkumníku předá skladbu také již spuštěnému přehrávači.

Pro výběr výchozí aplikace nejprve rozbal přehrávač na místo, kde jej budeš používat. Spusť MusicFolderPlayer.exe a vyber **☰ → Výchozí přehrávač ve Windows…**. V nastavení Windows zvol Music Folder Player pro přípony MP3, WAV, FLAC, AAC, M4A nebo OGG. Po přesunutí programu stejnou volbou aktualizuj jeho umístění.

Světlý a tmavý vzhled, přepnutí akcentu a kompaktní režim najdeš v horní liště.

### Novinky ve verzi 1.6

- Kliknutím na prázdné srdíčko vedle skladby ji označíš jako oblíbenou. Další kliknutí ji odebere. Srdíčko funguje také u právě přehrávané skladby v hlavním i mini okně.
- **♥ Oblíbené** v levém panelu zobrazí označenou hudbu ze všech složek. **Přehrát** spustí celý seznam, dvojklik vybranou skladbu a zbytek seznamu; fungují Shuffle i Repeat.
- **Uložit oblíbené jako playlist…** vytvoří UTF-8 soubor `.m3u8`. Playlist obsahuje odkazy na původní soubory, hudba se nekopíruje. Otevřeš jej v přehrávači podporujícím M3U8; Music Folder Player nyní přehrává oblíbené přes tlačítko Oblíbené a import M3U8 nenabízí.
- Oblíbené se ukládají ihned a odděleně od nastavení okna. Nedostupné skladby se v seznamu a exportu přeskočí, ale jejich srdíčka zůstanou uložená. Po návratu souboru na stejné místo se znovu zobrazí. Přesunuté nebo přejmenované soubory je potřeba označit znovu.
- Hodnocení se ukládá pouze v aplikaci; ID3 ani jiné hudební soubory se nemění.

### Novinky ve verzi 1.5

- Levý panel skládá velké složky vedle sebe do tolika sloupců, kolik se jich vejde. Rozšiř ho přetažením dělicí příčky mezi složkami a skladbami. Při zúžení se dlaždice vrátí pod sebe.
- Šipka v rohu složky rozbaluje nebo sbaluje podsložky. Ty se řadí do vlastních řádků pod rodičovskou složkou. Jedno kliknutí otevře obsah, dvojklik spustí hudbu. Funguje hledání, obaly i zvýraznění právě přehrávané složky.
- Po zavření a dalším spuštění se obnoví šířka panelů, rozbalené složky, posunutí seznamu, velikost a poloha okna. Při zmenšení okna zůstává místo také pro skladby; po opětovném rozšíření se vrátí požadovaná šířka panelu.
- Seznam virtualizuje celé řádky složek a obaly načítá pouze pro zobrazené dlaždice.

### Novinky ve verzi 1.4

- Zvukový výstup používá WASAPI ve sdíleném režimu přes NAudio. Nahrazuje starší WaveOut, jehož zavírání při přepínání skladeb vykazovalo nativní chybu. Hlasitost se mění pouze pro tento přehrávač.
- Přehrávač si pamatuje aktuální skladbu, přesné místo a celý rozehraný seznam včetně pořadí Shuffle a historie předchozích skladeb.
- Po opětovném spuštění se skladba obnoví pozastavená. Stiskni Play a pokračuj od uloženého místa. Hudba se sama nespustí.
- Pozice se ukládá při zavření, pozastavení, posunu a změně skladby; během přehrávání také každých pět sekund. Při násilném ukončení může chybět posledních několik sekund.
- Otevřená složka a přehrávaná fronta se obnovují nezávisle. Platí i pro seznam z podsložek a kompaktní režim.
- Smazané nebo nedostupné soubory se při obnovení přeskočí. Pokud chybí rozehraná skladba, vybere se další dostupná od začátku. Je-li nedostupná celá fronta, uložený stav se zachová pro příští spuštění.

### Novinky ve verzi 1.3

- Levý panel zobrazuje velké složky s náhledem obalu alba, názvem a počtem skladeb. Čtvercový obal se zobrazuje celý uvnitř grafiky složky.
- Kliknutí vybere složku a otevře hudbu. Dvojklik spustí její skladby. Šipka vedle velké složky rozbaluje nebo sbaluje podsložky.
- Přehrávaná složka má barevný rámeček, vybraná složka zvýrazněné pozadí. Funguje světlý i tmavý režim a hledání složek.
- Obal se vezme z folder.jpg / cover.jpg / album.jpg / folder.png / cover.png nebo z metadat první hudební skladby. Složky bez obalu mají výchozí notu. Obnovit znovu načte i náhledy.
- Strom používá virtualizaci a sdílí omezenou cache obalů s galerií; načítání obrázků probíhá mimo UI.

### Novinky ve verzi 1.2

- **Ovládání z hlavního panelu Windows:** najeď myší na ikonu přehrávače. Pod náhledem okna najdeš Předchozí, Přehrát/Pauza a Další. Tlačítka fungují i při minimalizaci a neobnovují okno. Jsou připojená jak k plnému, tak ke kompaktnímu oknu. Ikona Play/Pause a popisek sledují stav skutečného přehrávání.
- V tlačítku na hlavním panelu se zobrazuje průběh skladby; náhled má popisek s názvem a interpretem. Dostupnost a podobu náhledu určuje Průzkumník Windows a nastavení systému.
- **Mini okno podle obalu:** plocha pro obal zachovává jeho skutečný poměr stran, výška okna se přepočítá podle šířky, obrázku a ovládacích prvků. Čtvercový obal má čtvercovou plochu, jiné obaly se neořezávají ani nedeformují. Při změně skladby se velikost přizpůsobí novému obalu; při chybějícím obalu se okno zmenší.
- Velmi vysoké obaly se zmenší, aby přehrávač nepřesáhl pracovní plochu aktuálního monitoru. Ovládací prvky jsou nad obrázkem. Tlačítka v horní liště mini okna jsou kratší, aby se vešla i do úzkého zobrazení.

### Novinky ve verzi 1.1

- **Alba** zobrazí složky jako dlaždice s obaly; **Kořeny** vrátí hlavní adresáře. **Otevřít** prochází složku, **▶** spustí její hudbu včetně podsložek. **Skladby** přepne na původní tabulku. Složka obsahující pouze skladby ji otevře automaticky.
- Obaly v galerii se načítají na pozadí, nejvýše tři současně, jen pro viditelné dlaždice. Přednost má obrázek ve složce; jinak se použije vložený obal první skladby. Soubory se nepřesouvají ani neimportují.
- Volby vzhledu, zobrazení alb a vizualizace se ukládají společně s ostatním nastavením. Mini režim si pamatuje také polohu.
