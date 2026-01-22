#  ExpenseTrackers


##  Setup & Installation

### 1. Clone Repository
```bash
git clone https://github.com/Sunnylooks/ExpenseTrackers.git
cd ExpenseTrackers
```

### 2. Install Dependencies
```bash
dotnet restore
```

### 3. Setup Database
Edit `appsettings.json` dan sesuaikan connection string:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=yourdbname;User=root;Password=;"
  }
}
```

### 4. Run Migrations
```bash
dotnet ef database update
```

### 5. Run Application
```bash
dotnet run
```

Aplikasi akan berjalan di: `http://localhost:5000` atau `https://localhost:5001`
