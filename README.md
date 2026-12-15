# System Kurierski — Architektura Zdarzeniowa (.NET 10 + Apache Kafka)

Rozproszony system obsługi przesyłek kurierskich zbudowany w architekturze mikroserwisów z asynchroniczną wymianą zdarzeń przez Apache Kafka.

Pełna dokumentacja techniczna (opis systemu, diagramy C4, analiza zalet i wad) znajduje się w pliku **[docs/documentation.md](docs/documentation.md)**.

---

## Wymagania środowiskowe

* **.NET SDK:** 10.0 (projekt wykorzystuje ASP.NET Core 10 oraz Entity Framework Core 10)
* **Docker & Docker Compose:** wymagane do uruchomienia kontenerów PostgreSQL, Apache Kafka oraz Kafka UI
* **PowerShell:** do uruchomienia skryptów z danymi startowymi (`scripts/`)

---

## Uruchomienie aplikacji

### 1. Uruchomienie infrastruktury (Docker)

W głównym katalogu repozytorium wykonaj:

```powershell
docker compose up -d
```

Po uruchomieniu dostępne są:
* **Kafka UI:** `http://localhost:8080`
* **PostgreSQL:** `localhost:5432` (użytkownik: `admin`, hasło: `password`, bazy: `sender_db`, `courier_db`, `recipient_db`)

### 2. Uruchomienie mikroserwisów

Uruchom każdy z trzech serwisów w osobnym oknie terminala:

**Standardowo (Windows x64 / Linux / macOS):**
```powershell
dotnet run --project src/SenderService
dotnet run --project src/CourierService
dotnet run --project src/RecipientService
```

**Windows ARM64** *(natywna biblioteka `librdkafka.dll` wymaga uruchomienia w trybie `win-x64`)*:
```powershell
dotnet run --project src/SenderService -r win-x64 --self-contained
dotnet run --project src/CourierService -r win-x64 --self-contained
dotnet run --project src/RecipientService -r win-x64 --self-contained
```

### 3. Interfejsy testowe (Swagger UI)

* **SenderService (Nadawca):** `http://localhost:5001/swagger`
* **CourierService (Kurier):** `http://localhost:5002/swagger`
* **RecipientService (Odbiorca):** `http://localhost:5003/swagger`

---

## Załadowanie danych startowych i testy

Po uruchomieniu wszystkich trzech serwisów uruchom skrypty w katalogu `scripts/` w nowym oknie terminala:

```powershell
# 1. Załadowanie danych demonstracyjnych i przetestowanie obu ścieżek (doręczenie + zwrot po 3 próbach)
.\scripts\demo.ps1

# 2. Test idempotentności (wysłanie duplikatu zdarzenia z tym samym EventId bezpośrednio do Kafki)
.\scripts\test-idempotency.ps1
```
