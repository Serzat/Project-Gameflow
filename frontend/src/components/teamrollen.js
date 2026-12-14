// De drie rollen binnen een team. "waarde" is wat de backend opslaat (TeamRollen.cs).
export const TEAMROLLEN = [
  {
    waarde: "manager",
    label: "Resort manager",
    icoon: "profiel",
    uitleg: "Bewaakt de koers van het team en keurt de keuzes goed.",
  },
  {
    waarde: "finance",
    label: "Finance & Operations",
    icoon: "tag",
    uitleg: "Prijs, investeringen, duurzaamheid en onderhoud.",
  },
  {
    waarde: "people",
    label: "People & Experience",
    icoon: "taart",
    uitleg: "Personeel, marketing en de gasten.",
  },
];

// De naam van een rol voor op het scherm ("" als er nog geen rol is)
export const teamRolLabel = (waarde) =>
  TEAMROLLEN.find((r) => r.waarde === waarde)?.label ?? "";
