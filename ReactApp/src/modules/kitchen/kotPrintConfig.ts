/** Print options for the KOT, kept in step with the restaurant module settings. */
export interface KotPrintConfig {
  /** One slip per kitchen section instead of a single combined slip. */
  splitBySection: boolean;
}

let config: KotPrintConfig = { splitBySection: false };

export const getKotPrintConfig = (): KotPrintConfig => config;

export const setKotPrintConfig = (next: Partial<KotPrintConfig>): void => {
  config = { ...config, ...next };
};
