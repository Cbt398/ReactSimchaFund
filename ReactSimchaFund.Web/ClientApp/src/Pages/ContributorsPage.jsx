import React from 'react';
import axios from 'axios';
import { Link } from 'react-router-dom';
import { ClipboardList, Search, UserPlus, WalletCards } from 'lucide-react';
import EmptyState from '../components/EmptyState';
import IconButton from '../components/IconButton';
import PageTitle from '../components/PageTitle';
import { money } from '../utils/formatters';
import initials from '../utils/initials';

const ContributorsPage = () => {
    const [contributors, setContributors] = React.useState([]);
    const [search, setSearch] = React.useState('');

    React.useEffect(() => {
        axios.get('/api/contributors').then(response => setContributors(response.data));
    }, []);

    const filteredContributors = contributors.filter(c =>
        c.name.toLowerCase().includes(search.toLowerCase())
        || (c.phoneNumber || '').toLowerCase().includes(search.toLowerCase()));

    const totalHeld = contributors.reduce((sum, c) => sum + c.balance, 0);
    const lowBalanceCount = contributors.filter(c => c.balance < 20).length;

    return (
        <div className="flow">
            <PageTitle
                eyebrow="People"
                title="Contributors"
                actions={
                    <>
                        <IconButton to="/deposits/new" icon={WalletCards}>Deposit</IconButton>
                        <IconButton to="/contributors/new" icon={UserPlus}>Add Person</IconButton>
                    </>
                }
            />

            <section className="metric-strip">
                <article>
                    <span>Total held</span>
                    <strong>{money(totalHeld)}</strong>
                </article>
                <article>
                    <span>Contributors</span>
                    <strong>{contributors.length}</strong>
                </article>
                <article>
                    <span>Low balances</span>
                    <strong>{lowBalanceCount}</strong>
                </article>
            </section>

            <section className="surface">
                <div className="surface-tools">
                    <div className="search-box">
                        <Search size={18} />
                        <input value={search} onChange={e => setSearch(e.target.value)} placeholder="Search contributors" />
                    </div>
                </div>

                {filteredContributors.length === 0
                    ? <EmptyState icon={ClipboardList} title="No contributors found" />
                    : (
                        <div className="people-list">
                            {filteredContributors.map(c => (
                                <Link to={`/contributors/${c.id}`} className="person-row" key={c.id}>
                                    <div className="avatar">{initials(c.name)}</div>
                                    <div className="person-main">
                                        <strong>{c.name}</strong>
                                        <span>{c.phoneNumber || 'No phone number'}</span>
                                    </div>
                                    <div className="person-note">{c.notes}</div>
                                    <div className={c.balance < 20 ? 'pill warn' : 'pill'}>{money(c.balance)}</div>
                                </Link>
                            ))}
                        </div>
                    )}
            </section>
        </div>
    );
};

export default ContributorsPage;
