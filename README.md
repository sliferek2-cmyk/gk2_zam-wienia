# GK2 Smart Porters

**v0.2.0 — wersja testowa Smart Stock.** Logikę zamówień v0.1.0 potwierdził gracz 11.12.2026; nowe ograniczenie drewna nie było jeszcze testowane w uruchomionej grze. Mod BepInEx 5 do Graveyard Keeper 2 (Steam/Windows, plik gry z wersji 1.013.6). Pełne testy regresji nie zostały jeszcze wykonane.

## Działanie

- Tragarze przy fabryce pobierają paczki tylko do przyjętych, niezakończonych zamówień miasta.
- Od zapotrzebowania odejmowane są już zaliczone dostawy, paczki w porcie i piwnicy oraz paczki w drodze u tragarzy fabrycznych.
- Mod zachowuje filtry stacji, oryginalną pojemność i szybkość zombie, receptury oraz nagrody.
- Smart Stock ogranicza pobieranie kłód (wood) w obu stacjach tartaku do aktualnej wolnej pojemności ich natywnych magazynów docelowych, pomniejszonej o ładunki już niesione do tych samych magazynów.
- Opał (fire) jest odrębnym towarem: ograniczenie działa warunkowo na istniejącej trasie tragarza do szopy opałowej; mod nie dodaje tras ani nie tworzy opału. W sprawdzonym zapisie żadna ze stacji nie miała filtra fire.
- Kamień, marmur, ruda i inne surowce pozostają bez zmian. Nie zwiększamy pojemności składów ani zombie.
- Nie cofa paczek zabranych przed anulowaniem zamówienia i nie blokuje ręcznych dostaw.
- Nie zapisuje dodatkowych danych do zapisu gry i nie wykonuje połączeń sieciowych.

## Instalacja (Windows)

1. Pobierz [kod jako ZIP](https://github.com/sliferek2-cmyk/gk2_zam-wienia/archive/refs/heads/v0.2-smart-stock.zip) i rozpakuj cały folder.
2. Zamknij grę i zrób kopię zapisu.
3. W Steam wybierz Graveyard Keeper 2 → Właściwości → Zainstalowane pliki → Przeglądaj. Skopiuj ścieżkę do folderu gry.
4. Sprawdź obecność BepInEx 5 i Harmony w BepInEx/core.
5. Uruchom Zbuduj-i-zainstaluj.cmd i podaj ścieżkę gry. Skrypt korzysta z lokalnego kompilatora .NET Framework i lokalnych bibliotek. Niczego nie pobiera.
6. Po sukcesie uruchom grę i sprawdź BepInEx/LogOutput.log. Szukaj komunikatu „Smart Porters 0.2.0: aktywny; zgodny SHA256; 3 poprawki Harmony. Smart Stock: gotowy”.
7. Zaznacz rodzaje paczek dozwolone w ustawieniach tragarzy. Nie uruchamiaj innych modów modyfikujących ten sam mechanizm.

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

## Smart Stock — konfiguracja i testy

```ini
[SmartStock]
Wlaczony = true
```

Oddzielny przełącznik od `[Ogolne] Wlaczony`, który dotyczy zamówień. Włączenie Smart Stock nie wymaga podawania liczby 500: korzysta z `Item.CanAddItemCountToInventory` oraz z tych samych `PorterStationDef.customTargets` lub `MultiInventory` co natywny rozładunek. Nie liczy dwukrotnie magazynów ze wspólnym ekwipunkiem. Jeśli trasy częściowo się pokrywają, dla bezpieczeństwa rezerwuje cały ładunek z pokrywającej się trasy. Nie wycofuje ładunków już pobranych przed instalacją lub zmianą pojemności.

Testy w grze na kopii zapisu: opróżnij kilka miejsc w składzie, sprawdź dostawę; przy pełnym składzie nie powinno być nowych pobrań; zużyj drewno i sprawdź ponowne dostawy; sprawdź dwa niezależne składy, dwóch tragarzy i zachowanie po rozbudowie. Włącz `Diagnostyka = true` i sprawdź linie `Smart Stock: stacja=... wolne=... w_drodze=... wyslij=...`. Wyłączenie `[SmartStock] Wlaczony = false` przywraca natywny transport drewna bez wyłączania zamówień. Kod przeanalizowany statycznie względem przesłanego DLL; kompilacja i testy w grze nadal wymagają komputera gracza.
