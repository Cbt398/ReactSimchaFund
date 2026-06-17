import React from 'react';
import axios from 'axios';
import { BotMessageSquare, Send, Smartphone, CheckCircle, XCircle, HelpCircle, ShieldCheck } from 'lucide-react';
import PageTitle from '../components/PageTitle';

const ActionBadge = ({ action, actionTaken }) => {
    if (action === 'insufficient') return <span className="ai-badge warn">Insufficient funds</span>;
    if (!action || action === 'unknown') return <span className="ai-badge unknown"><HelpCircle size={13} /> Unclear</span>;
    if (!actionTaken) return <span className="ai-badge warn"><XCircle size={13} /> {action} - pending</span>;
    return <span className="ai-badge success"><CheckCircle size={13} /> {action} recorded</span>;
};

// Bug 4: when contributor already gave to this simcha, ask add-or-replace first
const DuplicateCard = ({ item, onChoice }) => (
    <div className="wa-confirm-bubble">
        <p className="wa-confirm-prompt">You've already contributed ${Number(item.priorAmount).toFixed(2)} to this simcha. What would you like to do?</p>
        <div className="wa-confirm-btns">
            <button className="wa-btn yes" onClick={() => onChoice('add')}>
                <CheckCircle size={14} /> Add ${Number(item.amount).toFixed(2)} on top (total: ${(Number(item.priorAmount) + Number(item.amount)).toFixed(2)})
            </button>
            <button className="wa-btn edit" onClick={() => onChoice('replace')}>
                Replace with ${Number(item.amount).toFixed(2)}
            </button>
            <button className="wa-btn no" onClick={() => onChoice('cancel')}>
                <XCircle size={14} /> Cancel
            </button>
        </div>
    </div>
);

// Bug 1 & 2: ConfirmCard - correct action init, simcha dropdown only for contribute
const ConfirmCard = ({ item, simchas, onConfirm, onDismiss }) => {
    // Bug 2: initialize action from item, never default to contribute for a deposit
    const [editAction, setEditAction] = React.useState(
        item.action === 'deposit' ? 'deposit' : 'contribute'
    );
    const [editSimchaId, setEditSimchaId] = React.useState(
        item.simchaId ? String(item.simchaId) : ''
    );
    const [editAmount, setEditAmount] = React.useState(item.amount ?? '');

    // Bug 1: editing mode when any required field is missing
    const missingSimcha = editAction === 'contribute' && !editSimchaId;
    const missingAmount = !editAmount || Number(editAmount) <= 0;
    const [editing, setEditing] = React.useState(missingSimcha || missingAmount || !item.simchaId || !item.amount);

    const selectedSimcha = simchas.find(s => String(s.id) === String(editSimchaId));

    const canConfirm = editAction === 'deposit'
        ? Number(editAmount) > 0
        : Number(editAmount) > 0 && editSimchaId !== '';

    return (
        <div className="wa-confirm-bubble">
            {editing ? (
                <>
                    <p className="wa-confirm-prompt">Just to confirm - fill in any missing details:</p>
                    <div className="wa-confirm-rows">
                        <div className="wa-inline-field">
                            <span>Action</span>
                            <select value={editAction} onChange={e => {
                                setEditAction(e.target.value);
                                // Bug 2: clear simcha when switching to deposit
                                if (e.target.value === 'deposit') setEditSimchaId('');
                            }}>
                                <option value="contribute">Contribute to simcha</option>
                                <option value="deposit">Add to my balance</option>
                            </select>
                        </div>

                        {/* Bug 1 & 2: only show simcha picker for contribute */}
                        {editAction === 'contribute' && (
                            <div className="wa-inline-field">
                                <span>Which simcha?</span>
                                <select value={editSimchaId} onChange={e => setEditSimchaId(e.target.value)}>
                                    <option value="">Pick one...</option>
                                    {simchas.map(s => (
                                        <option key={s.id} value={s.id}>{s.name}</option>
                                    ))}
                                </select>
                            </div>
                        )}

                        <div className="wa-inline-field">
                            <span>Amount</span>
                            <div className="wa-amount-row">
                                <span className="wa-dollar">$</span>
                                <input
                                    type="number" min="0.01" step="0.01"
                                    value={editAmount}
                                    onChange={e => setEditAmount(e.target.value)}
                                    placeholder="0.00"
                                />
                            </div>
                        </div>
                    </div>
                </>
            ) : (
                <p className="wa-confirm-summary">
                    Confirm: <strong>
                        {editAction === 'deposit'
                            ? 'add to my balance'
                            : `contribute to ${selectedSimcha?.name ?? 'simcha'}`}
                    </strong> for <strong>${Number(editAmount).toFixed(2)}</strong>?
                </p>
            )}

            <div className="wa-confirm-btns">
                {!editing && (
                    <button className="wa-btn edit" onClick={() => setEditing(true)}>Edit</button>
                )}
                <button className="wa-btn yes" disabled={!canConfirm} onClick={() => onConfirm({
                    action: editAction,
                    simchaId: editAction === 'contribute' ? Number(editSimchaId) : null,
                    amount: Number(editAmount),
                    addToPrior: false
                })}>
                    <CheckCircle size={14} /> Yes, confirm
                </button>
                <button className="wa-btn no" onClick={onDismiss}>
                    <XCircle size={14} /> No thanks
                </button>
            </div>
        </div>
    );
};

