
import { Routes } from '@angular/router';

import { Accueil } from './pages/accueil/accueil';
import { Login } from './pages/login/login';
import { Register } from './pages/register/register';

import { PatientComponent } from './pages/patient/patient';
import { AdminComponent } from './pages/admin/admin';
import { Medecin } from './pages/medecin/medecin';
import { Pharmacien } from './pages/pharmacien/pharmacien';
import { VerifyPrescriptionComponent } from './pages/verify-prescription';

export const routes: Routes = [
  { path: '', component: Accueil },

  { path: 'login', component: Login },
  { path: 'register', component: Register },

  { path: 'verify-prescription/:id', component: VerifyPrescriptionComponent },

  { path: 'patient', component: PatientComponent },
  { path: 'admin', component: AdminComponent },
  { path: 'medecin', component: Medecin },
  { path: 'pharmacien', component: Pharmacien },

  { path: '**', redirectTo: '' }
];
