# Set-SriLankaHolidays.ps1
# PowerShell script to set the HOLIDAYS environment variable for testing

$holidays = @'
[{"date":"2026-01-15","countryCode":"LK","name":"Thai Pongal"},{"date":"2026-02-04","countryCode":"LK","name":"Independence Day"},{"date":"2026-02-15","countryCode":"LK","name":"Maha Shivaratri"},{"date":"2026-03-02","countryCode":"LK","name":"Medin Poya"},{"date":"2026-03-21","countryCode":"LK","name":"Eid-ul-Fitr (Ramazan Festival Day)"},{"date":"2026-04-03","countryCode":"LK","name":"Good Friday"},{"date":"2026-04-13","countryCode":"LK","name":"Sinhala and Tamil New Year Eve"},{"date":"2026-04-14","countryCode":"LK","name":"Sinhala and Tamil New Year Day"},{"date":"2026-05-01","countryCode":"LK","name":"Vesak Poya & May Day"},{"date":"2026-05-02","countryCode":"LK","name":"Day Following Vesak Poya"},{"date":"2026-05-28","countryCode":"LK","name":"Eid al-Adha (Hajj Festival Day)"},{"date":"2026-05-30","countryCode":"LK","name":"Adhi Poson Poya"},{"date":"2026-06-29","countryCode":"LK","name":"Poson Poya"},{"date":"2026-07-29","countryCode":"LK","name":"Esala Poya"},{"date":"2026-08-26","countryCode":"LK","name":"Milad-un-Nabi"},{"date":"2026-08-27","countryCode":"LK","name":"Nikini Poya"},{"date":"2026-09-26","countryCode":"LK","name":"Binara Poya"},{"date":"2026-10-25","countryCode":"LK","name":"Vap Poya"},{"date":"2026-11-08","countryCode":"LK","name":"Deepavali"},{"date":"2026-11-24","countryCode":"LK","name":"Il Poya"},{"date":"2026-12-23","countryCode":"LK","name":"Unduvap Poya"},{"date":"2026-12-25","countryCode":"LK","name":"Christmas Day"}]
'@

# Set the environment variable for this session
$env:HOLIDAYS = $holidays

Write-Host "✓ HOLIDAYS environment variable set for current PowerShell session" -ForegroundColor Green
Write-Host ""
Write-Host "Number of holidays configured: 22" -ForegroundColor Cyan
Write-Host "Country: Sri Lanka (LK)" -ForegroundColor Cyan
Write-Host "Year: 2026" -ForegroundColor Cyan
Write-Host ""
Write-Host "To verify the variable is set, you can run:" -ForegroundColor Yellow
Write-Host "  `$env:HOLIDAYS | ConvertFrom-Json | Select-Object date, name | Format-Table" -ForegroundColor Gray
Write-Host ""
Write-Host "Now you can start the application with:" -ForegroundColor Yellow
Write-Host "  dotnet run" -ForegroundColor Gray
Write-Host ""
Write-Host "Note: This environment variable is only set for this PowerShell session." -ForegroundColor DarkYellow
Write-Host "      If you close this terminal, the variable will be lost." -ForegroundColor DarkYellow
