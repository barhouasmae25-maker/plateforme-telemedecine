
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  Component,
  OnInit,
  ChangeDetectorRef,
  inject
} from '@angular/core';
import { finalize, timeout } from 'rxjs';

import {
  AppointmentService,
  DoctorAppointment
} from '../../services/appointment';

import {
  PrescriptionService,
  Prescription,
  CreatePrescriptionRequest,
  SignatureVerificationResponse
} from '../../services/prescription';

import {
  MedicineService,
  Medicine
} from '../../services/medicine';

import {
  ConsultationService,
  Consultation,
  ConsultationResponse
} from '../../services/consultation';

interface PrescriptionFormItem {
  medicineId: number | null;
  dosage: string;
  frequency: string;
  duration: string;
  quantity: number;
  instructions: string;
}

type DoctorSection =
  | 'dashboard'
  | 'appointments'
  | 'patients'
  | 'consultations'
  | 'prescriptions'
  | 'signatures';

type DoctorAppointmentApiResponse = DoctorAppointment & {
  CancellationReason?: string | null;
};

@Component({
  selector: 'app-medecin',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './medecin.html',
  styleUrl: './medecin.scss'
})
export class Medecin implements OnInit {

  private appointmentService = inject(AppointmentService);
  private prescriptionService = inject(PrescriptionService);
  private medicineService = inject(MedicineService);
  private consultationService = inject(ConsultationService);
  private cdr = inject(ChangeDetectorRef);

  // NAVIGATION
  activeSection: DoctorSection = 'dashboard';

  setActiveSection(section: DoctorSection): void {
    this.activeSection = section;
    this.errorMessage = '';
    this.successMessage = '';
  }

  // DATA
  appointments: DoctorAppointment[] = [];
  prescriptions: Prescription[] = [];
  medicines: Medicine[] = [];
  consultations: Record<number, Consultation> = {};
  consultationProcessingId: number | null = null;

  // LOADING STATES
  isLoading = false;
  isPrescriptionLoading = false;
  isMedicineLoading = false;
  isSavingPrescription = false;
  processingId: number | null = null;

  // MESSAGES
  errorMessage = '';
  successMessage = '';

  // FILTERS
  selectedFilter = 'ALL';

  // PRESCRIPTION FORM
  showPrescriptionForm = false;
  selectedPatientId: number | null = null;
  prescriptionForm = { notes: '', validUntil: '' };
  prescriptionItems: PrescriptionFormItem[] = [this.createEmptyItem()];

  // DIGITAL SIGNATURE
  signingPrescriptionId: number | null = null;
  verifyingPrescriptionId: number | null = null;
  signatureVerification: Record<number, SignatureVerificationResponse> = {};

  ngOnInit(): void {
    this.loadAppointments();
    this.loadDoctorPrescriptions();
    this.loadMedicines();
  }

  private createEmptyItem(): PrescriptionFormItem {
    return {
      medicineId: null,
      dosage: '',
      frequency: '',
      duration: '',
      quantity: 1,
      instructions: ''
    };
  }

