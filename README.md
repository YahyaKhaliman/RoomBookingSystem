# 🏢 Room Booking System (Sistem Manajemen Reservasi Ruangan)

Sistem Reservasi Ruangan berbasis web modern yang dibangun dengan arsitektur **Clean Architecture**, menggunakan **ASP.NET Core (.NET 10)**, **Entity Framework Core**, basis data **MySQL**, antarmuka responsif **TailwindCSS**, kalender interaktif **FullCalendar**, dan generator laporan **ClosedXML**.

---

## 📑 Daftar Isi
1. [Arsitektur & Tech Stack](#-arsitektur--tech-stack)
2. [Relasi Antar Tabel (Database ERD)](#-relasi-antar-tabel-database-erd)
3. [Dokumentasi API / Endpoint Backend](#-dokumentasi-api--endpoint-backend)
4. [Tampilan Layar & Penjelasan Modul (Frontend)](#-tampilan-layar--penjelasan-modul-frontend)
5. [Panduan Menjalankan Proyek](#-panduan-menjalankan-proyek)

---

## 🏛️ Arsitektur & Tech Stack

Proyek ini mengadopsi prinsip **Clean Architecture** yang terbagi ke dalam 4 layer utama:

```
RoomBookingSystem/
├── src/
│   ├── RoomBooking.Core/            # Domain Entities & Business Rules
│   ├── RoomBooking.Infrastructure/  # Data Access (DbContext, EF Core, Indexing)
│   ├── RoomBooking.Api/             # RESTful Web API Controller Layer
│   └── RoomBooking.Web/             # Web Client (ASP.NET Core Razor Pages + TailwindCSS)
├── start.ps1                        # Script runner API Backend (Port 5000)
└── start-web.ps1                    # Script runner Web Client (Port 5001)
```

- **Backend API:** ASP.NET Core 10 Web API, Entity Framework Core 10, MySQL (Pomelo Provider), ClosedXML (.xlsx generation).
- **Frontend Web:** ASP.NET Core Razor Pages, Vanilla CSS & TailwindCSS (Design System), FullCalendar v6, Chart.js, Lucide Icons.
- **Keamanan & Performa:** Role-Based Access Control (Admin vs User), Allen's Interval Algebra Collision Detection (<200 ms), Composite Indexing.

---

## 🗄️ Relasi Antar Tabel (Database ERD)

Basis data relasional menggunakan MySQL dengan 4 entitas terhubung:

```mermaid
erDiagram
    DEPARTMENTS ||--o{ USERS : "memiliki"
    DEPARTMENTS ||--o{ BOOKINGS : "mengajukan"
    USERS ||--o{ BOOKINGS : "membuat"
    ROOMS ||--o{ BOOKINGS : "dipesan_pada"

    DEPARTMENTS {
        int DepartmentId PK "Auto Increment"
        string DepartmentName "Max 100, Not Null"
    }

    USERS {
        int UserId PK "Auto Increment"
        string Email "Max 150, Unique Index"
        string Password "Not Null"
        string Role "Admin / User"
        int DepartmentId FK "References Departments"
        datetime CreatedAt "Default CURRENT_TIMESTAMP"
    }

    ROOMS {
        int RoomId PK "Auto Increment"
        string RoomName "Max 100, Not Null"
        int Capacity "Not Null"
        text Facilities "Daftar fasilitas dipisahkan koma"
    }

    BOOKINGS {
        int BookingId PK "Auto Increment"
        string BookingCode "Max 50, Unique (BKG-YYYYMM-XXXX)"
        int RoomId FK "References Rooms"
        int UserId FK "References Users"
        int DepartmentId FK "References Departments"
        datetime StartTime "Not Null"
        datetime EndTime "Not Null"
        string Status "Pending / Approved / Rejected / Cancelled"
        datetime CreatedAt "Default CURRENT_TIMESTAMP"
    }
```

### 🔑 Karakteristik & Optimasi Indeks:
1. **`UQ_Users_Email`**: Memastikan tidak ada duplikasi akun email pengguna.
2. **`UQ_Bookings_Code`**: Menjamin keunikan nomor registrasi booking (`BKG-YYYYMM-XXXX`).
3. **`IX_Bookings_Conflict_Check`**: Indeks komposit pada `(RoomId, StartTime, EndTime, Status)` untuk mengoptimasi kueri deteksi bentrok jadwal (*Collision Query*) agar dieksekusi instan di bawah **20 ms**.
4. **Relasi `ON DELETE RESTRICT`**: Mencegah penghapusan master data (Departemen, User, Ruangan) jika masih memiliki riwayat transaksi booking aktif.

---

## 🔌 Dokumentasi API / Endpoint Backend

API berjalan pada base URL: `http://localhost:5000/api/v1`

### 1. Autentikasi (`/api/v1/auth`)
| HTTP Method | Endpoint | Deskripsi | Status Code |
| :--- | :--- | :--- | :---: |
| `POST` | `/auth/login` | Memvalidasi login email & password. Mengembalikan data profil & role. | `200 OK`, `401 Unauthorized` |
| `GET` | `/auth/me` | Mengambil data sesi pengguna aktif berdasarkan parameter ID. | `200 OK`, `404 Not Found` |

### 2. Reservasi & Kalender (`/api/v1/bookings`)
| HTTP Method | Endpoint | Query Param / Payload | Deskripsi |
| :--- | :--- | :--- | :--- |
| `GET` | `/bookings/calendar` | `?month=&year=&roomId=&status=&userId=` | Mengambil jadwal reservasi bulanan untuk FullCalendar & agenda hari ini. |
| `POST` | `/bookings` | `{ roomId, userId, departmentId, startTime, endTime }` | Mengajukan booking baru. Sistem memvalidasi tabrakan jadwal (*collision check*). Mengembalikan `409 Conflict` jika bentrok. |
| `PUT` | `/bookings/{id}/status` | `{ status: "Approved" / "Rejected" }` | Mengubah status persetujuan booking (khusus Admin/Approver). |

### 3. Dashboard Ringkasan (`/api/v1/dashboard`)
| HTTP Method | Endpoint | Deskripsi |
| :--- | :--- | :--- |
| `GET` | `/dashboard/summary` | Mengambil angka statistik: Total Booking, Menunggu Persetujuan, Booking Hari Ini, dan Total Ruangan. Serta data chart pemesanan per departemen. |
| `GET` | `/dashboard/rooms-status` | Mengambil status operasional seluruh ruangan hari ini (Sedang Digunakan / Ada Jadwal / Tersedia). |

### 4. Katalog Ruangan (`/api/v1/rooms`)
| HTTP Method | Endpoint | Payload | Deskripsi |
| :--- | :--- | :--- | :--- |
| `GET` | `/rooms` | — | Mengambil seluruh daftar ruangan beserta fasilitas & kapasitas. |
| `GET` | `/rooms/{id}` | — | Mengambil detail 1 ruangan berdasarkan ID. |
| `POST` | `/rooms` | `{ roomName, capacity, facilities }` | Menambahkan ruangan baru (Admin). |
| `PUT` | `/rooms/{id}` | `{ roomName, capacity, facilities }` | Memperbarui data ruangan & fasilitas (Admin). |
| `DELETE` | `/rooms/{id}` | — | Menghapus ruangan dari database (Admin). |

### 5. Manajemen Pengguna & Departemen (`/api/v1/users`)
| HTTP Method | Endpoint | Payload | Deskripsi |
| :--- | :--- | :--- | :--- |
| `GET` | `/users` | — | Mengambil seluruh daftar user beserta departemen & peran. |
| `GET` | `/users/departments`| — | Mengambil daftar master departemen. |
| `POST` | `/users` | `{ email, password, role, departmentId }` | Menambahkan akun pengguna baru (Admin). |
| `DELETE` | `/users/{id}` | — | Menghapus akun pengguna (Admin). |

### 6. Laporan & Ekspor Spreadsheet (`/api/v1/reports`)
| HTTP Method | Endpoint | Format File | Deskripsi |
| :--- | :--- | :---: | :--- |
| `GET` | `/reports/export/excel` | `.xlsx` (ClosedXML) | Menghasilkan dan men-download file Microsoft Excel resmi dengan *Merge & Center Header*, pewarnaan status, dan *Auto-fit Column*. |

---

## 🖥️ Tampilan Layar & Penjelasan Modul (Frontend)

Aplikasi frontend berjalan pada `http://localhost:5001` dengan antarmuka modern, responsif, dan konsisten:

### 1. 📊 Dashboard Utama (`/`)
- **Kartu Statistik:** Ringkasan cepat total booking, antrean persetujuan, agenda aktif hari ini, dan jumlah ruangan.
- **Grafik Pemesanan Departemen:** Visualisasi Chart.js interaktif untuk mengetahui departemen paling aktif.
- **Status Ruangan Hari Ini:** Menampilkan status *real-time* setiap ruangan (🔵 Sedang Digunakan, 🟡 X Jadwal Terdaftar, 🟢 Tersedia/Kosong) lengkap dengan baris sesi jam yang sedang berjalan.

### 2. 📅 Kalender Interaktif (`/Calendar`)
- **Tampilan Bulanan Terstandar:** Menampilkan jadwal reservasi dengan palet warna sesuai spesifikasi (🟢 *Approved/Terkunci*, 🟡 *Pending/Diblokir*, 🔴 *Rejected/Tersedia*).
- **Filter "Jadwal Saya":** Tombol checkbox terintegrasi pada toolbar bulan untuk memfilter jadwal milik user yang login.
- **Panel "Agenda Hari Ini":** Mengelompokkan jadwal per ruangan hari ini lengkap dengan badge kapasitas dan rincian waktu.
- **Modal Detail Reservasi:** Menampilkan rincian pemohon, departemen, estimasi durasi, dan penjelasan status jadwal.

### 3. ✍️ Form Pengajuan Booking Room (`/NewBooking`)
- **Identitas Pemohon Adaptif:** 
  - *User Biasa:* Terkunci otomatis atas nama akun yang sedang login.
  - *Role Admin:* Menyediakan dropdown pemohon untuk mengajukan reservasi atas nama pengguna lain.
- **Kalkulator Durasi Instan:** Menghitung jam & menit secara otomatis saat tanggal dan jam dipilih.
- **Deteksi Tabrakan Cerdas:** Memberikan peringatan instan jika waktu yang dipilih bertabrakan dengan jadwal terdaftar.
- **Modal Konfirmasi Ringkasan:** Memunculkan pop-up konfirmasi ringkasan data sebelum dikirimkan ke server.

### 4. 🏢 Katalog Ruangan (`/Rooms`)
- **Kartu Ruangan Industrial:** Menampilkan nama ruangan, kapasitas orang, dan daftar fasilitas.
- **List Chip Fasilitas Interaktif:** Form modal tambah/edit ruangan menggunakan tag chip builder dengan tombol hapus `×` dan tombol preset cepat (*TV 65 Inch*, *AC*, *Whiteboard*, *Proyektor*, *Sound System*).
- **Hak Akses Admin:** Tombol aksi Edit dan Hapus hanya tampil jika login sebagai `Admin`.

### 5. ✅ Pusat Persetujuan (`/Approvals`)
- **Filter Tab:** Memilah antrean reservasi berdasarkan tab *Semua*, *Pending*, *Disetujui*, atau *Ditolak*.
- **Aksi Persetujuan 1-Klik:** Tombol Setujui (*Approved*) dan Tolak (*Rejected*) dengan validasi anti-bentrok.
- **Tombol Export Excel:** Mengunduh file spreadsheet `.xlsx` asli dengan judul tabel rapi dan pewarnaan status otomatis.

### 6. 👥 Manajemen Pengguna (`/UserManagement`)
- Khusus diakses oleh `Admin` untuk mengelola akun pengguna, mengatur peran (*Admin* vs *User*), dan menetapkan departemen.

---

## 🚀 Panduan Menjalankan Proyek

### Prasyarat:
1. **.NET SDK 10.0** (atau .NET 8.0+)
2. **MySQL Server** (Database default: `room_booking_lokal`, User: `root`, Port: `3306`)

### Langkah Menjalankan:
Buka dua jendela terminal PowerShell pada folder root proyek:

**Terminal 1 — Menjalankan Backend API:**
```powershell
.\start.ps1
# Backend berjalan pada: http://localhost:5000
```

**Terminal 2 — Menjalankan Web Client Frontend:**
```powershell
.\start-web.ps1
# Frontend terbuka pada: http://localhost:5001
```

Akses sistem melalui browser di: **`http://localhost:5001`**
