
import { Component, ChangeDetectorRef, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../services/auth';

type AccountType = 'PATIENT' | 'MEDECIN' | 'PHARMACIEN';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './register.html',
  styleUrl: './register.scss'
})
export class Register {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly cdr = inject(ChangeDetectorRef);

  accountType: AccountType = 'PATIENT';

  // Informations communes
  firstName = '';
  lastName = '';
  email = '';
  phoneNumber = '';
  password = '';
  confirmPassword = '';

  // Informations médecin
  specialty = '';
  doctorLicenseNumber = '';
  clinicAddress = '';
  description = '';
  consultationFee: number | null = null;

  // Informations pharmacien
  pharmacyName = '';
  pharmacistLicenseNumber = '';
  pharmacyAddress = '';
  city = '';

  errorMessage = '';
  validationErrors: string[] = [];
  successMessage = '';
  isLoading = false;

  onAccountTypeChange(): void {
    this.errorMessage = '';
    this.validationErrors = [];
    this.successMessage = '';
  }

  onSubmit(): void {
    this.errorMessage = '';
    this.validationErrors = [];
    this.successMessage = '';

    if (
      !this.firstName.trim() ||
      !this.lastName.trim() ||
      !this.email.trim() ||
      !this.password ||
      !this.confirmPassword
    ) {
      this.errorMessage =
        'Veuillez remplir tous les champs obligatoires.';
      return;
    }

    if (this.password.length < 8) {
      this.errorMessage =
        'Le mot de passe doit contenir au moins 8 caractères.';
      return;
    }

    if (this.password !== this.confirmPassword) {
      this.errorMessage =
        'Les mots de passe ne correspondent pas.';
      return;
    }

    if (this.accountType === 'MEDECIN') {
      if (
        !this.specialty.trim() ||
        !this.doctorLicenseNumber.trim() ||
        this.consultationFee === null ||
        this.consultationFee < 0
      ) {
        this.errorMessage =
          'Veuillez remplir les informations obligatoires du médecin.';
        return;
      }
    }

    if (this.accountType === 'PHARMACIEN') {
      if (
        !this.pharmacyName.trim() ||
        !this.pharmacistLicenseNumber.trim() ||
        !this.pharmacyAddress.trim() ||
        !this.city.trim()
      ) {
        this.errorMessage =
          'Veuillez remplir toutes les informations de la pharmacie.';
        return;
      }
    }

    this.isLoading = true;

    const commonData = {
      firstName: this.firstName.trim(),
      lastName: this.lastName.trim(),
      email: this.email.trim(),
      password: this.password,
      phoneNumber: this.phoneNumber.trim() || undefined
    };

    let request$;

    if (this.accountType === 'MEDECIN') {
      request$ = this.authService.registerDoctor({
        ...commonData,
        specialty: this.specialty.trim(),
        licenseNumber: this.doctorLicenseNumber.trim(),
        clinicAddress: this.clinicAddress.trim() || undefined,
        description: this.description.trim() || undefined,
        consultationFee: Number(this.consultationFee)
      });
    } else if (this.accountType === 'PHARMACIEN') {
      request$ = this.authService.registerPharmacist({
        ...commonData,
        pharmacyName: this.pharmacyName.trim(),
        licenseNumber: this.pharmacistLicenseNumber.trim(),
        pharmacyAddress: this.pharmacyAddress.trim(),
        city: this.city.trim()
      });
    } else {
      request$ = this.authService.register(commonData);
    }

    request$.subscribe({
      next: () => {
        this.isLoading = false;

        if (this.accountType === 'PATIENT') {
          this.successMessage =
            'Compte créé avec succès ! Vous pouvez vous connecter.';

          this.cdr.detectChanges();

          setTimeout(() => {
            this.router.navigate(['/login']);
          }, 1500);
        } else {
          this.successMessage =
            'Votre demande a été envoyée avec succès. ' +
            'Elle sera examinée par l’administration. ' +
            'Vous pourrez vous connecter après approbation.';
        }

        this.cdr.detectChanges();
      },

      error: (error: HttpErrorResponse) => {
        this.isLoading = false;
        this.errorMessage = '';
        this.validationErrors = [];

        const response = error.error;

        console.log('Register API response:', response);

        if (response && typeof response === 'object') {
          this.errorMessage =
            response.message || 'Impossible de créer le compte.';

          if (Array.isArray(response.errors)) {
            this.validationErrors = response.errors.map(
              (message: unknown) => this.translateError(String(message))
            );
          } else if (
            response.errors &&
            typeof response.errors === 'object'
          ) {
            this.validationErrors = Object.values(response.errors)
              .flat()
              .map((message: unknown) =>
                this.translateError(String(message))
              );
          }
        } else {
          this.errorMessage =
            error.status === 0
              ? 'Impossible de contacter le serveur.'
              : 'Une erreur est survenue lors de la création du compte.';
        }

        this.cdr.detectChanges();
      }
    });
  }

  private translateError(message: string): string {
    const lowerMessage = message.toLowerCase();

    if (lowerMessage.includes('non alphanumeric')) {
      return 'Le mot de passe doit contenir un caractère spécial (@, #, !, etc.).';
    }

    if (lowerMessage.includes('at least one digit')) {
      return 'Le mot de passe doit contenir au moins un chiffre.';
    }

    if (lowerMessage.includes('at least one uppercase')) {
      return 'Le mot de passe doit contenir au moins une lettre majuscule.';
    }

    if (lowerMessage.includes('at least one lowercase')) {
      return 'Le mot de passe doit contenir au moins une lettre minuscule.';
    }

    if (lowerMessage.includes('email')) {
      return 'L’adresse e-mail est invalide ou déjà utilisée.';
    }

    return message;
  }
}
