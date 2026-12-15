import { TEAMROLLEN, teamRolLabel } from "./teamrollen";
import "./rollentabs.css";

// Wie in het team heeft deze rol? ("" als niemand)
function naamVan(team, rol) {
  return team?.teamleden?.find((t) => t.teamRol === rol)?.naam ?? "";
}

function StatusLabel({ status }) {
  return <span className={`rt-status rt-status-${status.toLowerCase()}`}>{status}</span>;
}

// De drie tabs bovenaan: Resort manager, Finance & Operations, People & Experience.
// "form" komt uit useRolFormulier.
export function RolTabs({ form }) {
  return (
    <div className="rt-tabs" role="tablist" aria-label="Rollen in je team">
      {TEAMROLLEN.map((rol) => {
        const actief = form.tab === rol.waarde;
        const naam = naamVan(form.team, rol.waarde);
        const eigen = form.team?.mijnRol === rol.waarde;

        return (
          <button
            key={rol.waarde}
            type="button"
            role="tab"
            aria-selected={actief}
            className={actief ? "rt-tab rt-tab-actief" : "rt-tab"}
            onClick={() => form.setTab(rol.waarde)}
          >
            <span className="rt-tab-titel">
              {rol.label}
              {eigen && <span className="rt-jij">jij</span>}
            </span>
            <span className="rt-tab-onder">
              {naam || "nog niemand"}
              {rol.waarde !== "manager" && <StatusLabel status={form.status(rol.waarde)} />}
            </span>
          </button>
        );
      })}
    </div>
  );
}

// Boven de velden van een onderdeel: kan ik dit invullen, en wat is de status?
export function OnderdeelUitleg({ form, onderdeel, ookOp }) {
  const naam = naamVan(form.team, onderdeel);
  const status = form.status(onderdeel);

  let tekst;
  if (status === "Ingediend") {
    tekst = "Dit onderdeel is ingediend en ligt vast voor deze ronde.";
  } else if (form.bewerkbaar(onderdeel)) {
    // Bewerkbaar maar niet mijn rol: dan ben ik de manager en ontbreekt deze rol in het team
    tekst = form.team?.mijnRol !== onderdeel
      ? `Je vult dit onderdeel in omdat niemand in je team ${teamRolLabel(onderdeel)} is.`
      : `Dit is jouw onderdeel. Je keuzes op ${ookOp} horen er ook bij.`;
  } else {
    tekst = `${naam || teamRolLabel(onderdeel)} vult dit onderdeel in. Jij kunt het alleen bekijken.`;
  }

  return (
    <div className="rt-uitleg">
      <StatusLabel status={status} />
      <p>{tekst}</p>
    </div>
  );
}

// De knoppen onderaan, alleen als je het onderdeel mag invullen
export function OnderdeelKnoppen({ form, onderdeel }) {
  if (!form.bewerkbaar(onderdeel)) return null;

  return (
    <div className="bs-acties-rechts">
      <button type="button" className="bs-knop-tekst" onClick={() => form.reset(onderdeel)} disabled={form.bezig}>
        Resetten
      </button>
      <button type="button" className="bs-knop-secundair" onClick={() => form.opslaan(onderdeel)} disabled={form.bezig}>
        Opslaan als concept
      </button>
      <button type="button" className="ov-knop-primair" onClick={() => form.indienen(onderdeel)} disabled={form.bezig}>
        {form.bezig ? "BEZIG..." : "INDIENEN"}
      </button>
    </div>
  );
}

// De tab van de Resort manager: hoe staan de onderdelen ervoor?
// Goedkeuren, terugsturen en een strategische notitie komen in stap 4.
export function ManagerOverzicht({ form }) {
  const onderdelen = TEAMROLLEN.filter((r) => r.waarde !== "manager");

  return (
    <section className="rt-manager">
      <p className="rt-manager-intro">
        {form.team?.mijnRol === "manager"
          ? "Als Resort manager houd je overzicht. Bekijk de keuzes van je team in de andere tabs."
          : `${naamVan(form.team, "manager") || "De Resort manager"} houdt het overzicht over de keuzes van het team.`}
      </p>
      <ul className="rt-manager-lijst">
        {onderdelen.map((rol) => (
          <li key={rol.waarde}>
            <div>
              <strong>{rol.label}</strong>
              <span>{naamVan(form.team, rol.waarde) || "Niemand in het team: de Resort manager mag dit overnemen."}</span>
            </div>
            <StatusLabel status={form.status(rol.waarde)} />
          </li>
        ))}
      </ul>
    </section>
  );
}
