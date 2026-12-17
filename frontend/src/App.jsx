import { Navigate, Route, Routes } from "react-router";
import Competitie from "./pages/competitie";
import Login from "./pages/login";
import Register from "./pages/register";
import Startprofiel from "./pages/startprofiel";
import Overzicht from "./pages/overzicht";
import Beslissingen from "./pages/beslissingen";
import ExtraBeslissingen from "./pages/extra_beslissingen";
import Feedback from "./pages/feedback";
import Ranglijst from "./pages/ranglijst";
import Startscherm from "./pages/startscherm";
import Host from "./pages/host";
import Woordspel from "./pages/woordspel"
import BeslissingenOverzicht from "./pages/beslissingen_overzicht";
import BeslissingenUitleg from "./pages/beslissingen_uitleg";
import Eindstand from "./pages/eindstand";

// React Router kiest het component bij de URL (les 9)
export default function App() {
  return (
    <Routes>
      <Route path="/" element={<Login />} />
      <Route path="/register" element={<Register />} />
      <Route path="/startscherm" element={<Startscherm />} />
      <Route path="/competitie" element={<Competitie />} />
      <Route path="/host" element={<Host />} />
      <Route path="/beslissingen-overzicht" element={<BeslissingenOverzicht />} />
      <Route path="/startprofiel" element={<Startprofiel />} />
      <Route path="/overzicht" element={<Overzicht />} />
      <Route path="/beslissingen" element={<Beslissingen />} />
        <Route path="/beslissingen/uitleg" element={<BeslissingenUitleg />} />
      <Route path="/extra-beslissingen" element={<ExtraBeslissingen />} />
      <Route path="/feedback" element={<Feedback />} />
      <Route path="/ranglijst" element={<Ranglijst />} />
      <Route path="/eindstand" element={<Eindstand />} />
        <Route path="/woordspel" element={<Woordspel />} />
      {/* Onbekende URL: terug naar de loginpagina */}
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}