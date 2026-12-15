# Dokumentacja techniczna — System Kurierski

## 1. Opis systemu

### Użytkownicy systemu
System obsługuje trzy role użytkowników, z których każda korzysta z dedykowanego mikroserwisu (poprzez REST API):
1. **Nadawca** – rejestruje nowe przesyłki w systemie oraz monitoruje ich status (w tym automatyczną informację o zwrocie).
2. **Kurier** – przegląda listę przesyłek przypisanych do realizacji, potwierdza ich odbiór od nadawcy, rejestruje doręczenie lub zgłasza nieudane próby doręczenia z podaniem powodu.
3. **Odbiorca** – śledzi aktualny status swojej przesyłki oraz pełną, chronologiczną historię wszystkich zdarzeń na podstawie numeru `TrackingNumber`.

### Obsługiwany proces biznesowy
System realizuje pełny cykl życia przesyłki w dwóch wariantach:
* **Ścieżka pomyślnego doręczenia:** Nadawca rejestruje przesyłkę (`ShipmentCreated`) → Kurier odbiera paczkę (`ShipmentPickedUp`) → Kurier doręcza paczkę odbiorcy (`ShipmentDelivered`).
* **Ścieżka zwrotu po nieudanych próbach:** Nadawca rejestruje przesyłkę (`ShipmentCreated`) → Kurier odbiera paczkę (`ShipmentPickedUp`) → Kurier zgłasza nieudane próby doręczenia (`DeliveryAttemptFailed`). Po **3. nieudanej próbie** system automatycznie zmienia status przesyłki na `Returned` i generuje zdarzenie `ShipmentReturned`, które aktualizuje stan zarówno u Odbiorcy, jak i u Nadawcy.

---

### Wykaz modułów i mikroserwisów

System składa się ze wspólnej biblioteki kontraktów oraz trzech niezależnych mikroserwisów. Każdy mikroserwis posiada własną bazę danych PostgreSQL i wymienia informacje z pozostałymi wyłącznie asynchronicznie przez wspólny temat Apache Kafka (`shipment-events`).

#### 1. `CourierSystem.Contracts` (biblioteka współdzielona)
* **Zadania:** Definiuje wspólny format zdarzeń przesyłanych przez Kafkę oraz stałe nazwy tematów i typów zdarzeń.
* **Najważniejsze klasy:**
  * `ShipmentEvent` – kontrakt wiadomości JSON (pola: `EventId`, `EventType`, `TrackingNumber`, `OccurredAt`, `RecipientName`, `RecipientAddress`, `Details`).
  * `EventTypes` – stałe nazw zdarzeń (`ShipmentCreated`, `ShipmentPickedUp`, `ShipmentDelivered`, `DeliveryAttemptFailed`, `ShipmentReturned`).
  * `KafkaTopics` – nazwa tematu (`shipment-events`).

#### 2. `SenderService` (Moduł Nadawcy, port `5001`)
* **Zadania:** Rejestracja nowych przesyłek (generowanie numeru `PKG-...`), udostępnianie listy nadanych paczek oraz automatyczna aktualizacja statusu przesyłki na `Returned` po otrzymaniu zdarzenia zwrotu.
* **Przechowywane dane (`sender_db`):**
  * `Shipments` – nadane przesyłki (numer, odbiorca, adres, status, data utworzenia).
  * `ProcessedEvents` – identyfikatory `EventId` przetworzonych zdarzeń zwrotu (idempotentność).
* **Komunikacja:**
  * REST API: `POST /api/shipments`, `GET /api/shipments`.
  * Kafka (Producent): wysyła `ShipmentCreated` z kluczem `TrackingNumber`.
  * Kafka (Konsument, grupa `sender-service-group`): odbiera `ShipmentReturned`.
* **Najważniejsze klasy:** `ShipmentsController`, `SenderDbContext`, `Shipment`, `ProcessedEvent`, `KafkaProducerService`, `KafkaConsumerService`.

