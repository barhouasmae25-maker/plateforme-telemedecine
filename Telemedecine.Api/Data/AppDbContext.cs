
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Telemedecine.Api.Models;

namespace Telemedecine.Api.Data;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // DATABASE TABLES

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Consultation> Consultations => Set<Consultation>();
    public DbSet<Pharmacist> Pharmacists => Set<Pharmacist>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<PharmacyStock> PharmacyStocks => Set<PharmacyStock>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();

    public DbSet<PrescriptionDispensing> PrescriptionDispensings
        => Set<PrescriptionDispensing>();

    public DbSet<Notification> Notifications
        => Set<Notification>();

    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // DOCTOR

        builder.Entity<Doctor>()
            .HasIndex(d => d.UserId)
            .IsUnique();

        builder.Entity<Doctor>()
            .HasIndex(d => d.LicenseNumber)
            .IsUnique();

        builder.Entity<Doctor>()
            .HasOne(d => d.User)
            .WithOne()
            .HasForeignKey<Doctor>(d => d.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Doctor>()
            .Property(d => d.ConsultationFee)
            .HasPrecision(10, 2);

        // PATIENT

        builder.Entity<Patient>()
            .HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // APPOINTMENT

        builder.Entity<Appointment>()
            .HasOne(a => a.Patient)
            .WithMany()
            .HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Doctor)
            .WithMany()
            .HasForeignKey(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasIndex(a => new { a.DoctorId, a.StartAt });

        builder.Entity<Appointment>()
            .Property(a => a.Status)
            .HasConversion<string>();

        builder.Entity<Appointment>()
            .Property(a => a.CancellationReason)
            .HasMaxLength(1000);

        // CONSULTATION - ONE TO ONE

        builder.Entity<Consultation>()
            .HasOne(c => c.Appointment)
            .WithOne(a => a.Consultation)
            .HasForeignKey<Consultation>(c => c.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Consultation>()
            .HasIndex(c => c.AppointmentId)
            .IsUnique();

        builder.Entity<Consultation>()
            .Property(c => c.Status)
            .HasConversion<string>();

        // PAYMENT - ONE TO ONE

        builder.Entity<Payment>()
            .HasOne(p => p.Appointment)
            .WithOne()
            .HasForeignKey<Payment>(p => p.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Payment>()
            .HasIndex(p => p.AppointmentId)
            .IsUnique();

        builder.Entity<Payment>()
            .Property(p => p.Amount)
            .HasPrecision(10, 2);

        builder.Entity<Payment>()
            .Property(p => p.Status)
            .HasConversion<string>();

        // PHARMACIST

        builder.Entity<Pharmacist>()
            .HasIndex(p => p.UserId)
            .IsUnique();

        builder.Entity<Pharmacist>()
            .HasIndex(p => p.LicenseNumber)
            .IsUnique();

        builder.Entity<Pharmacist>()
            .HasOne(p => p.User)
            .WithOne()
            .HasForeignKey<Pharmacist>(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // PHARMACY STOCK

        builder.Entity<PharmacyStock>()
            .HasOne(s => s.Pharmacist)
            .WithMany()
            .HasForeignKey(s => s.PharmacistId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PharmacyStock>()
            .HasOne(s => s.Medicine)
            .WithMany()
            .HasForeignKey(s => s.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PharmacyStock>()
            .HasIndex(s => new { s.PharmacistId, s.MedicineId })
            .IsUnique();

        builder.Entity<PharmacyStock>()
            .Property(s => s.UnitPrice)
            .HasPrecision(10, 2);

        // PRESCRIPTION

        builder.Entity<Prescription>()
            .HasOne(p => p.Patient)
            .WithMany()
            .HasForeignKey(p => p.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Prescription>()
            .HasOne(p => p.Doctor)
            .WithMany()
            .HasForeignKey(p => p.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Prescription>()
            .HasOne(p => p.DispensedByPharmacist)
            .WithMany()
            .HasForeignKey(p => p.DispensedByPharmacistId)
            .OnDelete(DeleteBehavior.Restrict);

        // PRESCRIPTION ITEMS

        builder.Entity<PrescriptionItem>()
            .HasOne(i => i.Prescription)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.PrescriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PrescriptionItem>()
            .HasOne(i => i.Medicine)
            .WithMany()
            .HasForeignKey(i => i.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);

        // PRESCRIPTION DISPENSING HISTORY

        builder.Entity<PrescriptionDispensing>()
            .HasOne(d => d.Prescription)
            .WithOne(p => p.Dispensing)
            .HasForeignKey<PrescriptionDispensing>(
                d => d.PrescriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PrescriptionDispensing>()
            .HasOne(d => d.Pharmacist)
            .WithMany()
            .HasForeignKey(d => d.PharmacistId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PrescriptionDispensing>()
            .HasIndex(d => d.PrescriptionId)
            .IsUnique();

        // NOTIFICATIONS

        builder.Entity<Notification>()
            .HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Notification>()
            .HasIndex(n => new
            {
                n.UserId,
                n.IsRead,
                n.CreatedAt
            });

        builder.Entity<Notification>()
            .Property(n => n.Title)
            .HasMaxLength(150);

        builder.Entity<Notification>()
            .Property(n => n.Message)
            .HasMaxLength(1000);

        builder.Entity<Notification>()
            .Property(n => n.Type)
            .HasMaxLength(50);
    }
}
