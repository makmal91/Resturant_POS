/** yyyy-MM-dd of the date on the user's clock. toISOString() would give the UTC date, a day behind until 5am in Pakistan. */
export const toDateInput = (date: Date = new Date()) =>
  `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
