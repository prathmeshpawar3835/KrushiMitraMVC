# KrushiMitra — कृषिमित्र
Smart Farming, Better Earnings — शेतीचा संपूर्ण हिशोब

See `IMPLEMENTATION_PROGRESS.md` for what is really built and `FEATURE_COVERAGE.md` for the matrix.

## Run locally (SQLite, no setup)
```powershell
$env:ASPNETCORE_ENVIRONMENT="Development"; $env:Seed__DemoPassword="<choose a dev password>"
dotnet run --project src/KrushiMitra.Web --no-launch-profile --urls http://localhost:5080
```
Dev seed creates `farmer@demo.krushimitra.local`, `worker@demo.krushimitra.local`, `admin@krushimitra.local` (password = `Seed__DemoPassword`; if unset a random one is logged). Seeding of demo users **only runs in Development**.

## Test
```powershell
dotnet test
```
## Production
Set `Database__Provider=Postgres` and `ConnectionStrings__Default` via environment/secret store. Generate EF migrations first (`dotnet ef migrations add Initial -p src/KrushiMitra.Persistence -s src/KrushiMitra.Web`); production currently has no migrations and must not use `EnsureCreated`.

## Regenerate translations
Edit the table in `tools/gen-resx.ps1`, then `powershell -File tools/gen-resx.ps1`.

## Database (SQL Server)
`Database:Provider` = `SqlServer` uses EF migrations in `src/KrushiMitra.Persistence/Migrations` (applied automatically at startup). After changing an entity:
```
dotnet ef migrations add <Name> --project src/KrushiMitra.Persistence --startup-project src/KrushiMitra.Web
```
SQLite is still used by the tests; set `KM_TEST_SQLSERVER=(localdb)\MSSQLLocalDB` to run integration tests on SQL Server.