#### 3. `CourierService` (Moduł Kuriera, port `5002`)
* **Zadania:** Przyjmowanie nowych przesyłek do realizacji, obsługa przejść stanów (`ReadyForPickup` → `PickedUp` → `Delivered` lub `Returned`) oraz zliczanie nieudanych prób doręczenia z automatycznym zwrotem po 3. próbie.
* **Przechowywane dane (`courier_db`):**
  * `Deliveries` – przesyłki w obsłudze kurierskiej wraz z aktualnym statusem i licznikiem `FailedAttempts`.
  * `ProcessedEvents` - rejestr przetworzonych `EventId` chroniący przed duplikatami.
* **Komunikacja:**
  * REST API: `GET /api/deliveries`, `POST /api/deliveries/{trackingNumber}/pickup`, `POST /api/deliveries/{trackingNumber}/deliver`, `POST /api/deliveries/{trackingNumber}/fail`.
  * Kafka (Konsument, grupa `courier-service-group`): odbiera `ShipmentCreated`.
  * Kafka (Producent): wysyła `ShipmentPickedUp`, `ShipmentDelivered`, `DeliveryAttemptFailed`, `ShipmentReturned` z kluczem `TrackingNumber`.
* **Najważniejsze klasy:** `DeliveriesController`, `CourierDbContext`, `Delivery`, `ProcessedEvent`, `KafkaProducerService`, `KafkaConsumerService`.

#### 4. `RecipientService` (Moduł Odbiorcy, port `5003`)
* **Zadania:** Budowanie chronologicznej historii zdarzeń dla każdej przesyłki oraz udostępnianie aktualnego statusu i osi czasu odbiorcy.
* **Przechowywane dane (`recipient_db`):**
  * `TrackingHistory` – wszystkie zdarzenia przesyłek wraz z czasem wystąpienia i szczegółami.
  * `ProcessedEvents` – rejestr przetworzonych `EventId` (idempotentność).
* **Komunikacja:**
  * REST API: `GET /api/tracking/{trackingNumber}`, `GET /api/tracking`.
  * Kafka (Konsument, grupa `recipient-service-group`): odbiera wszystkie typy zdarzeń z tematu `shipment-events`.
* **Najważniejsze klasy:** `TrackingController`, `RecipientDbContext`, `TrackingHistoryItem`, `ProcessedEvent`, `KafkaConsumerService`.

---

## 2. Diagramy architektury (Model C4)

Wszystkie diagramy w formacie PNG znajdują się w katalogu `docs/`. Architektura została udokumentowana zgodnie ze standardem **C4** na wszystkich czterech poziomach szczegółowości:

### Poziom 1: Kontekst systemu (Context)
Pokazuje system jako całość oraz role użytkowników komunikujących się z nim przez HTTP/REST (`Nadawca`, `Kurier`, `Odbiorca`).
* Plik: `docs/c4-1-context.png`

![Poziom 1: Diagram kontekstu systemu](./c4-1-context.png)

---

### Poziom 2: Kontenery (Containers)
Przedstawia podział systemu na niezależnie uruchamiane aplikacje (`.NET 10 Web API`), osobne bazy danych (`PostgreSQL`) oraz brokera zdarzeń (`Apache Kafka` w trybie KRaft).
* Plik: `docs/c4-2-containers.png`

![Poziom 2: Diagram kontenerów](./c4-2-containers.png)

---

### Poziom 3: Komponenty (Components)
Szczegółowy widok wewnętrznej budowy każdego z trzech mikroserwisów (kontrolery HTTP, producenci/konsumenci Kafki oraz konteksty).

#### 3a. `SenderService`
* Plik: `docs/c4-3a-components-sender.png`

![Poziom 3a: Komponenty SenderService](./c4-3a-components-sender.png)

#### 3b. `CourierService`
* Plik: `docs/c4-3b-components-courier.png`

![Poziom 3b: Komponenty CourierService](./c4-3b-components-courier.png)

#### 3c. `RecipientService`
* Plik: `docs/c4-3c-components-recipient.png`

![Poziom 3c: Komponenty RecipientService](./c4-3c-components-recipient.png)

---

### Poziom 4: Kod (Code — Diagram klas)
Model danych prezentujący encje bazodanowe (`Shipment`, `Delivery`, `TrackingHistoryItem`, `ProcessedEvent`) oraz współdzielony kontrakt zdarzeń (`ShipmentEvent`).
* Plik: `docs/c4-4-code.png`

