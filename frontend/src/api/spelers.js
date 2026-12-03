import { apiRequest, ApiError } from "./client";

// Alle spelers met hun team (alleen voor de spelbegeleider)
export const getSpelers = (signal) => apiRequest("/auth/spelers", { signal });

// De spelbegeleider haalt een speler uit zijn team
export async function verwijderUitTeam(id) {
  try {
    return await apiRequest(`/auth/spelers/${id}/team`, { method: "DELETE" });
  } catch (err) {
    if (err instanceof ApiError && err.status === 404) {
      throw new Error("Deze speler bestaat niet meer.", { cause: err });
    }
    if (err instanceof ApiError && err.status === 403) {
      throw new Error("Alleen de spelbegeleider mag spelers uit een team halen.", { cause: err });
    }
    throw new Error("De speler kon niet uit het team worden gehaald.", { cause: err });
  }
}