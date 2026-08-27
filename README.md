# 🏢 Room Booking System (Sistem Manajemen Reservasi Ruangan)

RoomBookingSystem/
├── src/
│ ├── RoomBooking.Core/ # Domain Entities & Business Rules
│ ├── RoomBooking.Infrastructure/ # Data Access (DbContext, EF Core, Indexing)
│ ├── RoomBooking.Api/ # RESTful Web API Controller Layer
│ └── RoomBooking.Web/ # Web Client (ASP.NET Core Razor Pages + TailwindCSS)

````

## Relasi Antar Tabel (Database ERD)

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
        datetime CreatedAt "Default CURRENT_TIMESTAMP"
    }

    USERS {
        int UserId PK "Auto Increment"
        string Email "Max 150, Unique Index"
        string Role "Admin / User"
        int DepartmentId FK "References Departments"
        datetime CreatedAt "Default CURRENT_TIMESTAMP"
    }

    ROOMS {
        int RoomId PK "Auto Increment"
        string RoomName "Max 100, Not Null"
        int Capacity "Not Null"
        text Facilities "Daftar fasilitas dipisahkan koma"
        datetime CreatedAt "Default CURRENT_TIMESTAMP"
    }

    BOOKINGS {
        int BookingId PK "Auto Increment"
        string BookingCode "Max 50, Unique (BKG-YYYYMM-XXXX)"
        datetime StartTime "Not Null"
        datetime EndTime "Not Null"
        string Status "Pending / Approved / Rejected / Cancelled"
        int RoomId FK "References Rooms"
        int UserId FK "References Users"
        int DepartmentId FK "References Departments"
        datetime CreatedAt "Default CURRENT_TIMESTAMP"
    }
````

## 🔌 Dokumentasi API / Endpoint Backend

### 1. Autentikasi (`/api/v1/auth`)

| HTTP Method | Endpoint      | Deskripsi                                                             |         Status Code          |
| :---------- | :------------ | :-------------------------------------------------------------------- | :--------------------------: |
| `POST`      | `/auth/login` | Memvalidasi login email & password. Mengembalikan data profil & role. | `200 OK`, `401 Unauthorized` |
| `GET`       | `/auth/me`    | Mengambil data sesi pengguna aktif berdasarkan parameter ID.          |  `200 OK`, `404 Not Found`   |

### 2. Reservasi & Kalender (`/api/v1/bookings`)

| HTTP Method | Endpoint                | Query Param / Payload                                  | Deskripsi                                                                                                                   |
| :---------- | :---------------------- | :----------------------------------------------------- | :-------------------------------------------------------------------------------------------------------------------------- |
| `GET`       | `/bookings/calendar`    | `?month=&year=&roomId=&status=&userId=`                | Mengambil jadwal reservasi bulanan untuk FullCalendar & agenda hari ini.                                                    |
| `POST`      | `/bookings`             | `{ roomId, userId, departmentId, startTime, endTime }` | Mengajukan booking baru. Sistem memvalidasi tabrakan jadwal (_collision check_). Mengembalikan `409 Conflict` jika bentrok. |
| `PUT`       | `/bookings/{id}/status` | `{ status: "Approved" / "Rejected" }`                  | Mengubah status persetujuan booking (khusus Admin/Approver).                                                                |

### 3. Dashboard Ringkasan (`/api/v1/dashboard`)

| HTTP Method | Endpoint                  | Deskripsi                                                                                                                                       |
| :---------- | :------------------------ | :---------------------------------------------------------------------------------------------------------------------------------------------- |
| `GET`       | `/dashboard/summary`      | Mengambil angka statistik: Total Booking, Menunggu Persetujuan, Booking Hari Ini, dan Total Ruangan. Serta data chart pemesanan per departemen. |
| `GET`       | `/dashboard/rooms-status` | Mengambil status operasional seluruh ruangan hari ini (Sedang Digunakan / Ada Jadwal / Tersedia).                                               |

### 4. Katalog Ruangan (`/api/v1/rooms`)

| HTTP Method | Endpoint      | Payload                              | Deskripsi                                                       |
| :---------- | :------------ | :----------------------------------- | :-------------------------------------------------------------- |
| `GET`       | `/rooms`      | —                                    | Mengambil seluruh daftar ruangan beserta fasilitas & kapasitas. |
| `GET`       | `/rooms/{id}` | —                                    | Mengambil detail 1 ruangan berdasarkan ID.                      |
| `POST`      | `/rooms`      | `{ roomName, capacity, facilities }` | Menambahkan ruangan baru (Admin).                               |
| `PUT`       | `/rooms/{id}` | `{ roomName, capacity, facilities }` | Memperbarui data ruangan & fasilitas (Admin).                   |
| `DELETE`    | `/rooms/{id}` | —                                    | Menghapus ruangan dari database (Admin).                        |

