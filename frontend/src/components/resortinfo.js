// Extra uitleg per resorttype voor het introductiescherm.
// De kansen en gevaren komen uit de events in backend/Gameflow.Api/Data/Seed/events.json:
// bij elk event staat hoe hard het elk type resort raakt (1 = volledig, 0.5 = half, 0 = niet).
export const RESORT_INFO = {
  beach: {
    icoon: "🏖️",
    kleur: "#e58a24",
    sfeer: "Zon, zee en strand. Jullie gasten komen voor warmte en ontspanning.",
    kansen: [
      "Een hittegolf brengt extra gasten (+10% bezetting)",
      "Het vakantieseizoen vult jullie kamers",
    ],
    gevaren: [
      "Een storing in de airconditioning kost geld en blije gasten",
      "Een economische dip raakt jullie volledig",
    ],
  },
  winter: {
    icoon: "🏔️",
    kleur: "#327b81",
    sfeer: "Sneeuw, skiën en après-ski hoog in de bergen.",
    kansen: [
      "Flinke sneeuwval: +12% bezetting én blijere gasten",
      "Hittegolven en airco-storingen raken jullie niet",
    ],
    gevaren: [
      "Het vakantieseizoen helpt jullie maar half",
      "Een nieuwe concurrent kost jullie marktaandeel",
    ],
  },
  cruise: {
    icoon: "🛳️",
    kleur: "#3f7fa6",
    sfeer: "Een drijvend hotel dat langs de mooiste havens vaart.",
    kansen: [
      "Het vakantieseizoen helpt jullie volledig",
      "Op zee zijn jullie veilig voor rampen op het vasteland 🧟",
    ],
    gevaren: [
      "Een storing in de airconditioning aan boord",
      "Een economische dip raakt jullie volledig",
    ],
  },
  city: {
    icoon: "🏙️",
    kleur: "#8a6fb0",
    sfeer: "Midden in een drukke stad vol cultuur, winkels en zakenreizigers.",
    kansen: [
      "Een festival in de stad: +10% bezetting en een hogere prijs",
      "Een economische dip raakt jullie maar half",
    ],
    gevaren: [
      "Een nieuwe concurrent in de regio",
      "Een storing in de airconditioning",
    ],
  },
};

// Voor een resorttype dat hierboven (nog) niet staat
export const STANDAARD_INFO = {
  icoon: "🏨",
  kleur: "#264f4b",
  sfeer: "Jullie eigen resort, klaar voor de eerste gasten.",
  kansen: ["Events kunnen jullie veel extra gasten opleveren"],
  gevaren: ["Events kunnen ook tegenvallen: houd wat budget achter de hand"],
};
