# Game Design Document (GDD): *Boreal Iceworks*
> *"Keep the Core Cool. Keep the Route Open."*

---

## 1. Wizja i Gatunek Gry

* **Tytuł oficjalny:** *Boreal Iceworks*
* **Tagline (hasło przewodnie):** *Keep the Core Cool. Keep the Route Open.*
* **Gatunek:** Strategia ekonomiczna / symulator zarządzania załogą i reaktorem jądrowym w warunkach ekstremalnych (turowy z elementami pauzy taktycznej).
* **Inspiracje:** *Barotrauma* (zarządzanie podsystemami statku i sytuacjami kryzysowymi), *HighFleet* (surowy, analogowy interfejs oraz planowanie tras), *Frostpunk* (walka z ekstremalnym mrozem i trudne decyzje operacyjne), *Software Inc.* (rozwój własnego przedsiębiorstwa i zarządzanie flotą).
* **Główna pętla rozgrywki (Core Loop):** 
  1. Przyjęcie kontraktu w porcie bazowym (Murmańsk / Archangielsk), uzupełnienie paliwa, utylizacja odpadów i rozbudowa statku.
  2. Zaplanowanie trasy przez zamarznięte wody Arktyki z uwzględnieniem prognoz pogody i niepewności pomiarowej grubości lodu.
  3. Rejs i bieżące sterowanie reaktorem jądrowym (bilans mocy cieplnej, ciśnienia, pracy pomp, rozdział energii elektrycznej) oraz reagowanie na awarie i zatory lodowe.
  4. Dostarczenie ładunku, odbiór wynagrodzenia, rozwój floty i budowanie reputacji u frakcji.

---

## 2. Świat Gry, Frakcje i Narracja Środowiskowa

Akcja toczy się na wodach sprywatyzowanej Północnej Drogi Morskiej (Arktyka). Klimat budowany jest poprzez surowy, industrialny interfejs (wskaźniki analogowe, oscyloskopy, schematy rurociągów), komunikaty radiowe oraz raporty pogodowe.

Gracz rozwija własną firmę żeglugową **Icebreaker Inc.** i współpracuje z trzema głównymi frakcjami zlecającymi zadania, z których każda oferuje unikalne kontrakty oraz dedykowane zaplecze paliwowe i technologiczne:
1. **Konsorcjum Naftowe (Północne):** Płaci najwięcej, ale narzuca bardzo restrykcyjne terminy dostaw ciężkiego sprzętu w najtrudniej dostępne rejony. Udostępnia wysokowydajne, lecz wymagające paliwo **MOX** (*Mixed Oxide Fuel*).
2. **Liga Transportowa:** Zleca masowe konwoje towarowe i eskortę statków handlowych; wymaga niezawodności i terminowości.
3. **Instytut Polarny:** Zleca misje badawcze i zaopatrzeniowe dla odciętych stacji arktycznych. Wymaga rygorystycznego przestrzegania norm bezpieczeństwa radiologicznego (brak zrzutów skażonej wody, niski poziom promieniowania) i dostarcza stabilne, nisko wzbogacone paliwo **uranowe** (`UraniumFuel`).

---

## 3. Główne Mechaniki Rozgrywki

### A. Zarządzanie Reaktorem i Termodynamiką (Rdzeń Symulacji)
Gracz pełni rolę głównego inżyniera i kapitana jednostki. W każdej turze kontroluje:
* **Pręty kontrolne:** Regulują reakcję rozszczepienia i generowaną moc cieplną ($MW_t$).
* **Obieg pierwotny i wtórny:** Sterowanie przepływem pomp chłodziwa oraz odbiorem ciepła przez wytwornicę pary.
* **Gospodarka paliwowa i odpady:** Wybór między bezpieczniejszym paliwem uranowym a wydajniejszym paliwem MOX; po wyeksploatowaniu zestawu paliwowego wypalone pręty trafiają do basenu chłodzącego (`SpentFuelPool`) i muszą zostać zutylizowane w porcie za odpowiednią opłatą.
* **Zagrożenie termiczne (Mrozy Arktyczne):** Ekstremalnie niska temperatura otoczenia ($T_{env}$) wymaga utrzymywania minimalnego obiegu ciepła oraz zasilania grzałek przeciwoblodzeniowych — zbyt mocne wychłodzenie nieaktywnych rurociągów grozi ich zamarznięciem i pęknięciem.
* **Systemy bezpieczeństwa:** Zawory nadmiarowe ciśnienia oraz awaryjne wygaszenie reaktora (**SCRAM**), które ratuje rdzeń przed stopieniem, ale odcina statek od głównego zasilania na kilka tur.

