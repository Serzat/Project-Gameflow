
import Competitie from "./pages/competitie";
import Feedback from "./pages/feedback";
import Ranglijst from "./pages/ranglijst";
import Login from "./pages/login";
import Register from "./pages/register";
import Startprofiel from "./pages/startprofiel";
import Overzicht from "./pages/overzicht";
import Beslissingen from "./pages/beslissingen";
import ExtraBeslissingen from "./pages/extra_beslissingen";

function App() {
  const path = window.location.pathname;

  if (path === "/competitie") {
    return <Competitie />;
  }

  if (path === "/register") {
    return <Register />;
  }

  if (path === "/startprofiel") {
    return <Startprofiel />;
  }

  if (path === "/beslissingen") {
    return <Beslissingen />;
  }

  if (path === "/extra-beslissingen") {
    return <ExtraBeslissingen />;
  }

  if (path === "/overzicht") {
    return <Overzicht />;
  }

  if (path === "/ranglijst") {
    return <Ranglijst />;
  }

  if (path === "/feedback") {
  return <Feedback />;
}

  return <Login />;
}

export default App;
