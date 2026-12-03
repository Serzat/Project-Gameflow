// Een fout van de backend, met de statuscode erbij
export class ApiError extends Error {
  constructor(status, details) {
    super(`Request failed with status ${status}`);
    this.status = status;
    this.details = details;
  }
}

// een plek voor alle verzoeken naar de backend
export async function apiRequest(path, { body, ...options } = {}) {
  const request = {
    ...options,
    credentials: "include", // stuurt de sessiecookie mee
    headers: {
      ...(body !== undefined ? { "Content-Type": "application/json" } : {}),
      ...options.headers,
    },
    ...(body !== undefined ? { body: JSON.stringify(body) } : {}),
  };

  const response = await fetch(`/api${path}`, request);

  if (!response.ok) {
    const tekst = await response.text();
    let details = tekst || null;
    try {
      details = tekst ? JSON.parse(tekst) : null;
    } catch {
      // Een gewone tekstmelding van de backend behouden.
    }
    throw new ApiError(response.status, details);
  }

  // Sommige antwoorden zijn leeg, bijvoorbeeld login (200) en logout (204)
  const text = await response.text();
  return text ? JSON.parse(text) : null;
}