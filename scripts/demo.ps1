#Skrypt demonstracyjny obu scenariuszy biznesowych (Doręczenie + Zwrot po 3 próbach)
#Wymagane jest uruchomienie wszystkich 3 serwisów (5001, 5002, 5003) oraz Dockera.

$ErrorActionPreference = "Stop"

Write-Host "SCENARIUSZ 1: Nadanie i pomyślne doręczenie" -ForegroundColor Cyan

# 1.Nadawca tworzy paczkę
$body1 = @{ recipientName = "Jan Kowalski"; recipientAddress = "ul. Marszalkowska 10, Warszawa" } | ConvertTo-Json
$pkg1 = Invoke-RestMethod -Uri "http://localhost:5001/api/shipments" -Method Post -Body $body1 -ContentType "application/json"
Write-Host "Nadano paczkę 1: $($pkg1.trackingNumber)" -ForegroundColor Green

Start-Sleep -Seconds 2 #Chwilowa przerwa, aby paczka została zarejestrowana w RecipientService (asynchronicznie przez Kafkę)

# 2.Kurier odbiera i doręcza
Invoke-RestMethod -Uri "http://localhost:5002/api/deliveries/$($pkg1.trackingNumber)/pickup" -Method Post | Out-Null
Write-Host "Kurier odebrał paczkę 1."
Start-Sleep -Seconds 1

Invoke-RestMethod -Uri "http://localhost:5002/api/deliveries/$($pkg1.trackingNumber)/deliver" -Method Post | Out-Null
Write-Host "Kurier doręczył paczkę 1." -ForegroundColor Green
Start-Sleep -Seconds 2

# 3.Odbiorca sprawdza historię
$track1 = Invoke-RestMethod -Uri "http://localhost:5003/api/tracking/$($pkg1.trackingNumber)" -Method Get
Write-Host "Status u Odbiorcy (paczka 1): $($track1.currentStatus) (liczba zdarzeń w historii: $($track1.history.Count))" -ForegroundColor Yellow


Write-Host "`nSCENARIUSZ 2: 3 nieudane próby i automatyczny zwrot" -ForegroundColor Cyan

# 1.Nadawca tworzy drugą paczkę
$body2 = @{ recipientName = "Anna Nowak"; recipientAddress = "ul. Dluga 5, Krakow" } | ConvertTo-Json
$pkg2 = Invoke-RestMethod -Uri "http://localhost:5001/api/shipments" -Method Post -Body $body2 -ContentType "application/json"
Write-Host "Nadano paczkę 2: $($pkg2.trackingNumber)" -ForegroundColor Green

Start-Sleep -Seconds 2

# 2.Kurier odbiera i zgłasza 3 nieudane próby
Invoke-RestMethod -Uri "http://localhost:5002/api/deliveries/$($pkg2.trackingNumber)/pickup" -Method Post | Out-Null
Write-Host "Kurier odebrał paczkę 2."

$failBody = @{ reason = "Odbiorca nieobecny pod adresem" } | ConvertTo-Json
for ($i = 1; $i -le 3; $i++) {
    $res = Invoke-RestMethod -Uri "http://localhost:5002/api/deliveries/$($pkg2.trackingNumber)/fail" -Method Post -Body $failBody -ContentType "application/json"
    Write-Host "Nieudana próba $i/3 -> status u Kuriera: $($res.status)"
    Start-Sleep -Seconds 1
}

Start-Sleep -Seconds 2

# 3.Sprawdzenie u Odbiorcy i Nadawcy (domknięcie pętli)
$track2 = Invoke-RestMethod -Uri "http://localhost:5003/api/tracking/$($pkg2.trackingNumber)" -Method Get
Write-Host "Status u Odbiorcy (paczka 2): $($track2.currentStatus) (liczba zdarzeń w historii: $($track2.history.Count))" -ForegroundColor Yellow

$allSender = Invoke-RestMethod -Uri "http://localhost:5001/api/shipments" -Method Get
$senderPkg2 = $allSender | Where-Object { $_.trackingNumber -eq $pkg2.trackingNumber }
Write-Host "Status u Nadawcy (paczka 2): $($senderPkg2.status) (zaktualizowany automatycznie przez Kafkę!)" -ForegroundColor Magenta