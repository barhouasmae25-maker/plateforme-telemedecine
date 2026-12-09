
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';

const API_URL = 'http://localhost:5229/api';

export interface PrescriptionItem {
  id: number;
  medicineId: number;
  medicineName: string;
  dosage: string;
  frequency: string;
  duration: string;
  quantity: number;
  instructions: string | null;
}

export interface Prescription {
  id: number;
  patientId: number;
  patientName: string;
  doctorId: number;
  doctorName: string;
  notes: string | null;
  createdAt: string;
  validUntil: string | null;
  status: string;
  items: PrescriptionItem[];
  isSigned: boolean;
  signedAt: string | null;
  signatureHash: string | null;
  signatureAlgorithm: string | null;
}

export interface SignatureVerificationResponse {
  isValid: boolean;
  message: string;
}

export interface CreatePrescriptionItemRequest {
  medicineId: number;
  dosage: string;
  frequency: string;
  duration: string;
  quantity: number;
  instructions: string | null;
}

export interface CreatePrescriptionRequest {
  patientId: number;
  notes: string | null;
  validUntil: string | null;
  items: CreatePrescriptionItemRequest[];
}

@Injectable({ providedIn: 'root' })
export class PrescriptionService {
  private readonly http = inject(HttpClient);

  private getHeaders(): HttpHeaders {
    const token = localStorage.getItem('auth_token');

    return new HttpHeaders({
      Authorization: `Bearer ${token ?? ''}`,
      'Content-Type': 'application/json'
    });
  }

  createPrescription(
    data: CreatePrescriptionRequest
  ): Observable<Prescription> {
    return this.http.post<Prescription>(
      `${API_URL}/prescriptions`,
      data,
      { headers: this.getHeaders() }
    );
  }

  getDoctorPrescriptions(): Observable<Prescription[]> {
    return this.http.get<Prescription[]>(
      `${API_URL}/prescriptions/doctor`,
      { headers: this.getHeaders() }
    );
  }

  getPatientPrescriptions(): Observable<Prescription[]> {
    return this.http.get<Prescription[]>(
      `${API_URL}/prescriptions/patient`,
      { headers: this.getHeaders() }
    );
  }

  signPrescription(prescriptionId: number): Observable<Prescription> {
    return this.http.post<Prescription>(
      `${API_URL}/prescriptions/${prescriptionId}/sign`,
      {},
      { headers: this.getHeaders() }
    );
  }

  verifyPrescriptionSignature(
    prescriptionId: number
  ): Observable<SignatureVerificationResponse> {
    return this.http.get<SignatureVerificationResponse>(
      `${API_URL}/prescriptions/${prescriptionId}/verify`,
      { headers: this.getHeaders() }
    );
  }

  verifyPrescriptionPublic(
    prescriptionId: number
  ): Observable<SignatureVerificationResponse> {
    return this.http.get<SignatureVerificationResponse>(
      `${API_URL}/prescriptions/${prescriptionId}/public-verify`
    );
  }

  downloadPrescriptionPdf(prescriptionId: number): Observable<Blob> {
    return this.http.get(
      `${API_URL}/prescriptions/${prescriptionId}/pdf`,
      {
        headers: this.getHeaders(),
        responseType: 'blob'
      }
    );
  }
}
