import { useEffect, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router";
import { getMe, logout } from "../api/auth";
import Icoon from "./icoon";
import "./layout.css";
import { RondeTimer, useSpelstatusContext } from "./spelstatus";
import { teamRolLabel } from "./teamrollen";

// Zijbalk + bovenbalk die je om elke pagina heen zet.
// menuItems: lijst met { label, href, icoon }
// gebruiker: { naam, rol }
// kruimel: lijst met teksten, bijv. ["Ronde 1", "Overzicht"]

function Layout({ menuItems, gebruiker, kruimel = [], children }) {
  const huidigPad = useLocation().pathname;
  const navigate = useNavigate();
  const spelstatus = useSpelstatusContext();
  // De ranglijst en het woordspel staan altijd in het menu van de speler
  const altijdZichtbaar = ["/ranglijst", "/woordspel"];
  const zichtbareItems = !spelstatus || spelstatus.isSpelbegeleider ? menuItems : menuItems.filter(item =>
    altijdZichtbaar.includes(item.href) || (
      spelstatus.status === "Actief"
        ? ["/overzicht", "/beslissingen", "/extra-beslissingen"].includes(item.href)
        : ["Afgelopen", "Voltooid"].includes(spelstatus.status)
          ? ["/feedback"].includes(item.href)
          : false));
  const huidigeKruimel = spelstatus?.rondeNummer && kruimel.length > 1
    ? [`Ronde ${spelstatus.rondeNummer}`, ...kruimel.slice(1)] : kruimel;

  // De rol van de speler in zijn team, voor onderin de zijbalk.
  // Eén keer ophalen bij het openen van de pagina; de rol verandert daarna niet meer.
  const [teamRol, setTeamRol] = useState("");
  useEffect(() => {
    let gestopt = false;
    getMe()
      .then((ik) => {
        if (!gestopt) setTeamRol(ik.teamRol ?? "");
      })
      .catch(() => {
        // Niet ingelogd of backend weg: dan tonen we gewoon geen rol
      });
    return () => { gestopt = true; };
  }, []);

  // Uitloggen: eerst de backend de cookie laten verwijderen, daarna naar het inlogscherm.
  // preventDefault stopt de gewone link, anders laadt de browser "/" voordat logout klaar is.
  async function uitloggen(e) {
    e.preventDefault();
    try {
      await logout();
    } catch {
      // Al uitgelogd (bijv. 401)? Dan gewoon door naar het inlogscherm.
    }
    navigate("/", { replace: true });
  }

  return (
    <div className="layout-page">
      {/* ZIJBALK */}
      <aside className="layout-sidebar">
        <div className="layout-brand">
          RESORT<br />MANAGEMENT
        </div>

        <nav className="layout-nav">
          {zichtbareItems.map((item) => {
            const actief = item.href === huidigPad;

            return (
              <Link
                key={item.href}
                to={item.href}
                className={actief ? "layout-link layout-link-actief" : "layout-link"}
                aria-current={actief ? "page" : undefined}
              >
                <Icoon naam={item.icoon} />
                <span>{item.label}</span>
              </Link>
            );
          })}
        </nav>

        <div className="layout-nav-onder">
          {teamRol && (
            <div className="layout-teamrol">
              <span className="layout-teamrol-label">Jouw rol</span>
              <span className="layout-teamrol-naam">{teamRolLabel(teamRol)}</span>
            </div>
          )}
          <a href="/" className="layout-link" onClick={uitloggen}>
            <Icoon naam="logout" />
            <span>Logout</span>
          </a>
        </div>
      </aside>

      {/* HOOFDGEDEELTE */}
      <div className="layout-main">
        <header className="layout-topbar">
          <div className="layout-kruimel">
            {huidigeKruimel.map((deel, index) => {
              const laatste = index === huidigeKruimel.length - 1;

              return (
                <span key={deel} className="layout-kruimel-deel">
                  {laatste ? <strong>{deel}</strong> : deel}
                  {!laatste && (
                    <span className="layout-kruimel-scheiding">/</span>
                  )}
                </span>
              );
            })}
          </div>

          {huidigPad !== "/ranglijst" && <RondeTimer spelstatus={spelstatus} />}

          <div className="layout-gebruiker">
            <div className="layout-avatar">
              <Icoon naam="profiel" grootte={18} />
            </div>
            <div className="layout-gebruiker-tekst">
              <span className="layout-gebruiker-naam">
                {gebruiker.naam}
              </span>
              <span className="layout-gebruiker-rol">
                {gebruiker.rol}
              </span>
            </div>
          </div>
        </header>

        <main className="layout-content">
          {children}
        </main>
      </div>
    </div>
  );
}

export default Layout;
