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

// Resort manager: een ingediend onderdeel goedkeuren
export async function keurOnderdeelGoed(onderdeel) {
  try {
    return await apiRequest(`/teambeslissingen/${onderdeel}/goedkeuren`, { method: "POST" });
  } catch (err) {
    throw new Error(foutMelding(err, "Het onderdeel kon niet worden goedgekeurd."), { cause: err });
  }
}

// Resort manager: een onderdeel terugsturen, met een reden
export async function stuurOnderdeelTerug(onderdeel, reden) {
  try {
    return await apiRequest(`/teambeslissingen/${onderdeel}/terugsturen`, { method: "POST", body: { reden } });
  } catch (err) {
    // Bij een te korte reden stuurt de validatie "errors" mee in plaats van "message"
    const validatie = err instanceof ApiError ? Object.values(err.details?.errors ?? {})[0]?.[0] : null;
    throw new Error(validatie ?? foutMelding(err, "Het onderdeel kon niet worden teruggestuurd."), { cause: err });
  }
}

// Resort manager: de strategische notitie voor deze ronde opslaan
export async function slaNotitieOp(notitie) {
  try {
    return await apiRequest("/teambeslissingen/notitie", { method: "PUT", body: { notitie } });
  } catch (err) {
    const validatie = err instanceof ApiError ? Object.values(err.details?.errors ?? {})[0]?.[0] : null;
    throw new Error(validatie ?? foutMelding(err, "De notitie kon niet worden opgeslagen."), { cause: err });
  }
}

// Resort manager: het budget verdelen over Finance en People ("70/30", "50/50" of "30/70") en vrijgeven.
// Daarna mogen Finance en People opslaan en ligt de verdeling vast voor deze ronde.
export async function geefBudgetVrij(budgetVerdeling) {
  try {
    return await apiRequest("/teambeslissingen/budget/vrijgeven", { method: "POST", body: { budgetVerdeling } });
  } catch (err) {
    const validatie = err instanceof ApiError ? Object.values(err.details?.errors ?? {})[0]?.[0] : null;
    throw new Error(validatie ?? foutMelding(err, "Het budget kon niet worden vrijgegeven."), { cause: err });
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
