
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';

const API_URL = 'http://localhost:5229/api/medicines';

export interface Medicine {
  id: number;
  name: string;
  activeIngredient: string;
  dosage: string;
  form: string;
  description?: string | null;
  requiresPrescription: boolean;
  createdAt: string;
}

export interface MedicineRequest {
  name: string;
  activeIngredient: string;
  dosage: string;
  form: string;
  description?: string;
  requiresPrescription: boolean;
}

@Injectable({
  providedIn: 'root'
})
export class MedicineService {
  private readonly http = inject(HttpClient);

  private getHeaders(): HttpHeaders {
    const token = localStorage.getItem('auth_token');

    return new HttpHeaders({
      Authorization: `Bearer ${token ?? ''}`
    });
  }

  // Afficher tous les médicaments
  getAll(): Observable<Medicine[]> {
    return this.http.get<Medicine[]>(API_URL, {
      headers: this.getHeaders()
    });
  }

  // Afficher un médicament par ID
  getById(id: number): Observable<Medicine> {
    return this.http.get<Medicine>(`${API_URL}/${id}`, {
      headers: this.getHeaders()
    });
  }

  // Ajouter un médicament
  create(data: MedicineRequest): Observable<Medicine> {
    return this.http.post<Medicine>(API_URL, data, {
      headers: this.getHeaders()
    });
  }

  // Modifier un médicament
  update(id: number, data: MedicineRequest): Observable<unknown> {
    return this.http.put(`${API_URL}/${id}`, data, {
      headers: this.getHeaders()
    });
  }

  // Supprimer un médicament
  delete(id: number): Observable<unknown> {
    return this.http.delete(`${API_URL}/${id}`, {
      headers: this.getHeaders()
    });
  }
}
