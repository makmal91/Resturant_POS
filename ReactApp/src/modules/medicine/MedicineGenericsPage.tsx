import MedicineMasterPage from './MedicineMasterPage';

const MedicineGenericsPage = () => (
  <MedicineMasterPage
    kind="generic"
    title="Medicine Generics"
    subtitle="Manage generic (salt) names for medical products."
    entityLabel="Generic"
    permissionModule="Medicine Generics"
    showDescription
  />
);

export default MedicineGenericsPage;
