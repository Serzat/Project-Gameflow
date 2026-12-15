import { apiRequest, ApiError } from "./client";

// Per resorttype: hoeveel spelers zitten er al in, is het team vol,
// en welke rollen zijn al gekozen (bezetteRollen)?
export const getTeams = (signal) => apiRequest("/auth/teams", { signal });

// De ingelogde speler kiest een team en een rol (kan maar één keer)
export async function kiesTeam(team, teamRol) {
  try {
    return await apiRequest("/auth/team", {
      method: "PUT",
      body: { team, teamRol },
    });
  } catch (err) {
    if (err instanceof ApiError && err.status === 409) {
      // De backend stuurt een duidelijke melding mee,
      // bijv. "Dit team is vol." of "Deze rol is in dit team al gekozen."
      throw new Error(err.details?.message ?? "Dit team kan niet gekozen worden.", { cause: err });
    }
    if (err instanceof ApiError && err.status === 401) {
      throw new Error("Je bent niet meer ingelogd. Log opnieuw in.", { cause: err });
    }
    if (err instanceof ApiError && err.status === 403) {
      throw new Error("Alleen spelers kunnen een team kiezen.", { cause: err });
    }
    throw new Error("Het team kon niet worden opgeslagen.", { cause: err });
  }
}