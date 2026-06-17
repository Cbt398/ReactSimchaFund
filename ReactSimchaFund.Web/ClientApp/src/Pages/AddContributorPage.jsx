import React from 'react';
import axios from 'axios';
import { useNavigate } from 'react-router-dom';
import { Check } from 'lucide-react';
import Field from '../components/Field';
import FormActions from '../components/FormActions';
import FormPage from '../components/FormPage';

const AddContributorPage = () => {
    const navigate = useNavigate();
    const [form, setForm] = React.useState({ name: '', phoneNumber: '', notes: '', openingDeposit: '' });
    const [message, setMessage] = React.useState('');

    const addContributor = (e) => {
        e.preventDefault();
        axios.post('/api/contributors', {
            ...form,
            openingDeposit: Number(form.openingDeposit || 0)
        }).then(() => navigate('/'))
            .catch(error => setMessage(error.response?.data || 'Could not add contributor.'));
    };

    return (
        <FormPage eyebrow="New contributor" title="Add a person" backTo="/">
            <form onSubmit={addContributor} className="form-card">
                <Field label="Name">
                    <input required value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} />
                </Field>
                <Field label="Phone">
                    <input value={form.phoneNumber} onChange={e => setForm({ ...form, phoneNumber: e.target.value })} />
                </Field>
                <Field label="Opening deposit">
                    <input type="number" min="0" step="0.01" value={form.openingDeposit} onChange={e => setForm({ ...form, openingDeposit: e.target.value })} />
                </Field>
                <Field label="Notes">
                    <textarea value={form.notes} onChange={e => setForm({ ...form, notes: e.target.value })}></textarea>
                </Field>
                <FormActions message={message} buttonText="Save Contributor" icon={Check} />
            </form>
        </FormPage>
    );
};

export default AddContributorPage;
