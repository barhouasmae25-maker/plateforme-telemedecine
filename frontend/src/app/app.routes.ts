
import { Routes } from '@angular/router';

import { Accueil } from './pages/accueil/accueil';
import { Login } from './pages/login/login';
import { Register } from './pages/register/register';

import { PatientComponent } from './pages/patient/patient';
import { AdminComponent } from './pages/admin/admin';
import { Medecin } from './pages/medecin/medecin';
import { Pharmacien } from './pages/pharmacien/pharmacien';
import { VerifyPrescriptionComponent } from './pages/verify-prescription';

import { authGuard } from './guards/auth.guard';
import { roleGuard } from './guards/role.guard';

export const routes: Routes = [
  // Pages publiques
  { path: '', component: Accueil },
  { path: 'login', component: Login },
  { path: 'register', component: Register },
  { path: 'verify-prescription/:id', component: VerifyPrescriptionComponent },

  // Espace Patient
  {
    path: 'patient',
    component: PatientComponent,
    canActivate: [authGuard, roleGuard],
    data: { roles: ['PATIENT'] }
  },

  // Espace Admin
  {
    path: 'admin',
    component: AdminComponent,
    canActivate: [authGuard, roleGuard],
    data: { roles: ['ADMIN'] }
  },

  // Espace Médecin
  {
    path: 'medecin',
    component: Medecin,
    canActivate: [authGuard, roleGuard],
    data: { roles: ['MEDECIN'] }
  },

  // Espace Pharmacien
  {
    path: 'pharmacien',
    component: Pharmacien,
    canActivate: [authGuard, roleGuard],
    data: { roles: ['PHARMACIEN'] }
  },

  // Route inconnue
  { path: '**', redirectTo: '' }
];
