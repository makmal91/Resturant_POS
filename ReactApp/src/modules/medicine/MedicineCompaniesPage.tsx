import MedicineMasterPage from './MedicineMasterPage';

const MedicineCompaniesPage = () => (
  <MedicineMasterPage
    kind="company"
    title="Medicine Companies"
    subtitle="Manage pharmaceutical companies / manufacturers for medical products."
    entityLabel="Company"
    permissionModule="Medicine Companies"
  />
);

export default MedicineCompaniesPage;
