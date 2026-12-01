import { apiRequest, ApiError } from "./client";

// Haalt het startscherm op: de competitie en de teams met het aantal spelers.
export async function getStartscherm(signal) {
  try {
    return await apiRequest("/startscherm", { signal });
  } catch (err) {
    if (err.name === "AbortError") throw err;

    if (err instanceof ApiError && err.status === 401) {
      throw new Error("Log in om een team te kiezen.", { cause: err });
    }
    throw new Error("De teams konden niet worden geladen.", { cause: err });
  }
}

// De ingelogde speler neemt deel aan een team (team = beach, winter, cruise of city).
export async function neemDeel(team) {
  try {
    return await apiRequest("/startscherm/deelnemen", {
      method: "POST",
      body: { team },
    });
  } catch (err) {
    if (err instanceof ApiError && err.status === 401) {
      throw new Error("Log in om een team te kiezen.", { cause: err });
    }
    if (err instanceof ApiError && err.status === 409) {
      throw new Error("Dit team is net vol geraakt. Kies een ander team.", { cause: err });
    }
    if (err instanceof ApiError && err.status === 400) {
      throw new Error("Je zit al in een team, of dit team bestaat niet.", { cause: err });
    }
    throw new Error("Deelnemen is niet gelukt. Probeer het opnieuw.", { cause: err });
  }
}
