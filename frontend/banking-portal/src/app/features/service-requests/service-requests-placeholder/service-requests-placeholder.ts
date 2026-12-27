import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, HostListener, inject, signal } from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, debounceTime, distinctUntilChanged, finalize, forkJoin, map, Observable, of, shareReplay, switchMap, tap } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { BankingApiService } from '../../../core/services/banking-api.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-service-requests-placeholder',
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './service-requests-placeholder.html',
  styleUrl: './service-requests-placeholder.scss',
})
export class ServiceRequestsPlaceholder {
  private readonly api = inject(BankingApiService);
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly customerLookups = new Map<string, Observable<any>>();
  private readonly employeeSearchCache = new Map<string, any[]>();

  readonly requests = signal<any[]>([]);
  readonly customers = signal<any[]>([]);
  readonly employees = signal<any[]>([]);
  readonly employeeSearchResults = signal<any[] | null>(null);
  readonly pending = signal<any[]>([]);
  readonly detail = signal<any>(null);
  readonly approvalHistory = signal<any[]>([]);
  readonly communications = signal<any[]>([]);
  readonly error = signal('');
  readonly toast = signal('');
  readonly detailError = signal('');
  readonly detailSuccess = signal('');
  readonly approvalError = signal('');
  readonly communicationError = signal('');
  readonly customerLookupError = signal('');
  readonly employeeDirectoryError = signal('');
  readonly showCreate = signal(false);
  readonly showDetail = signal(false);
  readonly saving = signal(false);
  readonly detailLoading = signal(false);
  readonly detailActionLoading = signal(false);
  readonly detailActionInProgress = signal('');
  readonly employeeSearchLoading = signal(false);
  readonly employeeSearch = new FormControl('', { nonNullable: true });

  readonly form = this.fb.nonNullable.group({
    customerId: ['', Validators.required],
    requestType: ['ChequeBook', Validators.required],
    description: ['', [Validators.required, Validators.maxLength(500)]],
    priority: ['Normal', Validators.required]
  });
  readonly editForm = this.fb.nonNullable.group({
    description: ['', [Validators.required, Validators.maxLength(500)]],
    priority: ['Normal', Validators.required]
  });
  readonly assignForm = this.fb.nonNullable.group({ employeeId: ['', Validators.required] });
  readonly approvalRemarks = this.fb.nonNullable.control('');
  readonly communicationForm = this.fb.nonNullable.group({
    channel: ['Email', Validators.required],
    subject: ['', Validators.required],
    message: ['', Validators.required]
  });

  constructor() {
    this.load();
    this.api.customers(1, 100).subscribe({
      next: value => this.customers.set(value.items ?? []),
      error: error => this.error.set(this.apiErrorMessage(error, 'Customer directory is unavailable.'))
    });
    if (this.auth.hasRole(['Admin'])) {
      this.api.employees(1, 100).subscribe({
        next: value => this.employees.set((value.items ?? []).filter((employee: any) => employee.isActive !== false)),
        error: error => this.employeeDirectoryError.set(this.apiErrorMessage(error, 'Employee directory is unavailable.'))
      });
      this.employeeSearch.valueChanges.pipe(
        map(query => query.trim()),
        debounceTime(250),
        distinctUntilChanged(),
        switchMap(query => {
          if (!query) {
            this.employeeSearchResults.set(null);
            this.employeeDirectoryError.set('');
            return of(null);
          }
          const cached = this.employeeSearchCache.get(query.toLocaleLowerCase());
          if (cached) {
            this.employeeSearchResults.set(cached);
            return of(null);
          }
          this.employeeSearchLoading.set(true);
          this.employeeSearchResults.set([]);
          return this.api.employees(1, 100, query).pipe(
            map(value => (value.items ?? []).filter((employee: any) => employee.isActive !== false)),
            tap(value => {
              this.employeeSearchCache.set(query.toLocaleLowerCase(), value);
              this.employeeDirectoryError.set('');
            }),
            catchError(error => {
              this.employeeDirectoryError.set(this.apiErrorMessage(error, 'Unable to search the employee directory.'));
              return of([]);
            }),
            finalize(() => this.employeeSearchLoading.set(false)),
            tap(value => {
              if (this.employeeSearch.value.trim() === query) this.employeeSearchResults.set(value);
            })
          );
        })
      ).subscribe(() => this.employeeSearchLoading.set(false));
    }
    this.loadPending();
  }

