import { CommonModule } from '@angular/common';
import {
  Component,
  OnInit,
  ChangeDetectorRef,
  inject
} from '@angular/core';

import { Router } from '@angular/router';
import { AuthService } from '../../services/auth';

import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';

import { finalize, timeout } from 'rxjs';

import {
  PatientService,
  PatientProfile,
  UpdatePatientProfileRequest,
  UpdatePatientProfileResponse
} from '../../services/patient';

import {
  AppointmentService,
  AvailableDoctor,
  PatientAppointment,
  CreateAppointmentRequest,
  CreateAppointmentResponse
} from '../../services/appointment';

import {
  PrescriptionService,
  Prescription
} from '../../services/prescription';

import {
  NotificationService,
  AppNotification
} from '../../services/notification';

import {
  ConsultationService,
  Consultation
} from '../../services/consultation';

import {
  PaymentService,
  PaymentResponse
} from '../../services/payment';

export type PatientSection =
  | 'dashboard'
  | 'doctors'
  | 'appointments'
  | 'prescriptions'
  | 'notifications'
  | 'profile'
  | 'settings';

@Component({
  selector: 'app-patient',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './patient.html',
  styleUrl: './patient.scss'
})
export class PatientComponent implements OnInit {

  // ===============================
  // NAVIGATION
  // ===============================

  activeSection: PatientSection = 'dashboard';
  isSidebarOpen = false;

  setActiveSection(section: PatientSection): void {
    this.activeSection = section;
    this.isSidebarOpen = false;
    this.isNotificationPanelOpen = false;
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  toggleSidebar(): void {
    this.isSidebarOpen = !this.isSidebarOpen;
  }

  // ===============================
  // SERVICES
  // ===============================

  private readonly patientService = inject(PatientService);
  private readonly appointmentService = inject(AppointmentService);
  private readonly prescriptionService = inject(PrescriptionService);
  private readonly notificationService = inject(NotificationService);
  private readonly consultationService = inject(ConsultationService);
  private readonly paymentService = inject(PaymentService);

  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);

  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  // ===============================
  // LOGOUT
  // ===============================

  logout(): void {
    this.authService.logout();
    this.isSidebarOpen = false;

    this.router.navigate(['/login'], {
      replaceUrl: true
    });
  }

  // ===============================
  // PROFILE
  // ===============================

  profile: PatientProfile | null = null;

  isLoading = false;
  isEditing = false;
  isSaving = false;

  errorMessage = '';
  successMessage = '';

  patientForm = this.fb.group({
    firstName: ['', [Validators.required, Validators.minLength(2)]],
    lastName: ['', [Validators.required, Validators.minLength(2)]],
    phoneNumber: [''],
    dateOfBirth: ['']
  });