### 5. Manajemen Pengguna & Departemen (`/api/v1/users`)

| HTTP Method | Endpoint             | Payload                                   | Deskripsi                                                 |
| :---------- | :------------------- | :---------------------------------------- | :-------------------------------------------------------- |
| `GET`       | `/users`             | —                                         | Mengambil seluruh daftar user beserta departemen & peran. |
| `GET`       | `/users/departments` | —                                         | Mengambil daftar master departemen.                       |
| `POST`      | `/users`             | `{ email, password, role, departmentId }` | Menambahkan akun pengguna baru (Admin).                   |
| `DELETE`    | `/users/{id}`        | —                                         | Menghapus akun pengguna (Admin).                          |

### 6. Laporan & Ekspor Spreadsheet (`/api/v1/reports`)

| HTTP Method | Endpoint                |     Format File     | Deskripsi                                                                                                                         |
| :---------- | :---------------------- | :-----------------: | :-------------------------------------------------------------------------------------------------------------------------------- |
| `GET`       | `/reports/export/excel` | `.xlsx` (ClosedXML) | Menghasilkan dan men-download file Microsoft Excel resmi dengan _Merge & Center Header_, pewarnaan status, dan _Auto-fit Column_. |

---

## 🖥️ Tampilan Layar & Penjelasan Modul (Frontend)

### 1. 📊 Dashboard Utama (`/`)

- **Kartu Statistik:** Ringkasan cepat total booking, antrean persetujuan, agenda aktif hari ini, dan jumlah ruangan.
- **Grafik Pemesanan Departemen:** Visualisasi Chart.js interaktif untuk mengetahui departemen paling aktif.
- **Status Ruangan Hari Ini:** Menampilkan status _real-time_ setiap ruangan (🔵 Sedang Digunakan, 🟡 X Jadwal Terdaftar, 🟢 Tersedia/Kosong) lengkap dengan baris sesi jam yang sedang berjalan.

### 2. 📅 Kalender Interaktif (`/Calendar`)

- **Tampilan Bulanan Terstandar:** Menampilkan jadwal reservasi dengan palet warna sesuai spesifikasi (🟢 _Approved/Terkunci_, 🟡 _Pending/Diblokir_, 🔴 _Rejected/Tersedia_).
- **Filter "Jadwal Saya":** Tombol checkbox terintegrasi pada toolbar bulan untuk memfilter jadwal milik user yang login.
- **Panel "Agenda Hari Ini":** Mengelompokkan jadwal per ruangan hari ini lengkap dengan badge kapasitas dan rincian waktu.
- **Modal Detail Reservasi:** Menampilkan rincian pemohon, departemen, estimasi durasi, dan penjelasan status jadwal.

### 3. ✍️ Form Pengajuan Booking Room (`/NewBooking`)

- **Identitas Pemohon Adaptif:**
  - _User Biasa:_ Terkunci otomatis atas nama akun yang sedang login.
  - _Role Admin:_ Menyediakan dropdown pemohon untuk mengajukan reservasi atas nama pengguna lain.
- **Kalkulator Durasi Instan:** Menghitung jam & menit secara otomatis saat tanggal dan jam dipilih.
- **Deteksi Tabrakan Cerdas:** Memberikan peringatan instan jika waktu yang dipilih bertabrakan dengan jadwal terdaftar.
- **Modal Konfirmasi Ringkasan:** Memunculkan pop-up konfirmasi ringkasan data sebelum dikirimkan ke server.

### 4. 🏢 Katalog Ruangan (`/Rooms`)

- **Kartu Ruangan Industrial:** Menampilkan nama ruangan, kapasitas orang, dan daftar fasilitas.
- **List Chip Fasilitas Interaktif:** Form modal tambah/edit ruangan menggunakan tag chip builder dengan tombol hapus `×` dan tombol preset cepat (_TV 65 Inch_, _AC_, _Whiteboard_, _Proyektor_, _Sound System_).
- **Hak Akses Admin:** Tombol aksi Edit dan Hapus hanya tampil jika login sebagai `Admin`.

### 5. ✅ Pusat Persetujuan (`/Approvals`)

- Khusus diakses oleh `Admin`
- **Filter Tab:** Memilah antrean reservasi berdasarkan tab _Semua_, _Pending_, _Disetujui_, atau _Ditolak_.
- **Aksi Persetujuan 1-Klik:** Tombol Setujui (_Approved_) dan Tolak (_Rejected_) dengan validasi anti-bentrok.
- **Tombol Export Excel:** Mengunduh file spreadsheet `.xlsx` asli dengan judul tabel rapi dan pewarnaan status otomatis.

### 6. 👥 Manajemen Pengguna (`/UserManagement`)

- Khusus diakses oleh `Admin` untuk mengelola akun pengguna, mengatur peran (_Admin_ vs _User_), dan menetapkan departemen.