  load(): void {
    this.api.serviceRequests().subscribe({
      next: value => { this.requests.set(value); this.error.set(''); },
      error: error => this.error.set(this.apiErrorMessage(error, 'Unable to load service requests.'))
    });
  }

  loadPending(): void {
    this.api.pendingApprovals().subscribe({
      next: value => this.pending.set(value),
      error: error => this.error.set(this.apiErrorMessage(error, 'Unable to load pending approvals.'))
    });
  }

  openCreate(): void {
    this.form.reset({ customerId: '', requestType: 'ChequeBook', description: '', priority: 'Normal' });
    this.showCreate.set(true);
  }

  submitCreate(): void {
    if (this.form.invalid || this.saving()) { this.form.markAllAsTouched(); return; }
    this.saving.set(true);
    this.api.createServiceRequest(this.form.getRawValue()).subscribe({
      next: () => {
        this.saving.set(false);
        this.showCreate.set(false);
        this.toast.set('Service request created.');
        this.load();
      },
      error: error => {
        this.saving.set(false);
        this.error.set(this.apiErrorMessage(error, 'Unable to create service request.'));
      }
    });
  }

  openDetail(id: string): void {
    if (this.detailLoading() || this.detailActionLoading()) return;
    this.detailError.set('');
    this.detailSuccess.set('');
    this.approvalRemarks.reset('');
    this.communicationForm.reset({ channel: 'Email', subject: '', message: '' });
    this.employeeSearch.setValue('', { emitEvent: false });
    this.employeeSearchResults.set(null);
    if (this.detail()?.id === id) {
      this.showDetail.set(true);
      this.customerLookupError.set('');
      this.ensureCustomerLoaded(this.detail()?.customerId);
      return;
    }

    this.detail.set(null);
    this.approvalHistory.set([]);
    this.communications.set([]);
    this.detailError.set('');
    this.detailSuccess.set('');
    this.approvalError.set('');
    this.communicationError.set('');
    this.customerLookupError.set('');
    this.showDetail.set(true);
    this.loadDetailBundle(id);
  }

  private loadDetailBundle(id: string): void {
    this.detailLoading.set(true);
    this.approvalError.set('');
    this.communicationError.set('');
    forkJoin({
      request: this.api.serviceRequest(id),
      approvals: this.api.approvalHistory(id).pipe(catchError(error => {
        this.approvalError.set(this.apiErrorMessage(error, 'Approval history is unavailable.'));
        return of([]);
      })),
      communications: this.api.communicationsByRequest(id).pipe(catchError(error => {
        this.communicationError.set(this.apiErrorMessage(error, 'Communication history is unavailable.'));
        return of([]);
      }))
    }).subscribe({
      next: result => {
        this.detail.set(result.request);
        this.approvalHistory.set(result.approvals ?? []);
        this.communications.set(result.communications ?? []);
        this.editForm.reset({
          description: result.request.description ?? '',
          priority: result.request.priority ?? 'Normal'
        });
        this.assignForm.reset({ employeeId: result.request.assignedTo ?? '' });
        this.ensureCustomerLoaded(result.request.customerId);
        this.detailLoading.set(false);
      },
      error: error => {
        this.detailLoading.set(false);
        this.detailError.set(this.apiErrorMessage(error, 'Unable to load service request details.'));
      }
    });
  }

  edit(): void {
    if (!this.canEditRequest() || this.detailActionLoading()) return;
    if (this.editForm.invalid) { this.editForm.markAllAsTouched(); return; }
    this.detailActionLoading.set(true);
    this.detailActionInProgress.set('edit');
    this.api.updateServiceRequest(this.detail().id, this.editForm.getRawValue()).subscribe({
      next: () => this.finishMutation('Service request updated.', true),
      error: error => this.failMutation(error, 'Unable to update service request.')
    });
  }

  assign(): void {
    if (!this.canAssign() || this.detailActionLoading()) return;
    if (this.assignForm.invalid) { this.assignForm.markAllAsTouched(); return; }
    this.detailActionLoading.set(true);
    this.detailActionInProgress.set('assign');
    this.api.assignServiceRequest(this.detail().id, this.assignForm.getRawValue().employeeId).subscribe({
      next: () => this.finishMutation('Service request assigned.', true),
      error: error => this.failMutation(error, 'Unable to assign service request.')
    });
  }

