# 09 — Uprawnienia ABAC w WPF

```powershell
dotnet run --project Samples/09-Abac/AbacDemo.csproj -c Release
```

Wybierz użytkownika nad tabelami. To symulacja zmiany osoby. Baza demonstracyjna SQLite jest w pamięci i zaczyna od tych samych danych po każdym uruchomieniu.

| Użytkownik | Widoczne pensje | Magazyn z edycją |
| --- | --- | --- |
| Anna Nowak | Operacje | Poznań |
| Ewa Wójcik | Wysyłka | Gdańsk |
| Piotr Lis | Żadne | Bielsko-Biała |
| Jan Kos | Żadne | Poznań |
| Marta Zielińska (dyrektor) | Wszystkie | Poznań |

Ukryta pensja ma kłódkę, napis „Ukryta” i podpowiedź o braku uprawnień. Suma wymagająca ukrytych wartości jest niedostępna. Dyrektor widzi wszystkie kwoty i sumę 62 100 zł. Zmień Uwagi w swoim wierszu, zatwierdź Enterem i kliknij Zapisz. Dwuklik, F2 lub „Edytuj” w cudzym magazynie pokazuje informację o braku uprawnień pod tabelą. Polecenie Usuń pokazuje „Nie masz uprawnień do usunięcia tego rekordu.” Usuwanie jest niedozwolone także we własnym magazynie. Przełączenie użytkownika przy niezapisanych zmianach wymaga potwierdzenia ich odrzucenia.

## Gdzie jest kod

1. [DemoRepository](Infrastructure/DemoRepository.cs) odczytuje SQLite. Zapytanie zwraca w JSON-ie wartości oraz uprawnienia wybranego użytkownika. Repozytorium tworzy rekordy [EmployeeRow](Models/EmployeeRow.cs) i [WarehouseRow](Models/WarehouseRow.cs) przez `AbacValue<T>.FromRestrictions(...)`. Dla pensji przekazuje tylko `denyRead`, bo kolumna jest już tylko do odczytu. Dla uwag przekazuje tylko `denyEdit`, bo każdy może je przeczytać.
2. [AbacGridComposition](Composition/AbacGridComposition.cs) tworzy sesje z kolumn przekazanych przez ViewModel i rekordów przekazanych przez `.Records(...)`. Grid odczytuje flagę z rekordu podczas pracy z komórką. Zapis uwag przechodzi przez [WarehouseCommitPort](Infrastructure/WarehouseCommitPort.cs), a SQLite ponownie sprawdza przypisanie do magazynu.
3. [AbacViewModel](ViewModels/AbacViewModel.cs) definiuje kolumny obu siatek, udostępnia listę użytkowników i tworzy nową kompozycję po przełączeniu osoby. [Widok](Views/MainWindow.xaml.cs) podpina kontrolki i wyświetla komunikaty.

Demo korzysta z paczek PhialeTech.Grid w wersji 2.0.0-preview.13 i Phiale.Design.Wpf w wersji 0.1.0-preview.52. Automatyczna obsługa flag na tym etapie dotyczy pełnego zbioru odczytanego z SQLite. Oznaczenie i komunikaty są częścią tego widoku.

Te dwa widoki pokazują odczyt na poziomie pola, edycję na poziomie rekordu, zmianę użytkownika oraz sprawdzanie uprawnień podczas zapisu. Osobne scenariusze są potrzebne dla dodawania, usuwania, cofnięcia praw w trakcie edycji i ABAC podczas doczytywania stron.
