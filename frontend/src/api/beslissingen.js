import { apiRequest, ApiError } from "./client";

// Zet een fout van de backend om in een duidelijke melding
function foutMelding(err, standaard) {
  if (err instanceof ApiError && err.status === 400) {
    // Bijv. "Je zit nog niet in een team." of "Sla eerst standaard beslissingen op..."
    return err.details?.message ?? standaard;
  }
  if (err instanceof ApiError && err.status === 401) {
    return "Je bent niet meer ingelogd. Log opnieuw in.";
  }
  if (err instanceof ApiError && err.status === 403) {
    return "Alleen spelers kunnen beslissingen opslaan.";
  }
  return standaard;
}

// Standaard beslissingen opslaan. Team en ronde bepaalt de backend zelf.
export async function slaBeslissingenOp(beslissingen) {
  try {
    return await apiRequest("/Beslissingen", { method: "POST", body: beslissingen });
  } catch (err) {
    throw new Error(foutMelding(err, "De beslissingen konden niet worden opgeslagen."), { cause: err });
  }
}

// Extra beslissingen opslaan (kan pas na de standaard beslissingen)
export async function slaExtraBeslissingenOp(extra) {
  try {
    return await apiRequest("/Extrabeslissingen", { method: "POST", body: extra });
  } catch (err) {
    throw new Error(foutMelding(err, "De extra beslissingen konden niet worden opgeslagen."), { cause: err });
  }
}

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