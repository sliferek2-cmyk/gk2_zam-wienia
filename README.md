# GK2 Smart Porters

**v0.1.0 — wersja testowa, której działanie potwierdził gracz 11.12.2026.** Mod BepInEx 5 do Graveyard Keeper 2 (Steam/Windows, plik gry z wersji 1.013.6). Pełne testy regresji nie zostały jeszcze wykonane.

## Działanie

- Tragarze przy fabryce pobierają paczki tylko do przyjętych, niezakończonych zamówień miasta.
- Od zapotrzebowania odejmowane są już zaliczone dostawy, paczki w porcie i piwnicy oraz paczki w drodze u tragarzy fabrycznych.
- Mod zachowuje filtry stacji, oryginalną pojemność i szybkość zombie, receptury oraz nagrody.
- Nie zmienia transportu surowców z innych stacji (kopalnia, tartak itp.).
- Nie cofa paczek zabranych przed anulowaniem zamówienia i nie blokuje ręcznych dostaw.
- Nie zapisuje dodatkowych danych do zapisu gry i nie wykonuje połączeń sieciowych.

## Instalacja i aktualizacja (Windows)

1. Zamknij grę i zrób kopię zapisu.
2. W Steam wybierz Graveyard Keeper 2 → Właściwości → Zainstalowane pliki → Przeglądaj. Obok `GraveyardKeeper2.exe` utwórz folder `mody`.
3. Pobierz [kod jako ZIP](https://github.com/sliferek2-cmyk/gk2_zam-wienia/archive/refs/heads/main.zip) i wypakuj cały folder do `mody`.
4. Sprawdź obecność BepInEx 5 i Harmony w `BepInEx/core`.
5. Uruchom `Zbuduj-i-zainstaluj.cmd`. Instalator sam znajdzie katalog gry, przechodząc w górę od własnego położenia. Nie trzeba wpisywać ścieżki ani wybierać folderu. Skrypt korzysta z lokalnego kompilatora .NET Framework i lokalnych bibliotek. Niczego nie pobiera.
6. Po sukcesie uruchom grę i sprawdź `BepInEx/LogOutput.log`. Szukaj komunikatu „Smart Porters 0.1.0: aktywny; zgodny SHA256; 3 poprawki Harmony”.
7. Zaznacz rodzaje paczek dozwolone w ustawieniach tragarzy. Nie instaluj połączonego prototypu Smart Porters v0.2 razem z samodzielnym Smart Stock.

```text
Graveyard Keeper 2/
├── GraveyardKeeper2.exe
├── BepInEx/
└── mody/
    ├── gk2_zam-wienia-main/
    │   └── Zbuduj-i-zainstaluj.cmd
    └── gk2_smartstock-main/
        └── Zbuduj-i-zainstaluj.cmd
```

Przy aktualizacji rozpakuj nowy ZIP do `mody` (nazwa podfolderu jest dowolna) i uruchom instalator. Każdy mod ma własny instalator i własny DLL. Nie trzeba przeszukiwać bibliotek Steam ani korzystać z PowerShella. Jeśli wypakujesz ZIP poza grą, nadal możesz podać ścieżkę ręcznie, użyć parametru `/wybierz` lub przeciągnąć folder gry na plik CMD.

Zmieniono wyłącznie instalator i instrukcję. Nowy mechanizm rozpoznawania katalogu wymaga potwierdzenia na Windows.

Konfiguracja: BepInEx/config/pl.smartporters.gk2.cfg. Ustaw Wlaczony = false, by wyłączyć mod, lub Diagnostyka = true, by włączyć szczegółowe logi. Po zmianie uruchom grę ponownie. Aby odinstalować, zamknij grę i usuń folder BepInEx/plugins/GK2.SmartPorters.

## Testy

| Sytuacja | Oczekiwany rezultat |
|---|---|
| Brak aktywnego zamówienia | Zero nowych paczek |
| Zamówienie 12, 4 w porcie, 2 w drodze | Najwyżej 6 nowych paczek |
| Dwóch tragarzy | Wspólny limit |
| Zamówienie zakończone | Nowe pobrania ustają |
| Transport surowców z kopalni/tartaku | Bez zmian |
| Zwykłe i duże paczki | Obie ścieżki podlegają ograniczeniu |

## Kompatybilność

Mod weryfikuje dokładny SHA-256 Assembly-CSharp.dll. Inny plik wymaga ponownej weryfikacji. Repozytorium zawiera kod i skrypt lokalnej kompilacji, nie gotowy DLL, zapis gry ani biblioteki gry. Własne menu w grze, priorytety pilnych zamówień i automatyczna kompilacja nie są jeszcze gotowe.
