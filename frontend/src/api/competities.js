import { apiRequest } from "./client";

// Gebruik dezelfde API-client en sessiecookie als de andere schermen.
export const getCompetitieOpties = () => apiRequest("/competities/opties");
export const getCompetities = () => apiRequest("/competities");
export const maakCompetitie = (body) => apiRequest("/competities", { method: "POST", body });
export const getRondes = (id) => apiRequest(`/competities/${id}/rondes`);
export const getTeams = (id) => apiRequest(`/competities/${id}/teams`);
export const startRonde = (id, nummer, { versnel = false } = {}) =>
    apiRequest(`/competities/${id}/rondes/${nummer}/start${versnel ? "?versnel=true" : ""}`, { method: "POST" });
export const sluitCompetitieAf = (id) => apiRequest(`/competities/${id}/afsluiten`, { method: "POST" });