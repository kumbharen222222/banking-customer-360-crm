import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { catchError, forkJoin, of } from 'rxjs';
import { BankingApiService } from '../../../core/services/banking-api.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
  selector: 'app-customer-overview',
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './customer-overview.html',
  styleUrl: './customer-overview.scss'
})
export class CustomerOverview {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(BankingApiService);
  private readonly fb = inject(FormBuilder);
  readonly activeTab = signal('Overview');
  readonly addresses = signal<any[]>([]);
  readonly relationships = signal<any[]>([]);
  readonly relationshipManagers = signal<any[]>([]);
  readonly showAddressForm = signal(false);
  readonly showAccountForm = signal(false);
  readonly showRelationshipForm = signal(false);
  readonly saving = signal(false);
  readonly toast = signal('');
  readonly addressForm = this.fb.nonNullable.group({
    addressType: ['Residential', Validators.required],
    addressLine1: ['', [Validators.required, Validators.maxLength(200)]],
    addressLine2: ['', Validators.maxLength(200)],
    city: ['', [Validators.required, Validators.maxLength(100)]],
    state: ['', [Validators.required, Validators.maxLength(100)]],
    postalCode: ['', [Validators.required, Validators.maxLength(20)]],
    country: ['', [Validators.required, Validators.maxLength(100)]],
    isPrimary: [false]
  });
  readonly accountForm = this.fb.nonNullable.group({
    accountType: ['Savings', Validators.required],
    branchName: ['Nagpur Main', Validators.required],
    ifscCode: ['HCLB0000123', Validators.required],
    initialBalance: [0, [Validators.required, Validators.min(0)]],
    currency: ['INR', Validators.required]
  });
  readonly relationshipForm = this.fb.nonNullable.group({
    relationshipManagerId: ['', Validators.required]
  });
  readonly customer = signal<any>(null);
  readonly accounts = signal<any[]>([]);
  readonly accountSummary = signal<any>(null);
  readonly complaints = signal<any[]>([]);
  readonly serviceRequests = signal<any[]>([]);
  readonly communications = signal<any[]>([]);
  readonly failures = signal<string[]>([]);
  readonly loading = signal(true);

  constructor() {
    const id = this.route.snapshot.paramMap.get('id')!;
    forkJoin({
      customer: this.api.customer(id).pipe(catchError(() => { this.failures.update(v => [...v, 'Customer']); return of(null); })),
      accounts: this.api.accountsByCustomer(id).pipe(catchError(() => { this.failures.update(v => [...v, 'Accounts']); return of([]); })),
      summary: this.api.accountSummary(id).pipe(catchError(() => of(null))),
      complaints: this.api.complaints({ customerId: id }).pipe(catchError(() => { this.failures.update(v => [...v, 'Complaints']); return of({ items: [] }); })),
      requests: this.api.serviceRequests().pipe(catchError(() => { this.failures.update(v => [...v, 'Service requests']); return of([]); })),
      communications: this.api.communicationsByCustomer(id).pipe(catchError(() => { this.failures.update(v => [...v, 'Communications']); return of([]); }))
    }).subscribe(value => {
      this.customer.set(value.customer);
      this.accounts.set(value.accounts);
      this.accountSummary.set(value.summary);
      const complaintItems = value.complaints?.items ?? value.complaints ?? [];
      this.complaints.set(Array.isArray(complaintItems) ? complaintItems : []);
      this.serviceRequests.set((value.requests as any[]).filter((item: any) => item.customerId === id));
      this.communications.set(value.communications);
      this.loading.set(false);
    });
    this.api.customerAddresses(id).pipe(catchError(() => of([]))).subscribe(value => this.addresses.set(value));
    this.api.relationshipHistory(id).pipe(catchError(() => of([]))).subscribe(value => this.relationships.set(value));
    this.api.employees(1, 100).pipe(catchError(() => of({ items: [] }))).subscribe(value => {
      this.relationshipManagers.set((value.items ?? []).filter((employee: any) => employee.role === 'RelationshipManager' && employee.isActive));
    });
  }
  setTab(tab: string) { this.activeTab.set(tab); }
  submitAddress() {
    if (this.addressForm.invalid) { this.addressForm.markAllAsTouched(); return; }
    const id = this.route.snapshot.paramMap.get('id')!;
    this.saving.set(true);
    this.api.createCustomerAddress(id, this.addressForm.getRawValue()).subscribe({
      next: () => {
        this.saving.set(false);
        this.showAddressForm.set(false);
        this.toast.set('Address added.');
        this.api.customerAddresses(id).subscribe(value => this.addresses.set(value));
      },
      error: (error) => { this.saving.set(false); this.failures.update(v => [...v, error?.error?.title || 'Address save']); }
    });
  }
  setPrimary(addressId: string) {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.api.setPrimaryAddress(id, addressId).subscribe({
      next: () => {
        this.toast.set('Primary address updated.');
        this.api.customerAddresses(id).subscribe(value => this.addresses.set(value));
      }
    });
  }
  deleteAddress(addressId: string) {
    if (!confirm('Delete this address?')) return;
    const id = this.route.snapshot.paramMap.get('id')!;
    this.api.deleteCustomerAddress(id, addressId).subscribe({
      next: () => {
        this.toast.set('Address deleted.');
        this.api.customerAddresses(id).subscribe(value => this.addresses.set(value));
      }
    });
  }
  submitAccount() {
    if (this.accountForm.invalid) { this.accountForm.markAllAsTouched(); return; }
    const id = this.route.snapshot.paramMap.get('id')!;
    this.saving.set(true);
    this.api.createAccount({ customerId: id, ...this.accountForm.getRawValue() }).subscribe({
      next: () => {
        this.saving.set(false);
        this.showAccountForm.set(false);
        this.toast.set('Account created.');
        this.api.accountsByCustomer(id).subscribe(value => this.accounts.set(value));
        this.api.accountSummary(id).subscribe(value => this.accountSummary.set(value));
      },
      error: (error) => { this.saving.set(false); this.failures.update(v => [...v, error?.error?.title || 'Account create']); }
    });
  }
  submitRelationship() {
    if (this.relationshipForm.invalid) { this.relationshipForm.markAllAsTouched(); return; }
    const id = this.route.snapshot.paramMap.get('id')!;
    this.saving.set(true);
    this.api.assignRelationship(id, this.relationshipForm.getRawValue().relationshipManagerId).subscribe({
      next: () => {
        this.saving.set(false);
        this.showRelationshipForm.set(false);
        this.toast.set('Relationship manager assigned.');
        this.api.relationshipHistory(id).subscribe(value => this.relationships.set(value));
        this.api.customer(id).subscribe(value => this.customer.set(value));
      },
      error: (error) => { this.saving.set(false); this.failures.update(v => [...v, error?.error?.title || 'Relationship assignment']); }
    });
  }
  endRelationship() {
    if (!confirm('End the current relationship-manager assignment?')) return;
    const id = this.route.snapshot.paramMap.get('id')!;
    this.api.endRelationship(id).subscribe({
      next: () => {
        this.toast.set('Relationship assignment ended.');
        this.api.relationshipHistory(id).subscribe(value => this.relationships.set(value));
        this.api.customer(id).subscribe(value => this.customer.set(value));
      }
    });
  }
}
