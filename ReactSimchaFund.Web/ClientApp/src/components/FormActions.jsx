import React from 'react';

const FormActions = ({ message, buttonText, icon }) => {
    const Icon = icon;

    return (
        <div className="form-actions">
            <button>
                <Icon size={18} />
                {buttonText}
            </button>
            {message && <p className="message">{message}</p>}
        </div>
    );
};

export default FormActions;