  cancel(): void {
    if (!this.canCancel() || this.detailActionLoading()) return;
    if (!confirm('Cancel this service request?')) return;
    this.detailActionLoading.set(true);
    this.detailActionInProgress.set('cancel');
    this.api.cancelServiceRequest(this.detail().id).subscribe({
      next: () => this.finishMutation('Service request cancelled.', true),
      error: error => this.failMutation(error, 'Unable to cancel service request.')
    });
  }

  approve(): void {
    if (!this.canApprove() || this.detailActionLoading()) return;
    if (!confirm('Approve this service request?')) return;
    this.detailActionLoading.set(true);
    this.detailActionInProgress.set('approve');
    this.api.approveServiceRequest(this.detail().id, this.approvalRemarks.value.trim()).subscribe({
      next: () => this.finishMutation('Service request approved.', true),
      error: error => this.failMutation(error, 'Unable to approve service request.')
    });
  }

  reject(): void {
    if (!this.canReject() || this.detailActionLoading()) return;
    if (!this.approvalRemarks.value.trim()) {
      this.approvalRemarks.markAsTouched();
      this.detailError.set('Rejection remarks are required.');
      return;
    }
    if (!confirm('Reject this service request?')) return;
    this.detailActionLoading.set(true);
    this.detailActionInProgress.set('reject');
    this.api.rejectServiceRequest(this.detail().id, this.approvalRemarks.value.trim()).subscribe({
      next: () => this.finishMutation('Service request rejected.', true),
      error: error => this.failMutation(error, 'Unable to reject service request.')
    });
  }

  recordCommunication(): void {
    if (!this.canRecordCommunication() || this.detailActionLoading()) return;
    if (this.communicationForm.invalid) { this.communicationForm.markAllAsTouched(); return; }
    this.detailActionLoading.set(true);
    this.detailActionInProgress.set('communication');
    this.api.createCommunication({
      serviceRequestId: this.detail().id,
      customerId: this.detail().customerId,
      ...this.communicationForm.getRawValue(),
      subject: this.communicationForm.controls.subject.value.trim(),
      message: this.communicationForm.controls.message.value.trim()
    }).subscribe({
      next: () => {
        this.detailActionLoading.set(false);
        this.detailActionInProgress.set('');
        this.communicationForm.reset({ channel: 'Email', subject: '', message: '' });
        this.detailSuccess.set('Communication recorded.');
        this.detailError.set('');
        this.loadCommunications(this.detail().id);
      },
      error: error => this.failMutation(error, 'Unable to record communication.')
    });
  }

  private loadCommunications(id: string): void {
    this.communicationError.set('');
    this.api.communicationsByRequest(id).subscribe({
      next: value => this.communications.set(value ?? []),
      error: error => this.communicationError.set(this.apiErrorMessage(error, 'Communication history is unavailable.'))
    });
  }

  private finishMutation(message: string, refreshPending: boolean): void {
    this.detailActionLoading.set(false);
    this.detailActionInProgress.set('');
    this.detailSuccess.set(message);
    this.detailError.set('');
    this.toast.set(message);
    this.load();
    if (refreshPending) this.loadPending();
    this.loadDetailBundle(this.detail().id);
  }

  private failMutation(error: any, fallback: string): void {
    this.detailActionLoading.set(false);
    this.detailActionInProgress.set('');
    this.detailError.set(this.apiErrorMessage(error, fallback));
  }

  canEditRequest(): boolean {
    return this.isActiveStatus() && this.auth.hasRole([
      'Admin', 'RelationshipManager', 'SupportAgent', 'OperationsOfficer'
    ]);
  }

  canAssign(): boolean {
    return this.isActiveStatus() && this.auth.hasRole(['Admin']) && this.employees().length > 0;
  }

  canAssignButDirectoryUnavailable(): boolean {
    return this.isActiveStatus() &&
      this.auth.hasRole(['OperationsOfficer', 'Admin']) &&
      this.employees().length === 0;
  }

  employeeAssignmentNotice(): string {
    if (this.auth.hasRole(['Admin'])) {
      return this.employeeDirectoryError() || 'No active employees are available for assignment.';
    }
    return 'Assignment is permitted for Operations Officers, but the employee directory is restricted to administrators.';
  }

  canApprove(): boolean {
    return this.isApprovalStatus() && this.auth.hasRole(['Admin', 'OperationsOfficer']);
  }

  canReject(): boolean {
    return this.canApprove();
  }

  canCancel(): boolean {
    return this.isActiveStatus() && this.auth.hasRole(['Admin', 'OperationsOfficer']);
  }

