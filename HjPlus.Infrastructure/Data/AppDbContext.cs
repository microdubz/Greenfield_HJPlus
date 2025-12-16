using Microsoft.EntityFrameworkCore;
using HjPlus.Core.Entities;
using HjPlus.Core.Enums;

namespace HjPlus.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Entitás táblák
        public DbSet<Employee> Employees { get; set; }
        public DbSet<EmployeeStatusHistory> EmployeeStatusHistories { get; set; }
        public DbSet<ContractHourHistory> ContractHourHistories { get; set; }
        public DbSet<OvertimeRecord> OvertimeRecords { get; set; }
        public DbSet<WorkLog> WorkLogs { get; set; }
        public DbSet<Project> Projects { get; set; }
        public DbSet<ProjectTopicCode> ProjectTopicCodes { get; set; }
        public DbSet<WeekAllocation> WeekAllocations { get; set; }
        public DbSet<SpecialDate> SpecialDates { get; set; }
        public DbSet<ActivityDefinition> ActivityDefinitions { get; set; }
        public DbSet<ProjectComponent> ProjectComponents { get; set; }
        public DbSet<ProjectHourBudget> ProjectHourBudgets { get; set; }
        public DbSet<ProjectDocument> ProjectDocuments { get; set; }

        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<CostCenter> CostCenters { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Itt konfiguráljuk a relációkat és megszorításokat

            // Employee konfiguráció
            modelBuilder.Entity<Employee>()
                .HasMany(e => e.StatusHistory)
                .WithOne(s => s.Employee)
                .HasForeignKey(s => s.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Employee>()
                .HasMany(e => e.ContractHistory)
                .WithOne(c => c.Employee)
                .HasForeignKey(c => c.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Employee>()
                .HasMany(e => e.OvertimeRecords)
                .WithOne(o => o.Employee)
                .HasForeignKey(o => o.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Employee>()
                .HasMany(e => e.WorkLogs)
                .WithOne(w => w.Employee)
                .HasForeignKey(w => w.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict); // Ne töröljük a jelentéseket, ha a dolgozót törlik (audit)

            // Projekt konfiguráció
            modelBuilder.Entity<Project>()
                .HasMany(p => p.TopicCodes)
                .WithOne(tc => tc.Project)
                .HasForeignKey(tc => tc.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}