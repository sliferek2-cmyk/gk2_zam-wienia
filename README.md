# GK2 Smart Porters

**Prototyp v0.1.0 — nieprzetestowany w grze.** Mod BepInEx 5 dla Graveyard Keeper 2 (Steam/Windows), przygotowany dla konkretnego pliku gry z wersji 1.013.6.

## Działanie

- Tragarze przy fabryce pobierają towary tylko do przyjętych, niezakończonych zamówień miasta.
- Od zapotrzebowania odejmowane są już zaliczone dostawy, paczki w porcie i piwnicy oraz paczki w drodze u pozostałych tragarzy fabrycznych.
- Mod nie zwiększa pojemności, szybkości ani nagród; nie zmienia receptur ani transportu surowców z innych stacji.
- Zachowuje filtry stacji: zaznacz rodzaje paczek, które wolno transportować.
- Nie cofa paczek zabranych przed anulowaniem zamówienia. Nie blokuje ręcznych dostaw.
- Nie zapisuje dodatkowych danych w zapisie gry i nie wykonuje połączeń sieciowych.

## Instalacja i testy

1. Zamknij grę i zrób kopię zapisu.
2. Upewnij się, że gra ma BepInEx 5 i Harmony. Na Steam od wersji 1.011 loader jest dołączony do gry.
3. Zbuduj projekt lokalnie lub pobierz DLL z zakończonego pomyślnie workflow w zakładce Actions (jeśli dostępny).
4. Skopiuj wyłącznie `GK2.SmartPorters.dll` do `BepInEx/plugins/GK2.SmartPorters/`.
5. Uruchom grę i sprawdź `BepInEx/LogOutput.log`. Szukaj komunikatu „Smart Porters 0.1.0: aktywny; zgodny SHA256; 3 poprawki Harmony”.
6. Testuj na kopii zapisu. Nie używaj jednocześnie innych modów modyfikujących pobieranie przez tragarzy.

Po uruchomieniu konfiguracja pojawi się w `BepInEx/config/pl.smartporters.gk2.cfg`. Ustaw `Wlaczony = false` i uruchom ponownie grę, aby wyłączyć mod. `Diagnostyka = true` włącza szczegółowy log decyzji. Aby odinstalować, zamknij grę i usuń folder samego moda.

## Przypadki testowe

| Sytuacja | Oczekiwany rezultat |
|---|---|
| Brak aktywnego zamówienia | Zero nowych paczek |
| Zamówienie 12, 4 w porcie, 2 w drodze | Najwyżej 6 nowych paczek |
| Dwóch tragarzy | Wspólny limit, bez podwójnego pobrania |
| Zamówienie zakończone | Nowe pobrania ustają |
| Transport surowców z kopalni/tartaku | Bez zmian |
| Zwykłe i duże paczki | Obie ścieżki podlegają ograniczeniu |

## Kompatybilność

Kod weryfikuje SHA-256 `Assembly-CSharp.dll` i nie instaluje poprawek, jeśli wersja jest inna. Kompilacja nie jest równoznaczna z potwierdzeniem działania w grze. Własne menu w grze i opcja oczekiwania na skompletowanie zamówienia pilnego nie są jeszcze gotowe.

Repozytorium zawiera wyłącznie własny kod moda i pliki budowania; nie zawiera zapisów, bibliotek gry ani prywatnych danych.
