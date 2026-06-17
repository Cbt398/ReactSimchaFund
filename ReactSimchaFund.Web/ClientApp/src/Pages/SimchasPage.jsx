import React from 'react';
import axios from 'axios';
import { Link } from 'react-router-dom';
import { CalendarDays, ClipboardList, Gift } from 'lucide-react';
import IconButton from '../components/IconButton';
import PageTitle from '../components/PageTitle';
import { dateOnly, money } from '../utils/formatters';

const SimchasPage = () => {
    const [simchas, setSimchas] = React.useState([]);

    React.useEffect(() => {
        axios.get('/api/simchas').then(response => setSimchas(response.data));
    }, []);

    const totalPledged = simchas.reduce((sum, s) => sum + s.totalContributed, 0);
    const activeCount = simchas.filter(s => s.totalContributed < s.totalGiftCost).length;

    return (
        <div className="flow">
            <PageTitle
                eyebrow="Occasions"
                title="Simchas"
                actions={<IconButton to="/simchas/new" icon={Gift}>Add Simcha</IconButton>}
            />

            <section className="metric-strip">
                <article>
                    <span>Total pledged</span>
                    <strong>{money(totalPledged)}</strong>
                </article>
                <article>
                    <span>Simchas</span>
                    <strong>{simchas.length}</strong>
                </article>
                <article>
                    <span>Still open</span>
                    <strong>{activeCount}</strong>
                </article>
            </section>

            <section className="simcha-list">
                {simchas.map(s => {
                    const percent = s.totalGiftCost > 0 ? Math.min((s.totalContributed / s.totalGiftCost) * 100, 100) : 0;

                    return (
                        <article className="simcha-card" key={s.id}>
                            <div className="date-tile">
                                <CalendarDays size={20} />
                                <span>{dateOnly(s.simchaDate)}</span>
                            </div>
                            <div className="simcha-content">
                                <h3>{s.name}</h3>
                                <p>{s.giftDescription || 'No gift selected yet'}</p>
                                <div className="progress-track">
                                    <div style={{ width: `${percent}%` }}></div>
                                </div>
                            </div>
                            <div className="simcha-money">
                                <span>{s.contributorCount} contributors</span>
                                <strong>{money(s.totalContributed)} / {money(s.totalGiftCost)}</strong>
                                <Link className="button muted" to={`/simchas/${s.id}/contributions`}>
                                    <ClipboardList size={18} />
                                    Contributions
                                </Link>
                            </div>
                        </article>
                    );
                })}
            </section>
        </div>
    );
};

export default SimchasPage;
