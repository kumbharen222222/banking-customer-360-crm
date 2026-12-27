import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BankingApiService } from '../../../core/services/banking-api.service';
import { AuthService } from '../../../core/auth/auth.service';
import { Subject, debounceTime, distinctUntilChanged, switchMap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-customers-placeholder',
  imports: [CommonModule, FormsModule, ReactiveFormsModule, RouterLink],
  templateUrl: './customers-placeholder.html',
  styleUrl: './customers-placeholder.scss',
})
export class CustomersPlaceholder {
  private readonly api = inject(BankingApiService);
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  readonly customers = signal<any[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly saving = signal(false);
  readonly toast = signal('');
  private readonly searchInput = new Subject<string>();
  readonly showForm = signal(false);
  readonly editingId = signal<string | null>(null);
  page = 1;
  pageSize = 20;
  totalPages = 1;
  search = '';
  status = '';
  readonly form = this.fb.nonNullable.group({
    firstName: ['', [Validators.required, Validators.maxLength(100)]],
    lastName: ['', [Validators.required, Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    phoneNumber: ['', [Validators.required, Validators.maxLength(32)]],
    dateOfBirth: ['', Validators.required]
  });
  constructor() {
    this.load();
    this.searchInput.pipe(
      debounceTime(300),
      distinctUntilChanged(),
      switchMap(search => this.api.customers(this.page, this.pageSize, search, this.status)),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe({
      next: value => {
        this.customers.set(value.items ?? []);
        this.totalPages = value.totalPages || 1;
        this.loading.set(false);
      },
      error: () => { this.error.set('Unable to search customers.'); this.loading.set(false); }
    });
  }
  searchChanged(value: string) {
    this.search = value;
    this.page = 1;
    this.searchInput.next(value);
  }
  load() {
    this.loading.set(true);
    this.api.customers(this.page, this.pageSize, this.search, this.status).subscribe({
      next: value => {
        this.customers.set(value.items ?? []);
        this.totalPages = value.totalPages || 1;
        this.loading.set(false);
      },
      error: () => { this.error.set('Unable to load customers.'); this.loading.set(false); }
    });
  }
  openCreate() {
    this.editingId.set(null);
    this.form.reset();
    this.showForm.set(true);
  }
  openEdit(customer: any) {
    this.api.customer(customer.id).subscribe({
      next: value => {
        this.editingId.set(value.id);
        this.form.patchValue({
          firstName: value.firstName,
          lastName: value.lastName,
          email: value.email,
          phoneNumber: value.phoneNumber,
          dateOfBirth: value.dateOfBirth
        });
        this.showForm.set(true);
      },
      error: () => this.error.set('Unable to load the customer profile.')
    });
  }
  closeForm() { this.showForm.set(false); this.form.reset(); }
  submit() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.saving.set(true);
    const payload = this.form.getRawValue();
    const request = this.editingId()
      ? this.api.updateCustomer(this.editingId()!, payload)
      : this.api.createCustomer(payload);
    request.subscribe({
      next: () => {
        this.saving.set(false);
        this.showForm.set(false);
        this.toast.set(this.editingId() ? 'Customer updated.' : 'Customer created.');
        this.editingId.set(null);
        this.load();
      },
      error: (error) => {
        this.saving.set(false);
        this.error.set(error?.error?.title || error?.error?.detail || 'Unable to save the customer.');
      }
    });
  }
  changeStatus(customer: any) {
    const nextStatus = customer.status === 'Active' ? 'Inactive' : 'Active';
    if (!confirm(`Change ${customer.firstName} ${customer.lastName} to ${nextStatus}?`)) return;
    this.api.updateCustomerStatus(customer.id, nextStatus).subscribe({
      next: () => { this.toast.set(`Customer status changed to ${nextStatus}.`); this.load(); },
      error: () => this.error.set('Unable to change customer status.')
    });
  }
  canManageStatus() { return this.auth.hasRole(['Admin', 'OperationsOfficer']); }
  canWrite() { return this.auth.hasRole(['Admin', 'RelationshipManager', 'SupportAgent', 'OperationsOfficer']); }
  changePage(nextPage: number) {
    if (nextPage < 1 || nextPage > this.totalPages) return;
    this.page = nextPage;
    this.load();
  }
}
