# Boreal Iceworks
> *Keep the Core Cool. Keep the Route Open.*

Symulator operatora reaktora jądrowego i systemów energetycznych atomowego lodołamacza w warunkach arktycznych, rozbudowany o warstwę strategiczną zarządzania flotą, kontraktami frakcji oraz interfejs graficzny 2D (`Raylib-cs`).

---

## O projekcie

Gracz zarządza prywatną spółką żeglugową **Boreal Iceworks**, operującą na sprywatyzowanych szlakach Arktyki. Rozgrywka toczy się w systemie turowym i łączy dwa poziomy decyzyjne:
* **Inżynieria reaktora i energetyka statku:** sterowanie wysunięciem prętów kontrolnych, pompami chłodziwa obiegu pierwotnego i wtórnego, grzałkami przeciwzamrożeniowymi oraz rozdziałem mocy między napęd, systemy pokładowe i stacje polarne.
* **Nawigacja, ekonomia i flota:** realizacja kontraktów dla trzech rywalizujących frakcji (*Konsorcjum Naftowe*, *Liga Transportowa*, *Instytut Polarny*), pokonywanie pokrywy lodowej w warunkach ograniczonej widoczności (*Fog of War*), modernizacja kadłubów w porcie oraz zatrudnianie kapitanów AI.

---

## Architektura i wzorce projektowe

Projekt został zaprojektowany zgodnie z zasadami **SOLID** (m.in. pełny rozdział logiki domenowej od warstwy prezentacji poprzez fasadę):

* **Stan (`State` – główny wzorzec projektowy):** obsługa trybów pracy reaktora (`ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, `ScramEmergencyState`) wraz z dynamiczną zmianą fizyki i blokad sterowania.
* **Obserwator (`Observer`):** czujniki (`TemperatureSensor`, `PressureSensor`, `RadiationSensor`) powiadamiające centralny system alarmów (`AlarmSystem`).
* **Fasada (`Facade`):** `SimulationFacade` izoluje silnik `BorealIceworks.Core` od interfejsu `BorealIceworks.UI2D`.
* **Polecenie (`Command`):** kolejkowanie rozkazów operatora w turze z możliwością cofania (`Undo`) oraz zapisem historii do raportu „czarnej skrzynki”.
* **Dekorator (`Decorator`):** warstwowe nakładanie ulepszeń kadłuba (`ReinforcedBowDecorator`, `ThermalInsulationDecorator`, `SonarArrayDecorator`).
* **Pełnomocnik (`Proxy`):** `RadarFogOfWarProxy` symulujący niepewność pomiarową grubości lodu.
* **Strategia (`Strategy`):** wymienne sterowanie jednostkami przez gracza lub kapitanów AI.
* **Fabryka Abstrakcyjna (`Abstract Factory`):** generowanie spójnych pakietów kontraktów i paliwa (`UraniumFuel`, `MOXFuel`) dla poszczególnych frakcji.

---

## Struktura repozytorium

```text
BorealIceworks/
├── BorealIceworks.sln          # Solucja .NET
├── README.md
├── docs/                       # Dokumentacja projektowa i diagramy UML
│   ├── game_design_document.md
│   ├── tech_architecture_plan.md
│   ├── Plan_projektu_Boreal_Iceworks.docx
│   └── uml/                    # Diagramy klas w PlantUML
├── data/                       # Konfiguracja świata i kontraktów (JSON)
├── src/
│   ├── BorealIceworks.Core/    # Silnik symulacji (C# Class Library)
│   └── BorealIceworks.UI2D/    # Interfejs graficzny 2D (Raylib-cs)
└── tests/
    └── BorealIceworks.Tests/   # Testy jednostkowe (xUnit)
