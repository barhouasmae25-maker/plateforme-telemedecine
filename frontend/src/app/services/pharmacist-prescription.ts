
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';

const API_URL = 'http://localhost:5229/api/prescriptions';

// ===============================
// PRESCRIPTION ITEM
// ===============================

export interface PharmacistPrescriptionItem {
  id: number;
  medicineId: number;
  medicineName: string;
  dosage: string;
  frequency: string;
  duration: string;
  quantity: number;
  instructions: string;
}

// ===============================
// PRESCRIPTION
// ===============================

export interface PharmacistPrescription {
  id: number;
  patientId: number;
  patientName: string;
  doctorId: number;
  doctorName: string;
  notes: string | null;
  createdAt: string;
  validUntil: string | null;
  status: string;
  dispensedAt?: string | null;
  dispensedByPharmacistId?: number | null;
  items: PharmacistPrescriptionItem[];
}

// ===============================
// DISPENSE RESPONSE
// ===============================

export interface DispenseResponse {
  message: string;
  prescription: PharmacistPrescription;
}

// ===============================
// SERVICE
// ===============================

@Injectable({
  providedIn: 'root'
})
export class PharmacistPrescriptionService {

  private readonly http = inject(HttpClient);

  private getHeaders(): HttpHeaders {
    const token = localStorage.getItem('auth_token');

    return new HttpHeaders({
      Authorization: `Bearer ${token ?? ''}`,
      'Content-Type': 'application/json'
    });
  }

  // 1. Get prescriptions available for pharmacist
  getAll(): Observable<PharmacistPrescription[]> {
    return this.http.get<PharmacistPrescription[]>(
      `${API_URL}/pharmacist`,
      { headers: this.getHeaders() }
    );
  }

  // 2. Dispense a prescription
  dispense(id: number): Observable<DispenseResponse> {
    return this.http.post<DispenseResponse>(
      `${API_URL}/${id}/dispense`,
      {},
      { headers: this.getHeaders() }
    );
  }

  // 3. Get dispensing history
  getDispensingHistory(): Observable<PharmacistPrescription[]> {
    return this.http.get<PharmacistPrescription[]>(
      `${API_URL}/dispensing-history`,
      { headers: this.getHeaders() }
    );
  }

  // 4. Get dispensing details
  getDispensingDetails(id: number): Observable<PharmacistPrescription> {
    return this.http.get<PharmacistPrescription>(
      `${API_URL}/dispensing-history/${id}`,
      { headers: this.getHeaders() }
    );
  }
}
