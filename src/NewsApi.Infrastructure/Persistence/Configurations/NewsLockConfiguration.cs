using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NewsApi.Domain.Entities;

namespace NewsApi.Infrastructure.Persistence.Configurations;

public class NewsLockConfiguration : IEntityTypeConfiguration<NewsLock>
{
    public void Configure(EntityTypeBuilder<NewsLock> builder)
    {
        builder.ToTable("news_locks");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id");

        builder.Property(e => e.NewsId)
            .HasColumnName("news_id");

        builder.Property(e => e.LockedByUserId)
            .HasColumnName("locked_by_user_id");

        builder.Property(e => e.LockedAt)
            .HasColumnName("locked_at");

        builder.HasIndex(e => e.NewsId)
            .IsUnique();

        builder.HasOne(e => e.News)
            .WithOne(n => n.Lock)
            .HasForeignKey<NewsLock>(e => e.NewsId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.LockedByUser)
            .WithMany(u => u.Locks)
            .HasForeignKey(e => e.LockedByUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