// Manager panel -collapsed by default, always available
const ManagerPanel = ({ item, simchas, onApply }) => {
    const [simchaId, setSimchaId] = React.useState(item.simchaId ? String(item.simchaId) : '');
    const [amount, setAmount] = React.useState(item.amount ?? '');
    const [action, setAction] = React.useState(item.action === 'deposit' ? 'deposit' : 'contribute');
    const [open, setOpen] = React.useState(false);
    const [applied, setApplied] = React.useState(false);
    const [error, setError] = React.useState('');

    const canApply = action === 'deposit' ? Number(amount) > 0 : Number(amount) > 0 && simchaId !== '';

    const handleApply = () => {
        setError('');
        onApply({
            action,
            simchaId: action === 'contribute' ? Number(simchaId) : null,
            amount: Number(amount),
            addToPrior: false
        }, (err) => {
            if (err) setError(err);
            else { setApplied(true); setOpen(false); }
        });
    };

    if (applied) return (
        <div className="wa-manager-row">
            <span className="wa-manager-done"><CheckCircle size={13} /> Applied by manager</span>
        </div>
    );

    return (
        <div className="wa-manager-row">
            {!open ? (
                <button className="wa-manager-toggle" onClick={() => setOpen(true)}>
                    <ShieldCheck size={13} /> Manager: apply action
                </button>
            ) : (
                <div className="wa-manager-open">
                    <div className="wa-manager-fields">
                        <select value={action} onChange={e => {
                            setAction(e.target.value);
                            if (e.target.value === 'deposit') setSimchaId('');
                        }}>
                            <option value="contribute">Contribute</option>
                            <option value="deposit">Deposit</option>
                        </select>
                        {action === 'contribute' && (
                            <select value={simchaId} onChange={e => setSimchaId(e.target.value)}>
                                <option value="">Simcha...</option>
                                {simchas.map(s => <option key={s.id} value={s.id}>{s.name}</option>)}
                            </select>
                        )}
                        <div className="wa-amount-row">
                            <span className="wa-dollar">$</span>
                            <input type="number" min="0.01" step="0.01" value={amount}
                                onChange={e => setAmount(e.target.value)} placeholder="0.00" />
                        </div>
                    </div>
                    {error && <p className="wa-manager-err">{error}</p>}
                    <div className="wa-manager-actions">
                        <button className="wa-btn yes sm" disabled={!canApply} onClick={handleApply}>
                            <ShieldCheck size={13} /> Apply
                        </button>
                        <button className="wa-btn no sm" onClick={() => setOpen(false)}>Cancel</button>
                    </div>
                </div>
            )}
        </div>
    );
};

// ---- Main page ----

