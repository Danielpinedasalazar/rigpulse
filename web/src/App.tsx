// Routes = the list of pages. Route = "this address shows this component".
import { Route, Routes } from 'react-router'
import { Layout } from './components/Layout'
import { ComingSoon } from './pages/ComingSoon'
import { Overview } from './pages/Overview'
import { Alerts } from './pages/Alerts'

function App() {
    return (
        <Routes>
            {/* A Route without a path that wraps others: Layout is around all of them. */}
            <Route element={<Layout />}>
                <Route path="/" element={<Overview />} />
                <Route path="/equipment" element={<ComingSoon title="Equipment" />} />
                <Route path="/alerts" element={<Alerts />} />
                <Route path="/ask" element={<ComingSoon title="Ask AI" />} />
            </Route>
        </Routes>
    )
}

export default App