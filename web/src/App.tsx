// Routes = the list of pages. Route = "this address shows this component".
import { Route, Routes } from 'react-router'
import { Layout } from './components/Layout'
import { ComingSoon } from './pages/ComingSoon'
import { Overview } from './pages/Overview'
import { Alerts } from './pages/Alerts'
import { EquipmentDetail } from './pages/EquipmentDetail'

function App() {
    return (
        <Routes>
            {/* A Route without a path that wraps others: Layout is around all of them. */}
            <Route element={<Layout />}>
                <Route path="/" element={<Overview />} />
                <Route path="/equipment" element={<EquipmentDetail />} />
                {/* :id = a changing part of the address, read with useParams. */}
                <Route path="/equipment/:id" element={<EquipmentDetail />} />
                <Route path="/alerts" element={<Alerts />} />
                <Route path="/ask" element={<ComingSoon title="Ask AI" />} />
            </Route>
        </Routes>
    )
}

export default App