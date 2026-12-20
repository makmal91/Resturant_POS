/**
 * Module-level tax configuration, kept in sync with the 'product' module settings
 * (EnableTax / TaxInclusive) by useModuleSettings. Read by the POS cart maths so every
 * call site of computeLineTotal agrees with the server.
 */
export interface TaxConfig {
  enabled: boolean;
  /** true = selling prices already include tax (tax is extracted, not added). */
  inclusive: boolean;
}

let current: TaxConfig = { enabled: false, inclusive: false };

export const getTaxConfig = (): TaxConfig => current;
export const setTaxConfig = (next: Partial<TaxConfig>) => {
  current = { ...current, ...next };
};

/** Tax and line total for a net amount (after item discount). Mirrors SaleTaxCalculator on the API. */
export const calcLineTax = (net: number, taxPercent: number, inclusive = getTaxConfig().inclusive) => {
  if (!(taxPercent > 0)) return { tax: 0, total: net };
  if (inclusive) return { tax: net * taxPercent / (100 + taxPercent), total: net };
  const tax = net * taxPercent / 100;
  return { tax, total: net + tax };
};
