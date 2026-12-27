import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';
import { MainLayout } from './layout/main-layout/main-layout';
import { LoginComponent } from './features/auth/login.component';
import { ForbiddenComponent } from './features/auth/forbidden.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'forbidden', component: ForbiddenComponent, canActivate: [authGuard] },
  {
    path: '',
    component: MainLayout,
    canActivate: [authGuard],
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard', loadComponent: () => import('./features/dashboard/dashboard-placeholder/dashboard-placeholder').then(m => m.DashboardPlaceholder) },
      { path: 'customers', loadComponent: () => import('./features/customers/customers-placeholder/customers-placeholder').then(m => m.CustomersPlaceholder) },
      { path: 'customers/:id/overview', loadComponent: () => import('./features/customers/customer-overview/customer-overview').then(m => m.CustomerOverview) },
      { path: 'accounts', loadComponent: () => import('./features/accounts/accounts-placeholder/accounts-placeholder').then(m => m.AccountsPlaceholder) },
      { path: 'transactions', loadComponent: () => import('./features/accounts/accounts-placeholder/accounts-placeholder').then(m => m.AccountsPlaceholder) },
      { path: 'complaints', loadComponent: () => import('./features/complaints/complaints-placeholder/complaints-placeholder').then(m => m.ComplaintsPlaceholder) },
      { path: 'service-requests', loadComponent: () => import('./features/service-requests/service-requests-placeholder/service-requests-placeholder').then(m => m.ServiceRequestsPlaceholder) },
      { path: 'communications', loadComponent: () => import('./features/communications/communications-placeholder/communications-placeholder').then(m => m.CommunicationsPlaceholder) },
      { path: 'employees', loadComponent: () => import('./features/employees/employees-placeholder/employees-placeholder').then(m => m.EmployeesPlaceholder), canActivate: [roleGuard], data: { roles: ['Admin'] } }
    ]
  },
  { path: '**', redirectTo: 'dashboard' }
];
