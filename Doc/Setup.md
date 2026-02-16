# Card Optimizer Setup Guide

## Prerequisites

Before running the Card Optimizer application, ensure you have the following installed:

- **.NET 9.0 SDK** or later ([Download](https://dotnet.microsoft.com/download))
- **SQL Server LocalDB** (included with Visual Studio or install standalone)
- **Git** (for version control)
- A modern web browser (Chrome, Edge, Firefox, Safari)

## Installation Steps

### 1. Clone or Download the Repository

If using Git:
```bash
git clone <repository-url>
cd CardOptimizer
```

Or download and extract the project ZIP file.

### 2. Verify .NET Installation

Check your .NET version:
```bash
dotnet --version
```

Expected output: `9.0.xxx` or higher

### 3. Restore NuGet Packages

Navigate to the project directory and restore dependencies:
```bash
cd CardOptimizer
dotnet restore
```

This will download:
- Entity Framework Core 9.0
- Microsoft Playwright
- Other required packages

### 4. Apply Database Migrations

Create the database and seed initial data:
```bash
dotnet ef database update
```

This will:
- Create `CardOptimizerDb` in SQL Server LocalDB
- Create tables: Banks, CreditCards, RewardCategories
- Seed Chase bank and 4 credit cards with reward data

**Database Location**: `C:\Users\<YourUsername>\CardOptimizerDb.mdf`

## Running the Application

### Development Mode

1. **Start the application**:
   ```bash
   dotnet run
   ```

2. **Open your browser** to the URL shown in the console:
   - Usually: `https://localhost:5001` or `http://localhost:5000`
   - Or the URL displayed in the terminal output

3. **The app will automatically open** (if configured in `launchSettings.json`)

### Using Visual Studio

1. Open `CardOptimizer.sln` in Visual Studio
2. Press **F5** or click the "Play" button
3. The browser will launch automatically

### Using Visual Studio Code

1. Open the project folder in VS Code
2. Press **F5** or use the Run and Debug panel
3. Select ".NET Core Launch (web)" configuration

## First-Time Usage

### 1. Add Your Credit Cards

- Navigate to **"My Cards"** page
- Click on bank dropdown and select "Chase"
- Select a credit card from the dropdown
- Click "Add Card"
- Repeat for all your cards

### 2. Get Recommendations

- Go to **Home** page
- Select a purchase category (Gas, Grocery, Dining, etc.)
- Click **"Find Best Card"**
- See which card gives the best rewards!

### 3. Save Your Profile (Optional)

- Go to **Profile** page
- Click **"Download Profile"**
- Save the JSON file
- Upload it later to restore your cards

## Troubleshooting

### Database Connection Issues

If you see database connection errors:

1. **Verify LocalDB is installed**:
   ```bash
   sqllocaldb info
   ```

2. **Start LocalDB instance**:
   ```bash
   sqllocaldb start mssqllocaldb
   ```

3. **Re-run migrations**:
   ```bash
   dotnet ef database update
   ```

### Port Already in Use

If the default port is in use:

1. Edit `Properties/launchSettings.json`
2. Change the port numbers in `applicationUrl`
3. Save and run again

### Build Errors

If you encounter build errors:

1. **Clean the solution**:
   ```bash
   dotnet clean
   ```

2. **Restore packages**:
   ```bash
   dotnet restore
   ```

3. **Rebuild**:
   ```bash
   dotnet build
   ```

### EF Core Tools Not Found

If `dotnet ef` command is not recognized:

```bash
dotnet tool install --global dotnet-ef
```

## Configuration

### Connection String

Located in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=CardOptimizerDb;Trusted_Connection=true;MultipleActiveResultSets=true"
  }
}
```

Modify if using a different SQL Server instance.

### Session Timeout

Default session timeout is 30 minutes. Change in `Program.cs`:

```csharp
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Change here
});
```

## Production Deployment

### Publishing the Application

Create a production build:

```bash
dotnet publish -c Release -o ./publish
```

The compiled application will be in the `./publish` folder.

### Database for Production

For production, consider using:
- Azure SQL Database
- SQL Server (full version)
- PostgreSQL (with Npgsql provider)

Update connection string in `appsettings.Production.json`.

## Development Workflow

### Adding New Cards

1. Update seed data in `Data/ApplicationDbContext.cs`
2. Create a new migration:
   ```bash
   dotnet ef migrations add AddNewCards
   ```
3. Apply migration:
   ```bash
   dotnet ef database update
   ```

### Modifying Database Schema

1. Update entity models in `Models/` folder
2. Generate migration:
   ```bash
   dotnet ef migrations add <MigrationName>
   ```
3. Review generated migration in `Migrations/` folder
4. Apply to database:
   ```bash
   dotnet ef database update
   ```

### Running Tests (Future)

When tests are added:
```bash
dotnet test
```

## Quick Reference Commands

| Command | Description |
|---------|-------------|
| `dotnet run` | Run the application |
| `dotnet build` | Build the project |
| `dotnet clean` | Clean build outputs |
| `dotnet restore` | Restore NuGet packages |
| `dotnet ef database update` | Apply migrations |
| `dotnet ef migrations add <Name>` | Create new migration |
| `dotnet watch run` | Run with hot reload |

## Getting Help

- Check the main [README.md](../README.md) for project overview
- Review [implementation_plan.txt](../../implementation_plan.txt) for architecture details
- Open an issue in the repository for bugs or feature requests

---

**Version**: 1.0  
**Last Updated**: February 2026
