import React from 'react';
import { Link } from 'react-router-dom';
import { ArrowLeft } from 'lucide-react';
import PageTitle from './PageTitle';

const FormPage = ({ eyebrow, title, backTo, children }) => (
    <div className="form-page">
        <Link className="back-link" to={backTo}>
            <ArrowLeft size={17} />
            Back
        </Link>
        <PageTitle eyebrow={eyebrow} title={title} />
        {children}
    </div>
);

export default FormPage;
