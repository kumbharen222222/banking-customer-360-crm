import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  { path: 'dashboard', loadComponent: () => import('./features/dashboard/dashboard-placeholder/dashboard-placeholder').then(m => m.DashboardPlaceholder) },
  { path: 'auth', loadComponent: () => import('./features/auth/auth-placeholder/auth-placeholder').then(m => m.AuthPlaceholder) },
  { path: 'customers', loadComponent: () => import('./features/customers/customers-placeholder/customers-placeholder').then(m => m.CustomersPlaceholder) },
  { path: 'accounts', loadComponent: () => import('./features/accounts/accounts-placeholder/accounts-placeholder').then(m => m.AccountsPlaceholder) },
  { path: 'complaints', loadComponent: () => import('./features/complaints/complaints-placeholder/complaints-placeholder').then(m => m.ComplaintsPlaceholder) },
  { path: 'service-requests', loadComponent: () => import('./features/service-requests/service-requests-placeholder/service-requests-placeholder').then(m => m.ServiceRequestsPlaceholder) },
  { path: 'communications', loadComponent: () => import('./features/communications/communications-placeholder/communications-placeholder').then(m => m.CommunicationsPlaceholder) },
  { path: '**', redirectTo: 'dashboard' }
];
