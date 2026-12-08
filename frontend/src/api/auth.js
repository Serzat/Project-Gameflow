import { apiRequest, ApiError } from "./client";

// Inloggen via Identity; de backend zet daarna een sessiecookie
export async function login(email, password) {
  try {
    await apiRequest("/auth/login?useCookies=true", {
      method: "POST",
      body: { email, password },
    });
  } catch (err) {
    if (err instanceof ApiError && err.status === 401) {
      throw new Error("Je e-mailadres of wachtwoord klopt niet.", { cause: err });
    }
    throw new Error("Er ging iets mis. Probeer het opnieuw.", { cause: err });
  }
}

// Registreren met gebruikersnaam (ons eigen endpoint).
// Het team kies je later, op het startscherm.
export async function signup(username, email, password) {
  try {
    return await apiRequest("/auth/signup", {
      method: "POST",
      body: { username, email, password },
    });
  } catch (err) {
    if (err instanceof ApiError && err.status === 400) {
      const errors = err.details?.errors ?? {};
      if (errors.DuplicateUserName || errors.DuplicateEmail) {
        throw new Error("Er bestaat al een account met dit e-mailadres.", { cause: err });
      }
      throw new Error("Controleer je gegevens en probeer het opnieuw.", { cause: err });
    }
    throw new Error("Er ging iets mis. Probeer het opnieuw.", { cause: err });
  }
}

// Wie is er ingelogd? (gebruikt de cookie)
export const getMe = () => apiRequest("/auth/me");

// Uitloggen
export const logout = () => apiRequest("/auth/logout", { method: "POST" });