import { apiRequest } from "./client";

export function getSpelstatus(competitieId, signal) {
  const query = competitieId == null ? "" : `?competitieId=${competitieId}`;
  return apiRequest(`/spelstatus${query}`, { signal, cache: "no-store" });
}
