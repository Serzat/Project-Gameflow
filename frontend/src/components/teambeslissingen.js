import { useCallback, useEffect, useState } from "react";
import { dienOnderdeelIn, getTeamBeslissingen, slaOnderdeelOp } from "../api/teambeslissingen";

// Welke velden bij welk onderdeel horen (zelfde verdeling als in de backend).
// Een onderdeel staat verdeeld over twee pagina's: Beslissingen en Extra beslissingen.
export const VELDEN = {
  finance: ["kamerprijs", "extraKamers", "korting", "typeInvestering", "duurzaamheidMaatregel", "onderhoudsNiveau", "energiecontract"],
  people: ["aantalMedewerkers", "personeelTraining", "marketingBudget", "marketingFocus", "marketingKanaal", "doelGroep",
    "gastenprogramma"],
};

// Bedrag als "€ 1.400"
export const euro = (bedrag) => `€ ${Number(bedrag ?? 0).toLocaleString("nl-NL")}`;

// Statussen (zelfde als OnderdeelStatus in de backend)
// LIGT_VAST: niet meer te wijzigen. TELT_MEE: telt aan het einde van de ronde met de ingevulde keuzes.
export const LIGT_VAST = ["Ingediend", "Goedgekeurd"];
export const TELT_MEE = ["Ingediend", "Goedgekeurd"];

// Hoe vaak we de keuzes van het team opnieuw ophalen (in ms)
const VERVERS_INTERVAL = 5000;

// Haalt de beslissingen van het team op en ververst ze elke 5 seconden,
// zodat je ziet wat je teamgenoten opslaan en indienen.
// herlaad() haalt meteen opnieuw op (bijv. na opslaan).
export function useTeamBeslissingen() {
  const [team, setTeam] = useState(null);
  const [fout, setFout] = useState("");

  useEffect(() => {
    let gestopt = false;
    let timer;
    const controller = new AbortController();

    async function laden() {
      try {
        const data = await getTeamBeslissingen(controller.signal);
        if (gestopt) return;
        setTeam(data);
        setFout("");
      } catch (err) {
        if (gestopt || err.name === "AbortError") return;
        setFout(err.message);
      } finally {
        if (!gestopt) timer = setTimeout(laden, VERVERS_INTERVAL);
      }
    }

    laden();
    return () => {
      gestopt = true;
      clearTimeout(timer);
      controller.abort();
    };
  }, []);

  const herlaad = useCallback(async () => {
    setTeam(await getTeamBeslissingen());
  }, []);

  return { team, fout, herlaad };
}

// De opgeslagen keuzes als tekst (voor de <select>-velden).
// Heeft nog niemand iets opgeslagen, dan de standaardkeuzes (zoals de backend die ook gebruikt).
export function opgeslagenWaarden(team, overzicht) {
  const b = team?.beslissing;
  const huidigePrijs = overzicht?.kpis?.find((k) => k.key === "kamerprijs")?.waarde ?? overzicht?.team.startprijs ?? 45;

  return {
    extraKamers: String(b?.extraKamers ?? 0),
    kamerprijs: String(b?.kamerprijs ?? huidigePrijs),
    korting: b?.korting ? String(b.korting) : "Geen",
    typeInvestering: b?.typeInvestering ?? "Geen",
    duurzaamheidMaatregel: b?.duurzaamheidMaatregel ?? "Geen",
    onderhoudsNiveau: b?.onderhoudsNiveau ?? "Minimaal",
    aantalMedewerkers: String(b?.aantalMedewerkers ?? team?.beginMedewerkers ?? overzicht?.team.aantalMedewerkers ?? 2),
    personeelTraining: b?.personeelTraining ?? "Geen",
    marketingBudget: String(b?.marketingBudget ?? 0),
    marketingFocus: b?.marketingFocus ?? "Alle doelgroepen",
    marketingKanaal: b?.marketingKanaal ?? "Geen",
    doelGroep: b?.doelGroep ?? "Geen",
    energiecontract: b?.energiecontract ?? "Grijs",
    gastenprogramma: b?.gastenprogramma ?? "Geen",
  };
}

