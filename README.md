# Gameflow – Resort Management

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

## Tests draaien

```
cd backend
dotnet test
```

## Werkwijze met Git

- `main` bevat alleen stabiele, geteste versies.
- `Test-Developer` is de gezamenlijke ontwikkelbranch.
- Nieuwe functionaliteit bouw je op een eigen feature-branch met een duidelijke naam en gaat via een pull request naar `Test-Developer`.
