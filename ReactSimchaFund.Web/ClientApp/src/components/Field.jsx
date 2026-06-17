import React from 'react';

const Field = ({ label, children }) => (
    <label className="field">
        <span>{label}</span>
        {children}
    </label>
);

export default Field;
