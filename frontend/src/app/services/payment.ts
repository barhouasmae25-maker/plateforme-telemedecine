
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';

const API_URL = 'http://localhost:5229/api';

export interface PaymentResponse {
  id: number;
  appointmentId: number;
  amount: number;
  currency: string;
  status: number; // 0 Pending, 1 Paid, 2 Failed, 3 Refunded
  paymentMethod: string;
  createdAt: string;
  paidAt: string | null;
}

export interface PaymentApiResponse {
  message: string;
  payment: PaymentResponse;
}

@Injectable({
  providedIn: 'root'
})
export class PaymentService {
  private readonly http = inject(HttpClient);

  private getHeaders(): HttpHeaders {
    const token = localStorage.getItem('auth_token');

    return new HttpHeaders({
      Authorization: `Bearer ${token ?? ''}`,
      'Content-Type': 'application/json'
    });
  }

  // Initialiser un paiement
  initiatePayment(
    appointmentId: number
  ): Observable<PaymentApiResponse> {
    return this.http.post<PaymentApiResponse>(
      `${API_URL}/payments/appointments/${appointmentId}/initiate`,
      {},
      { headers: this.getHeaders() }
    );
  }

  // Simuler un paiement
  simulatePayment(
    paymentId: number,
    success: boolean
  ): Observable<PaymentApiResponse> {
    return this.http.post<PaymentApiResponse>(
      `${API_URL}/payments/${paymentId}/simulate`,
      { success },
      { headers: this.getHeaders() }
    );
  }

  // Récupérer le paiement d'un rendez-vous
  getPaymentByAppointment(
    appointmentId: number
  ): Observable<PaymentApiResponse> {
    return this.http.get<PaymentApiResponse>(
      `${API_URL}/payments/appointments/${appointmentId}`,
      { headers: this.getHeaders() }
    );
  }
}
