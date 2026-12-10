# Gameflow – frontend

React-frontend (Vite + React Router) van het spel Gameflow / Resort Management.

## Starten

1. Start eerst de backend vanuit de hoofdmap van de repository:
   ```
   dotnet run --project backend/Gameflow.Api
   ```
   De API draait dan op `http://localhost:5063`.
2. Start daarna de frontend:
   ```
   cd frontend
   npm install
   npm run dev
   ```
3. Open `http://localhost:5173` in de browser.

Alle verzoeken naar `/api` worden door de Vite-proxy (`vite.config.js`) doorgestuurd naar de backend, zodat inloggen met cookies werkt.

## Overige commando's

- `npm run build` – maakt een productieversie in `dist/`
- `npm run lint` – controleert de code met ESLint

## Mappen

- `src/pages` – één bestand per scherm (login, startprofiel, beslissingen, feedback, ranglijst, …)
- `src/components` – gedeelde onderdelen zoals de layout en het menu
- `src/api` – functies die de backend aanroepen
