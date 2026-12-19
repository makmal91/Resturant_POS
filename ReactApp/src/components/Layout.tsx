import React, { useEffect, useState } from 'react';
import { Outlet } from 'react-router-dom';
import Sidebar from './Sidebar';
import TopHeader from './TopHeader';
import { useBranchStore } from '../stores/useBranchStore';
import { useAuth } from '../contexts/AuthContext';

const Layout: React.FC = () => {
  const fetchBranches = useBranchStore((state) => state.fetchBranches);
  const { selectedBranchId } = useAuth();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  useEffect(() => {
    void fetchBranches();
  }, [fetchBranches]);

  useEffect(() => {
    useBranchStore.getState().setSelectedBranchId(selectedBranchId);
  }, [selectedBranchId]);

  return (
    <div className="flex h-screen bg-gray-50 overflow-hidden">
      <Sidebar mobileOpen={mobileMenuOpen} onMobileClose={() => setMobileMenuOpen(false)} />
      <div className="flex-1 min-w-0 flex flex-col overflow-hidden">
        <TopHeader onMenuClick={() => setMobileMenuOpen(true)} />
        <main key={selectedBranchId ?? 'none'} className="flex-1 min-h-0 overflow-auto p-3 sm:p-4 lg:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  );
};

export default Layout;