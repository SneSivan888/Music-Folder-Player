# MusicFolder 1.9.0 — ověření 21. 12. 2026

Sestavení Release pro Windows x64 proběhlo bez chyb a upozornění. Všech 170 kontrol prošlo v oddělených testovacích adresářích.

| Sada | Úspěšné | Neúspěšné |
| --- | ---: | ---: |
| Formáty, metadata, obaly, přehrávání, fronta, okna a hlavní panel | 84 | 0 |
| Ovládání, ekvalizér, čas, vizualizace a mini okno | 25 | 0 |
| Panel složek, hledání, dlaždice a změna rozměrů | 21 | 0 |
| Oblíbené a export M3U8 | 19 | 0 |
| Obnovení přehrávání | 17 | 0 |
| Otevírání souborů v samostatném vydaném EXE | 4 | 0 |

Ověřeno dekódování a posun v MP3, WAV, FLAC, M4A, AAC a OGG. Testy kontrolují i vypnutí časovače vizualizace při pauze a minimalizaci, přechod do mini okna, načtení obalu z MP3 a sdílení stejného obrázku při souběžných požadavcích. Rozložení jsem vizuálně zkontroloval ve světlé i tmavé variantě, včetně velikosti 860 × 570 s otevřeným ekvalizérem. Náhledy vznikly s ukázkovou knihovnou.

## Porovnání výpočtu vizualizace

Medián sedmi měření po zahřátí v sestavení Release s vypnutou stupňovitou kompilací .NET. V obou verzích zpracoval SpectrumTap stejnou minutu vstupu v paměti, stereo 44,1 kHz, 1 500 bloků po 40 ms. Starší kód pochází ze zdrojů přibalených k verzi 1.8.0. Test načítal spektrum 25krát za sekundu.

| Vlastnost | 1.8.0 | 1.9.0 |
| --- | ---: | ---: |
| Celkový čas analýzy a předání dat spektra | 39,93 ms | 16,22 ms |
| Nově alokovaná spravovaná paměť ve smyčce | 1 800 000 B | 0 B |
| Zpracování vstupu při vypnutém zobrazení | 38,84 ms | méně než 0,1 ms |

Měření zahrnuje jen průchod vzorků a přípravu dat pro vizualizaci. Nezahrnuje dekódování, vykreslování WPF ani výstup na zvukovou kartu. Z těchto hodnot nelze odvodit celkové využití CPU přehrávače.

# Music Folder Player 1.8.0 — ověření 12. 12. 2026

Release pro Windows x64 se sestavil bez chyb a upozornění. Prošlo všech 153 automatických kontrol včetně 4 ověření samostatného EXE.

| Sada | Úspěšné | Neúspěšné |
| --- | ---: | ---: |
| Formáty, fronta, metadata, okna a ovládání z hlavního panelu | 77 | 0 |
| Obnovení přehrávání | 17 | 0 |
| Složky a změna rozměrů okna | 20 | 0 |
| Oblíbené a export M3U8 | 19 | 0 |
| Klasické rozhraní, ekvalizér, vyvážení a čas | 16 | 0 |
| Otevření souborů přes argumenty vydaného EXE | 4 | 0 |

Test zpracování signálu měřil zesílení sinusového tónu 1 kHz o 6 dB, kompenzaci předzesílením, vypnutí ekvalizéru, vyvážení stereo kanálů a chování při vzorkování 8 kHz. Testy aktivace spouštěly přehrávač s odděleným nastavením, s relativní i absolutní cestou včetně diakritiky, po restartu s uloženou frontou i během přehrávání.

## Music Folder Player 1.6 — ověření 31. 10. 2026

Release sestavení: bez chyb a upozornění. Nová verze obsahuje srdíčka pro oblíbené skladby, seznam oblíbených napříč složkami a export M3U8 v UTF-8. Hudební soubory se nemění.

Aktuální automatické kontroly: **133 úspěšných, 0 neúspěšných**.

| Sada | Úspěšné | Neúspěšné |
| --- | ---: | ---: |
| Zvukové formáty, fronta, metadata, UI, taskbar, mini okno | 77 | 0 |
| Obnovení skladby, pozice, Shuffle a nedostupné soubory | 17 | 0 |
| Rozložení, šířka panelů, podsložky a posunutí | 20 | 0 |
| Oblíbené, ukládání, restart, M3U8, mini okno a poškozená data | 19 | 0 |

Ověřeno skutečné spuštění audio výstupu, přechod oblíbeného seznamu na další skladbu a pokračování zvuku po odebrání srdíčka. Oblíbené se ukládají ihned do samostatného souboru favorites.json vedle settings.json. Chybějící soubory zůstávají zapamatované a po návratu se opět objeví. Poškozený soubor oblíbených se nepřepíše.