  canRecordCommunication(): boolean {
    return this.auth.hasRole(['Admin', 'RelationshipManager', 'SupportAgent', 'OperationsOfficer']);
  }

  isActiveStatus(): boolean {
    return ['Pending', 'UnderReview', 'Processing'].includes(this.detail()?.status);
  }

  isApprovalStatus(): boolean {
    return ['Pending', 'UnderReview'].includes(this.detail()?.status);
  }

  customerById(id: string | null | undefined): any {
    if (!id) return undefined;
    return this.customers().find(customer => customer.id === id);
  }

  customerName(id: string | null | undefined): string {
    const customer = this.customerById(id);
    if (!customer) return 'Customer details unavailable';
    const name = [customer.firstName, customer.lastName].filter(Boolean).join(' ').trim();
    return name || 'Customer profile';
  }

  customerNumber(id: string | null | undefined): string {
    return this.customerById(id)?.customerNumber || '—';
  }

  assignedEmployeeLabel(): string {
    const id = this.detail()?.assignedTo;
    if (!id) return 'Unassigned';
    return this.employeeLabel(id);
  }

  employeeLabel(id: string | null | undefined): string {
    if (!id) return 'Banking360 employee';
    const currentEmployee = this.auth.employee();
    if (id === currentEmployee?.id) return currentEmployee.fullName || 'Banking360 employee';
    return this.employees().find(employee => employee.id === id)?.fullName || 'Employee';
  }

  filteredEmployees(): any[] {
    const query = this.employeeSearch.value.trim().toLocaleLowerCase();
    if (!query) return this.employees();
    const searchResults = this.employeeSearchResults();
    if (searchResults) return searchResults;
    return this.employees().filter(employee =>
      `${employee.fullName} ${employee.role} ${employee.employeeCode}`.toLocaleLowerCase().includes(query)
    );
  }

  formatEnumLabel(value: string | null | undefined): string {
    if (!value) return '—';
    return value.replace(/([a-z0-9])([A-Z])/g, '$1 $2');
  }

  statusClass(status: string | undefined): string {
    return status?.toLowerCase() || '';
  }

  sortedStatusHistory(): any[] {
    const history = this.detail()?.statusHistory ?? [];
    return [...history].sort((left, right) =>
      new Date(left.changedAt).getTime() - new Date(right.changedAt).getTime()
    );
  }

  statusHistoryTitle(item: any): string {
    const remarks = (item.remarks ?? '').toLocaleLowerCase();
    if (remarks.includes('request created')) return 'Request created';
    if (remarks.includes('assigned to employee')) return 'Request assigned';
    if (item.newStatus === 'Approved') return 'Request approved';
    if (item.newStatus === 'Rejected') return 'Request rejected';
    if (item.newStatus === 'Cancelled') return 'Request cancelled';
    return 'Status updated';
  }

  communicationPreview(message: string | null | undefined): string {
    const preview = message?.trim() || 'No message content.';
    return preview.length > 240 ? `${preview.slice(0, 237)}…` : preview;
  }

  apiErrorMessage(error: any, fallback: string): string {
    return error?.error?.detail || error?.error?.title || error?.error?.message || fallback;
  }

  closeDetails(): void {
    if (this.detailActionLoading()) return;
    this.showDetail.set(false);
    this.detailError.set('');
    this.detailSuccess.set('');
    this.approvalRemarks.reset('');
    this.communicationForm.reset({ channel: 'Email', subject: '', message: '' });
    this.employeeSearch.setValue('', { emitEvent: false });
    this.employeeSearchResults.set(null);
  }

  @HostListener('document:keydown.escape', ['$event'])
  onDialogKeydown(event: Event): void {
    if (!this.showDetail()) return;
    event.preventDefault();
    this.closeDetails();
  }

  private ensureCustomerLoaded(id: string | undefined): void {
    if (!id || this.customerById(id)) return;
    let request = this.customerLookups.get(id);
    if (!request) {
      request = this.api.customer(id).pipe(
        tap(customer => {
          if (customer && !this.customerById(customer.id)) {
            this.customers.update(customers => [...customers, customer]);
          }
          this.customerLookupError.set('');
          this.customerLookups.delete(id);
        }),
        catchError(error => {
          this.customerLookupError.set(this.apiErrorMessage(error, 'Customer details are unavailable.'));
          this.customerLookups.delete(id);
          return of(null);
        }),
        shareReplay({ bufferSize: 1, refCount: false })
      );
      this.customerLookups.set(id, request);
    }
    request.subscribe();
  }
}
