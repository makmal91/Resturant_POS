/**
 * Converts an entered quantity (in a given unit) to base-unit stock.
 *
 * The base unit is the SMALLEST sellable unit and stock is stored in it.
 * ConversionFactor = number of BASE units contained in 1 of this unit
 * (base unit = 1). So selling/buying a larger unit multiplies:
 * e.g. base = PCS, 1 Package = 3 PCS → 1 Package = 3 base PCS.
 */
export const toBaseQuantity = (quantity: number, conversionFactor: number): number => {
  const factor = conversionFactor > 0 ? conversionFactor : 1;
  return quantity * factor;
};

/**
 * Converts base-unit stock back to a quantity expressed in another unit.
 * unitQty = baseQuantity ÷ factor.
 */
export const fromBaseQuantity = (baseQuantity: number, conversionFactor: number): number => {
  const factor = conversionFactor > 0 ? conversionFactor : 1;
  return baseQuantity / factor;
};

/**
 * MRP entered in a product unit → per-base MRP (MRPBase).
 * MRPBase = enteredMrp ÷ conversionFactor.
 */
export const toBaseMrp = (enteredMrp: number, conversionFactor: number): number => {
  if (enteredMrp <= 0) return 0;
  const factor = conversionFactor > 0 ? conversionFactor : 1;
  return enteredMrp / factor;
};

/**
 * Per-base MRP → MRP for a purchase/sale unit.
 * unitMrp = mrpBase × conversionFactor.
 */
export const fromBaseMrp = (mrpBase: number, conversionFactor: number): number => {
  const factor = conversionFactor > 0 ? conversionFactor : 1;
  return mrpBase * factor;
};

/** Re-express MRP when the purchase unit changes (via base). */
export const convertMrpBetweenUnits = (
  mrpInOldUnit: number | null | undefined,
  oldFactor: number,
  newFactor: number,
): number | null => {
  if (mrpInOldUnit == null || mrpInOldUnit <= 0) return null;
  const base = toBaseMrp(mrpInOldUnit, oldFactor);
  if (base <= 0) return null;
  return Math.round(fromBaseMrp(base, newFactor) * 100) / 100;
};