const AiMessagesPage = () => {
    const [contributors, setContributors] = React.useState([]);
    const [simchas, setSimchas] = React.useState([]);
    const [selectedContributorId, setSelectedContributorId] = React.useState('');
    const [message, setMessage] = React.useState('');
    const [loading, setLoading] = React.useState(false);
    const [sentMessages, setSentMessages] = React.useState([]);
    const chatRef = React.useRef(null);

    React.useEffect(() => {
        axios.get('/api/contributors').then(r => {
            setContributors(r.data);
            if (r.data.length > 0) setSelectedContributorId(r.data[0].id.toString());
        });
        axios.get('/api/simchas').then(r => setSimchas(r.data));
    }, []);

    React.useEffect(() => {
        if (chatRef.current) chatRef.current.scrollTop = chatRef.current.scrollHeight;
    }, [sentMessages]);

    const selectedContributor = contributors.find(c => c.id.toString() === selectedContributorId);

    const updateMessage = (id, updates) =>
        setSentMessages(prev => prev.map(m => m.id === id ? { ...m, ...updates } : m));

    const applyAction = (msgId, contributorId, payload, callback) => {
        axios.post('/api/aimessages/apply', {
            contributorId,
            action: payload.action,
            simchaId: payload.simchaId,
            amount: payload.amount,
            addToPrior: payload.addToPrior ?? false
        }).then(response => {
            updateMessage(msgId, {
                actionTaken: true,
                actionResult: response.data.message,
                pendingConfirmation: false,
                pendingDuplicate: false
            });
            axios.get('/api/contributors').then(r => setContributors(r.data));
            if (callback) callback(null);
        }).catch(err => {
            const errText = err.response?.data || 'Could not apply action.';
            if (callback) callback(typeof errText === 'string' ? errText : JSON.stringify(errText));
        });
    };

    const sendMessage = (e) => {
        e.preventDefault();
        if (!selectedContributor || !message.trim() || loading) return;

        const outgoing = message;
        setMessage('');
        setLoading(true);

        const tempId = Date.now();
        setSentMessages(prev => [...prev, {
            id: tempId,
            contributorId: selectedContributor.id,
            contributorName: selectedContributor.name,
            phoneNumber: selectedContributor.phoneNumber,
            messageText: outgoing,
            pending: true
        }]);

        axios.post('/api/aimessages/parse', {
            contributorId: selectedContributor.id,
            phoneNumber: selectedContributor.phoneNumber,
            messageText: outgoing
        }).then(response => {
            const data = response.data;
            updateMessage(tempId, {
                pending: false,
                responseText: data.reply,
                action: data.action,
                simchaId: data.simchaId,
                simchaName: data.simchaName,
                amount: data.amount,
                confidence: data.confidence,
                missingDetails: data.missingDetails,
                hasSufficientBalance: data.hasSufficientBalance,
                alreadyContributed: data.alreadyContributed,
                priorAmount: data.priorAmount,
                // Bug 5: always require confirmation - never auto-apply
                pendingConfirmation: data.action !== 'insufficient' && data.action !== 'unknown',
                // Bug 4: if duplicate, show the add/replace prompt first
                pendingDuplicate: data.alreadyContributed === true,
                actionTaken: false
            });
        }).catch(err => {
            const errText = err.response?.data || 'Could not reach the AI service.';
            updateMessage(tempId, {
                pending: false,
                responseText: typeof errText === 'string' ? errText : JSON.stringify(errText),
                action: 'unknown',
                actionTaken: false,
                error: true
            });
        }).finally(() => setLoading(false));
    };

    const handleKey = (e) => {
        if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); sendMessage(e); }
    };

    const handleDuplicateChoice = (msgId, item, choice) => {
        if (choice === 'cancel') {
            updateMessage(msgId, { pendingDuplicate: false, pendingConfirmation: false });
            return;
        }
        // After choosing add/replace, move to normal confirmation with addToPrior set
        applyAction(msgId, item.contributorId, {
            action: 'contribute',
            simchaId: item.simchaId,
            amount: item.amount,
            addToPrior: choice === 'add'
        });
    };

    return (
        <div className="flow">
            <PageTitle eyebrow="AI intake" title="Message Simulator">
                <p>Simulate incoming WhatsApp messages. The AI parses intent and always asks for confirmation before recording anything.</p>
            </PageTitle>

            <section className="ai-layout">
                <div className="phone-shell">
                    <div className="phone-header">
                        <div className="phone-avatar"><BotMessageSquare size={21} /></div>
                        <div>
                            <strong>Simcha Fund AI</strong>
                            <span>Powered by Ollama - llama3.1:8b</span>
                        </div>
                    </div>

                    <div className="chat-window" ref={chatRef}>
                        <div className="chat-bubble system">
                            Send a text as a contributor. The AI will parse it and ask you to confirm before anything is recorded.
                        </div>

                        {sentMessages.map(item => (
                            <React.Fragment key={item.id}>
                                <div className="chat-bubble outgoing">
                                    <small>{item.contributorName} - {item.phoneNumber || 'No phone'}</small>
                                    {item.messageText}
                                </div>

                                {item.pending ? (
                                    <div className="chat-bubble incoming typing">
                                        <span /><span /><span />
                                    </div>
                                ) : (
                                    <div className={`chat-bubble incoming${item.error ? ' error' : ''}`}>
                                        {item.responseText}

                                        {!item.error && (
                                            <div className="chat-meta">
                                                <ActionBadge action={item.action} actionTaken={item.actionTaken} />
                                                {item.amount && <span className="ai-amount">${Number(item.amount).toFixed(2)}</span>}
                                                {item.confidence && item.action !== 'insufficient' && (
                                                    <span className="ai-conf">{item.confidence} confidence</span>
                                                )}
                                            </div>
                                        )}

                                        {/* Bug 4: duplicate contribution add or replace? */}
                                        {!item.error && item.pendingDuplicate && !item.actionTaken && (
                                            <DuplicateCard
                                                item={item}
                                                onChoice={(choice) => handleDuplicateChoice(item.id, item, choice)}
                                            />
                                        )}

                                        {/* Normal confirmation - only shown after duplicate resolved or no duplicate */}
                                        {!item.error && item.pendingConfirmation && !item.pendingDuplicate && !item.actionTaken && (
                                            <ConfirmCard
                                                item={item}
                                                simchas={simchas}
                                                onConfirm={(payload) => applyAction(item.id, item.contributorId, payload)}
                                                onDismiss={() => updateMessage(item.id, { pendingConfirmation: false })}
                                            />
                                        )}

                                        {item.actionTaken && item.actionResult && (
                                            <div className="action-result">
                                                <CheckCircle size={13} /> {item.actionResult}
                                            </div>
                                        )}
                                    </div>
                                )}

                                {/* Manager panel - shown whenever not yet actioned and not an error/insufficient */}
                                {!item.pending && !item.error && !item.actionTaken
                                    && item.action !== 'unknown' && item.action !== 'insufficient' && (
                                        <ManagerPanel
                                            item={item}
                                            simchas={simchas}
                                            onApply={(payload, cb) => applyAction(item.id, item.contributorId, payload, cb)}
                                        />
                                    )}
                            </React.Fragment>
                        ))}
                    </div>

                    <form onSubmit={sendMessage} className="chat-composer">
                        <textarea
                            value={message}
                            onChange={e => setMessage(e.target.value)}
                            onKeyDown={handleKey}
                            placeholder="Type a message... (Enter to send)"
                            disabled={loading}
                            rows={2}
                        />
                        <button title="Send message" disabled={loading || !message.trim()}>
                            <Send size={19} />
                        </button>
                    </form>
                </div>

                <aside className="message-panel">
                    <div className="section-label">
                        <Smartphone size={18} />
                        <strong>Sender</strong>
                    </div>
                    <label className="field">
                        <span>Contributor</span>
                        <select value={selectedContributorId} onChange={e => setSelectedContributorId(e.target.value)}>
                            {contributors.map(c => (
                                <option key={c.id} value={c.id}>
                                    {c.name} - {c.phoneNumber || 'No phone'}
                                </option>
                            ))}
                        </select>
                    </label>

                    {selectedContributor && (
                        <div className="sender-card">
                            <span>Selected contributor</span>
                            <strong>{selectedContributor.name}</strong>
                            <p>{selectedContributor.phoneNumber || 'No phone number on file'}</p>
                            <p style={{ color: selectedContributor.balance < 20 ? '#c0392b' : '#27483f', fontWeight: 700 }}>
                                Balance: ${Number(selectedContributor.balance).toFixed(2)}
                            </p>
                        </div>
                    )}

                    <div className="placeholder-card">
                        <span>How it works</span>
                        <strong>Always confirms first</strong>
                        <p>The AI parses every message but never records anything automatically. The contributor must confirm, or the manager can apply an override from the blue panel.</p>
                    </div>
                </aside>
            </section>
        </div>
    );
};

export default AiMessagesPage;
