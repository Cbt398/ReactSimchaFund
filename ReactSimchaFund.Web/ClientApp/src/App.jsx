import React from 'react';
import { Route, Routes } from 'react-router-dom';
import Layout from './components/Layout';
import AiMessagesPage from './Pages/AiMessagesPage';
import AddContributorPage from './Pages/AddContributorPage';
import AddSimchaPage from './Pages/AddSimchaPage';
import ContributionChooserPage from './Pages/ContributionChooserPage';
import ContributorHistoryPage from './Pages/ContributorHistoryPage';
import ContributorsPage from './Pages/ContributorsPage';
import RecordDepositPage from './Pages/RecordDepositPage';
import SimchasPage from './Pages/SimchasPage';

const App = () => {
    return (
        <Layout>
            <Routes>
                <Route path="/" element={<ContributorsPage />} />
                <Route path="/contributors/new" element={<AddContributorPage />} />
                <Route path="/contributors/:id" element={<ContributorHistoryPage />} />
                <Route path="/deposits/new" element={<RecordDepositPage />} />
                <Route path="/ai-messages" element={<AiMessagesPage />} />
                <Route path="/simchas" element={<SimchasPage />} />
                <Route path="/simchas/new" element={<AddSimchaPage />} />
                <Route path="/simchas/:id/contributions" element={<ContributionChooserPage />} />
            </Routes>
        </Layout>
    );
};

export default App;
