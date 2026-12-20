import BranchMasterPage from './BranchMasterPage';

const TaxRatePage = () => (
  <BranchMasterPage
    type="tax-rate"
    title="Tax Rates"
    subtitle="Item-wise sales tax rates (e.g. GST 18%, Reduced 5%, Exempt 0%). Assign a rate on each product, then turn tax on in Module Settings."
    entityLabel="Tax Rate"
    permissionModule="Tax Rates"
    showRate
    showDescription
  />
);

export default TaxRatePage;
