# FORMULARZ ZGŁOSZENIOWY PROJEKTU (ETAP 1)

## 1. Informacje ogólne
* **Tytuł projektu:** Kierownik Lodołamacza Atomowego (*Nuclear Icebreaker Manager*)
* **Rodzaj aplikacji:** Gra strategiczno-symulacyjna 2D (turowy symulator zarządzania reaktorem jądrowym, załogą i flotą w warunkach arktycznych)
* **Język programowania:** C# 12 (.NET 8)
* **Biblioteki i narzędzia:** `Raylib-cs` (warstwa graficzna 2D i UI), `System.Text.Json` (konfiguracja i zapis stanu gry), `xUnit` (testy jednostkowe logiki symulacji)

---

## 2. Krótki opis idei i celów projektu
Celem projektu jest stworzenie dwuwymiarowej gry strategiczno-symulacyjnej osadzonej w realiach Północnej Drogi Morskiej (Arktyka). Gracz wciela się w rolę głównego inżyniera i kapitana atomowego lodołamacza, realizującego kontrakty transportowe, wydobywcze i badawcze dla trzech frakcji (*Konsorcjum Naftowego*, *Ligi Transportowej* oraz *Instytutu Polarnego*).

Kluczowym elementem rozgrywki jest uproszczony, lecz spójny fizycznie model termodynamiczny reaktora jądrowego (obieg pierwotny, wytwornica pary, kondensator, gospodarka paliwowa i odpady), zintegrowany z warunkami środowiskowymi Arktyki (kruszenie pokrywy lodowej, niepewność pomiarowa radaru, ryzyko zamarzania rurociągów przy skrajnych mrozach).

---

## 3. Główne funkcjonalności (Zakres MVP)
1. **Symulacja termodynamiki reaktora jądrowego:**
   * Sterowanie wysunięciem prętów kontrolnych, przepływem pomp obiegu pierwotnego oraz grzałkami przeciwoblodzeniowymi.
   * Obsługa dwóch typów paliwa (`UraniumFuel` oraz `MOXFuel`), wypalania rdzenia oraz składowania i utylizacji odpadów promieniotwórczych w porcie (`SpentFuelPool`).
   * Reakcja na stany krytyczne: przegrzanie rdzenia, zamarznięcie nieaktywnego obiegu wtórnego oraz awaryjne wygaszenie reaktora (**SCRAM**).
2. **Dystrybucja mocy elektrycznej i nawigacja arktyczna:**
   * Rozdział wygenerowanej mocy ($MW_e$) pomiędzy śruby napędowe, systemy grzewcze i aparaturę nawigacyjną.
   * Ruch statku po mapie sektorowej z uwzględnieniem grubości pokrywy lodowej, zużycia kadłuba oraz niepewności pomiarowej (*Fog of War*).
3. **System planowania tury i rejestracja zdarzeń:**
   * Możliwość kolejkowania rozkazów na pulpicie sterowniczym oraz ich cofania (*Undo*) przed zatwierdzeniem tury.
   * Automatyczne logowanie zdarzeń i alarmów do tzw. „Czarnej Skrzynki” na potrzeby raportu po zakończeniu rejsu.
4. **Ekonomia, stocznia i zarządzanie flotą:**
   * Realizacja kontraktów frakcyjnych, naprawa statku i utylizacja paliwa w porcie bazowym.
   * Warstwowa rozbudowa statku (wzmocniony dziób, izolacja termiczna, ulepszony sonar) oraz delegowanie dodatkowych jednostek we flocie pod dowództwo kapitanów AI.
5. **Interfejs graficzny 2D (`Raylib-cs`):**
   * Pulpit sterowniczy z wykresami telemetrycznymi w czasie rzeczywistym, kontrolkami alarmowymi oraz widokiem taktycznym mapy Arktyki.

---

## 4. Architektura aplikacji i zasady SOLID
Projekt podzielony jest na dwa niezależne moduły w ramach solucji `Icebreaker.sln`:
* **`Icebreaker.Core`** – czysta biblioteka klas zawierająca model fizyczny, logikę gry oraz wzorce projektowe (bez jakichkolwiek zależności od biblioteki graficznej, co realizuje zasadę **DIP** i ułatwia testowanie jednostkowe).
* **`Icebreaker.UI`** – warstwa prezentacji oparta na `Raylib-cs`, komunikująca się z silnikiem symulacji wyłącznie poprzez dedykowaną fasadę.

---

## 5. Planowane wzorce projektowe (Uzasadnienie architektoniczne)

### Wzorzec główny:
* **Stan (*State*)** – zarządzanie cyklem życia i trybami pracy reaktora jądrowego (`ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, `ScramEmergencyState`). Reaktor dynamicznie zmienia swoje zachowanie oraz dostępne akcje operatora w zależności od temperatury i ciśnienia, eliminując rozbudowane instrukcje warunkowe w klasie `NuclearReactor`.

### Wzorce uzupełniające:
* **Obserwator (*Observer*)** – system czujników (`Sensor`) powiadamiający niezależnych subskrybentów (`CockpitAlarmPanel`, `BlackBoxLogger`, `EmergencySafetyValve`) w momencie przekroczenia progów krytycznych temperatury, ciśnienia lub promieniowania.
* **Fasada (*Facade*)** – klasa `SimulationFacade` izolująca złożoną logikę termodynamiczną i flotową w `Icebreaker.Core` od pętli renderowania w `Raylib-cs`.
* **Polecenie (*Command*)** – enkapsulacja decyzji gracza (`AdjustControlRodsCommand`, `SetPumpFlowCommand`, `ToggleAntiFreezeHeaterCommand`) w kolejce `TurnCommandQueue`, umożliwiająca cofanie ruchów (*Undo*) w trakcie planowania tury oraz zapis historii rozkazów w czarnej skrzynce.
* **Dekorator (*Decorator*)** – dynamiczne, warstwowe łączenie ulepszeń kadłuba w stoczni (`ReinforcedBowDecorator`, `ThermalInsulationDecorator`, `SonarArrayDecorator`) bez konieczności tworzenia kombinatorycznej liczby podklas statku.
* **Pełnomocnik (*Proxy*)** – klasa `RadarFogOfWarProxy` pośrednicząca w odczycie danych z sektorów mapy (`RealIceSector`) i nakładająca margines błędu pomiarowego zależny od klasy sonaru statku.
* **Kompozyt (*Composite*)** – jednolita dystrybucja mocy elektrycznej w rozdzielni `ShipPowerGrid` zarówno do pojedynczych urządzeń (`PropulsionMotor`, `RadarSystem`), jak i całych grup podsystemów (`PowerSubsystemGroup`).
* **Strategia (*Strategy*)** – wymienne algorytmy sterowania statkami we flocie (`ManualPlayerController` dla gracza oraz `CautiousCaptainStrategy` / `AggressiveIcebreakingStrategy` dla kapitanów AI).
* **Fabryka Abstrakcyjna (*Abstract Factory*)** – generowanie spójnych zestawów kontraktów oraz dedykowanych pakietów paliwa (`UraniumFuel` / `MOXFuel`) dla poszczególnych frakcji (`OilConsortiumFactory`, `PolarInstituteFactory`).
