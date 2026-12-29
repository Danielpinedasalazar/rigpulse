import { Route, Routes } from 'react-router'                // Match URLs to page components.
import { Layout } from './components/Layout'                // Shared navigation and child page outlet.
import { Overview } from './pages/Overview'                 // Fleet summary and live charts.
import { Alerts } from './pages/Alerts'                     // Filter and acknowledge stored alerts.
import { EquipmentDetail } from './pages/EquipmentDetail'   // Run selection and sensor history.
import { AskAi } from './pages/AskAi'                       // Submit questions and display answers.

// ------------------------------------------------------------
// STEP 1: Match the browser location to one child of Layout.
// ------------------------------------------------------------

// App returns JSX, a description of the UI.
// A capitalized tag refers to a component.
// Routes chooses the matching branch for the browser URL, independently of the API routes in
// C#.
function App() {
    return (
        <Routes>
            {/* The parent has no path of its own. Layout keeps the sidebar and connection
                mounted while its Outlet displays the matching child page. */}
            <Route element={<Layout />}>
                <Route path="/" element={<Overview />} />
                {/* Both URLs render EquipmentDetail. At /equipment the page defaults to machine
                    1. At /equipment/2 the :id parameter captures the string "2". */}
                <Route path="/equipment" element={<EquipmentDetail />} />
                <Route path="/equipment/:id" element={<EquipmentDetail />} />
                {/* /alerts opens the history table. /ask opens the question form.
                    Both pages keep the same Layout and SignalR connection. */}
                <Route path="/alerts" element={<Alerts />} />
                <Route path="/ask" element={<AskAi />} />
            </Route>
        </Routes>
    )
}

// ------------------------------------------------------------
// STEP 2: Expose the root component to main.tsx.
// ------------------------------------------------------------

// The default export lets main.tsx import this function as App without braces.
export default App
