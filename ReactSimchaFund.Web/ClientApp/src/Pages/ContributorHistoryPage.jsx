import React from 'react';
import axios from 'axios';
import { useParams } from 'react-router-dom';
import { History, WalletCards } from 'lucide-react';
import IconButton from '../components/IconButton';
import PageTitle from '../components/PageTitle';
import { dateOnly, money } from '../utils/formatters';

const ContributorHistoryPage = () => {
    const { id } = useParams();
    const [contributor, setContributor] = React.useState(null);

    React.useEffect(() => {
        axios.get(`/api/contributors/${id}`).then(response => setContributor(response.data));
    }, [id]);

    if (!contributor) {
        return <div className="surface loading">Loading...</div>;
    }

    return (
        <div className="flow">
            <PageTitle
                eyebrow="Account"
                title={contributor.name}
                actions={<IconButton to="/deposits/new" icon={WalletCards}>Deposit</IconButton>}
            >
                <p>{contributor.phoneNumber}</p>
            </PageTitle>

            <section className="profile-band">
                <div>
                    <span>Current balance</span>
                    <strong>{money(contributor.balance)}</strong>
                </div>
                <p>{contributor.notes || 'No notes yet.'}</p>
            </section>

            <section className="surface">
                <div className="section-label">
                    <History size={18} />
                    <strong>History</strong>
                </div>
                <div className="timeline">
                    {contributor.transactions.map(t => (
                        <article className="timeline-item" key={t.id}>
                            <div className={t.amount < 0 ? 'dot out' : 'dot in'}></div>
                            <div>
                                <strong>{t.simchaName || t.description}</strong>
                                <span>{dateOnly(t.date)}{t.simchaName ? ` - ${t.description}` : ''}</span>
                            </div>
                            <div className={t.amount < 0 ? 'amount out' : 'amount in'}>{money(t.amount)}</div>
                        </article>
                    ))}
                </div>
            </section>
        </div>
    );
};

export default ContributorHistoryPage;
