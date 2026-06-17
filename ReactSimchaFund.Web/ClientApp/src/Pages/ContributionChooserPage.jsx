import React from 'react';
import axios from 'axios';
import { useParams } from 'react-router-dom';
import { Check } from 'lucide-react';
import PageTitle from '../components/PageTitle';
import { dateOnly, money } from '../utils/formatters';
import initials from '../utils/initials';

const ContributionChooserPage = () => {
    const { id } = useParams();
    const [setup, setSetup] = React.useState(null);
    const [message, setMessage] = React.useState('');

    React.useEffect(() => {
        axios.get(`/api/simchas/${id}/contributions`).then(response => setSetup(response.data));
    }, [id]);

    const updateContribution = (contributorId, changes) => {
        setSetup({
            ...setup,
            contributors: setup.contributors.map(c => c.contributorId === contributorId ? { ...c, ...changes } : c)
        });
    };

    const save = () => {
        const contributions = setup.contributors
            .filter(c => c.selected)
            .map(c => ({ contributorId: c.contributorId, amount: Number(c.amount || 0) }));

        axios.post(`/api/simchas/${id}/contributions`, { contributions })
            .then(() => setMessage('Contributions saved.'))
            .catch(error => setMessage(error.response?.data || 'Could not save contributions.'));
    };

    if (!setup) {
        return <div className="surface loading">Loading...</div>;
    }

    const selectedTotal = setup.contributors
        .filter(c => c.selected)
        .reduce((sum, c) => sum + Number(c.amount || 0), 0);

    const selectedCount = setup.contributors.filter(c => c.selected).length;

    return (
        <div className="flow">
            <PageTitle eyebrow="Contributions" title={setup.simcha.name}>
                <p>{dateOnly(setup.simcha.simchaDate)} - {setup.simcha.giftDescription}</p>
            </PageTitle>

            <section className="sticky-summary">
                <div>
                    <span>Selected</span>
                    <strong>{selectedCount}</strong>
                </div>
                <div>
                    <span>Total</span>
                    <strong>{money(selectedTotal)}</strong>
                </div>
                <div>
                    <span>Gift cost</span>
                    <strong>{money(setup.simcha.totalGiftCost)}</strong>
                </div>
                <button onClick={save}>
                    <Check size={18} />
                    Save
                </button>
            </section>

            <section className="surface">
                <div className="contribution-table">
                    {setup.contributors.map(c => (
                        <label className={c.selected ? 'contribution-row selected' : 'contribution-row'} key={c.contributorId}>
                            <input type="checkbox" checked={c.selected} onChange={e => updateContribution(c.contributorId, { selected: e.target.checked })} />
                            <div className="avatar small">{initials(c.name)}</div>
                            <div className="person-main">
                                <strong>{c.name}</strong>
                                <span>{c.phoneNumber || 'No phone'} - balance {money(c.balance)}</span>
                            </div>
                            <input className="amount-input" disabled={!c.selected} type="number" min="0" step="0.01" value={c.amount} onChange={e => updateContribution(c.contributorId, { amount: e.target.value })} />
                        </label>
                    ))}
                </div>
                {message && <p className="message">{message}</p>}
            </section>
        </div>
    );
};

export default ContributionChooserPage;