// Alles wat een beslissingenpagina met tabs nodig heeft (Beslissingen én Extra beslissingen).
// - "wijzigingen" bevat alleen wat de speler zelf heeft veranderd. Het verversen elke
//   5 seconden overschrijft dat niet, zodat je niet je keuze kwijtraakt tijdens het kiezen.
// - Wat je niet hebt veranderd, toont de opgeslagen waarde (ook die van je teamgenoten).
export function useRolFormulier(overzicht) {
  const { team, fout, herlaad } = useTeamBeslissingen();
  const [gekozenTab, setTab] = useState(null);
  const [wijzigingen, setWijzigingen] = useState({});
  const [bezig, setBezig] = useState(false);
  const [melding, setMelding] = useState(null); // { tekst, fout }

  // Zolang de speler zelf geen tab kiest: open op zijn eigen rol
  const tab = gekozenTab ?? (team?.mijnRol === "finance" || team?.mijnRol === "people" ? team.mijnRol : "manager");

  // Laat lokale concepten van een afgelopen ronde nooit doorwerken in de volgende ronde.
  const rondeSleutel = team ? `${team.competitieId}-${team.ronde}` : "";
  const waarden = { ...opgeslagenWaarden(team, overzicht),
    ...(wijzigingen.rondeSleutel === rondeSleutel ? wijzigingen : {}) };

  const status = (onderdeel) => (onderdeel === "finance" ? team?.financeStatus : team?.peopleStatus) ?? "Concept";

  // Mag ik dit onderdeel nu invullen? Alleen mijn eigen rol (of een rol die ontbreekt,
  // als ik de manager ben), en niet als het ingediend of goedgekeurd is.
  // Teruggestuurd mag wel: dan moet het juist opnieuw worden ingediend.
  const bewerkbaar = (onderdeel) =>
    overzicht?.ronde?.huidig === team?.ronde && (team?.magBewerken ?? []).includes(onderdeel) && !LIGT_VAST.includes(status(onderdeel));

  const zet = (veld) => (e) => {
    const nieuw = e.target.value;
    setWijzigingen((oud) => ({ ...(oud.rondeSleutel === rondeSleutel ? oud : {}), rondeSleutel, [veld]: nieuw }));
  };

  // Na opslaan: de wijzigingen van dit onderdeel weggooien, want ze staan nu in de database
  const vergeet = (onderdeel) =>
    setWijzigingen((oud) =>
      Object.fromEntries(Object.entries(oud).filter(([veld]) => !VELDEN[onderdeel].includes(veld))));

  const opslaan = async (onderdeel) => {
    setBezig(true);
    setMelding(null);
    try {
      const result = await slaOnderdeelOp(onderdeel, verzendKeuzes(onderdeel, waarden));
      await herlaad();
      vergeet(onderdeel);
      setMelding({ tekst: result.message, fout: false });
      return true;
    } catch (err) {
      setMelding({ tekst: err.message, fout: true });
      return false;
    } finally {
      setBezig(false);
    }
  };

  // Indienen = eerst opslaan wat er nu staat, en dan indienen
  const indienen = async (onderdeel) => {
    if (!window.confirm(
      "Weet je het zeker? Na het indienen kun je dit onderdeel niet meer wijzigen. " +
      "Het geldt voor je keuzes op Beslissingen én Extra beslissingen.")) {
      return;
    }
    if (!(await opslaan(onderdeel))) return;

    setBezig(true);
    try {
      const result = await dienOnderdeelIn(onderdeel);
      await herlaad();
      setMelding({ tekst: result.message, fout: false });
    } catch (err) {
      setMelding({ tekst: err.message, fout: true });
    } finally {
      setBezig(false);
    }
  };

  const reset = (onderdeel) => {
    vergeet(onderdeel);
    setMelding(null);
  };

  return { team, fout, herlaad, tab, setTab, waarden, zet, status, bewerkbaar, opslaan, indienen, reset, bezig, melding };
}

// Wat we naar de backend sturen: altijd het hele onderdeel,
// dus ook de velden die op de andere pagina staan (die komen uit "waarden").
export function verzendKeuzes(onderdeel, waarden) {
  if (onderdeel === "finance") {
    return {
      extraKamers: Number(waarden.extraKamers ?? 0),
      kamerprijs: Number(waarden.kamerprijs),
      korting: waarden.korting === "Geen" ? null : Number(waarden.korting),
      typeInvestering: waarden.typeInvestering,
      duurzaamheidMaatregel: waarden.duurzaamheidMaatregel,
      onderhoudsNiveau: waarden.onderhoudsNiveau,
      energiecontract: waarden.energiecontract,
    };
  }
  return {
    aantalMedewerkers: Number(waarden.aantalMedewerkers),
    personeelTraining: waarden.personeelTraining,
    marketingBudget: Number(waarden.marketingBudget),
    marketingFocus: waarden.marketingFocus,
    marketingKanaal: waarden.marketingKanaal,
    doelGroep: waarden.doelGroep,
    gastenprogramma: waarden.gastenprogramma,
  };
}
