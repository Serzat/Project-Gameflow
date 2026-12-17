# Gameflow – Resort Management

Site: https://ca-gameflow-web.purpleforest-80a6dee6.germanywestcentral.azurecontainerapps.io/

Gameflow is een bedrijfssimulatie voor het semester SE3 van De Haagse Hogeschool. Teams beheren een resort (beach, winter, cruise of city) en nemen per ronde beslissingen over prijs, marketing, personeel, investeringen en duurzaamheid. Een spelbegeleider maakt de competitie aan en volgt de teams.

## Techniek

| Onderdeel | Techniek |
|---|---|
| Frontend | React + Vite, React Router (`frontend/`) |
| Backend | ASP.NET Core Web API, .NET 10 (`backend/Gameflow.Api/`) |
| Database | SQL Server via Entity Framework Core |
| Tests | xUnit met een InMemory-database (`backend/GameflowTests/`) |

## Starten

1. Zorg dat SQL Server draait en dat de connection string in `backend/Gameflow.Api/appsettings.json` klopt.
2. Maak de database aan:
   ```
   cd backend/Gameflow.Api
   dotnet ef database update
   ```
3. Start de backend vanuit de hoofdmap:
   ```
   dotnet run --project backend/Gameflow.Api
   ```
4. Start de frontend (zie ook `frontend/README.md`):
   ```
   cd frontend
   npm install
   npm run dev
   ```
5. Open `http://localhost:5173`.

## Starten met Docker

Alles in één keer (database, API en website), zonder SQL Server of .NET op je laptop:

1. Kopieer `.env.example` naar `.env` en vul de wachtwoorden in.
2. Start alles:
   ```
   docker compose up --build
   ```
3. Open `http://localhost:8080`. De database wordt bij het opstarten automatisch bijgewerkt.

## Online (Microsoft Azure)

Bij elke push naar `main` zet `.github/workflows/deploy.yml` Gameflow online:

1. De API- en frontend-image worden gebouwd en naar Azure Container Registry gestuurd.
2. De migraties worden met een migratiebundle op de Azure SQL-database uitgevoerd.
3. Azure Container Apps start de nieuwe versie. De website stuurt `/api` via nginx door naar de API.

Controleren of de API draait: `/api/health`.

## Tests draaien

```
cd backend
dotnet test
```

## Werkwijze met Git

- `main` bevat alleen stabiele, geteste versies.
- `Test-Developer` is de gezamenlijke ontwikkelbranch.
- Nieuwe functionaliteit bouw je op een eigen feature-branch met een duidelijke naam en gaat via een pull request naar `Test-Developer`.
