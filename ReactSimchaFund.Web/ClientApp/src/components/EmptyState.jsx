import React from 'react';

const EmptyState = ({ icon, title }) => {
    const Icon = icon;

    return (
        <div className="empty-state">
            <Icon size={34} />
            <strong>{title}</strong>
        </div>
    );
};

export default EmptyState;
