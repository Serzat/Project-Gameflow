import { apiRequest } from "./client";

// Gebruik dezelfde API-client en sessiecookie als de andere schermen.
export const getCompetitieOpties = () => apiRequest("/competities/opties");
export const getCompetities = () => apiRequest("/competities");
export const maakCompetitie = (body) => apiRequest("/competities", { method: "POST", body });
export const getRondes = (id) => apiRequest(`/competities/${id}/rondes`);
export const getTeams = (id) => apiRequest(`/competities/${id}/teams`);
export const startRonde = (id, nummer) => apiRequest(`/competities/${id}/rondes/${nummer}/start`, { method: "POST" });
// Een lopende ronde direct stoppen; de volgende ronde start de begeleider daarna zelf
export const stopRonde = (id, nummer) => apiRequest(`/competities/${id}/rondes/${nummer}/stoppen`, { method: "POST" });
export const sluitCompetitieAf = (id) => apiRequest(`/competities/${id}/afsluiten`, { method: "POST" });