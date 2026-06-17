export const money = (amount) => new Intl.NumberFormat('en-US', {
    style: 'currency',
    currency: 'USD'
}).format(amount || 0);

export const dateOnly = (date) => {
    if (!date) {
        return '';
    }

    return new Date(date).toLocaleDateString();
};