![Poziom 4: Diagram klas](./c4-4-code.png)

---

## 3. Zalety i wady zastosowanej architektury

Poniżej zestawiono kluczowe zalety i wady architektury mikroserwisów opartej na zdarzeniach na podstawie konkretnych rozwiązań zaimplementowanych w projekcie.

### 1. Odporność na niedostępność innych serwisów vs spójność ostateczna
* **Zaleta:** Gdy `CourierService` lub `RecipientService` są wyłączone, `SenderService` nadal bez problemu przyjmuje nowe przesyłki (`POST /api/shipments`) i wysyła zdarzenia `ShipmentCreated` do Kafki. Po uruchomieniu `RecipientService` automatycznie nadrabia zaległości dzięki ustawieniu `AutoOffsetReset.Earliest` i własnej grupie `recipient-service-group`.
* **Wada:** Dane między serwisami nie są spójne natychmiastowo. W skrypcie `scripts/demo.ps1` konieczne było dodanie opóźnień (`Start-Sleep -Seconds 2`) między nadaniem paczki w `SenderService` a wywołaniem `/pickup` w `CourierService`, ponieważ bez tego żądanie do kuriera może trafić wcześniej niż zdarzenie z Kafki (zwracając `404 Not Found`).

### 2. Brak bezpośrednich zależności między serwisami vs narzut idempotentności
* **Zaleta:** `CourierService` po 3. nieudanej próbie doręczenia nie musi znać adresu URL ani struktury API `SenderService` czy `RecipientService` — po prostu wysyła zdarzenie `ShipmentReturned` na temat `shipment-events`. Dzięki temu dodanie w przyszłości np. serwisu powiadomień SMS wymagałoby jedynie dopisania nowego konsumenta bez modyfikacji istniejących kontrolerów.
* **Wada:** Ponieważ Kafka gwarantuje dostarczenie *at-least-once*, każdy konsument musiał samodzielnie zaimplementować ochronę przed duplikatami. Wymagało to utrzymywania dodatkowej tabeli `ProcessedEvents` w każdej z trzech baz danych (`sender_db`, `courier_db`, `recipient_db`) oraz sprawdzania `EventId` przed każdym zapisem w `KafkaConsumerService`.

### 3. Gwarancja kolejności zdarzeń przez partycjonowanie vs powielenie logiki i brak transakcji rozproszonych
* **Zaleta:** Ustawienie `Key = shipmentEvent.TrackingNumber` w `KafkaProducerService` gwarantuje, że dla pojedynczej paczki zdarzenia `ShipmentCreated`, `ShipmentPickedUp`, trzy `DeliveryAttemptFailed` i `ShipmentReturned` trafiają zawsze na tę samą partycję i są przetwarzane we właściwej kolejności.
* **Wada:** Zapis do lokalnej bazy danych (`await _db.SaveChangesAsync()`) oraz wysłanie wiadomości do Kafki (`await _kafka.PublishEventAsync(...)`) w `ShipmentsController` i `DeliveriesController` to dwie osobne operacje bez wspólnej transakcji. W razie awarii brokera dokładnie pomiędzy tymi dwoma krokami paczka istniałaby w `sender_db`, ale nigdy nie trafiłaby do `CourierService`.

### 4. Izolacja baz danych (*Database per Service*) vs koszt operacyjny i konfiguracji
* **Zaleta:** Zmiana struktury tabeli `Deliveries` w `CourierService` (np. dodanie kolumny `FailedAttempts`) nie wymaga żadnych zmian w `SenderService` ani `RecipientService`, ponieważ każdy serwis zarządza własnym schematem (`sender_db`, `courier_db`, `recipient_db`).
* **Wada:** Uruchomienie i utrzymanie projektu jest znacznie bardziej złożone niż w przypadku monolitu - wymaga konfiguracji Dockera (PostgreSQL, Kafka, Kafka UI), zarządzania trzema osobnymi procesami webowymi i trzema połączeniami bazodanowymi, a także dbania o kompatybilność wspólnej biblioteki `CourierSystem.Contracts` między wszystkimi serwisami.