# Zadanie 3.2 — Notatnik i cztery rundy próśb

Aplikacja desktopowa **Notatnik** w Avalonia 12 (.NET 9), zapisująca notatki do pliku `notatnik/notatki.md` w formacie z rundy 4 (UTF-8 bez BOM, polskie znaki bez zniekształceń, najnowsza notatka na górze, brak utraty wpisów po piątym i kolejnych zapisach) wraz z ręcznie dopisaną obsługą błędu zapisu (`try`/`catch` i kontrolka `StatusText`).

## Uruchomienie

```bash
dotnet run --project notatnik/notatnik.csproj
```

Notatki zapisywane są w pliku `notatnik/notatki.md` w formacie:

```markdown
## 2026-12-03 10:02 — Zakupy na piątek
mleko
chleb żytni
jabłka

## 2026-12-03 10:00 — Pomysł na projekt — notatnik
Aplikacja w Avalonii z zapisem do pliku.
```

## Podsumowanie rund i pliki w `rundy/`

Wszystkie rundy były testowane tymi samymi dwiema notatkami (zawierającymi polskie znaki `ą ć ę ł ń ó ś ź ż`, wieloliniową treść oraz pauzę `—` w tytule), a rzeczywisty wynik zapisany na dysku znajduje się w katalogu `rundy/`:

| Runda | Plik z wynikiem | Technika promptowania | Co powstało na dysku |
| --- | --- | --- | --- |
| Runda 1 | `rundy/runda-1.md` | Zero-shot (sama prośba, bez formatu) | JSON w `%LOCALAPPDATA%\Notatnik\notes.json` |
| Powtórka rundy 1 | `rundy/runda-1-powtorka.md` | Identyczna prośba jak w rundzie 1, bez zmian | JSON w `%APPDATA%\notatnik\notes.json` |
| Runda 2 | `rundy/runda-2.md` | Prośba z jawnym opisem formatu | Markdown `notatnik/notatki.md` (UTF-8 bez BOM) |
| Runda 3 | `rundy/runda-3.md` | One-shot (opis formatu + 1 przykładowy plik) | Markdown `notatnik/notatki.md` (dopisywanie przez odczyt + wstawienie na początek) |
| Runda 4 | `rundy/runda-4.md` | Few-shot (3 zróżnicowane przykłady + warunek dla 5 zapisów) | Markdown `notatnik/notatki.md` (atomowy zapis, pewne parsowanie pauzy `—` w tytule i wielolinijkowej treści) |
| Runda 5 | `rundy/runda-5.md` | Meta-prompt (prośba poprawiona przez model) | JSON w `notatnik/data/notes.json` (camelCase, `createdAt`/`updatedAt` w ISO 8601) — model dopisał wymagania niezamówione w oryginale (JSON zamiast Markdown, pełny CRUD) |

## Powtórka bez zmiany prośby (`rundy/runda-1-powtorka.md`)

Powtórzono **rundę 1** w osobnym, czystym wątku z dokładnie tą samą jednozdaniową prośbą na czystym szablonie projektu.

**Co się różni między `rundy/runda-1.md` a `rundy/runda-1-powtorka.md`:**
- **Inna ścieżka i nazwa katalogu:** w rundzie 1 model wybrał `%LOCALAPPDATA%\Notatnik\notes.json` (z zapasowym `AppContext.BaseDirectory`), natomiast w powtórce `%APPDATA%\notatnik\notes.json` (katalog Roaming, mała litera w nazwie, bez ścieżki zapasowej).
- **Inna implementacja zapisu i modelu:** runda 1 użyła bezpośredniego `File.WriteAllText` oraz prostego obiektu `Note`, podczas gdy powtórka zastosowała zapis atomowy przez plik tymczasowy `.tmp` + `File.Move`, interfejs `INotifyPropertyChanged` oraz inne etykiety przycisków w interfejsie (`+ Nowa` / `Usuń` zamiast `Nowa` / `Usuń zaznaczoną`).
- W obu uruchomieniach wybrano jednak tablicę JSON z polami `Id`, `Title`, `Content` i `UpdatedAt` (różniącymi się losowymi identyfikatorami `Guid`).

**Ile z różnicy między rundami 1–4 mogło wziąć się z niedeterminizmu:**
Niedeterminizm modelu wyjaśnia przede wszystkim nieokreślone w prośbie detale implementacyjne (takie jak wybór `%LOCALAPPDATA%` vs `%APPDATA%`, nazwy klas czy sposób zapisu pliku tymczasowego), natomiast zasadnicza zmiana wyniku między rundami 1–4 — przejście z przypadkowego pliku JSON w katalogu systemowym na spójny plik `notatki.md` w żądanym formacie z najnowszą notatką na górze — wynikała z jawnego opisania formatu i podania zróżnicowanych przykładów, a nie z losowości.

## Rada z dokumentacji producenta modelu (Google Gemini)

- **Źródło:** [Prompt design strategies — Core prompting principles (Google Gemini API Docs)](https://ai.google.dev/gemini-api/docs/prompting-strategies#core-prompting-principles)
- **Data odczytania:** `2026-12-03`
- **Rada (nieomawiana na lekcji):** **Use consistent structure** — oddzielanie poszczególnych części promptu spójnymi znacznikami (np. tagami XML `<context>`, `<task>`, `<constraints>` lub nagłówkami Markdown), aby jednoznacznie rozgraniczyć kontekst, instrukcje i ograniczenia.
- **Co zrobiła z notatnikiem:** Rozdzielenie końcowego promptu na sekcje `<context>`, `<task>` i `<constraints>` sprawiło, że model precyzyjnie dopracował przypadki brzegowe (zachowanie pustych linii i podtytułów `##` wewnątrz wieloakapitowej treści, podgląd klikniętej notatki oraz rzucanie `UnauthorizedAccessException` dla pliku `ReadOnly`) bez naruszenia formatu `notatki.md` i bez dopisywania zablokowanego w `<constraints>` bloku `try`/`catch`.

## Własną ręką: obsługa błędu zapisu

- **Przed dodaniem `try`/`catch`:** próba zapisu do pliku `notatnik/notatki.md` z ustawionym atrybutem „tylko do odczytu” (`ReadOnly`) powodowała nieobsłużony wyjątek `UnauthorizedAccessException` i zamknięcie aplikacji bez komunikatu.
- **Po zmianie (commit `wlasna reka: obsluga bledu zapisu`):** wywołanie zapisu w `MainWindow.axaml.cs` zostało otoczone blokiem `try`/`catch (Exception ex)`, a pod przyciskiem zapisu w `MainWindow.axaml` znajduje się kontrolka `<TextBlock Name="StatusText" />`, wyświetlająca `"Zapisano"` po udanym zapisie lub `$"Nie udało się zapisać: {ex.Message}"` w razie błędu; zweryfikowano, że przy pliku `ReadOnly` aplikacja nie znika i nie uszkadza zawartości `notatki.md`, a po zdjęciu atrybutu zapisuje kolejną notatkę poprawnie.
