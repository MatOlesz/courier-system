#Test idempotentności: wysyła 2 razy dokładnie to samo zdarzenie (czyliten sam EventId) do Kafki
#Oczekiwanym rezultatem jest: RecipientService zapisze je tylko RAZ, a drugi raz zostanie zignorowane

$eventId = [guid]::NewGuid().ToString()
$trackingNumber = "PKG-DUPLICATE-TEST"
$timestamp = (Get-Date).ToUniversalTime().ToString("o")

$json = "{`"EventId`":`"$eventId`",`"EventType`":`"ShipmentCreated`",`"TrackingNumber`":`"$trackingNumber`",`"OccurredAt`":`"$timestamp`",`"RecipientName`":`"Test Duplikatu`",`"RecipientAddress`":`"ul. Testowa 1`"}"

Write-Host "Wysyłam zdarzenie z EventId: $eventId (PRÓBA 1)..." -ForegroundColor Cyan
"$trackingNumber`:$json" | docker exec -i courier-kafka /opt/kafka/bin/kafka-console-producer.sh --bootstrap-server localhost:9092 --topic shipment-events --property "parse.key=true" --property "key.separator=:"

Start-Sleep -Seconds 1

Write-Host "Wysyłam IDENTYCZNE zdarzenie z tym samym EventId (PRÓBA 2 - DUPLIKAT)..." -ForegroundColor Yellow
"$trackingNumber`:$json" | docker exec -i courier-kafka /opt/kafka/bin/kafka-console-producer.sh --bootstrap-server localhost:9092 --topic shipment-events --property "parse.key=true" --property "key.separator=:"

Start-Sleep -Seconds 2

$result = Invoke-RestMethod -Uri "http://localhost:5003/api/tracking/$trackingNumber" -Method Get
Write-Host "`nLiczba wpisów w bazie Odbiorcy dla $trackingNumber : $($result.history.Count)" -ForegroundColor Green
Write-Host "Sprawdź też terminal RecipientService - powinno tam być ostrzeżenie 'Zignorowano duplikat zdarzenia'!" -ForegroundColor Magenta