import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { BankingApiService } from '../../../core/services/banking-api.service';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-complaints-placeholder',
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  templateUrl: './complaints-placeholder.html',
  styleUrl: './complaints-placeholder.scss',
})
export class ComplaintsPlaceholder {
  private readonly api = inject(BankingApiService);
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  readonly complaints = signal<any[]>([]);
  readonly customers = signal<any[]>([]);
  readonly categories = signal<any[]>([]);
  readonly employees = signal<any[]>([]);
  readonly detail = signal<any>(null);
  readonly detailLoading = signal(false);
  readonly detailActionLoading = signal(false);
  readonly detailError = signal('');
  readonly detailSuccess = signal('');
  readonly error = signal('');
  readonly toast = signal('');
  readonly showCreate = signal(false);
  readonly showDetail = signal(false);
  readonly saving = signal(false);
  search = '';
  status = '';
  priority = '';
  readonly form = this.fb.nonNullable.group({
    customerId: ['', Validators.required],
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.required, Validators.maxLength(4000)]],
    category: ['', Validators.required],
    priority: ['Medium', Validators.required]
  });
  readonly resolutionForm = this.fb.nonNullable.group({
    resolutionDetails: ['', [Validators.required, Validators.maxLength(4000)]]
  });
  readonly assignmentForm = this.fb.nonNullable.group({
    employeeId: ['', Validators.required],
    comment: ['']
  });
  readonly priorityForm = this.fb.nonNullable.group({
    priority: ['Medium', Validators.required],
    comment: ['']
  });
  readonly noteForm = this.fb.nonNullable.group({
    comment: ['', [Validators.required, Validators.maxLength(4000)]]
  });
  constructor() {
    this.load();
    this.api.customers(1, 100).subscribe({ next: value => this.customers.set(value.items ?? []) });
    this.api.complaintCategories().subscribe({ next: value => this.categories.set(value) });
    if (this.auth.hasRole(['Admin'])) {
      this.api.employees(1, 100).subscribe({
        next: value => this.employees.set(value.items ?? []),
        error: () => this.error.set('Employee directory is unavailable.')
      });
    }
  }
  load() {
    this.api.complaints({ page: 1, pageSize: 20, search: this.search, status: this.status, priority: this.priority }).subscribe({
      next: value => { this.complaints.set(value.items ?? []); this.error.set(''); },
      error: () => this.error.set('Unable to load complaints.')
    });
  }
  openCreate() { this.form.reset({ customerId: '', title: '', description: '', category: '', priority: 'Medium' }); this.showCreate.set(true); }
  submitCreate() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.saving.set(true);
    this.api.createComplaint(this.form.getRawValue()).subscribe({
      next: () => { this.saving.set(false); this.showCreate.set(false); this.toast.set('Complaint registered.'); this.load(); },
      error: (error) => { this.saving.set(false); this.error.set(error?.error?.title || 'Unable to register complaint.'); }
    });
  }
  openDetail(id: string) {
    this.detailLoading.set(true);
    this.detailError.set('');
    this.api.complaint(id).subscribe({
      next: value => {
        this.detail.set(value);
        this.priorityForm.reset({ priority: value.priority, comment: '' });
        const selectedAssignee = this.employees().find(employee =>
          employee.id === value.assignedTo || employee.fullName === value.assignedTo);
        this.assignmentForm.reset({ employeeId: selectedAssignee?.id ?? '', comment: '' });
        this.detailLoading.set(false);
        this.showDetail.set(true);
      },
      error: (error) => {
        this.detailLoading.set(false);
        this.detailError.set(this.apiErrorMessage(error, 'Unable to load complaint details.'));
      }
    });
  }
  refreshDetail() {
    const id = this.detail()?.complaintId;
    if (!id) return;
    this.detailLoading.set(true);
    this.api.complaint(id).subscribe({
      next: value => {
        this.detail.set(value);
        this.priorityForm.patchValue({ priority: value.priority });
        const selectedAssignee = this.employees().find(employee =>
          employee.id === value.assignedTo || employee.fullName === value.assignedTo);
        this.assignmentForm.patchValue({ employeeId: selectedAssignee?.id ?? '' });
        this.detailLoading.set(false);
      },
      error: (error) => {
        this.detailLoading.set(false);
        this.detailError.set(this.apiErrorMessage(error, 'The action succeeded, but complaint details could not be refreshed.'));
      }
    });
  }
  addNote() {
    if (this.noteForm.invalid || !this.canAddNote()) {
      this.noteForm.markAllAsTouched();
      return;
    }
    this.detailActionLoading.set(true);
    const comment = this.noteForm.controls.comment.value.trim();
    this.api.addComplaintNote(this.detail().complaintId, comment).subscribe({
      next: () => {
        this.detailActionLoading.set(false);
        this.noteForm.reset();
        this.setDetailSuccess('Internal note added.');
        this.refreshDetail();
      },
      error: (error) => {
        this.detailActionLoading.set(false);
        this.detailError.set(this.apiErrorMessage(error, 'Unable to add internal note.'));
      }
    });
  }
  changeStatus(status: string) {
    if (!this.canChangeTo(status)) return;
    this.detailActionLoading.set(true);
    this.api.changeComplaintStatus(this.detail().complaintId, { status, comment: this.noteForm.controls.comment.value }).subscribe({
      next: () => {
        this.detailActionLoading.set(false);
        this.setDetailSuccess(`Complaint moved to ${status}.`);
        this.refreshDetail();
      },
      error: (error) => {
        this.detailActionLoading.set(false);
        this.detailError.set(this.apiErrorMessage(error, 'Unable to change complaint status.'));
      }
    });
  }
  resolve() {
    if (!this.canResolve()) return;
    if (this.resolutionForm.invalid) {
      this.resolutionForm.markAllAsTouched();
      return;
    }
    this.detailActionLoading.set(true);
    this.api.resolveComplaint(
      this.detail().complaintId,
      this.resolutionForm.controls.resolutionDetails.value
    ).subscribe({
      next: () => {
        this.detailActionLoading.set(false);
        this.resolutionForm.reset();
        this.setDetailSuccess('Complaint resolved.');
        this.refreshDetail();
      },
      error: (error) => {
        this.detailActionLoading.set(false);
        this.detailError.set(this.apiErrorMessage(error, 'Unable to resolve complaint.'));
      }
    });
  }
  assignComplaint() {
    if (!this.canAssign() || this.assignmentForm.invalid) {
      this.assignmentForm.markAllAsTouched();
      return;
    }
    this.detailActionLoading.set(true);
    const payload = this.assignmentForm.getRawValue();
    this.api.assignComplaint(this.detail().complaintId, {
      assignedTo: payload.employeeId,
      comment: payload.comment
    }).subscribe({
      next: () => {
        this.detailActionLoading.set(false);
        this.setDetailSuccess('Complaint assigned.');
        this.refreshDetail();
      },
      error: (error) => {
        this.detailActionLoading.set(false);
        this.detailError.set(this.apiErrorMessage(error, 'Unable to assign complaint.'));
      }
    });
  }
  updatePriority() {
    if (!this.canUpdatePriority() || this.priorityForm.invalid) {
      this.priorityForm.markAllAsTouched();
      return;
    }
    this.detailActionLoading.set(true);
    this.api.changeComplaintPriority(this.detail().complaintId, this.priorityForm.getRawValue()).subscribe({
      next: () => {
        this.detailActionLoading.set(false);
        this.setDetailSuccess('Complaint priority updated.');
        this.refreshDetail();
      },
      error: (error) => {
        this.detailActionLoading.set(false);
        this.detailError.set(this.apiErrorMessage(error, 'Unable to update priority.'));
      }
    });
  }
  canAssign() {
    return this.isActiveComplaint() &&
      this.auth.hasRole(['OperationsOfficer', 'Admin']) &&
      this.employees().length > 0;
  }
  canUpdatePriority() {
    return this.isActiveComplaint() && this.auth.hasRole(['OperationsOfficer', 'Admin']);
  }
  canAddNote() {
    return this.detail()?.status !== 'Closed' &&
      this.canActOnComplaint();
  }
  canResolve() {
    return this.detail()?.status === 'InProgress' &&
      this.canActOnComplaint();
  }
  canChangeTo(status: string) {
    if (status === 'InProgress') {
      return this.detail()?.status === 'Assigned' &&
        this.canActOnComplaint();
    }
    if (status === 'Closed') {
      return this.detail()?.status === 'Resolved' &&
        this.auth.hasRole(['OperationsOfficer', 'Admin']);
    }
    return false;
  }
  isActiveComplaint() {
    return ['Open', 'Assigned', 'InProgress'].includes(this.detail()?.status);
  }
  private canActOnComplaint() {
    const role = this.auth.employee()?.role;
    if (role === 'Admin' || role === 'OperationsOfficer') return true;
    return role === 'SupportAgent' &&
      this.detail()?.assignedTo === this.auth.employee()?.id;
  }
  canAssignButDirectoryUnavailable() {
    return this.isActiveComplaint() &&
      this.auth.hasRole(['OperationsOfficer']) &&
      this.employees().length === 0;
  }
  assignedEmployeeLabel() {
    const assignedTo = this.detail()?.assignedTo;
    if (!assignedTo) return 'Unassigned';
    const employee = this.employees().find(item => item.id === assignedTo || item.fullName === assignedTo);
    if (employee) return employee.fullName;
    return /^[0-9a-f]{8}-[0-9a-f-]{27}$/i.test(assignedTo) ? 'Assigned employee' : assignedTo;
  }
  employeeLabel(id: string | null | undefined) {
    if (!id) return 'Banking360 employee';
    if (id === this.auth.employee()?.id) return this.auth.employee()?.fullName || 'Banking360 employee';
    const employee = this.employees().find(item => item.id === id || item.fullName === id);
    if (employee) return employee.fullName;
    return /^[0-9a-f]{8}-[0-9a-f-]{27}$/i.test(id) ? 'Banking360 employee' : id;
  }
  historyValueLabel(item: any, value: string | null | undefined) {
    if (!value) return 'Unassigned';
    return item.eventType === 'Assigned' ? this.employeeLabel(value) : value;
  }
  apiErrorMessage(error: any, fallback: string) {
    return error?.error?.detail || error?.error?.title || fallback;
  }
  statusClass(status: string | undefined) {
    return status?.toLowerCase() || '';
  }
  private setDetailSuccess(message: string) {
    this.detailSuccess.set(message);
    this.detailError.set('');
  }
  closeDetails() {
    this.showDetail.set(false);
    this.detail.set(null);
    this.detailError.set('');
    this.detailSuccess.set('');
  }
  onDialogKeydown(event: KeyboardEvent) {
    if (event.key === 'Escape') {
      event.preventDefault();
      this.closeDetails();
    }
  }
  canManage() { return this.auth.hasRole(['Admin', 'RelationshipManager', 'SupportAgent', 'OperationsOfficer']); }
}
