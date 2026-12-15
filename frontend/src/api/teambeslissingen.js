import { apiRequest, ApiError } from "./client";

// Zet een fout van de backend om in een duidelijke melding
function foutMelding(err, standaard) {
  if (err instanceof ApiError && err.status === 401) {
    return "Je bent niet meer ingelogd. Log opnieuw in.";
  }
  // 400 (ongeldig/budget/geen ronde), 403 (niet jouw rol) en 409 (al ingediend)
  // sturen allemaal een melding mee in "message"
  if (err instanceof ApiError && [400, 403, 409].includes(err.status)) {
    return err.details?.message ?? standaard;
  }
  return standaard;
}

// De keuzes, statussen en teamleden van mijn team in de huidige ronde
export async function getTeamBeslissingen(signal) {
  try {
    return await apiRequest("/teambeslissingen", { signal });
  } catch (err) {
    if (err.name === "AbortError") throw err;
    throw new Error(foutMelding(err, "De beslissingen van je team konden niet worden geladen."), { cause: err });
  }
}

// Een onderdeel ("finance" of "people") opslaan als concept
export async function slaOnderdeelOp(onderdeel, keuzes) {
  try {
    return await apiRequest(`/teambeslissingen/${onderdeel}`, { method: "PUT", body: keuzes });
  } catch (err) {
    throw new Error(foutMelding(err, "Je keuzes konden niet worden opgeslagen."), { cause: err });
  }
}

// Een onderdeel indienen (daarna ligt het vast)
export async function dienOnderdeelIn(onderdeel) {
  try {
    return await apiRequest(`/teambeslissingen/${onderdeel}/indienen`, { method: "POST" });
  } catch (err) {
    throw new Error(foutMelding(err, "Je onderdeel kon niet worden ingediend."), { cause: err });
  }
}
