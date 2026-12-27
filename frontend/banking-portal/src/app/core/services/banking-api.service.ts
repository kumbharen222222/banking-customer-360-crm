import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { Account, Customer, CustomerSummary, PagedResponse } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class BankingApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiBaseUrl;

  loginSummary() {
    return this.http.get<CustomerSummary>(`${this.base}/customers/dashboard/summary`);
  }

  customers(page = 1, pageSize = 20, search = '', status = '') {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search) params = params.set('search', search);
    if (status) params = params.set('status', status);
    return this.http.get<PagedResponse<Customer>>(`${this.base}/customers`, { params });
  }

  customer(id: string) {
    return this.http.get<Customer>(`${this.base}/customers/${id}`);
  }

  createCustomer(payload: Partial<Customer>) {
    return this.http.post<Customer>(`${this.base}/customers`, payload);
  }
  updateCustomer(id: string, payload: any) {
    return this.http.put<Customer>(`${this.base}/customers/${id}`, payload);
  }
  updateCustomerStatus(id: string, status: 'Active' | 'Inactive') {
    return this.http.patch<Customer>(`${this.base}/customers/${id}/status`, { status });
  }
  customerAddresses(customerId: string) {
    return this.http.get<any[]>(`${this.base}/customers/${customerId}/addresses`);
  }
  createCustomerAddress(customerId: string, payload: any) {
    return this.http.post<any>(`${this.base}/customers/${customerId}/addresses`, payload);
  }
  updateCustomerAddress(customerId: string, addressId: string, payload: any) {
    return this.http.put<any>(`${this.base}/customers/${customerId}/addresses/${addressId}`, payload);
  }
  setPrimaryAddress(customerId: string, addressId: string) {
    return this.http.patch<any>(`${this.base}/customers/${customerId}/addresses/${addressId}/primary`, {});
  }
  deleteCustomerAddress(customerId: string, addressId: string) {
    return this.http.delete<void>(`${this.base}/customers/${customerId}/addresses/${addressId}`);
  }
  relationshipHistory(customerId: string) {
    return this.http.get<any[]>(`${this.base}/customers/${customerId}/relationships`);
  }
  assignRelationship(customerId: string, relationshipManagerId: string) {
    return this.http.post<any>(`${this.base}/customers/${customerId}/relationships`, { relationshipManagerId });
  }
  endRelationship(customerId: string) {
    return this.http.delete<void>(`${this.base}/customers/${customerId}/relationships/current`);
  }

  accountsByCustomer(customerId: string) {
    return this.http.get<Account[]>(`${this.base}/accounts/customer/${customerId}`);
  }

  accountSummary(customerId: string) {
    return this.http.get<any>(`${this.base}/accounts/customer/${customerId}/summary`);
  }
  account(id: string) {
    return this.http.get<Account>(`${this.base}/accounts/${id}`);
  }
  accountTransactions(accountId: string, params: Record<string, string | number | undefined> = {}) {
    let httpParams = new HttpParams();
    Object.entries(params).forEach(([key, value]) => {
      if (value !== undefined && value !== '') httpParams = httpParams.set(key, String(value));
    });
    return this.http.get<any>(`${this.base}/accounts/${accountId}/transactions`, { params: httpParams });
  }

  createAccount(payload: { customerId: string; accountType: string; branchName: string; ifscCode: string; initialBalance: number; currency: string }) {
    return this.http.post<Account>(`${this.base}/accounts`, payload);
  }

  complaints(params: Record<string, string | number | undefined> = {}) {
    let httpParams = new HttpParams();
    Object.entries(params).forEach(([key, value]) => {
      if (value !== undefined && value !== '') httpParams = httpParams.set(key, String(value));
    });
    return this.http.get<any>(`${this.base}/complaints`, { params: httpParams });
  }
  complaint(id: string) {
    return this.http.get<any>(`${this.base}/complaints/${id}`);
  }
  complaintCategories() {
    return this.http.get<any[]>(`${this.base}/complaints/categories`);
  }
  createComplaint(payload: any) {
    return this.http.post<any>(`${this.base}/complaints`, payload);
  }
  assignComplaint(id: string, payload: any) {
    return this.http.put<any>(`${this.base}/complaints/${id}/assignment`, payload);
  }
  changeComplaintPriority(id: string, payload: any) {
    return this.http.put<any>(`${this.base}/complaints/${id}/priority`, payload);
  }
  changeComplaintStatus(id: string, payload: any) {
    return this.http.put<any>(`${this.base}/complaints/${id}/status`, payload);
  }
  addComplaintNote(id: string, comment: string) {
    return this.http.post<any>(`${this.base}/complaints/${id}/notes`, { comment });
  }
  resolveComplaint(id: string, resolutionDetails: string) {
    return this.http.post<any>(`${this.base}/complaints/${id}/resolution`, { resolutionDetails });
  }
  complaintDashboard() {
    return this.http.get<any>(`${this.base}/complaints/dashboard`);
  }

  serviceRequests() {
    return this.http.get<any[]>(`${this.base}/service-requests`);
  }
  serviceRequest(id: string) {
    return this.http.get<any>(`${this.base}/service-requests/${id}`);
  }
  serviceRequestsByCustomer(customerId: string) {
    return this.http.get<any[]>(`${this.base}/service-requests/customer/${customerId}`);
  }
  createServiceRequest(payload: any) {
    return this.http.post<any>(`${this.base}/service-requests`, payload);
  }
  updateServiceRequest(id: string, payload: any) {
    return this.http.put<any>(`${this.base}/service-requests/${id}`, payload);
  }
  assignServiceRequest(id: string, employeeId: string) {
    return this.http.patch<any>(`${this.base}/service-requests/${id}/assign`, employeeId);
  }
  cancelServiceRequest(id: string) {
    return this.http.patch<any>(`${this.base}/service-requests/${id}/cancel`, {});
  }
  pendingApprovals() {
    return this.http.get<any[]>(`${this.base}/approvals/pending`);
  }
  approveServiceRequest(id: string, remarks: string) {
    return this.http.post<any>(`${this.base}/approvals/${id}/approve`, { remarks });
  }
  rejectServiceRequest(id: string, remarks: string) {
    return this.http.post<any>(`${this.base}/approvals/${id}/reject`, { remarks });
  }
  approvalHistory(id: string) {
    return this.http.get<any[]>(`${this.base}/approvals/${id}/history`);
  }

  communicationsByCustomer(customerId: string) {
    return this.http.get<any[]>(`${this.base}/communications/customer/${customerId}`);
  }
  communicationsByRequest(requestId: string) {
    return this.http.get<any[]>(`${this.base}/communications/request/${requestId}`);
  }
  createCommunication(payload: any) {
    return this.http.post<any>(`${this.base}/communications`, payload);
  }
  communication(id: string) {
    return this.http.get<any>(`${this.base}/communications/${id}`);
  }

  employees(page = 1, pageSize = 20, search = '') {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search.trim()) params = params.set('search', search.trim());
    return this.http.get<any>(`${this.base}/employees`, {
      params
    });
  }
  employee(id: string) {
    return this.http.get<any>(`${this.base}/employees/${id}`);
  }
  createEmployee(payload: any) {
    return this.http.post<any>(`${this.base}/employees`, payload);
  }
  updateEmployee(id: string, payload: any) {
    return this.http.put<any>(`${this.base}/employees/${id}`, payload);
  }
  updateEmployeeRole(id: string, role: string) {
    return this.http.patch<any>(`${this.base}/employees/${id}/role`, { role });
  }
  updateEmployeeStatus(id: string, isActive: boolean) {
    return this.http.patch<any>(`${this.base}/employees/${id}/status`, { isActive });
  }
}
