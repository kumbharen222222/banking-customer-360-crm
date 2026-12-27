import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { BankingApiService } from '../../../core/services/banking-api.service';
import { ServiceRequestsPlaceholder } from './service-requests-placeholder';

describe('ServiceRequestsPlaceholder', () => {
  let role: string;
  let component: ServiceRequestsPlaceholder;
  const employees = [{ id: 'employee-1', fullName: 'Alex Morgan', role: 'OperationsOfficer', employeeCode: 'EMP-1', isActive: true }];
  const api = {
    serviceRequests: vi.fn(() => of([])),
    customers: vi.fn(() => of({ items: [] })),
    employees: vi.fn(() => of({ items: employees })),
    pendingApprovals: vi.fn(() => of([])),
    serviceRequest: vi.fn(() => of({ id: 'request-2', status: 'Pending', description: '', priority: 'Normal' })),
    approvalHistory: vi.fn(() => of([])),
    communicationsByRequest: vi.fn(() => of([]))
  };
  const auth = {
    hasRole: (roles: string[]) => roles.includes(role),
    employee: () => ({ id: 'current-employee', fullName: 'Current Employee', role })
  };

  beforeEach(async () => {
    role = 'Admin';
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [ServiceRequestsPlaceholder],
      providers: [
        { provide: BankingApiService, useValue: api },
        { provide: AuthService, useValue: auth }
      ]
    }).compileComponents();

    component = TestBed.createComponent(ServiceRequestsPlaceholder).componentInstance;
    component.detail.set({ id: 'request-1', status: 'Pending', assignedTo: null });
  });

  afterEach(() => TestBed.resetTestingModule());

  it('formats enum labels without altering the API enum value', () => {
    expect(component.formatEnumLabel('ChequeBook')).toBe('Cheque Book');
    expect(component.formatEnumLabel('DebitCard')).toBe('Debit Card');
    expect(component.formatEnumLabel('AccountUpdate')).toBe('Account Update');
  });

  it('shows only status-appropriate actions after an approval decision', () => {
    expect(component.canEditRequest()).toBe(true);
    expect(component.canAssign()).toBe(true);
    expect(component.canApprove()).toBe(true);
    expect(component.canReject()).toBe(true);
    expect(component.canCancel()).toBe(true);

    component.detail.set({ id: 'request-1', status: 'Approved' });
    expect(component.canEditRequest()).toBe(false);
    expect(component.canAssign()).toBe(false);
    expect(component.canApprove()).toBe(false);
    expect(component.canReject()).toBe(false);
    expect(component.canCancel()).toBe(false);

    component.detail.set({ id: 'request-1', status: 'Rejected' });
    expect(component.canEditRequest()).toBe(false);
    expect(component.canCancel()).toBe(false);
  });

  it('respects role policies and does not expose employee identifiers as names', () => {
    role = 'OperationsOfficer';
    component.employees.set([]);
    expect(component.canApprove()).toBe(true);
    expect(component.canAssign()).toBe(false);
    expect(component.canAssignButDirectoryUnavailable()).toBe(true);

    role = 'RelationshipManager';
    expect(component.canEditRequest()).toBe(true);
    expect(component.canApprove()).toBe(false);
    expect(component.canCancel()).toBe(false);
    expect(component.employeeLabel('8c5e2a19-4f36-4a18-9abd-75f196833c22')).toBe('Employee');
    expect(component.customerName('a0a75352-2983-4872-a893-90a7e93b055c')).toBe('Customer details unavailable');
  });

  it('loads request details and independent histories once when opening the same request', () => {
    component.detail.set(null);
    component.openDetail('request-2');
    component.openDetail('request-2');

    expect(api.serviceRequest).toHaveBeenCalledTimes(1);
    expect(api.approvalHistory).toHaveBeenCalledTimes(1);
    expect(api.communicationsByRequest).toHaveBeenCalledTimes(1);
  });
});
