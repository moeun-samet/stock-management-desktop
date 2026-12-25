# stock-management-desktop

C# WPF Desktop Application (.NET 10) frontend for the Stock Management System.

## Tech Stack
- **UI Framework:** WPF (.NET 10 Windows, C#)
- **API Client:** `HttpClient` + `System.Text.Json` with JWT Bearer authentication
- **Backend:** Connects to [stock-management-back](https://github.com/moeun-samet/stock-management-back) (`http://localhost:5185`)

## Features
- Sign In with JWT authentication
- Dashboard KPIs & Recent Stock Movements
- Branch Management
- Products & Catalog Management
- Inventory & Stock Movements (`In`, `Out`, `Adjust`)
- Purchasing (Suppliers & Purchase Orders)
- Notifications & Low Stock Alerts

## Run
1. Make sure `stock-management-back` is running on `http://localhost:5185`.
2. Run:
   ```powershell
   dotnet run --project StockManagement.Desktop.csproj
   ```
3. Default login: `admin` / `Admin@123`