### B. Dystrybucja Mocy Elektrycznej na Pokładzie
Wygenerowana przez turbiny energia elektryczna ($MW_e$) jest rozdzielana pomiędzy kluczowe podsystemy statku (pojedyncze urządzenia oraz całe grupy obwodów):
* **Napęd główny (śruby napędowe):** Determinuje prędkość statku oraz siłę naporu podczas kruszenia pokrywy lodowej.
* **Systemy grzewcze i odladzające:** Chronią rurociągi obiegu wtórnego i kadłub przed zamarzaniem.
* **Radary i systemy nawigacyjne:** Zmniejszają niepewność pomiarową grubości lodu na trasie.
* **Złącza zewnętrzne:** Umożliwiają zasilanie odciętych stacji polarnych w ramach kontraktów energetycznych.

### C. Nawigacja, Lód i Niepewność Pomiarowa (*Fog of War*)
* Mapa podzielona jest na sektory o zróżnicowanej grubości pokrywy lodowej (od cienkiego lodu dryfującego po wieloletnie paki lodowe).
* **Niepewność pomiarowa:** Gracz nie zna dokładnej grubości lodu w nieodkrytych sektorach — odczyty z sonaru obarczone są marginesem błędu zależnym od klasy systemów wykrywania oraz aktualnych warunków pogodowych (sztormy śnieżne).
* **Wybór trasy:** Bezpieczniejsza trasa wzdłuż wybrzeża jest dłuższa i zużywa więcej paliwa; skrót przez gruby pak lodowy oszczędza czas, ale wymaga pracy reaktora na granicy bezpieczeństwa i grozi uszkodzeniem kadłuba.

### D. Planowanie Tury, System „Cofnij” i „Czarna Skrzynka”
* **Planowanie rozkazów:** W obrębie pojedynczej tury gracz może swobodnie eksperymentować z ustawieniami pulpitu (wysunięcie prętów, obroty pomp, przydział mocy) i w dowolnym momencie cofnąć błędną decyzję przed zatwierdzeniem tury.
* **Czarna Skrzynka:** Wszystkie zatwierdzone rozkazy oraz krytyczne odczyty czujników z całego rejsu są rejestrowane w dzienniku pokładowym, który stanowi podstawę do wygenerowania szczegółowego raportu po zakończeniu misji (wraz z analizą przyczyn ewentualnych awarii).

### E. Ekonomia, Port, Rozbudowa Statku i Flota
* **Baza w porcie:** Miejsce naprawy kadłuba, uzupełniania zapasów, utylizacji wypalonego paliwa i rekrutacji załogi.
* **Warstwowe ulepszenia kadłuba:** Statek można modyfikować w stoczni poprzez nakładanie na siebie dowolnych kombinacji ulepszeń — np. wzmocnionego dziobu do kruszenia grubego lodu, dodatkowej izolacji termicznej rurociągów oraz zaawansowanej macierzy sonarowej.
* **Zarządzanie flotą:** W późniejszym etapie gry gracz może zakupić kolejne lodołamacze i powierzać im automatyczne wykonywanie prostszych kontraktów pod dowództwem wynajętych kapitanów AI o różnych stylach prowadzenia jednostki (ostrożnym lub agresywnym).

---

## 4. Dekoracje i Elementy Audiowizualne (UI 2D)

* **Ekran tytułowy:** Minimalistyczne logo **ICEBREAKER INC.** na tle schematu taktycznego Arktyki z podtytułem *"Keep the Core Cool. Keep the Route Open."* oraz dźwiękiem pracującej turbiny w tle.
* **Pulpit sterowniczy reaktora:** Stylizowany na radzieckie i współczesne pulpity atomowe (wskaźniki wychyłowe, lampki ostrzegawcze, wykresy temperatury i ciśnienia w czasie rzeczywistym, przyciski w osłonach bezpieczeństwa).
* **Widok taktyczny mapy:** Minimalistyczna mapa nawigacyjna Arktyki z zaznaczonymi izoliniami grubości lodu, pozycją statku oraz zasięgiem radaru.
* **Udźwiękowienie (SFX):** Szum pomp chłodziwa zmieniający tonację wraz z obrotami, trzask kruszonego lodu, kliknięcia przełączników na pulpicie oraz charakterystyczne alarmy akustyczne przy przekroczeniu parametrów krytycznych.
