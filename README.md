# MusicFolder 1.9.0

Český hudební přehrávač pro Windows x64. Přidej složku nebo přetáhni soubory do okna a můžeš přehrávat rovnou z disku. MusicFolder si pamatuje frontu, rozehranou skladbu i pozici v ní.

**[Stáhnout MusicFolder 1.9.0 pro Windows x64 (ZIP)](https://github.com/SneSivan888/Music-Folder-Player/releases/download/v1.9.0/MusicFolderPlayer_1.9.0_Windows.zip)** · [Poznámky k vydání](https://github.com/SneSivan888/Music-Folder-Player/releases/tag/v1.9.0)

Rozbal archiv a spusť `MusicFolderPlayer.exe`. Při aktualizaci nejdřív zavři předchozí verzi.

![MusicFolder s otevřeným seznamem oblíbených skladeb](docs/MusicFolderPlayer_1.9.0.png)

## Funkce

- Přehrávání MP3, WAV, FLAC, AAC, M4A a OGG Vorbis
- Hledání v podsložkách, procházení alb a export oblíbených skladeb do M3U8
- Desetipásmový ekvalizér, vyvážení kanálů, spektrum a křivka zvuku
- [Světlý vzhled s ekvalizérem](docs/MusicFolderPlayer_1.9.0_light.png) a [mini přehrávač](docs/MusicFolderPlayer_1.9.0_mini.png)

## Sestavení

Ve Windows s .NET 10 SDK spusť z kořenové složky projektu v PowerShellu následující příkazy.

```powershell
dotnet build MusicFolderPlayer/MusicFolderPlayer.sln -c Release
.\MusicFolderPlayer\Publish.ps1
```

Přenosné EXE najdeš v `MusicFolderPlayer/artifacts/win-x64-1.9.0/`. Na cílovém počítači není nutné samostatně instalovat .NET.

[Návod a testy](MusicFolderPlayer/README.md) · [Výsledky 170 kontrol](MusicFolderPlayer/TEST-REPORT.md) · [Použité knihovny a licence](MusicFolderPlayer/THIRD-PARTY-NOTICES.md)
