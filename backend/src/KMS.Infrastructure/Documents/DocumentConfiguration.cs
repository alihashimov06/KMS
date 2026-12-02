using KMS.Domain.Documents;
using KMS.Domain.Organization;
using KMS.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Documents;

public static class DocumentConfiguration
{
    public static void ConfigureDocuments(this ModelBuilder model)
    {
        var doc = model.Entity<Document>();
        doc.ToTable("Documents");
        doc.Property(d => d.Title).HasMaxLength(200);
        doc.Property(d => d.Category).HasMaxLength(80);
        doc.Property(d => d.Status).HasMaxLength(20);
        doc.HasIndex(d => new { d.DepartmentId, d.CreatedAt });
        doc.HasOne<Department>().WithMany().HasForeignKey(d => d.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        doc.HasOne<ApplicationUser>().WithMany().HasForeignKey(d => d.AuthorId).OnDelete(DeleteBehavior.Restrict);

        var version = model.Entity<DocumentVersion>();
        version.ToTable("DocumentVersions");
        version.HasKey(v => new { v.DocumentId, v.Number });
        version.HasOne<Document>().WithMany(d => d.Versions).HasForeignKey(v => v.DocumentId);
        version.HasOne<ApplicationUser>().WithMany().HasForeignKey(v => v.UploadedBy).OnDelete(DeleteBehavior.Restrict);
        version.Property(v => v.FileName).HasMaxLength(255);
        version.Property(v => v.ContentType).HasMaxLength(100);

        var review = model.Entity<DocumentReviewEvent>();
        review.ToTable("DocumentReviewEvents");
        review.HasOne<DocumentVersion>().WithMany(v => v.ReviewEvents)
            .HasForeignKey(e => new { e.DocumentId, e.Version });
        review.HasOne<ApplicationUser>().WithMany().HasForeignKey(e => e.ActorId).OnDelete(DeleteBehavior.Restrict);
        review.Property(e => e.Status).HasMaxLength(20);
        review.Property(e => e.Comment).HasMaxLength(2000);
    }
}
