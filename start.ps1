$env:Path += ";C:\Program Files (x86)\dotnet"
Write-Host "🚀 Menjalankan RoomBooking API (Hot Reload Aktif)..." -ForegroundColor Cyan
& "C:\Program Files (x86)\dotnet\dotnet.exe" watch --project src/RoomBooking.Api/RoomBooking.Api.csproj --urls "http://localhost:5000"
