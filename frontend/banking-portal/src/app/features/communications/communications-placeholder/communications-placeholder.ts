import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { BankingApiService } from '../../../core/services/banking-api.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-communications-placeholder',
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  templateUrl: './communications-placeholder.html',
  styleUrl: './communications-placeholder.scss',
})
export class CommunicationsPlaceholder {
  private readonly api = inject(BankingApiService);
  private readonly fb = inject(FormBuilder);
  readonly customers = signal<any[]>([]);
  readonly requests = signal<any[]>([]);
  readonly communications = signal<any[]>([]);
  readonly error = signal('');
  readonly toast = signal('');
  readonly showForm = signal(false);
  readonly saving = signal(false);
  readonly form = this.fb.nonNullable.group({
    customerId: ['', Validators.required],
    serviceRequestId: ['', Validators.required],
    channel: ['Email', Validators.required],
    subject: ['', [Validators.required, Validators.maxLength(200)]],
    message: ['', [Validators.required, Validators.maxLength(4000)]]
  });
  customerId = '';
  constructor() { this.api.customers(1, 100).subscribe({ next: value => this.customers.set(value.items ?? []) }); }
  selectCustomer() {
    this.communications.set([]);
    if (!this.customerId) return;
    this.api.communicationsByCustomer(this.customerId).subscribe({ next: value => this.communications.set(value), error: () => this.error.set('Unable to load communications.') });
  }
  openForm() {
    this.form.reset({ customerId: this.customerId || '', serviceRequestId: '', channel: 'Email', subject: '', message: '' });
    this.loadRequests(this.customerId);
    this.showForm.set(true);
  }
  customerChanged() {
    this.form.patchValue({ serviceRequestId: '' });
    this.loadRequests(this.form.controls.customerId.value);
  }
  private loadRequests(customerId: string) {
    this.requests.set([]);
    if (!customerId) return;
    this.api.serviceRequestsByCustomer(customerId).subscribe({ next: value => this.requests.set(value) });
  }
  submit() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.saving.set(true);
    const payload = this.form.getRawValue();
    const request = this.requests().find(item => item.id === payload.serviceRequestId);
    if (!request || request.customerId !== payload.customerId) {
      this.error.set('Selected service request does not belong to the selected customer.');
      this.saving.set(false);
      return;
    }
    this.api.createCommunication(payload).subscribe({
      next: () => {
        this.saving.set(false);
        this.showForm.set(false);
        this.toast.set('Communication recorded.');
        this.customerId = payload.customerId;
        this.selectCustomer();
      },
      error: (error) => { this.saving.set(false); this.error.set(error?.error?.title || 'Unable to record communication.'); }
    });
  }
}