  loadProfile(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.patientService.getProfile()
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.isLoading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (profile: PatientProfile) => {
          this.profile = profile;
          this.fillForm(profile);
          this.isEditing = false;
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.errorMessage = this.getErrorMessage(
            error,
            'Impossible de charger votre profil.'
          );
          this.isEditing = false;
          this.cdr.detectChanges();
        }
      });
  }

  private fillForm(profile: PatientProfile): void {
    this.patientForm.patchValue({
      firstName: profile.firstName ?? '',
      lastName: profile.lastName ?? '',
      phoneNumber: profile.phoneNumber ?? '',
      dateOfBirth: profile.dateOfBirth
        ? profile.dateOfBirth.substring(0, 10)
        : ''
    });
  }

  startEditing(): void {
    if (!this.profile) return;

    this.successMessage = '';
    this.errorMessage = '';

    this.fillForm(this.profile);
    this.isEditing = true;
    this.cdr.detectChanges();
  }

  cancelEditing(): void {
    if (this.profile) {
      this.fillForm(this.profile);
    }

    this.isEditing = false;
    this.errorMessage = '';
    this.successMessage = '';
    this.cdr.detectChanges();
  }

  saveProfile(): void {
    if (this.patientForm.invalid || this.isSaving) {
      this.patientForm.markAllAsTouched();
      return;
    }

    const formValue = this.patientForm.getRawValue();

    const data: UpdatePatientProfileRequest = {
      firstName: formValue.firstName?.trim() ?? '',
      lastName: formValue.lastName?.trim() ?? '',
      phoneNumber: formValue.phoneNumber?.trim() || null,
      dateOfBirth: formValue.dateOfBirth || null
    };

    this.isSaving = true;
    this.errorMessage = '';
    this.successMessage = '';

    this.patientService.updateProfile(data)
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.isSaving = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (response: UpdatePatientProfileResponse) => {
          const updatedProfile = this.extractProfile(response);

          if (updatedProfile) {
            this.profile = updatedProfile;
            this.fillForm(updatedProfile);
            this.isEditing = false;
            this.successMessage =
              'Votre profil a été mis à jour avec succès.';
          } else {
            this.isEditing = false;
            this.successMessage = 'Modification enregistrée.';
            this.loadProfile();
          }

          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.errorMessage = this.getErrorMessage(
            error,
            'Impossible de modifier votre profil.'
          );
          this.cdr.detectChanges();
        }
      });
  }

  private extractProfile(
    response: UpdatePatientProfileResponse
  ): PatientProfile | null {
    if ('profile' in response && response.profile) {
      return response.profile;
    }

    if ('id' in response && typeof response.id === 'number') {
      return response as PatientProfile;
    }

    return null;
  }

  // ===============================
  // DOCTORS
  // ===============================

  doctors: AvailableDoctor[] = [];
  isLoadingDoctors = false;

  loadAvailableDoctors(): void {
    this.isLoadingDoctors = true;
    this.appointmentError = '';

    this.appointmentService.getAvailableDoctors()
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.isLoadingDoctors = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (doctors: AvailableDoctor[]) => {
          this.doctors = doctors;
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.appointmentError = this.getErrorMessage(
            error,
            'Impossible de charger la liste des médecins.'
          );
          this.cdr.detectChanges();
        }
      });
  }

  // ===============================
  // APPOINTMENTS
  // ===============================

  appointments: PatientAppointment[] = [];
  consultations: Record<number, Consultation> = {};

  isLoadingAppointments = false;
  isBooking = false;
  cancellingAppointmentId: number | null = null;

  appointmentError = '';
  appointmentSuccess = '';

  appointmentForm = this.fb.group({
    doctorId: [null as number | null, Validators.required],
    appointmentDate: ['', Validators.required],
    appointmentTime: ['', Validators.required],
    reason: ['', Validators.maxLength(1000)]
  });

  get minimumDate(): string {
    const now = new Date();

    const year = now.getFullYear();
    const month = String(now.getMonth() + 1).padStart(2, '0');
    const day = String(now.getDate()).padStart(2, '0');

    return `${year}-${month}-${day}`;
  }

  bookAppointment(): void {
    if (this.appointmentForm.invalid || this.isBooking) {
      this.appointmentForm.markAllAsTouched();
      return;
    }

    const value = this.appointmentForm.getRawValue();

    if (
      !value.doctorId ||
      !value.appointmentDate ||
      !value.appointmentTime
    ) {
      return;
    }

    const localStart = new Date(
      `${value.appointmentDate}T${value.appointmentTime}`
    );

    if (Number.isNaN(localStart.getTime()) || localStart <= new Date()) {
      this.appointmentError =
        'Veuillez choisir une date et une heure dans le futur.';
      return;
    }

    const localEnd = new Date(
      localStart.getTime() + 30 * 60 * 1000
    );

    const data: CreateAppointmentRequest = {
      doctorId: value.doctorId,
      startAt: localStart.toISOString(),
      endAt: localEnd.toISOString(),
      reason: value.reason?.trim() || null
    };

    this.isBooking = true;
    this.appointmentError = '';
    this.appointmentSuccess = '';

    this.appointmentService.createAppointment(data)
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.isBooking = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (response: CreateAppointmentResponse) => {
          this.appointmentSuccess =
            response.message ||
            'Votre demande de rendez-vous a été envoyée.';

          this.appointmentForm.reset({
            doctorId: null,
            appointmentDate: '',
            appointmentTime: '',
            reason: ''
          });

          this.loadAppointments();
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.appointmentError = this.getErrorMessage(
            error,
            'Impossible de réserver ce rendez-vous.'
          );
          this.cdr.detectChanges();
        }
      });
  }

  loadAppointments(): void {
    this.isLoadingAppointments = true;
    this.appointmentError = '';

    this.appointmentService.getMyAppointments()
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.isLoadingAppointments = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (appointments: PatientAppointment[]) => {
          this.appointments = appointments;

          this.consultations = {};
          this.payments = {};

          appointments.forEach(appointment => {
            if (
              appointment.status === 'Confirmed' ||
              appointment.status === 'Completed'
            ) {
              this.loadPaymentByAppointment(
                appointment.appointmentId
              );

              this.loadPatientConsultation(
                appointment.appointmentId
              );
            }
          });

          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.appointmentError = this.getErrorMessage(
            error,
            'Impossible de charger vos rendez-vous.'
          );
          this.cdr.detectChanges();
        }
      });
  }

  // ===============================
  // PAYMENT
  // ===============================

  payments: Record<number, PaymentResponse> = {};

  processingPaymentAppointmentId: number | null = null;
  processingSimulationPaymentId: number | null = null;

  paymentMessages: Record<number, string> = {};
  paymentErrors: Record<number, string> = {};

  loadPaymentByAppointment(appointmentId: number): void {
    this.paymentService.getPaymentByAppointment(appointmentId)
      .pipe(timeout({ first: 15000 }))
      .subscribe({
        next: (response) => {
          this.payments[appointmentId] = response.payment;
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          const status = this.getHttpStatus(error);

          if (status === 404) {
            delete this.payments[appointmentId];
            this.cdr.detectChanges();
            return;
          }

          console.error(
            `Erreur chargement paiement du rendez-vous ${appointmentId}:`,
            error
          );

          this.paymentErrors[appointmentId] =
            this.getErrorMessage(
              error,
              'Impossible de récupérer le statut du paiement.'
            );

          this.cdr.detectChanges();
        }
      });
  }

  initiatePayment(appointmentId: number): void {
    if (this.processingPaymentAppointmentId !== null) {
      return;
    }

    this.processingPaymentAppointmentId = appointmentId;
    this.paymentErrors[appointmentId] = '';
    this.paymentMessages[appointmentId] = '';

    this.paymentService.initiatePayment(appointmentId)
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.processingPaymentAppointmentId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (response) => {
          this.payments[appointmentId] = response.payment;

          this.paymentMessages[appointmentId] =
            response.message || 'Paiement initialisé.';

          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.paymentErrors[appointmentId] = this.getErrorMessage(
            error,
            'Impossible d’initialiser le paiement.'
          );

          this.loadPaymentByAppointment(appointmentId);
          this.cdr.detectChanges();
        }
      });
  }

  simulatePayment(
    paymentId: number,
    appointmentId: number,
    success: boolean
  ): void {
    if (this.processingSimulationPaymentId !== null) {
      return;
    }

    this.processingSimulationPaymentId = paymentId;
    this.paymentErrors[appointmentId] = '';
    this.paymentMessages[appointmentId] = '';

    this.paymentService.simulatePayment(paymentId, success)
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.processingSimulationPaymentId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (response) => {
          this.payments[appointmentId] = response.payment;

          this.paymentMessages[appointmentId] =
            response.message;

          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.paymentErrors[appointmentId] = this.getErrorMessage(
            error,
            'Une erreur est survenue pendant la simulation.'
          );

          this.loadPaymentByAppointment(appointmentId);
          this.cdr.detectChanges();
        }
      });
  }

  getPaymentStatusLabel(status: number): string {
    switch (status) {
      case 0:
        return 'En attente';
      case 1:
        return 'Payé';
      case 2:
        return 'Échoué';
      case 3:
        return 'Remboursé';
      default:
        return 'Inconnu';
    }
  }

  // ===============================
  // VIDEO CONSULTATION
  // ===============================

  loadPatientConsultation(appointmentId: number): void {
    this.consultationService.getForPatient(appointmentId)
      .pipe(timeout({ first: 15000 }))
      .subscribe({
        next: (consultation: Consultation) => {
          this.consultations[appointmentId] = consultation;
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          const status = this.getHttpStatus(error);

          if (status !== 404) {
            console.error(
              'Erreur consultation vidéo patient :',
              error
            );
          }
        }
      });
  }

  canJoinConsultation(appointmentId: number): boolean {
    const consultation = this.consultations[appointmentId];
    const payment = this.payments[appointmentId];

    return !!payment &&
      payment.status === 1 &&
      !!consultation &&
      consultation.status === 'InProgress' &&
      !!consultation.meetingUrl;
  }

  isConsultationCompleted(appointmentId: number): boolean {
    return this.consultations[appointmentId]?.status === 'Completed';
  }

  // ===============================
  // CANCEL APPOINTMENT
  // ===============================

  cancelAppointment(appointment: PatientAppointment): void {
    if (
      appointment.status !== 'Pending' &&
      appointment.status !== 'Confirmed'
    ) {
      return;
    }

    if (this.isConsultationCompleted(appointment.appointmentId)) {
      this.appointmentError =
        'Ce rendez-vous ne peut plus être annulé : la consultation est terminée.';
      return;
    }

    const confirmed = window.confirm(
      `Voulez-vous vraiment annuler le rendez-vous avec Dr ${appointment.doctorFirstName} ${appointment.doctorLastName} ?`
    );

    if (!confirmed) return;

    const reason = window.prompt(
      'Veuillez saisir le motif de votre annulation :'
    );

    if (reason === null) return;

    if (reason.trim().length > 1000) {
      this.appointmentError =
        'Le motif ne doit pas dépasser 1000 caractères.';
      return;
    }

    this.cancellingAppointmentId = appointment.appointmentId;
    this.appointmentError = '';
    this.appointmentSuccess = '';

    this.appointmentService.cancelAppointment(
      appointment.appointmentId,
      reason.trim() || null
    )
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.cancellingAppointmentId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (response) => {
          this.appointmentSuccess =
            response.message || 'Le rendez-vous a été annulé.';

          this.loadAppointments();
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.appointmentError = this.getErrorMessage(
            error,
            'Impossible d’annuler ce rendez-vous.'
          );
          this.cdr.detectChanges();
        }
      });
  }

  // ===============================
  // APPOINTMENT STATUS
  // ===============================

  getStatusLabel(status: string): string {
    switch (status) {
      case 'Pending':
        return 'En attente';
      case 'Confirmed':
        return 'Confirmé';
      case 'Rejected':
        return 'Refusé';
      case 'Cancelled':
        return 'Annulé';
      case 'Completed':
        return 'Terminé';
      default:
        return status;
    }
  }

  getStatusClass(status: string): string {
    switch (status) {
      case 'Pending':
        return 'status-pending';
      case 'Confirmed':
        return 'status-confirmed';
      case 'Rejected':
        return 'status-rejected';
      case 'Cancelled':
        return 'status-cancelled';
      case 'Completed':
        return 'status-completed';
      default:
        return '';
    }
  }

  // ===============================
  // PRESCRIPTIONS
  // ===============================

  prescriptions: Prescription[] = [];
  isLoadingPrescriptions = false;
  prescriptionError = '';

  downloadingPrescriptionId: number | null = null;
  prescriptionDownloadError = '';

  loadPrescriptions(): void {
    this.isLoadingPrescriptions = true;
    this.prescriptionError = '';
    this.prescriptionDownloadError = '';

    this.prescriptionService.getPatientPrescriptions()
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.isLoadingPrescriptions = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (prescriptions: Prescription[]) => {
          this.prescriptions = prescriptions;
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.prescriptionError = this.getErrorMessage(
            error,
            'Impossible de charger vos ordonnances.'
          );
          this.cdr.detectChanges();
        }
      });
  }

  downloadPrescriptionPdf(prescription: Prescription): void {
    if (this.downloadingPrescriptionId !== null) {
      return;
    }

    this.downloadingPrescriptionId = prescription.id;
    this.prescriptionDownloadError = '';

    this.prescriptionService
      .downloadPrescriptionPdf(prescription.id)
      .pipe(
        timeout({ first: 30000 }),
        finalize(() => {
          this.downloadingPrescriptionId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (pdf: Blob) => {
          const url = window.URL.createObjectURL(
            new Blob([pdf], { type: 'application/pdf' })
          );

          const link = document.createElement('a');
          link.href = url;
          link.download = `ordonnance-${prescription.id}.pdf`;

          document.body.appendChild(link);
          link.click();
          document.body.removeChild(link);

          window.setTimeout(() => {
            window.URL.revokeObjectURL(url);
          }, 1000);

          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          console.error('Erreur téléchargement PDF :', error);

          const status = this.getHttpStatus(error);

          if (status === 409) {
            this.prescriptionDownloadError =
              'Le PDF ne peut pas être généré : la signature est absente ou invalide.';
          } else if (status === 401 || status === 403) {
            this.prescriptionDownloadError =
              'Vous devez être connecté avec votre compte patient.';
          } else if (status === 404) {
            this.prescriptionDownloadError =
              'Cette ordonnance est introuvable.';
          } else {
            this.prescriptionDownloadError =
              'Impossible de télécharger cette ordonnance. Réessayez.';
          }

          this.cdr.detectChanges();
        }
      });
  }

  // ===============================
  // NOTIFICATIONS
  // ===============================

  notifications: AppNotification[] = [];
  unreadCount = 0;

  isLoadingNotifications = false;
  isNotificationPanelOpen = false;

  notificationError = '';
  isMarkingAllRead = false;
  markingNotificationId: number | null = null;

  loadNotifications(): void {
    this.isLoadingNotifications = true;
    this.notificationError = '';

    this.notificationService.getMyNotifications()
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.isLoadingNotifications = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (notifications: AppNotification[]) => {
          this.notifications = notifications;
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.notificationError = this.getErrorMessage(
            error,
            'Impossible de charger les notifications.'
          );
          this.cdr.detectChanges();
        }
      });
  }

  loadUnreadCount(): void {
    this.notificationService.getUnreadCount()
      .pipe(timeout({ first: 15000 }))
      .subscribe({
        next: (response) => {
          this.unreadCount = response.unreadCount;
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          console.error('Erreur chargement unread count:', error);
        }
      });
  }

  toggleNotificationPanel(): void {
    this.isNotificationPanelOpen = !this.isNotificationPanelOpen;

    if (this.isNotificationPanelOpen) {
      this.loadNotifications();
      this.loadUnreadCount();
    }
  }

  markNotificationAsRead(notification: AppNotification): void {
    if (notification.isRead || this.markingNotificationId !== null) {
      return;
    }

    this.markingNotificationId = notification.id;

    this.notificationService.markAsRead(notification.id)
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.markingNotificationId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: () => {
          notification.isRead = true;
          this.loadUnreadCount();
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.notificationError = this.getErrorMessage(
            error,
            'Impossible de marquer cette notification comme lue.'
          );
          this.cdr.detectChanges();
        }
      });
  }

  markAllNotificationsAsRead(): void {
    if (this.unreadCount === 0 || this.isMarkingAllRead) {
      return;
    }

    this.isMarkingAllRead = true;
    this.notificationError = '';

    this.notificationService.markAllAsRead()
      .pipe(
        timeout({ first: 15000 }),
        finalize(() => {
          this.isMarkingAllRead = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: () => {
          this.notifications.forEach(notification => {
            notification.isRead = true;
          });

          this.unreadCount = 0;
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          this.notificationError = this.getErrorMessage(
            error,
            'Impossible de marquer toutes les notifications comme lues.'
          );
          this.cdr.detectChanges();
        }
      });
  }

  // ===============================
  // ERROR HANDLING
  // ===============================

  private getHttpStatus(error: unknown): number | undefined {
    if (
      typeof error === 'object' &&
      error !== null &&
      'status' in error
    ) {
      return (error as { status?: number }).status;
    }

    return undefined;
  }

  private getErrorMessage(
    error: unknown,
    fallback: string
  ): string {
    if (
      typeof error === 'object' &&
      error !== null &&
      'name' in error &&
      error.name === 'TimeoutError'
    ) {
      return 'Le serveur met trop de temps à répondre. Réessayez.';
    }

    if (
      typeof error === 'object' &&
      error !== null &&
      'error' in error
    ) {
      const serverError = error.error;

      if (typeof serverError === 'string') {
        return serverError;
      }

      if (
        typeof serverError === 'object' &&
        serverError !== null &&
        'message' in serverError &&
        typeof serverError.message === 'string'
      ) {
        return serverError.message;
      }

      if (
        typeof serverError === 'object' &&
        serverError !== null &&
        'title' in serverError &&
        typeof serverError.title === 'string'
      ) {
        return serverError.title;
      }
    }

    return fallback;
  }

  // ===============================
  // INITIALIZATION
  // ===============================

  ngOnInit(): void {
    this.loadProfile();
    this.loadAvailableDoctors();
    this.loadAppointments();
    this.loadPrescriptions();
    this.loadNotifications();
    this.loadUnreadCount();
  }
}