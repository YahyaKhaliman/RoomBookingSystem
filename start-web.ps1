$env:Path += ";C:\Program Files (x86)\dotnet"
Write-Host "🌐 Menjalankan RoomBooking Frontend Web UI (Port 5001)..." -ForegroundColor Green
& "C:\Program Files (x86)\dotnet\dotnet.exe" watch --project src/RoomBooking.Web/RoomBooking.Web.csproj --urls "http://localhost:5001"
