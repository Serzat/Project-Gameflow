import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router";
import { Spelbewaking } from "./components/spelstatus.jsx";
import App from "./App.jsx";
import "./index.css";

// BrowserRouter om de app heen, zodat React Router de URL kan lezen
createRoot(document.getElementById("root")).render(
  <StrictMode>
    <BrowserRouter>
      <Spelbewaking>
        <App />
      </Spelbewaking>
    </BrowserRouter>
  </StrictMode>
);