
import {
  Component,
  OnInit,
  inject,
  ChangeDetectorRef
} from '@angular/core';

import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { finalize, timeout } from 'rxjs';

import {
  MedicineService,
  Medicine,
  MedicineRequest
} from '../../services/medicine';

import {
  PharmacyStockService,
  PharmacyStock,
  StockRequest
} from '../../services/pharmacy-stock';

import {
  PharmacistProfileService,
  PharmacistProfile,
  UpdatePharmacistProfileRequest
} from '../../services/pharmacist-profile';

import {
  PharmacistPrescriptionService,
  PharmacistPrescription
} from '../../services/pharmacist-prescription';

@Component({
  selector: 'app-pharmacien',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './pharmacien.html',
  styleUrl: './pharmacien.scss'
})
export class Pharmacien implements OnInit {

  private medicineService = inject(MedicineService);
  private stockService = inject(PharmacyStockService);
  private profileService = inject(PharmacistProfileService);
  private prescriptionService = inject(PharmacistPrescriptionService);
  private cdr = inject(ChangeDetectorRef);

  activeSection = 'dashboard';

  medicines: Medicine[] = [];
  stocks: PharmacyStock[] = [];
  profile: PharmacistProfile | null = null;

  // =========================
  // PRESCRIPTIONS
  // =========================

  prescriptions: PharmacistPrescription[] = [];
  prescriptionLoading = false;
  prescriptionError = '';
  prescriptionCount = 0;
  selectedPrescription: PharmacistPrescription | null = null;

  // =========================
  // DISPENSATION
  // =========================

  dispensingInProgressId: number | null = null;
  dispensingMessage = '';
  dispensingError = '';

  // =========================
  // DISPENSING HISTORY
  // =========================

  dispensingHistory: PharmacistPrescription[] = [];
  historyLoading = false;
  historyError = '';
  historyCount = 0;

  selectedHistoryPrescription: PharmacistPrescription | null = null;
  historyDetailsLoading = false;

  // =========================
  // DASHBOARD STATISTICS
  // =========================

  totalMedicines = 0;
  totalStock = 0;
  lowStockCount = 0;
  availableCount = 0;

  loading = false;
  errorMessage = '';

  // =========================
  // MEDICINES FORM
  // =========================

  showMedicineForm = false;
  editingMedicineId: number | null = null;
  medicineLoading = false;
  medicineMessage = '';
  medicineError = '';

  medicineForm: MedicineRequest = this.emptyMedicineForm();

  // =========================
  // STOCK FORM
  // =========================

  showStockForm = false;
  editingStockId: number | null = null;
  stockLoading = false;
  stockMessage = '';
  stockError = '';

  stockForm: StockRequest = this.emptyStockForm();

  // =========================
  // PROFILE
  // =========================

  profileLoading = false;
  profileSaving = false;
  profileMessage = '';
  profileError = '';

  profileForm: UpdatePharmacistProfileRequest = {
    pharmacyName: '',
    licenseNumber: '',
    pharmacyAddress: '',
    city: ''
  };

  // =========================
  // INIT
  // =========================

  ngOnInit(): void {
    this.loadDashboard();
    this.loadProfile();
  }

  // =========================
  // EMPTY FORMS
  // =========================

  private emptyMedicineForm(): MedicineRequest {
    return {
      name: '',
      activeIngredient: '',
      dosage: '',
      form: '',
      description: '',
      requiresPrescription: false
    };
  }

  private emptyStockForm(): StockRequest {
    return {
      medicineId: 0,
      quantity: 0,
      unitPrice: 0,
      minimumStock: 5
    };
  }

  // =========================
  // NAVIGATION
  // =========================

