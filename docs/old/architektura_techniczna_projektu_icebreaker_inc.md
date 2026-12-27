# Architektura Techniczna Projektu: *Boreal Iceworks*
> *"Keep the Core Cool. Keep the Route Open."*

---

## 1. Stos Technologiczny i Środowisko

* **Język i platforma:** C# 12 / .NET 8 (wieloplatformowy, kompilowany natywnie bez ciężkich zależności).
* **Silnik renderowania 2D i UI:** `Raylib-cs` (lekki wrapper na bibliotekę Raylib) – pozwala na pełną kontrolę nad rysowaniem prymitywów, wykresów telemetrycznych w czasie rzeczywistym, schematów rurociągów oraz mapy taktycznej Arktyki bez narzutu silników pokroju Unity.
* **Serializacja danych i zapis stanu:** `System.Text.Json` (wbudowany w .NET) – służy do wczytywania definicji statków, kontraktów i parametrów paliwa z plików konfiguracyjnych (`config/*.json`) oraz zapisu stanu rozgrywki (`savegame.json`).
* **Testy jednostkowe:** `xUnit` – osobny projekt `BorealIceworks.Tests` weryfikujący poprawność bilansu cieplnego, przejść stanów reaktora oraz logiki wzorców niezależnie od interfejsu graficznego.

---

## 2. Podział na Warstwy i Zasady SOLID

Projekt podzielony jest na dwa główne projekty w ramach jednej solucji (`BorealIceworks.sln`), co rygorystycznie realizuje zasady **SRP** (Single Responsibility Principle) oraz **DIP** (Dependency Inversion Principle):

1. **`BorealIceworks.Core` (Biblioteka klas – czysta logika symulacji):**
   * Zawiera wyłącznie model fizyczny reaktora, termodynamikę, logikę mapy, AI, kontrakty oraz wszystkie wzorce projektowe.
   * **Zero zależności od biblioteki graficznej** (`Raylib-cs` nie jest tu nawet zaimportowany).
   * Udostępnia warstwie prezentacji prosty kontrakt poprzez wzorzec **Fasady**.
2. **`BorealIceworks.UI2D` (Aplikacja okienkowa oparta na `Raylib-cs`):**
   * Odpowiada wyłącznie za pętlę renderowania, rysowanie wykresów ciśnienia i temperatury, obsługę kliknięć myszy na pulpicie sterowniczym oraz odtwarzanie efektów dźwiękowych alarmów.

---

## 3. Kompleksowa Architektura Wzorców Projektowych

W projekcie zastosowano **9 wzorców projektowych** z wszystkich trzech grup (konstrukcyjnych, strukturalnych i czynnościowych), z których każdy rozwiązuje konkretny problem domenowy symulatora:

### A. Wzorce Konstrukcyjne (Creational)

#### 1. Fabryka Abstrakcyjna (*Abstract Factory*) — Generowanie zleceń i paliwa frakcji
* **Problem:** Każda z frakcji w grze (*Konsorcjum Naftowe*, *Liga Transportowa*, *Instytut Polarny*) wymaga spójnego zestawu powiązanych obiektów: specyficznego typu kontraktu oraz dopasowanego do niego pakietu paliwa jądrowego.
* **Struktura klas:**
  * Interfejs `IFactionMissionFactory` z metodami `CreateContract(): Contract` oraz `CreateFuelBatch(): Fuel`.
  * Konkretne fabryki: `OilConsortiumFactory` (tworzy ciężkie kontrakty wydobywcze + wysokowydajne paliwo `MOXFuel`), `PolarInstituteFactory` (tworzy misje badawcze + bezpieczne, nisko wzbogacone paliwo `UraniumFuel`), `TransportLeagueFactory`.
* **Korzyść:** Gwarantuje spójność generowanych scenariuszy i pozwala dodać nową frakcję (np. *Marynarkę Wojenną*) bez modyfikacji kodu generatora misji (**OCP**).

---

### B. Wzorce Strukturalne (Structural)