  // MEDICINES
  loadMedicines(): void {
    this.isMedicineLoading = true;

    this.medicineService.getAll()
      .pipe(
        timeout(15000),
        finalize(() => {
          this.isMedicineLoading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: data => {
          this.medicines = data;
        },
        error: error => {
          console.error('Erreur chargement médicaments:', error);

          if (error.status === 401) {
            this.errorMessage = 'Session expirée. Veuillez vous reconnecter.';
          } else if (error.status === 403) {
            this.errorMessage = 'Accès refusé à la liste des médicaments.';
          } else {
            this.errorMessage = 'Impossible de charger les médicaments.';
          }
        }
      });
  }

  // PATIENTS
  get availablePatients(): DoctorAppointment[] {
    const patients = new Map<number, DoctorAppointment>();

    this.appointments.forEach(appointment => {
      patients.set(appointment.patientId, appointment);
    });

    return Array.from(patients.values());
  }

  // CONFIRMED APPOINTMENTS
  get confirmedAppointments(): DoctorAppointment[] {
    return this.appointments.filter(
      appointment => appointment.status?.toUpperCase() === 'CONFIRMED'
    );
  }

  // DATES
  get minimumValidDate(): string {
    const date = new Date();
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');

    return `${year}-${month}-${day}`;
  }

  // APPOINTMENTS
  loadAppointments(): void {
    if (this.isLoading) return;

    this.isLoading = true;
    this.errorMessage = '';

    this.appointmentService.getDoctorAppointments()
      .pipe(
        timeout(15000),
        finalize(() => {
          this.isLoading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: data => {
          const receivedAppointments =
            Array.isArray(data) ? data : [];

          // Normalisation du nom de la propriété :
          // cancellationReason ou CancellationReason
          this.appointments = receivedAppointments.map(
            (appointment: DoctorAppointmentApiResponse) => ({
              ...appointment,
              cancellationReason:
                appointment.cancellationReason ??
                appointment.CancellationReason ??
                null
            })
          );

          // Vérification des données reçues depuis l'API
          console.log('Doctor appointments API:', data);

          console.log(
            'Rendez-vous annulés:',
            this.appointments.filter(
              appointment =>
                appointment.status?.toUpperCase() === 'CANCELLED'
            )
          );

          // Chargement des téléconsultations confirmées
          this.appointments
            .filter(
              appointment =>
                appointment.status?.toUpperCase() === 'CONFIRMED'
            )
            .forEach(appointment => {
              this.loadConsultation(appointment.appointmentId);
            });

          this.cdr.detectChanges();
        },
        error: error => {
          console.error('Erreur chargement rendez-vous:', error);

          if (error.name === 'TimeoutError') {
            this.errorMessage = 'Le serveur ne répond pas. Veuillez réessayer.';
          } else if (error.status === 401) {
            this.errorMessage = 'Session expirée. Veuillez vous reconnecter.';
          } else if (error.status === 403) {
            this.errorMessage = 'Accès refusé. Votre compte médecin est nécessaire.';
          } else {
            this.errorMessage = 'Impossible de charger les rendez-vous.';
          }
        }
      });
  }

  // PRESCRIPTIONS
  loadDoctorPrescriptions(): void {
    this.isPrescriptionLoading = true;

    this.prescriptionService.getDoctorPrescriptions()
      .pipe(
        timeout(15000),
        finalize(() => {
          this.isPrescriptionLoading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: data => {
          this.prescriptions = data;
        },
        error: error => {
          console.error('Erreur chargement ordonnances:', error);

          if (error.status === 401) {
            this.errorMessage = 'Session expirée. Veuillez vous reconnecter.';
          } else {
            this.errorMessage = 'Impossible de charger les ordonnances.';
          }
        }
      });
  }

  // SIGN DIGITAL PRESCRIPTION
  signPrescription(prescription: Prescription): void {
    if (
      !prescription ||
      !Number.isInteger(Number(prescription.id)) ||
      Number(prescription.id) <= 0
    ) {
      this.errorMessage = 'Identifiant de l’ordonnance invalide.';
      console.error('Prescription invalide:', prescription);
      return;
    }

    const prescriptionId = Number(prescription.id);

    if (prescription.isSigned || this.signingPrescriptionId !== null) {
      return;
    }

    const confirmed = window.confirm(
      `Voulez-vous signer électroniquement l'ordonnance N° ${prescriptionId} ?`
    );

    if (!confirmed) return;

    this.signingPrescriptionId = prescriptionId;
    this.errorMessage = '';
    this.successMessage = '';

    console.log('Prescription ID envoyé pour signature:', prescriptionId);

    this.prescriptionService.signPrescription(prescriptionId)
      .pipe(
        timeout(15000),
        finalize(() => {
          this.signingPrescriptionId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: response => {
          const index = this.prescriptions.findIndex(
            prescription => prescription.id === prescriptionId
          );

          if (index !== -1) {
            this.prescriptions[index] = response;
          }

          const updatedVerification = {
            ...this.signatureVerification
          };

          delete updatedVerification[prescriptionId];

          this.signatureVerification = updatedVerification;

          this.successMessage =
            `L'ordonnance N° ${prescriptionId} a été signée avec succès.`;

          this.cdr.detectChanges();
        },
        error: error => {
          console.error('Erreur signature ordonnance:', error);

          if (error.name === 'TimeoutError') {
            this.errorMessage = 'Le serveur ne répond pas. Veuillez réessayer.';
          } else if (error.status === 401) {
            this.errorMessage = 'Session expirée. Veuillez vous reconnecter.';
          } else if (error.status === 403) {
            this.errorMessage = 'Vous ne pouvez pas signer cette ordonnance.';
          } else if (error.status === 404) {
            this.errorMessage = error.error?.message ||
              'Ordonnance introuvable. Vérifiez son identifiant et la route API.';
          } else {
            this.errorMessage = error.error?.message ||
              'Impossible de signer cette ordonnance.';
          }

          this.cdr.detectChanges();
        }
      });
  }

  // VERIFY DIGITAL SIGNATURE
  verifyPrescriptionSignature(prescriptionId: number): void {
    const id = Number(prescriptionId);

    if (!Number.isInteger(id) || id <= 0) {
      this.errorMessage = 'Identifiant de l’ordonnance invalide.';
      return;
    }

    if (this.verifyingPrescriptionId !== null) return;

    this.verifyingPrescriptionId = id;
    this.errorMessage = '';
    this.successMessage = '';

    const updatedVerification = {
      ...this.signatureVerification
    };

    delete updatedVerification[id];

    this.signatureVerification = updatedVerification;
    this.cdr.detectChanges();

    console.log('Prescription ID envoyé pour vérification:', id);

    this.prescriptionService.verifyPrescriptionSignature(id)
      .pipe(
        timeout(10000),
        finalize(() => {
          this.verifyingPrescriptionId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: response => {
          this.signatureVerification = {
            ...this.signatureVerification,
            [id]: response
          };

          console.log('Résultat vérification signature:', response);
          this.cdr.detectChanges();
        },
        error: error => {
          console.error('Erreur vérification signature:', error);

          if (error.name === 'TimeoutError') {
            this.errorMessage = 'La vérification a dépassé le délai autorisé.';
          } else if (error.status === 401) {
            this.errorMessage = 'Session expirée. Veuillez vous reconnecter.';
          } else if (error.status === 403) {
            this.errorMessage = 'Vous ne pouvez pas vérifier cette ordonnance.';
          } else {
            this.errorMessage = error.error?.message ||
              'Impossible de vérifier la signature électronique.';
          }

          this.cdr.detectChanges();
        }
      });
  }

  // PRESCRIPTION FORM
  openPrescriptionForm(): void {
    this.errorMessage = '';
    this.successMessage = '';
    this.showPrescriptionForm = true;
    this.selectedPatientId = null;
    this.prescriptionForm = { notes: '', validUntil: '' };
    this.prescriptionItems = [this.createEmptyItem()];

    if (this.medicines.length === 0) {
      this.loadMedicines();
    }
  }

  closePrescriptionForm(): void {
    this.showPrescriptionForm = false;
    this.errorMessage = '';
  }

  addPrescriptionItem(): void {
    this.prescriptionItems.push(this.createEmptyItem());
  }

  removePrescriptionItem(index: number): void {
    this.prescriptionItems.splice(index, 1);
  }

  submitPrescription(): void {
    this.errorMessage = '';
    this.successMessage = '';

    if (this.selectedPatientId === null) {
      this.errorMessage = 'Veuillez sélectionner un patient.';
      return;
    }

    if (this.prescriptionItems.length === 0) {
      this.errorMessage = 'Veuillez ajouter au moins un médicament.';
      return;
    }

    const invalidItem = this.prescriptionItems.some(item =>
      item.medicineId === null ||
      !item.dosage.trim() ||
      !item.frequency.trim() ||
      !item.duration.trim() ||
      !Number.isInteger(Number(item.quantity)) ||
      Number(item.quantity) < 1
    );

    if (invalidItem) {
      this.errorMessage =
        'Veuillez sélectionner un médicament et remplir correctement ses informations.';
      return;
    }

    if (this.isSavingPrescription) return;

    let validUntil: string | null = null;

    if (this.prescriptionForm.validUntil) {
      validUntil = new Date(
        `${this.prescriptionForm.validUntil}T23:59:59`
      ).toISOString();
    }

    const request: CreatePrescriptionRequest = {
      patientId: this.selectedPatientId,
      notes: this.prescriptionForm.notes.trim() || null,
      validUntil,
      items: this.prescriptionItems.map(item => ({
        medicineId: Number(item.medicineId),
        dosage: item.dosage.trim(),
        frequency: item.frequency.trim(),
        duration: item.duration.trim(),
        quantity: Number(item.quantity),
        instructions: item.instructions.trim() || null
      }))
    };

    this.isSavingPrescription = true;

    this.prescriptionService.createPrescription(request)
      .pipe(
        timeout(15000),
        finalize(() => {
          this.isSavingPrescription = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: response => {
          this.successMessage =
            `Ordonnance N° ${response.id} créée avec succès.`;

          this.showPrescriptionForm = false;
          this.prescriptionForm = { notes: '', validUntil: '' };
          this.prescriptionItems = [this.createEmptyItem()];
          this.selectedPatientId = null;

          this.loadDoctorPrescriptions();
        },
        error: error => {
          console.error('Erreur création ordonnance:', error);

          if (error.name === 'TimeoutError') {
            this.errorMessage = 'Le serveur ne répond pas. Veuillez réessayer.';
          } else if (error.status === 401) {
            this.errorMessage = 'Session expirée. Veuillez vous reconnecter.';
          } else if (error.status === 403) {
            this.errorMessage = 'Vous n’avez pas le droit de créer une ordonnance.';
          } else {
            this.errorMessage = error.error?.message ||
              'Impossible de créer une ordonnance.';
          }
        }
      });
  }

  // FILTERS
  resetFilters(): void {
    this.selectedFilter = 'ALL';
    this.errorMessage = '';
    this.successMessage = '';
  }

  get filteredAppointments(): DoctorAppointment[] {
    if (this.selectedFilter === 'ALL') {
      return this.appointments;
    }

    return this.appointments.filter(
      appointment =>
        appointment.status?.toUpperCase() === this.selectedFilter
    );
  }

  // STATISTICS
  get totalAppointments(): number {
    return this.appointments.length;
  }

  get pendingCount(): number {
    return this.appointments.filter(
      appointment => appointment.status?.toUpperCase() === 'PENDING'
    ).length;
  }

  get confirmedCount(): number {
    return this.appointments.filter(
      appointment => appointment.status?.toUpperCase() === 'CONFIRMED'
    ).length;
  }

  get rejectedCount(): number {
    return this.appointments.filter(
      appointment => appointment.status?.toUpperCase() === 'REJECTED'
    ).length;
  }

  get cancelledCount(): number {
    return this.appointments.filter(
      appointment => appointment.status?.toUpperCase() === 'CANCELLED'
    ).length;
  }

  isPending(status: string): boolean {
    return status?.toUpperCase() === 'PENDING';
  }

  // UPDATE APPOINTMENT STATUS
  acceptAppointment(appointment: DoctorAppointment): void {
    this.updateStatus(appointment, 'Confirmed');
  }

  rejectAppointment(appointment: DoctorAppointment): void {
    const confirmed = window.confirm(
      'Voulez-vous vraiment refuser ce rendez-vous ?'
    );

    if (!confirmed) return;

    this.updateStatus(appointment, 'Rejected');
  }

  private updateStatus(
    appointment: DoctorAppointment,
    status: 'Confirmed' | 'Rejected'
  ): void {
    if (this.processingId !== null) return;

    this.processingId = appointment.appointmentId;
    this.errorMessage = '';
    this.successMessage = '';

    this.appointmentService.updateAppointmentStatus(
      appointment.appointmentId,
      status
    )
      .pipe(
        timeout(15000),
        finalize(() => {
          this.processingId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: response => {
          appointment.status = status;

          this.successMessage = response.message ||
            'Statut du rendez-vous modifié avec succès.';
        },
        error: error => {
          console.error('Erreur modification statut:', error);

          if (error.name === 'TimeoutError') {
            this.errorMessage = 'Le serveur ne répond pas. Veuillez réessayer.';
          } else if (error.status === 401) {
            this.errorMessage = 'Session expirée. Veuillez vous reconnecter.';
          } else if (error.status === 403) {
            this.errorMessage =
              'Vous n’avez pas le droit de modifier ce rendez-vous.';
          } else {
            this.errorMessage = error.error?.message ||
              'Impossible de modifier le statut du rendez-vous.';
          }
        }
      });
  }

  // STATUS DISPLAY
  getStatusLabel(status: string): string {
    switch (status?.toUpperCase()) {
      case 'PENDING': return 'En attente';
      case 'CONFIRMED': return 'Confirmé';
      case 'REJECTED': return 'Refusé';
      case 'CANCELLED': return 'Annulé';
      default: return status;
    }
  }

  getStatusClass(status: string): string {
    switch (status?.toUpperCase()) {
      case 'PENDING': return 'status-pending';
      case 'CONFIRMED': return 'status-confirmed';
      case 'REJECTED': return 'status-rejected';
      case 'CANCELLED': return 'status-cancelled';
      default: return '';
    }
  }

  // PAYMENT DISPLAY
  getPaymentStatusLabel(status: string | null): string {
    switch (status?.toUpperCase()) {
      case 'PAID': return 'Payé';
      case 'PENDING': return 'En attente';
      case 'FAILED': return 'Échoué';
      case 'REFUNDED': return 'Remboursé';
      default: return 'Aucun paiement';
    }
  }

  getPaymentStatusClass(status: string | null): string {
    switch (status?.toUpperCase()) {
      case 'PAID': return 'status-confirmed';
      case 'PENDING': return 'status-pending';
      case 'FAILED': return 'status-rejected';
      case 'REFUNDED': return 'status-pending';
      default: return 'status-pending';
    }
  }

  // DATE FORMATTING
  formatDate(date: string): string {
    return new Date(date).toLocaleDateString('fr-FR', {
      day: '2-digit',
      month: 'long',
      year: 'numeric'
    });
  }

  formatTime(date: string): string {
    return new Date(date).toLocaleTimeString('fr-FR', {
      hour: '2-digit',
      minute: '2-digit'
    });
  }

  // VIDEO CONSULTATION
  loadConsultation(appointmentId: number): void {
    this.consultationService.getForDoctor(appointmentId)
      .pipe(timeout(15000))
      .subscribe({
        next: consultation => {
          this.consultations[appointmentId] = consultation;
          this.cdr.detectChanges();
        },
        error: error => {
          if (error.status !== 404) {
            console.error('Erreur récupération consultation:', error);
          }
        }
      });
  }

  startConsultation(appointmentId: number): void {
    if (this.consultationProcessingId !== null) return;

    this.consultationProcessingId = appointmentId;
    this.errorMessage = '';
    this.successMessage = '';

    this.consultationService.startConsultation(appointmentId)
      .pipe(
        timeout(15000),
        finalize(() => {
          this.consultationProcessingId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (response: ConsultationResponse) => {
          this.consultations[appointmentId] = response.consultation;
          this.successMessage = response.message;
        },
        error: error => {
          console.error('Erreur démarrage consultation:', error);
          this.errorMessage = error.error?.message ||
            'Impossible de démarrer la consultation.';
        }
      });
  }

  endConsultation(appointmentId: number): void {
    const confirmed = window.confirm(
      'Voulez-vous vraiment terminer cette consultation ?'
    );

    if (!confirmed || this.consultationProcessingId !== null) return;

    this.consultationProcessingId = appointmentId;
    this.errorMessage = '';
    this.successMessage = '';

    this.consultationService.endConsultation(appointmentId)
      .pipe(
        timeout(15000),
        finalize(() => {
          this.consultationProcessingId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (response: ConsultationResponse) => {
          this.consultations[appointmentId] = response.consultation;
          this.successMessage = response.message;
        },
        error: error => {
          console.error('Erreur fin consultation:', error);
          this.errorMessage = error.error?.message ||
            'Impossible de terminer la consultation.';
        }
      });
  }
}
