
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';

const API_URL = 'http://localhost:5229/api';

export interface Consultation {
  id: number;
  appointmentId: number;
  meetingUrl: string;
  status: 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';
  startedAt: string | null;
  endedAt: string | null;
}

export interface ConsultationResponse {
  message: string;
  consultation: Consultation;
}

@Injectable({
  providedIn: 'root'
})
export class ConsultationService {
  private readonly http = inject(HttpClient);

  private getHeaders(): HttpHeaders {
    const token = localStorage.getItem('auth_token');

    return new HttpHeaders({
      Authorization: token ? `Bearer ${token}` : ''
    });
  }

  getForPatient(appointmentId: number): Observable<Consultation> {
    return this.http.get<Consultation>(
      `${API_URL}/consultations/patient/${appointmentId}`,
      { headers: this.getHeaders() }
    );
  }

  getForDoctor(appointmentId: number): Observable<Consultation> {
    return this.http.get<Consultation>(
      `${API_URL}/consultations/doctor/${appointmentId}`,
      { headers: this.getHeaders() }
    );
  }

  startConsultation(appointmentId: number): Observable<ConsultationResponse> {
    return this.http.post<ConsultationResponse>(
      `${API_URL}/consultations/${appointmentId}/start`,
      {},
      { headers: this.getHeaders() }
    );
  }

  endConsultation(appointmentId: number): Observable<ConsultationResponse> {
    return this.http.post<ConsultationResponse>(
      `${API_URL}/consultations/${appointmentId}/end`,
      {},
      { headers: this.getHeaders() }
    );
  }
}