  setSection(section: string): void {

    this.activeSection = section;

    if (section === 'dashboard') {
      this.loadDashboard();
    }

    if (section === 'profile') {
      this.loadProfile();
    }

    if (section === 'medicines') {
      this.loadMedicines();
    }

    if (section === 'stock' || section === 'alerts') {
      this.loadStock();
      this.loadMedicines();
    }

    if (section === 'prescriptions') {
      this.loadPrescriptions();
    }

    if (section === 'history') {
      this.loadDispensingHistory();
    }
  }

  // =========================
  // DASHBOARD
  // =========================

  loadDashboard(): void {
    this.loadMedicines();
    this.loadStock();
  }

  // =========================
  // PROFILE
  // =========================

  loadProfile(): void {

    this.profileLoading = true;
    this.profileError = '';
    this.profileMessage = '';

    this.profileService.getProfile()
      .pipe(
        timeout(15000),
        finalize(() => {
          this.profileLoading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({

        next: (data: PharmacistProfile) => {

          this.profile = data;

          this.profileForm = {
            pharmacyName: data.pharmacyName ?? '',
            licenseNumber: data.licenseNumber ?? '',
            pharmacyAddress: data.pharmacyAddress ?? '',
            city: data.city ?? ''
          };

          this.cdr.detectChanges();
        },

        error: (error) => {

          console.error('PROFILE ERROR:', error);

          if (error.name === 'TimeoutError') {
            this.profileError =
              'Le serveur ne répond pas. Veuillez réessayer.';
          } else if (error.status === 401) {
            this.profileError =
              'Session expirée. Veuillez vous reconnecter.';
          } else {
            this.profileError =
              error.error?.message ??
              'Impossible de charger le profil.';
          }

          this.cdr.detectChanges();
        }
      });
  }

  saveProfile(): void {

    this.profileMessage = '';
    this.profileError = '';

    const data: UpdatePharmacistProfileRequest = {
      pharmacyName: this.profileForm.pharmacyName.trim(),
      licenseNumber: this.profileForm.licenseNumber.trim(),
      pharmacyAddress: this.profileForm.pharmacyAddress.trim(),
      city: this.profileForm.city.trim()
    };

    if (
      !data.pharmacyName ||
      !data.licenseNumber ||
      !data.pharmacyAddress ||
      !data.city
    ) {
      this.profileError = 'Veuillez remplir tous les champs.';
      return;
    }

    this.profileSaving = true;

    this.profileService.updateProfile(data)
      .pipe(
        finalize(() => {
          this.profileSaving = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({

        next: () => {
          this.profileMessage = 'Profil modifié avec succès.';
          this.loadProfile();
        },

        error: (error) => {

          console.error('PROFILE UPDATE ERROR:', error);

          this.profileError =
            error.error?.message ??
            'Erreur lors de la modification du profil.';

          this.cdr.detectChanges();
        }
      });
  }

  // =========================
  // MEDICINES
  // =========================

  loadMedicines(): void {

    this.medicineService.getAll().subscribe({

      next: (medicines) => {

        this.medicines = medicines;
        this.totalMedicines = medicines.length;
        this.medicineError = '';

        this.cdr.detectChanges();
      },

      error: (error) => {

        console.error('MEDICINES ERROR:', error);

        this.medicineError =
          'Erreur lors du chargement des médicaments.';

        this.cdr.detectChanges();
      }
    });
  }

  openAddMedicineForm(): void {

    this.editingMedicineId = null;
    this.medicineForm = this.emptyMedicineForm();

    this.medicineMessage = '';
    this.medicineError = '';

    this.showMedicineForm = true;
  }

  editMedicine(medicine: Medicine): void {

    this.editingMedicineId = medicine.id;

    this.medicineForm = {
      name: medicine.name,
      activeIngredient: medicine.activeIngredient,
      dosage: medicine.dosage,
      form: medicine.form,
      description: medicine.description ?? '',
      requiresPrescription: medicine.requiresPrescription
    };

    this.medicineMessage = '';
    this.medicineError = '';

    this.showMedicineForm = true;
  }

  saveMedicine(): void {

    this.medicineMessage = '';
    this.medicineError = '';

    const data: MedicineRequest = {
      name: this.medicineForm.name.trim(),
      activeIngredient: this.medicineForm.activeIngredient.trim(),
      dosage: this.medicineForm.dosage.trim(),
      form: this.medicineForm.form.trim(),
      description: this.medicineForm.description?.trim() ?? '',
      requiresPrescription: this.medicineForm.requiresPrescription
    };

    if (
      !data.name ||
      !data.activeIngredient ||
      !data.dosage ||
      !data.form
    ) {
      this.medicineError =
        'Veuillez remplir les champs obligatoires.';
      return;
    }

    this.medicineLoading = true;

    const medicineId = this.editingMedicineId;

    const request = medicineId !== null
      ? this.medicineService.update(medicineId, data)
      : this.medicineService.create(data);

    request.pipe(
      finalize(() => {
        this.medicineLoading = false;
        this.cdr.detectChanges();
      })
    ).subscribe({

      next: () => {

        this.medicineMessage = medicineId !== null
          ? 'Médicament modifié avec succès.'
          : 'Médicament ajouté avec succès.';

        this.closeMedicineForm();
        this.loadMedicines();
      },

      error: (error) => {

        console.error('MEDICINE SAVE ERROR:', error);

        this.medicineError =
          error.error?.message ?? 'Une erreur est survenue.';

        this.cdr.detectChanges();
      }
    });
  }

  deleteMedicine(id: number): void {

    if (!window.confirm(
      'Voulez-vous vraiment supprimer ce médicament ?'
    )) {
      return;
    }

    this.medicineService.delete(id).subscribe({

      next: () => {

        this.medicineMessage =
          'Médicament supprimé avec succès.';

        this.medicineError = '';

        this.loadMedicines();
        this.cdr.detectChanges();
      },

      error: (error) => {

        console.error('DELETE MEDICINE ERROR:', error);

        this.medicineError =
          error.error?.message ??
          'Impossible de supprimer ce médicament.';

        this.cdr.detectChanges();
      }
    });
  }

  closeMedicineForm(): void {

    this.showMedicineForm = false;
    this.editingMedicineId = null;
    this.medicineForm = this.emptyMedicineForm();
  }

  // =========================
  // PHARMACY STOCK
  // =========================

  loadStock(): void {

    this.loading = true;
    this.errorMessage = '';

    this.stockService.getAll()
      .pipe(
        finalize(() => {
          this.loading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({

        next: (stocks) => {

          this.stocks = stocks;
          this.totalStock = stocks.length;

          this.lowStockCount = stocks.filter(
            stock => stock.isLowStock
          ).length;

          this.availableCount = stocks.filter(
            stock => stock.isAvailable
          ).length;

          this.cdr.detectChanges();
        },

        error: (error) => {

          console.error('STOCK ERROR:', error);

          this.errorMessage =
            'Impossible de charger le stock.';

          this.cdr.detectChanges();
        }
      });
  }

  openAddStockForm(): void {

    this.editingStockId = null;
    this.stockForm = this.emptyStockForm();

    this.stockMessage = '';
    this.stockError = '';

    this.showStockForm = true;
    this.loadMedicines();
  }

  editStock(stock: PharmacyStock): void {

    this.editingStockId = stock.id;

    this.stockForm = {
      medicineId: stock.medicineId,
      quantity: stock.quantity,
      unitPrice: stock.unitPrice,
      minimumStock: stock.minimumStock
    };

    this.stockMessage = '';
    this.stockError = '';

    this.showStockForm = true;
    this.loadMedicines();
  }

  saveStock(): void {

    this.stockMessage = '';
    this.stockError = '';

    if (
      !this.stockForm.medicineId ||
      this.stockForm.quantity < 0 ||
      this.stockForm.unitPrice < 0 ||
      this.stockForm.minimumStock < 0
    ) {
      this.stockError =
        'Veuillez vérifier les informations saisies.';
      return;
    }

    const data: StockRequest = {
      medicineId: Number(this.stockForm.medicineId),
      quantity: Number(this.stockForm.quantity),
      unitPrice: Number(this.stockForm.unitPrice),
      minimumStock: Number(this.stockForm.minimumStock)
    };

    this.stockLoading = true;

    const stockId = this.editingStockId;

    const request = stockId !== null
      ? this.stockService.update(stockId, data)
      : this.stockService.add(data);

    request.pipe(
      finalize(() => {
        this.stockLoading = false;
        this.cdr.detectChanges();
      })
    ).subscribe({

      next: () => {

        this.stockMessage = stockId !== null
          ? 'Stock modifié avec succès.'
          : 'Produit ajouté au stock avec succès.';

        this.closeStockForm();
        this.loadStock();
      },

      error: (error) => {

        console.error('STOCK SAVE ERROR:', error);

        this.stockError =
          error.error?.message ??
          'Erreur lors de l’enregistrement du stock.';

        this.cdr.detectChanges();
      }
    });
  }

  deleteStock(id: number): void {

    if (!window.confirm(
      'Voulez-vous supprimer ce produit du stock ?'
    )) {
      return;
    }

    this.stockService.delete(id).subscribe({

      next: () => {

        this.stockMessage =
          'Produit supprimé du stock avec succès.';

        this.stockError = '';

        this.loadStock();
        this.cdr.detectChanges();
      },

      error: (error) => {

        console.error('DELETE STOCK ERROR:', error);

        this.stockError =
          error.error?.message ??
          'Impossible de supprimer ce produit.';

        this.cdr.detectChanges();
      }
    });
  }

  closeStockForm(): void {

    this.showStockForm = false;
    this.editingStockId = null;
    this.stockForm = this.emptyStockForm();
  }

  // =========================
  // PRESCRIPTIONS
  // =========================

  loadPrescriptions(): void {

    this.prescriptionLoading = true;
    this.prescriptionError = '';
    this.dispensingMessage = '';
    this.dispensingError = '';
    this.selectedPrescription = null;

    this.prescriptionService.getAll()
      .pipe(
        timeout(15000),
        finalize(() => {
          this.prescriptionLoading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({

        next: (data) => {

          this.prescriptions = Array.isArray(data) ? data : [];
          this.prescriptionCount = this.prescriptions.length;

          this.cdr.detectChanges();
        },

        error: (error) => {

          console.error('PRESCRIPTIONS ERROR:', error);

          if (error.name === 'TimeoutError') {
            this.prescriptionError =
              'Le serveur ne répond pas. Veuillez réessayer.';
          } else if (error.status === 401) {
            this.prescriptionError =
              'Session expirée. Veuillez vous reconnecter.';
          } else if (error.status === 403) {
            this.prescriptionError =
              'Accès refusé : cette section est réservée aux pharmaciens.';
          } else {
            this.prescriptionError =
              error.error?.message ??
              'Impossible de charger les ordonnances.';
          }

          this.cdr.detectChanges();
        }
      });
  }

  viewPrescription(
    prescription: PharmacistPrescription
  ): void {

    this.selectedPrescription = prescription;
    this.dispensingMessage = '';
    this.dispensingError = '';
  }

  closePrescriptionDetails(): void {
    this.selectedPrescription = null;
  }

  // =========================
  // DISPENSE PRESCRIPTION
  // =========================

  dispensePrescription(
    prescription: PharmacistPrescription
  ): void {

    if (prescription.status !== 'ACTIVE') {
      this.dispensingError =
        'Cette ordonnance ne peut pas être délivrée.';
      return;
    }

    const confirmed = window.confirm(
      `Voulez-vous vraiment délivrer l'ordonnance #${prescription.id} ?`
    );

    if (!confirmed) {
      return;
    }

    this.dispensingInProgressId = prescription.id;
    this.dispensingMessage = '';
    this.dispensingError = '';

    this.prescriptionService.dispense(prescription.id)
      .pipe(
        finalize(() => {
          this.dispensingInProgressId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({

        next: (response) => {

          this.dispensingMessage =
            response.message ||
            'Ordonnance délivrée avec succès.';

          this.selectedPrescription = null;

          // Refresh active prescriptions
          this.loadPrescriptions();

          // Refresh pharmacy stock and dashboard statistics
          this.loadStock();

          // Refresh history
          this.loadDispensingHistory();

          this.cdr.detectChanges();
        },

        error: (error) => {

          console.error('DISPENSE ERROR:', error);

          if (error.status === 401) {
            this.dispensingError =
              'Session expirée. Veuillez vous reconnecter.';
          } else if (error.status === 403) {
            this.dispensingError =
              'Accès réservé aux pharmaciens.';
          } else if (error.status === 404) {
            this.dispensingError =
              error.error?.message ?? 'Ordonnance introuvable.';
          } else if (error.status === 409) {
            this.dispensingError =
              error.error?.message ??
              'Stock insuffisant ou ordonnance déjà délivrée.';
          } else {
            this.dispensingError =
              error.error?.message ??
              'Erreur lors de la délivrance de l’ordonnance.';
          }

          this.cdr.detectChanges();
        }
      });
  }

  // =========================
  // DISPENSING HISTORY
  // =========================

  loadDispensingHistory(): void {

    this.historyLoading = true;
    this.historyError = '';

    this.prescriptionService.getDispensingHistory()
      .pipe(
        timeout(15000),
        finalize(() => {
          this.historyLoading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({

        next: (data) => {

          this.dispensingHistory = Array.isArray(data) ? data : [];
          this.historyCount = this.dispensingHistory.length;

          this.cdr.detectChanges();
        },

        error: (error) => {

          console.error('DISPENSING HISTORY ERROR:', error);

          if (error.status === 401) {
            this.historyError =
              'Session expirée. Veuillez vous reconnecter.';
          } else if (error.status === 403) {
            this.historyError =
              'Accès réservé aux pharmaciens.';
          } else if (error.name === 'TimeoutError') {
            this.historyError =
              'Le serveur ne répond pas. Veuillez réessayer.';
          } else {
            this.historyError =
              error.error?.message ??
              'Impossible de charger l’historique des délivrances.';
          }

          this.cdr.detectChanges();
        }
      });
  }

  viewHistoryDetails(
    prescription: PharmacistPrescription
  ): void {

    this.historyDetailsLoading = true;
    this.historyError = '';
    this.selectedHistoryPrescription = null;

    this.prescriptionService.getDispensingDetails(prescription.id)
      .pipe(
        timeout(15000),
        finalize(() => {
          this.historyDetailsLoading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({

        next: (data) => {

          this.selectedHistoryPrescription = data;
          this.cdr.detectChanges();
        },

        error: (error) => {

          console.error('HISTORY DETAILS ERROR:', error);

          this.historyError =
            error.error?.message ??
            'Impossible de charger les détails de cette délivrance.';

          this.cdr.detectChanges();
        }
      });
  }

  closeHistoryDetails(): void {
    this.selectedHistoryPrescription = null;
  }

  // =========================
  // DATE FORMAT
  // =========================

  formatPrescriptionDate(value: string | null): string {

    if (!value) {
      return 'Non précisée';
    }

    const date = new Date(value);

    if (Number.isNaN(date.getTime())) {
      return 'Date invalide';
    }

    return new Intl.DateTimeFormat('fr-FR', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric'
    }).format(date);
  }

  formatDateTime(value: string | null | undefined): string {

    if (!value) {
      return 'Non disponible';
    }

    const date = new Date(value);

    if (Number.isNaN(date.getTime())) {
      return 'Date invalide';
    }

    return new Intl.DateTimeFormat('fr-FR', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit'
    }).format(date);
  }
}
