
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';

const API_URL = 'http://localhost:5229/api';

export interface RegisterRequest {
  firstName: string;
  lastName: string;
  email: string;
  password: string;
  phoneNumber?: string;
}

export interface DoctorRegisterRequest extends RegisterRequest {
  specialty: string;
  licenseNumber: string;
  clinicAddress?: string;
  description?: string;
  consultationFee: number;
}

export interface PharmacistRegisterRequest extends RegisterRequest {
  pharmacyName: string;
  licenseNumber: string;
  pharmacyAddress: string;
  city: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber?: string | null;
  roles: string[];
}

export interface UserProfile {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber?: string | null;
  roles: string[];
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly http = inject(HttpClient);

  // Inscription patient
  register(data: RegisterRequest): Observable<unknown> {
    return this.http.post(`${API_URL}/auth/register`, data);
  }

  // Inscription médecin
  registerDoctor(data: DoctorRegisterRequest): Observable<unknown> {
    return this.http.post(`${API_URL}/doctors/register`, data);
  }

  // Inscription pharmacien
  registerPharmacist(
    data: PharmacistRegisterRequest
  ): Observable<unknown> {
    return this.http.post(`${API_URL}/pharmacist/register`, data);
  }

  // Connexion
  login(data: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(
      `${API_URL}/auth/login`,
      data
    ).pipe(
      tap(response => {
        localStorage.setItem('auth_token', response.token);

        localStorage.setItem(
          'auth_user',
          JSON.stringify({
            id: response.id,
            firstName: response.firstName,
            lastName: response.lastName,
            email: response.email,
            roles: response.roles
          })
        );
      })
    );
  }

  // Vérifier si l'utilisateur est connecté
  isAuthenticated(): boolean {
    return !!localStorage.getItem('auth_token');
  }

  // Récupérer les rôles de l'utilisateur connecté
  getRoles(): string[] {
    const user = localStorage.getItem('auth_user');

    if (!user) {
      return [];
    }

    try {
      const data = JSON.parse(user);

      return (data.roles ?? []).map((role: string) =>
        role.replace(/^ROLE_/, '').toUpperCase()
      );
    } catch {
      return [];
    }
  }

  // Profil utilisateur connecté
  getCurrentUser(): Observable<UserProfile> {
    return this.http.get<UserProfile>(
      `${API_URL}/auth/me`
    );
  }

  // Déconnexion
  logout(): void {
    localStorage.removeItem('auth_token');
    localStorage.removeItem('auth_user');
    localStorage.removeItem('role');
    localStorage.removeItem('email');
  }
}