Prohlédnut vykreslený snímek nového rozhraní; automaticky vykreslen také světlý režim. Srdíčko je dostupné v seznamu, spodním ovládání i mini okně. Export obsahuje absolutní cesty; při přesunu hudby na jiné místo je potřeba playlist vytvořit znovu. Import M3U8 není součástí této verze; vlastní oblíbený seznam se přehrává přímo tlačítkem Oblíbené.

Níže zůstává historie předchozích verzí.

---

# Music Folder Player 1.5 - ověření 31. 10. 2026

Release sestavení aplikace a testů: 0 chyb, 0 upozornění.

- `--layout`: **20 prošlo, 0 selhalo**. Ověřena skutečná vodorovná poloha dlaždic ve vykresleném WPF okně, tři sloupce v širokém panelu, jeden v úzkém, zanoření a sbalení složek, zachování všech položek, hledání, výběr složky, pixelové posouvání a virtualizace. Zavření a vytvoření nového okna ověřilo šířku panelu, rozbalené i sbalené složky a posunutí seznamu. Ověřeno zúžení a rozšíření celého okna i zavření při minimalizaci.
- `--resume`: **17 prošlo, 0 selhalo**. Obnovení přehrávání z verze 1.4 nadále funguje.
- Základní integrační sada: **77 prošlo, 0 selhalo**. Původní kontroly výběru a velikosti složek byly přizpůsobeny nové virtualizované galerii řádků. Audio formáty, přepínání, sledování změn, obaly, vzhled, kompaktní okno a tlačítka hlavního panelu prošly.

Celkem **114 úspěšných kontrol**. Vzhled širokého i obnoveného panelu byl zkontrolován na vykreslených snímcích. Testy používají syntetické soubory a oddělené nastavení. Nešlo o fyzické tažení myší; změna šířky byla provedena přes stejný WPF sloupec a ověřena vykreslením. Testy neměnily nastavení ochran Windows. EXE není digitálně podepsané.

## Historický výsledek verze 1.4 (31. 10. 2026)

Release sestavení aplikace a testů: 0 chyb, 0 upozornění.

- Nová sada `--resume`: **17 prošlo, 0 selhalo**. Ověřen JSON uložené fronty a pozice, přesné pořadí a historie Shuffle, opakované zavření a spuštění modelu se skutečným zvukovým výstupem, pokračování od uloženého času, navazující skladba, průběžný checkpoint, zachování samostatně procházené složky, smazané soubory, nedostupná celá fronta, staré nastavení bez session, neplatný a příliš velký čas.
- Celá původní integrační sada: **77 prošlo, 0 selhalo**. Zahrnuje všech šest audio formátů, přechod na další skladbu při EOF, poškozené soubory, metadata, hlídání složek, render WPF, velké složky, světle/tmavé prostředí, kompaktní okno a ovládání z náhledu hlavního panelu při minimalizaci.
- Při prvním ověření nové funkce se reprodukovala starší nativní chyba `waveOutClose`. Výstup byl změněn na NAudio WASAPI Shared. Po změně a závěrečné kompilaci prošly obě sady a také dříve selhávající kontrola širokého obalu mini okna.

Celkem **94 úspěšných kontrol**. Testy používají oddělené nastavení a syntetické audio. Nebyl proveden restart celého operačního systému ani fyzické kliknutí do náhledu Windows; obnovení se ověřovalo zavřením a vytvořením nové instance modelu s načtením nastavení z disku. Testy neměnily ochrany Windows. Balíček EXE není digitálně podepsaný. Bez sample-accurate gapless a crossfade.

## Historický výsledek verze 1.3 (21. 10. 2026)

Release kompilace aplikace i testovacího projektu: bez chyb a bez upozornění.

Poslední dokončený běh rozšířené sady: 76 kontrol prošlo, 1 kontrola selhala.

Nové kontroly levého panelu prošly: načtení obalu do složky, náhradní grafika pro nedostupný adresář, velká výška záhlaví složky a výběr adresáře. Vykreslený snímek potvrdil velké složky, obrázek alba, název, počet skladeb, zvýraznění a podsložky. Po vizuální kontrole se prostor obalu upravil na čtverec.

Prošly také kontroly audio formátů, fronty, metadat, sledování změn, světlého režimu, galerie alb, systémových multimédií, mini okna a příkazů tlačítek hlavního panelu při minimalizaci.

Selhala kontrola automatického přizpůsobení širokého obalu mini okna; kontrola vysokého obalu prošla. Běh zároveň zaznamenal nativní SEHException z waveOutClose při opakovaném přepínání zvukového výstupu. Uvolňování audio stavu bylo upraveno, aby chyba nativního zavření nezanechala původní výstup připojený a neblokovala všechny následující pokusy. Tato zbývající kontrola tedy není označena za ověřenou.

Testy nevynucovaly změny zabezpečení Windows. Fyzické kliknutí do náhledu hlavního panelu a výkon na velké skutečné knihovně nebyly měřeny. Bez sample-accurate gapless a crossfade.
