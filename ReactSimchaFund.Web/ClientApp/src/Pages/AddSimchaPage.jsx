import React from 'react';
import axios from 'axios';
import { useNavigate } from 'react-router-dom';
import { Gift } from 'lucide-react';
import Field from '../components/Field';
import FormActions from '../components/FormActions';
import FormPage from '../components/FormPage';

const AddSimchaPage = () => {
    const navigate = useNavigate();
    const [form, setForm] = React.useState({ name: '', simchaDate: '', giftDescription: '', totalGiftCost: '' });
    const [message, setMessage] = React.useState('');

    const addSimcha = (e) => {
        e.preventDefault();
        axios.post('/api/simchas', {
            ...form,
            totalGiftCost: Number(form.totalGiftCost || 0)
        }).then(() => navigate('/simchas'))
            .catch(error => setMessage(error.response?.data || 'Could not add simcha.'));
    };

    return (
        <FormPage eyebrow="New occasion" title="Add a simcha" backTo="/simchas">
            <form onSubmit={addSimcha} className="form-card">
                <Field label="Name">
                    <input required value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} />
                </Field>
                <Field label="Date">
                    <input required type="date" value={form.simchaDate} onChange={e => setForm({ ...form, simchaDate: e.target.value })} />
                </Field>
                <Field label="Gift">
                    <input value={form.giftDescription} onChange={e => setForm({ ...form, giftDescription: e.target.value })} />
                </Field>
                <Field label="Gift cost">
                    <input type="number" min="0" step="0.01" value={form.totalGiftCost} onChange={e => setForm({ ...form, totalGiftCost: e.target.value })} />
                </Field>
                <FormActions message={message} buttonText="Save Simcha" icon={Gift} />
            </form>
        </FormPage>
    );
};

export default AddSimchaPage;
