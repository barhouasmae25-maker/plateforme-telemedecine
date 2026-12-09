
import { CommonModule } from '@angular/common';
import {
  Component,
  OnInit,
  ChangeDetectorRef,
  inject
} from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { finalize, timeout } from 'rxjs';

import {
  PrescriptionService,
  SignatureVerificationResponse
} from '../services/prescription';

@Component({
  selector: 'app-verify-prescription',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './verify-prescription.html',
  styleUrl: './verify-prescription.scss'
})
export class VerifyPrescriptionComponent implements OnInit {

  private readonly route = inject(ActivatedRoute);
  private readonly prescriptionService = inject(PrescriptionService);
  private readonly cdr = inject(ChangeDetectorRef);

  prescriptionId: number | null = null;
  result: SignatureVerificationResponse | null = null;

  isLoading = true;
  errorMessage = '';

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));

    if (!Number.isInteger(id) || id <= 0) {
      this.errorMessage = 'Identifiant d’ordonnance invalide.';
      this.isLoading = false;
      this.cdr.detectChanges();
      return;
    }

    this.prescriptionId = id;
    this.verify();
  }

  verify(): void {
    if (this.prescriptionId === null) {
      return;
    }

    this.isLoading = true;
    this.errorMessage = '';
    this.result = null;

    this.cdr.detectChanges();

    this.prescriptionService
      .verifyPrescriptionPublic(this.prescriptionId)
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.isLoading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (response: SignatureVerificationResponse) => {
          console.log('Verification response:', response);

          this.result = response;
          this.isLoading = false;

          this.cdr.detectChanges();
        },

        error: (error) => {
          console.error('Verification error:', error);

          this.isLoading = false;

          if (error.status === 404) {
            this.errorMessage = 'Ordonnance introuvable.';
          } else {
            this.errorMessage =
              'Impossible de vérifier la signature. Réessayez plus tard.';
          }

          this.cdr.detectChanges();
        }
      });
  }
}

