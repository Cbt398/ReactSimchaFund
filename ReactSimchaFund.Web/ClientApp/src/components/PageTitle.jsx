import React from 'react';

const PageTitle = ({ eyebrow, title, children, actions }) => (
    <div className="page-title">
        <div>
            <p className="eyebrow">{eyebrow}</p>
            <h2>{title}</h2>
            {children}
        </div>
        {actions && <div className="page-actions">{actions}</div>}
    </div>
);

export default PageTitle;