#### 2. Fasada (*Facade*) — Izolacja silnika symulacji od UI (`Raylib-cs`)
* **Problem:** Interfejs graficzny potrzebuje dostępu do dziesiątek obiektów wewnętrznych (rdzeń, pompy, wytwornica pary, mapa, kolejka rozkazów), co doprowadziłoby do silnego sprzężenia UI z logiką fizyczną.
* **Struktura klas:**
  * Klasa `SimulationFacade` udostępniająca wysokopoziomowe metody: `QueueCommand(IControlCommand cmd)`, `UndoLastCommand()`, `ExecuteTurn()`, `GetTelemetrySnapshot(): TelemetryDto` oraz `GetVisibleSectors(): List<IIceSectorData>`.
* **Korzyść:** `Raylib-cs` komunikuje się wyłącznie z jedną klasą, a modyfikacja wzorów fizycznych wewnątrz `IcebreakerInc.Core` nie wymaga żadnych zmian w kodzie renderującym.

#### 3. Dekorator (*Decorator*) — Modułowe ulepszenia kadłuba w porcie
* **Problem:** Statek może posiadać dowolną kombinację ulepszeń (np. wzmocniony dziób + izolacja termiczna + zaawansowany sonar). Tworzenie osobnych klas dziedziczących dla każdej kombinacji doprowadziłoby do eksplozji podklas.
* **Struktura klas:**
  * Interfejs `IHull` z metodami `GetIceBreakingPower(): double`, `GetThermalInsulation(): double` oraz `GetSensorAccuracy(): double`.
  * Bazowa klasa `StandardHull` oraz abstrakcyjny `HullDecorator : IHull` przechowujący referencję do opakowywanego obiektu `IHull`.
  * Konkretne dekoratory nakładane warstwowo w stoczni: `ReinforcedBowDecorator`, `ThermalInsulationDecorator`, `SonarArrayDecorator`.
* **Korzyść:** Umożliwia dynamiczne, wielowarstwowe rozbudowywanie statku w trakcie kampanii bez zmiany klasy `IcebreakerShip`.

#### 4. Pełnomocnik (*Proxy*) — Mechanika *Fog of War* i błędu pomiarowego lodu
* **Problem:** Sektory na mapie Arktyki przechowują dokładną grubość pokrywy lodowej, jednak gracz nie powinien znać jej bezpośrednio — odczyt zależy od klasy sonaru i tego, czy dany akwen był już wcześniej badany.
* **Struktura klas:**
  * Interfejs `IIceSectorData` z metodami `GetIceThickness(): double` oraz `GetWeatherRisk(): double`.
  * `RealIceSector` — przechowuje rzeczywiste dane wczytane z mapy.
  * `RadarFogOfWarProxy : IIceSectorData` — pośredniczy w odczycie; na podstawie parametru `GetSensorAccuracy()` z udekorowanego kadłuba statku nakłada szum pomiarowy (np. $\pm 1.2\text{ m}$ dla nieznanego sektora lub dokładny odczyt dla zbadanej trasy).
* **Korzyść:** Czyste oddzielenie prawdziwej fizyki świata od tego, co widzi gracz na ekranie radaru.

#### 5. Kompozyt (*Composite*) — Zarządzanie bilansem mocy na pokładzie
* **Problem:** Reaktor generuje określoną moc elektryczną ($MW_e$), którą należy rozdzielić zarówno na pojedyncze urządzenia (silnik główny, radar), jak i całe sekcje statku (np. grupę wszystkich grzałek przeciwoblodzeniowych w rurociągach).
* **Struktura klas:**
  * Interfejs `IPowerConsumer` z metodami `GetRequiredPower(): double` oraz `AllocatePower(double availableMw): double`.
  * Liście (*Leaf*): `PropulsionMotor`, `AntiFreezeHeater`, `RadarSystem`.
  * Kompozyt (*Composite*): `PowerSubsystemGroup` przechowujący `List<IPowerConsumer>` i delegujący przydział energii do swoich elementów składowych.
* **Korzyść:** Rozdzielnia elektryczna (`ShipPowerGrid`) traktuje pojedyncze urządzenia i całe podsystemy w jednolity sposób.

---

### C. Wzorce Czynnościowe (Behavioral)

