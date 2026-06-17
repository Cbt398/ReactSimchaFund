import React from 'react';
import { Link } from 'react-router-dom';

const IconButton = ({ to, children, icon }) => {
    const Icon = icon;

    return (
        <Link className="button" to={to}>
            <Icon size={18} />
            {children}
        </Link>
    );
};

export default IconButton;
