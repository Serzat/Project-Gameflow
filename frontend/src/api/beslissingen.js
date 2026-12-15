import { apiRequest, ApiError } from "./client";

// Spelers slaan hun beslissingen op per onderdeel en per rol: zie api/teambeslissingen.js

// Voor de begeleider: per team de beslissingen van één ronde
export async function getBeslissingenOverzicht(ronde, signal) {
  try {
    return await apiRequest(`/Beslissingen?ronde=${ronde}`, { signal });
  } catch (err) {
    if (err.name === "AbortError") throw err;
    if (err instanceof ApiError && err.status === 403) {
      throw new Error("Alleen de spelbegeleider kan dit overzicht bekijken.", { cause: err });
    }
    if (err instanceof ApiError && err.status === 401) {
      throw new Error("Je bent niet ingelogd. Log opnieuw in.", { cause: err });
    }
    throw new Error("De beslissingen konden niet worden geladen.", { cause: err });
  }
}