#### 6. Stan (*State*) — Cykl życia i tryby pracy reaktora (Wzorzec Główny)
* **Problem:** Reaktor zachowuje się zupełnie inaczej podczas zimnego rozruchu, normalnej pracy, przegrzania, zamarzania obiegu wtórnego oraz awaryjnego wygaszenia (`SCRAM`). Obsługa tego za pomocą instrukcji warunkowych `if/else` uczyniłaby klasę `Reactor` nieczytelną.
* **Struktura klas:**
  * Interfejs `IReactorState` z metodami `UpdateThermodynamics(Reactor ctx)`, `InsertRods(Reactor ctx, double delta)` oraz `HandlePumpFailure(Reactor ctx)`.
  * Konkretne stany: `ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, `ScramEmergencyState`.
* **Korzyść:** Każda faza pracy reaktora jest zamknięta w osobnej klasie, a sam reaktor płynnie przełącza swój stan w odpowiedzi na przekroczenie progów temperatury i ciśnienia.

#### 7. Obserwator (*Observer*) — System czujników, alarmów i czarnej skrzynki
* **Problem:** Czujniki temperatury, ciśnienia i promieniowania muszą natychmiast powiadamiać różne niezależne moduły (system alarmowy w UI, log zdarzeń, automatyczne zawory bezpieczeństwa) bez tworzenia bezpośrednich powiązań między nimi.
* **Struktura klas:**
  * Klasa bazowa `Sensor` (*Publisher*) przechowująca listę `List<ISensorObserver>` oraz metody `Attach()`, `Detach()`, `NotifyObservers()`.
  * Interfejs `ISensorObserver` z metodą `OnThresholdExceeded(SensorReading reading)`.
  * Subskrybenci: `CockpitAlarmPanel` (uruchamia syrenę i migające kontrolki w UI), `BlackBoxLogger` (zapisuje zdarzenie do raportu po rejsie), `EmergencySafetyValve` (automatycznie zrzuca nadmiar ciśnienia).
* **Korzyść:** Luźne powiązanie między warstwą pomiarową a systemami reakcji.

#### 8. Strategia (*Strategy*) — Sterowanie statkiem przez gracza oraz kapitanów AI
* **Problem:** W dalszej części kampanii gracz zarządza flotą kilku lodołamaczy. Jeden statek jest sterowany bezpośrednio przez gracza, podczas gdy pozostałe wykonują kontrakty autonomicznie według charakteru wynajętego kapitana.
* **Struktura klas:**
  * Interfejs `IShipController` z metodą `DecideTurnActions(IcebreakerShip ship, MapContext map): List<IControlCommand>`.
  * Konkretne strategie: `ManualPlayerController` (pobiera rozkazy z interfejsu gracza), `CautiousCaptainStrategy` (omija gruby lód, utrzymuje niską temperaturę rdzenia), `AggressiveIcebreakingStrategy` (forsuje lód na pełnej mocy kosztem szybszego zużycia paliwa).
* **Korzyść:** Możliwość dynamicznej zmiany trybu sterowania dowolnym statkiem we flocie w locie.

#### 9. Polecenie (*Command*) — Kolejkowanie rozkazów w turze i cofanie ruchów
* **Problem:** W systemie turowym gracz przed zatwierdzeniem tury wykonuje serię operacji na pulpicie (wysunięcie prętów, zmiana obrotów pomp, włączenie grzałek). Powinien mieć możliwość cofnięcia błędnej decyzji przed kliknięciem „Wykonaj turę” oraz podglądu historii rozkazów po rejsie.
* **Struktura klas:**
  * Interfejs `IControlCommand` z metodami `Execute()` oraz `Undo()`.
  * Konkretne polecenia: `AdjustControlRodsCommand`, `SetPumpFlowCommand`, `ToggleAntiFreezeHeaterCommand`, `AllocatePowerCommand`.
  * Klasa `TurnCommandQueue` zarządzająca stosem poleceń bieżącej tury oraz archiwum wykonanych rozkazów.
* **Korzyść:** Zapewnia pełną obsługę funkcji *Undo/Redo* w obrębie tury oraz dostarcza gotowy zapis historii służby na ekran podsumowania misji.

---

## 4. Szczegółowy Przepływ Pojedynczej Tury Symulacji (`ExecuteTurn()`)

Każda tura w grze reprezentuje określony przedział czasu operacyjnego statku (np. 15 minut rejsu arktycznego) i przebiega w ścisłej, deterministycznej kolejności kroków wewnątrz `SimulationFacade`:

1. **Planowanie i kolejkowanie rozkazów (*Facade* + *Command*):**
   * Gracz w trakcie tury manipuluje elementami pulpitu w `Raylib-cs` (pozycja prętów kontrolnych, obroty pomp obiegu pierwotnego, grzałki przeciwoblodzeniowe, podział mocy).
   * Każda zmiana tworzy obiekt `IControlCommand` i trafia do `TurnCommandQueue`, umożliwiając natychmiastowe wycofanie błędnego ruchu metodą `Undo()` przed zatwierdzeniem tury.
2. **Zatwierdzenie decyzji floty (*Strategy* + *Command*):**
   * Po kliknięciu „Wykonaj turę” silnik wykonuje wszystkie zakolejkowane polecenia gracza (`Execute()`).
   * Jednocześnie dla pozostałych jednostek we flocie wywoływane są ich strategie sterowania (`IShipController.DecideTurnActions()`), które generują i wykonują analogiczny zestaw rozkazów dla kapitanów AI.
3. **Generacja ciepła w rdzeniu (*State*):**
   * `Reactor` deleguje obliczenia do swojego aktualnego obiektu stanu (`IReactorState.UpdateThermodynamics()`).
   * Na podstawie wysunięcia prętów kontrolnych ($u_{rods} \in [0, 1]$), wzbogacenia i wypalenia paliwa (`Fuel`) obliczana jest aktualna moc cieplna $P_{thermal}$ ($MW_t$) oraz przyrost temperatury paliwa i chłodziwa.
4. **Wymiana ciepła w obiegu pierwotnym i wtórnym (*Thermodynamics*):**
   * Pompy obiegu pierwotnego (`PrimaryLoop`) odbierają ciepło z rdzenia proporcjonalnie do swojego przepływu $\dot{m}_1$ i przekazują je do wytwornicy pary (`SteamGenerator`).
   * W wytwornicy pary woda z obiegu wtórnego (`SecondaryLoop`) zamienia się w parę pod wysokim ciśnieniem, napędzając turbinę (`Turbine`) i generując moc elektryczną $P_{elec}$ ($MW_e$).
   * Skraplacz (`Condenser`) oddaje nadmiar ciepła do lodowatej wody zaburtowej Arktyki (uwzględniając aktualną temperaturę otoczenia $T_{env}$ oraz współczynnik izolacji kadłuba z wzorca **Dekorator**).
5. **Dystrybucja mocy elektrycznej (*Composite*):**
   * Wygenerowana moc $P_{elec}$ trafia do rozdzielni `ShipPowerGrid`, która rozprowadza energię po drzewie konsumentów `IPowerConsumer` (napęd główny, radary, podsystemy grzałek przeciwoblodzeniowych).
   * Jeśli zapotrzebowanie przekracza produkcję (np. przy nagłym kruszeniu grubego lodu), system odcina energię od urządzeń o najniższym priorytecie.
6. **Ruch statku, kruszenie lodu i *Fog of War* (*Decorator* + *Proxy*):**
   * Na podstawie mocy przekazanej na śruby napędowe (`PropulsionMotor`) oraz oporu lodu w aktualnym sektorze (`RealIceSector`) obliczany jest postęp trasy na mapie oraz zużycie integralności kadłuba.
   * `RadarFogOfWarProxy` aktualizuje odczyty grubości lodu dla kolejnych sektorów trasy z uwzględnieniem dokładności sonaru statku (`IHull.GetSensorAccuracy()`).
7. **Odczyt czujników, alarmy i zmiana stanu reaktora (*Observer* + *State*):**
   * Wszystkie czujniki (`Sensor`) mierzą nowe wartości temperatury rdzenia, ciśnienia pary, poziomu promieniowania oraz temperatury rurociągów wtórnych.
   * W przypadku przekroczenia progów krytycznych (np. przegrzanie powyżej $320^\circ\text{C}$ lub spadek temperatury w nieaktywnym rurociągu poniżej $0^\circ\text{C}$), czujniki powiadamiają subskrybentów `ISensorObserver` (`CockpitAlarmPanel`, `BlackBoxLogger`, `EmergencySafetyValve`), a reaktor przełącza swój stan (`IReactorState`) na odpowiedni tryb awaryjny.
8. **Aktualizacja ekonomii i telemetrii (*Facade*):**
   * Naliczane są koszty eksploatacji, postęp realizacji kontraktu (`Contract`) oraz wynagrodzenia załogi, po czym `SimulationFacade` pakuje aktualny stan do obiektu `TelemetryDto` dla warstwy `Raylib-cs`.
